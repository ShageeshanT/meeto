using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Cicada;

// The on-device AI: llama.cpp's server for notes and translation, whisper.cpp's server for speech.
// Servers start when first needed, stop when idle, and die with the app (a job object kills them
// even if the app crashes), so nothing stays in memory after Cicada closes.
public sealed class LocalAI : IDisposable
{
    public static LocalAI? Current { get; set; }

    public static string DefaultRoot => Environment.GetEnvironmentVariable("CICADA_LOCAL_AI") is { Length: > 0 } r ? r
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cicada", "local");

    public const string TextModelId = "qwen3.5-4b-local";
    public const string HearModelId = "whisper-local";

    public static readonly (string Lang, string File)[] SpeechFiles =
    [
        ("auto", "ggml-small-q8_0.bin"),
        ("si", "ggml-small-sinhala-q8_0.bin"),
        ("ta", "ggml-tamil-small-q8_0.bin"),
        ("ta", "ggml-tamil-small-vasista22.bin"),
    ];

    public static readonly string[] TextFiles = ["Qwen3.5-4B-Q4_K_M.gguf", "Qwen3.5-2B-Q4_K_M.gguf"];

    public string Root { get; }
    public string ModelsDir => Path.Combine(Root, "models");
    public string LlamaExe => Path.Combine(Root, "engine", "llama", "llama-server.exe");
    public string WhisperExe => Path.Combine(Root, "engine", "whisper", "whisper-server.exe");
    public string VadModel => Path.Combine(ModelsDir, "ggml-silero-v6.2.0.bin");

    public string Device { get; set; } = "auto";
    public double IdleSeconds { get; set; } = 60;
    public Func<bool> KeepWarm { get; set; } = () => false;
    public int Threads { get; set; } = Math.Max(2, Environment.ProcessorCount / 2);
    int? speechThreads;
    public int SpeechThreads
    {
        get => speechThreads ?? Threads;
        set => speechThreads = value;
    }
    public int Context { get; set; } = 24576;
    public int AudioContext { get; set; } = Environment.GetEnvironmentVariable("CICADA_AUDIO_CTX") is { } ac && int.TryParse(ac, out var n) ? n : 512;

    readonly object gate = new();
    readonly Dictionary<string, Server> servers = [];
    readonly Dictionary<string, SemaphoreSlim> starting = [];
    readonly Timer idle;
    readonly Job? job;
    string? gpu;
    bool gpuProbed;
    volatile bool disposed;
    int epoch;

    public event Action? Changed;

    public LocalAI(string? root = null)
    {
        Root = root ?? DefaultRoot;
        if (OperatingSystem.IsWindows()) job = Job.Create();
        idle = new Timer(_ => StopIdle(), null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));
    }

    public string? TextModel => TextFiles.Select(f => Path.Combine(ModelsDir, f)).FirstOrDefault(File.Exists);

    public string? SpeechModel(string lang) =>
        SpeechFiles.Where(s => s.Lang == lang).Select(s => Path.Combine(ModelsDir, s.File)).FirstOrDefault(File.Exists);

    public bool HasText => File.Exists(LlamaExe) && TextModel is not null;
    public bool HasSpeech => File.Exists(WhisperExe) && SpeechModel("auto") is not null;
    public bool Installed => HasText && HasSpeech;

    public IReadOnlyList<string> DedicatedLanguages =>
        SpeechFiles.Where(s => s.Lang != "auto").Select(s => s.Lang).Distinct().Where(l => SpeechModel(l) is not null).ToList();

    internal sealed class Server
    {
        public required string Name;
        public required Process Process;
        public required int Port;
        public DateTime LastUsed = DateTime.UtcNow;
        public int Busy;
        public DateTime Started = DateTime.UtcNow;
        public string Where = "";
        public bool Alive { get { try { return !Process.HasExited; } catch { return false; } } }
    }

    public sealed class Lease : IDisposable
    {
        readonly LocalAI owner;
        readonly Server server;
        int done;
        internal Lease(LocalAI owner, Server server) { this.owner = owner; this.server = server; }
        public void Dispose() { if (Interlocked.Exchange(ref done, 1) == 0) owner.Release(server); }
    }

    public async Task<(string Base, Lease Lease)> Text(CancellationToken cancel = default)
    {
        var s = await Ensure("text", cancel);
        return ($"http://127.0.0.1:{s.Port}/v1/", new Lease(this, s));
    }

    public async Task<(string Base, Lease Lease)> Speech(string lang, CancellationToken cancel = default)
    {
        var name = lang == "auto" || SpeechModel(lang) is null ? "speech-auto" : "speech-" + lang;
        var s = await Ensure(name, cancel);
        return ($"http://127.0.0.1:{s.Port}/", new Lease(this, s));
    }

    public string? TextBaseIfRunning()
    {
        lock (gate) return servers.TryGetValue("text", out var s) && s.Alive ? $"http://127.0.0.1:{s.Port}/v1/" : null;
    }

    void Release(Server s)
    {
        lock (gate)
        {
            s.Busy = Math.Max(0, s.Busy - 1);
            s.LastUsed = DateTime.UtcNow;
        }
    }

    Server Take(Server s)
    {
        s.Busy++;
        s.LastUsed = DateTime.UtcNow;
        return s;
    }

    public void Touch()
    {
        lock (gate) foreach (var s in servers.Values) s.LastUsed = DateTime.UtcNow;
    }

    async Task<Server> Ensure(string name, CancellationToken cancel)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        int startEpoch;
        lock (gate)
        {
            if (servers.TryGetValue(name, out var running) && running.Alive) return Take(running);
            startEpoch = epoch;
        }
        SemaphoreSlim one;
        lock (gate) { if (!starting.TryGetValue(name, out one!)) starting[name] = one = new SemaphoreSlim(1, 1); }
        await one.WaitAsync(cancel);
        try
        {
            lock (gate)
            {
                if (servers.TryGetValue(name, out var running) && running.Alive) return Take(running);
                if (running is not null) { Log.Debug($"local: {name} had stopped (exit {Exit(running.Process)}), starting again"); servers.Remove(name); }
                if (disposed || epoch != startEpoch) throw new OperationCanceledException("local AI was stopped");
            }
            if (name == "text") await ProbeDevice().WaitAsync(cancel);
            for (int attempt = 1; ; attempt++)
            {
                var s = Launch(name, attempt);
                try
                {
                    await WaitReady(s, cancel);
                    lock (gate)
                    {
                        if (disposed || epoch != startEpoch) throw new OperationCanceledException("local AI was stopped while it started");
                        servers[name] = s;
                        Take(s);
                    }
                    Log.Debug($"local: {name} ready on {s.Port} ({s.Where}) in {(DateTime.UtcNow - s.Started).TotalSeconds:F1} s");
                    Changed?.Invoke();
                    return s;
                }
                catch (Exception e) when (e is not OperationCanceledException && attempt < (name == "text" ? 3 : 2))
                {
                    Log.Debug($"local: {name} did not start ({e.Message}), trying again");
                    Kill(s);
                }
                catch
                {
                    Kill(s);
                    throw;
                }
            }
        }
        finally { one.Release(); }
    }

    static string Exit(Process p) { try { return p.HasExited ? p.ExitCode.ToString() : "running"; } catch { return "?"; } }

    Server Launch(string name, int attempt = 1)
    {
        var port = FreePort();
        string exe;
        var args = new List<string>();
        var where = "";
        if (name == "text")
        {
            exe = LlamaExe;
            var model = TextModel ?? throw new LingException(LingException.Kind.NoKey);
            var device = attempt >= 3 ? null : PickDevice();
            var context = device is not null && attempt == 1 ? Context : Math.Min(Context, 16384);
            args.AddRange(["-m", model, "-c", context.ToString(), "-np", "2", "--kv-unified", "--cache-ram", "0",
                "--jinja", "--reasoning", "off", "--host", "127.0.0.1", "--port", port.ToString(), "-t", Threads.ToString(),
                "--no-webui"]);
            if (device is null) { args.AddRange(["--device", "none", "-ngl", "0"]); where = "processor"; }
            else if (attempt == 1) { args.AddRange(["--device", device, "-ngl", "99"]); where = device; }
            else { args.AddRange(["--device", device]); where = device + " (fitted)"; }
        }
        else
        {
            exe = WhisperExe;
            var lang = name["speech-".Length..];
            var model = SpeechModel(lang) ?? throw new LingException(LingException.Kind.NoKey);
            args.AddRange(["-m", model, "--host", "127.0.0.1", "--port", port.ToString(), "-t", SpeechThreads.ToString(), "-nt", "-nf", "-sns"]);
            if (AudioContext > 0) args.AddRange(["-ac", AudioContext.ToString()]);
            if (lang != "auto") args.AddRange(["-l", lang]);
            if (File.Exists(VadModel)) args.AddRange(["--vad", "-vm", VadModel]);
            where = "processor";
        }
        if (!File.Exists(exe)) throw new LingException(LingException.Kind.NoKey);
        var log = Path.Combine(Path.GetTempPath(), $"cicada-local-{name}.log");
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true,
            WorkingDirectory = Path.GetDirectoryName(exe)!,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        var p = Process.Start(psi) ?? throw new LingException(LingException.Kind.Network);
        try
        {
            job?.Add(p);
            try { p.PriorityClass = name == "text" ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Normal; } catch { }
            TextWriter writer = TextWriter.Null;
            try { writer = TextWriter.Synchronized(new StreamWriter(log, append: false) { AutoFlush = true }); } catch (IOException) { }
            p.OutputDataReceived += (_, e) => { if (e.Data is not null) try { writer.WriteLine(e.Data); } catch { } };
            p.ErrorDataReceived += (_, e) => { if (e.Data is not null) try { writer.WriteLine(e.Data); } catch { } };
            p.Exited += (_, _) => { try { writer.Dispose(); } catch { } };
            p.EnableRaisingEvents = true;
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
        }
        catch
        {
            try { p.Kill(entireProcessTree: true); } catch { }
            throw;
        }
        Log.Debug($"local: starting {name} pid {p.Id} port {port} on {where}");
        return new Server { Name = name, Process = p, Port = port, Where = where };
    }

    public static HttpMessageHandler Loopback() => new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false };
    static readonly HttpClient probe = new(Loopback()) { Timeout = TimeSpan.FromSeconds(3) };

    static async Task WaitReady(Server s, CancellationToken cancel)
    {
        var until = DateTime.UtcNow.AddSeconds(180);
        while (DateTime.UtcNow < until)
        {
            cancel.ThrowIfCancellationRequested();
            if (!s.Alive) throw new InvalidOperationException($"exited with {Exit(s.Process)}");
            try
            {
                using var res = await probe.GetAsync($"http://127.0.0.1:{s.Port}/health", cancel);
                if (res.StatusCode == HttpStatusCode.OK) return;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) when (!cancel.IsCancellationRequested) { }
            await Task.Delay(250, cancel);
        }
        throw new TimeoutException("not ready after 180 s");
    }

    static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    static readonly Regex DeviceLine = new(@"^\s*(Vulkan\d+|CUDA\d+):\s*(.+?)\s*\((\d+)\s*MiB", RegexOptions.Multiline);

    public bool DeviceKnown { get { lock (gate) return Device == "cpu" || gpuProbed; } }

    public string? DeviceIfKnown { get { lock (gate) return Device == "cpu" ? null : gpuProbed ? gpu : null; } }

    Task<string?>? probing;

    public Task<string?> ProbeDevice()
    {
        lock (gate) return probing ??= Task.Run(PickDevice);
    }

    public string? PickDevice()
    {
        if (Device == "cpu") return null;
        if (Device.StartsWith("Vulkan") || Device.StartsWith("CUDA")) return Device;
        lock (gate) if (gpuProbed) return gpu;
        string? found = null;
        try
        {
            var psi = new ProcessStartInfo(LlamaExe, "--list-devices")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(LlamaExe)!,
            };
            using var p = Process.Start(psi)!;
            var output = p.StandardOutput.ReadToEndAsync();
            var errors = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(20_000)) { try { p.Kill(); } catch { } }
            Task.WaitAll([output, errors], 5_000);
            var text = (output.IsCompletedSuccessfully ? output.Result : "") + "\n" + (errors.IsCompletedSuccessfully ? errors.Result : "");
            found = ChooseDevice(text);
            Log.Debug($"local: devices {string.Join(" | ", DeviceLine.Matches(text).Select(m => $"{m.Groups[1].Value} {m.Groups[2].Value} {m.Groups[3].Value} MiB"))} -> {found ?? "processor"}");
        }
        catch (Exception e) { Log.Debug($"local: device probe failed {e.GetType().Name}"); }
        lock (gate) { gpu = found; gpuProbed = true; }
        return found;
    }

    public static string? ChooseDevice(string listing)
    {
        string[] dedicated = ["NVIDIA", "GeForce", "Quadro", "RTX", "Radeon RX", "Radeon Pro", "Arc A", "Arc B"];
        string[] integrated = ["Intel(R) UHD", "Intel(R) Iris", "Intel(R) HD", "Radeon(TM) Graphics", "Radeon Graphics", "Microsoft Basic"];
        var best = DeviceLine.Matches(listing)
            .Select(m => (Id: m.Groups[1].Value, Name: m.Groups[2].Value, MiB: int.Parse(m.Groups[3].Value)))
            .Where(d => dedicated.Any(k => d.Name.Contains(k, StringComparison.OrdinalIgnoreCase))
                        && !integrated.Any(k => d.Name.Contains(k, StringComparison.OrdinalIgnoreCase)) && d.MiB >= 3500)
            .OrderByDescending(d => d.MiB).FirstOrDefault();
        return best.Id;
    }

    void StopIdle()
    {
        if (disposed) return;
        List<Server> stop = [];
        lock (gate)
        {
            if (KeepWarm()) { foreach (var s in servers.Values) s.LastUsed = DateTime.UtcNow; return; }
            foreach (var s in servers.Values)
                if (s.Busy == 0 && (DateTime.UtcNow - s.LastUsed).TotalSeconds >= IdleSeconds) stop.Add(s);
            foreach (var s in stop) servers.Remove(s.Name);
        }
        foreach (var s in stop) { Log.Debug($"local: {s.Name} idle for {IdleSeconds:F0} s, unloaded"); Kill(s); }
        if (stop.Count > 0) Changed?.Invoke();
    }

    public void StopAll()
    {
        List<Server> all;
        lock (gate) { epoch++; all = servers.Values.ToList(); servers.Clear(); }
        foreach (var s in all) Kill(s);
        if (all.Count > 0) { Log.Debug($"local: stopped {all.Count} server(s)"); Changed?.Invoke(); }
    }

    static void Kill(Server s)
    {
        try { if (!s.Process.HasExited) { s.Process.Kill(entireProcessTree: true); s.Process.WaitForExit(5000); } } catch { }
        try { s.Process.Dispose(); } catch { }
    }

    public JsonObject Status()
    {
        var o = new JsonObject
        {
            ["installed"] = Installed, ["root"] = Root, ["textModel"] = TextModel is { } t ? Path.GetFileName(t) : null,
            ["languages"] = new JsonArray(DedicatedLanguages.Select(l => (JsonNode?)l).ToArray()),
            ["device"] = Device, ["idleSeconds"] = IdleSeconds,
        };
        var list = new JsonArray();
        lock (gate)
            foreach (var s in servers.Values)
            {
                long mb = 0;
                try { s.Process.Refresh(); mb = s.Process.WorkingSet64 / 1_000_000; } catch { }
                list.Add(new JsonObject
                {
                    ["name"] = s.Name, ["pid"] = SafePid(s.Process), ["port"] = s.Port, ["on"] = s.Where, ["alive"] = s.Alive,
                    ["busy"] = s.Busy, ["idleFor"] = Math.Round((DateTime.UtcNow - s.LastUsed).TotalSeconds), ["ramMB"] = mb,
                });
            }
        o["servers"] = list;
        return o;
    }

    static int SafePid(Process p) { try { return p.Id; } catch { return 0; } }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        idle.Dispose();
        StopAll();
        job?.Dispose();
    }

    // MARK: Job object (Windows): every server is killed when Cicada's process ends, however it ends.

    sealed class Job : IDisposable
    {
        readonly IntPtr handle;
        Job(IntPtr h) { handle = h; }

        public static Job? Create()
        {
            try
            {
                var h = CreateJobObject(IntPtr.Zero, null);
                if (h == IntPtr.Zero) return null;
                var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                info.BasicLimitInformation.LimitFlags = 0x2000;
                int size = Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
                var ptr = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.StructureToPtr(info, ptr, false);
                    if (!SetInformationJobObject(h, 9, ptr, (uint)size)) { CloseHandle(h); return null; }
                }
                finally { Marshal.FreeHGlobal(ptr); }
                return new Job(h);
            }
            catch (Exception e) { Log.Debug($"local: no job object ({e.GetType().Name})"); return null; }
        }

        public void Add(Process p)
        {
            try { if (!AssignProcessToJobObject(handle, p.Handle)) Log.Debug($"local: job assign failed {Marshal.GetLastWin32Error()}"); }
            catch (Exception e) { Log.Debug($"local: job assign failed {e.GetType().Name}"); }
        }

        public void Dispose() => CloseHandle(handle);

        [StructLayout(LayoutKind.Sequential)]
        struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass, SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct IO_COUNTERS { public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount; }

        [StructLayout(LayoutKind.Sequential)]
        struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateJobObject(IntPtr attributes, string? name);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr job, int infoClass, IntPtr info, uint length);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr handle);
    }
}
