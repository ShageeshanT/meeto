using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Cicada;

// Speech to text on this computer. The multilingual Whisper hears every piece and names its language,
// chosen only among the languages this meeting can be in; Sinhala and Tamil pieces are then heard
// again by the model fine-tuned for that language, which is far more accurate than the general one.
public static class LocalHearing
{
    static readonly HttpClient http = new(LocalAI.Loopback()) { Timeout = Timeout.InfiniteTimeSpan };
    static readonly SemaphoreSlim oneAtATime = new(1, 1);

    public static readonly string[] MeetingLanguages = ["en", "si", "ta"];

    public sealed record Result(string Text, string? Lang, double NoSpeech, double LangProbability, Dictionary<string, double> Probabilities,
        double LogProb = 0);

    public const double Unsure = -0.30;
    public const double UnsureDedicated = -0.12;

    public static async Task<Result?> Transcribe(string baseUrl, byte[] wav, string language, double timeout, CancellationToken cancel, bool detectOnly = false,
        IReadOnlyList<string>? names = null, bool languages = true)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(wav);
        file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(file, "file", "audio.wav");
        form.Add(new StringContent("verbose_json"), "response_format");
        form.Add(new StringContent("0.0"), "temperature");
        form.Add(new StringContent(language), "language");
        if (detectOnly) form.Add(new StringContent("true"), "detect_language");
        if (!languages && !detectOnly) form.Add(new StringContent("true"), "no_language_probabilities");
        if (!detectOnly && names is { Count: > 0 } && language == "en") form.Add(new StringContent("Names: " + string.Join(", ", names) + "."), "prompt");
        await oneAtATime.WaitAsync(cancel);
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            cts.CancelAfter(TimeSpan.FromSeconds(timeout));
            HttpResponseMessage res;
            try { res = await http.PostAsync(new Uri(new Uri(baseUrl), "inference"), form, cts.Token); }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested) { throw new LingException(LingException.Kind.Timeout); }
            catch (HttpRequestException) { throw new LingException(LingException.Kind.Network); }
            using (res)
            {
                if (res.StatusCode != HttpStatusCode.OK) throw new LingException(LingException.Kind.Http, (int)res.StatusCode);
                var body = await res.Content.ReadAsStringAsync(cts.Token);
                return Parse(body);
            }
        }
        finally { oneAtATime.Release(); }
    }

    public static Result? Parse(string body)
    {
        JsonNode? root;
        try { root = JsonNode.Parse(body); } catch (JsonException) { return null; }
        if (root is not JsonObject o) return null;
        var text = o["text"] is JsonValue tv && tv.TryGetValue<string>(out var said) ? said.Trim() : "";
        var probs = new Dictionary<string, double>();
        if (o["language_probabilities"] is JsonObject lp)
            foreach (var (k, v) in lp) if (v is JsonValue n && n.TryGetValue<double>(out var p) && !double.IsNaN(p)) probs[k] = p;
        double noSpeech = 0, logSum = 0;
        int tokens = 0;
        if (o["segments"] is JsonArray segs && segs.Count > 0)
        {
            var list = segs.OfType<JsonObject>().ToList();
            noSpeech = list.Select(s => s["no_speech_prob"] is JsonValue n && n.TryGetValue<double>(out var p) ? p : 0).DefaultIfEmpty(0).Max();
            foreach (var s in list)
            {
                if (s["avg_logprob"] is not JsonValue v || !v.TryGetValue<double>(out var avg)) continue;
                var n = Math.Max(1, (s["tokens"] as JsonArray)?.Count ?? 1);
                logSum += avg * n; tokens += n;
            }
        }
        string? lang = null;
        double langP = 0;
        if (probs.Count > 0) { var top = probs.MaxBy(kv => kv.Value); lang = top.Key; langP = top.Value; }
        return new Result(text, lang, noSpeech, langP, probs, tokens > 0 ? logSum / tokens : 0);
    }

    public static string Pick(Result r, IReadOnlyCollection<string> allowed, string? hint)
    {
        if (r.Probabilities.Count == 0) return Languages.ScriptLanguage(r.Text) ?? hint ?? "en";
        var best = allowed.Select(l => (Lang: l, P: r.Probabilities.GetValueOrDefault(l))).MaxBy(x => x.P);
        if (best.P <= 0) return hint is not null && allowed.Contains(hint) ? hint : allowed.First();
        if (hint is not null && hint != best.Lang && allowed.Contains(hint))
        {
            var h = r.Probabilities.GetValueOrDefault(hint);
            if (h >= best.P * 0.5) return hint;
        }
        return best.Lang;
    }

    static readonly string[] Hallucinations =
    [
        "thank you for watching", "thanks for watching", "please subscribe", "subtitles by", "subtitled by", "amara.org",
        "transcribed by", "captions by", "the end.", "[music]", "(music)", "[applause]", "(applause)", "[silence]", "[blank_audio]",
        "♪", "you.", "bye.", "thank you.",
    ];

    static readonly HashSet<string> RealIfSure = ["you.", "bye.", "thank you."];

    public static bool LooksMadeUp(string text, double seconds, double noSpeech, double logProb = -1)
    {
        var t = text.Trim().ToLowerInvariant();
        if (t.Length == 0) return true;
        if (noSpeech >= 0.8) return true;
        bool sure = noSpeech < 0.3 && logProb > -0.4;
        if (Hallucinations.Any(h => (t == h || (t.Length <= h.Length + 3 && t.StartsWith(h))) && !(sure && RealIfSure.Contains(h)))) return true;
        if (t.StartsWith('[') && t.EndsWith(']') || t.StartsWith('(') && t.EndsWith(')')) return true;
        return Translator.IsNoise(text, seconds);
    }

    static bool Confident(Result? r, string lang) =>
        r is { Text.Length: > 0 } && r.LogProb >= (lang is "si" or "ta" ? UnsureDedicated : Unsure)
        && Languages.ScriptLanguage(r.Text) is var s && (s is null || s == lang || lang is not ("si" or "ta"));

    static async Task<Result?> With(LocalAI local, string lang, byte[] wav, string language, double timeout, CancellationToken cancel, bool detectOnly = false,
        IReadOnlyList<string>? names = null, bool languages = true)
    {
        var (b, lease) = await Start(local, lang, cancel);
        using (lease) return await Transcribe(b, wav, language, timeout, cancel, detectOnly, names, languages);
    }

    static readonly SemaphoreSlim pieces = new(1, 1);
    static (string Lang, DateTime At)? recent;

    /// A new meeting forgets the last meeting's language.
    public static void NewMeeting() => recent = null;

    /// Pieces are heard one after another, and each starts from the language the one before found:
    /// a queue of pieces that all arrived before the first answer no longer each run their own language check.
    public static async Task<Heard?> Hear(LocalAI local, byte[] wav, string target, string? hint, string spoken, CancellationToken cancel = default,
        IReadOnlyList<string>? names = null, bool queue = true)
    {
        if (!queue) return await HearOne(local, wav, target, hint ?? (recent is { } q && DateTime.UtcNow - q.At < TimeSpan.FromMinutes(10) ? q.Lang : null), spoken, cancel, names);
        await pieces.WaitAsync(cancel);
        try
        {
            if (hint is null && recent is { } r && DateTime.UtcNow - r.At < TimeSpan.FromMinutes(10)) hint = r.Lang;
            var heard = await HearOne(local, wav, target, hint, spoken, cancel, names);
            if (heard is not null && MeetingLanguages.Contains(heard.Lang)) recent = (heard.Lang, DateTime.UtcNow);
            return heard;
        }
        finally { pieces.Release(); }
    }

    static async Task<Heard?> HearOne(LocalAI local, byte[] wav, string target, string? hint, string spoken, CancellationToken cancel,
        IReadOnlyList<string>? names)
    {
        var seconds = Math.Max(0, wav.Length - 44) / 32000.0;
        var timeout = Math.Max(90, seconds * 20);
        var started = DateTime.UtcNow;
        Result? heard = null;
        string lang;
        var via = "auto";
        if (spoken != "auto")
        {
            lang = spoken;
            heard = await With(local, spoken, wav, spoken, timeout, cancel, names: names, languages: false);
            if (local.SpeechModel(spoken) is not null) via = spoken;
        }
        else
        {
            var allowed = MeetingLanguages;
            string? known = hint is not null && allowed.Contains(hint) ? hint : null;
            Result? tried = null;
            if (known is not null && known != "en" && local.SpeechModel(known) is not null)
            {
                tried = await With(local, known, wav, known, timeout, cancel, languages: false);
                if (Confident(tried, known) || seconds < 2 && tried is { Text.Length: > 0 } && Languages.ScriptLanguage(tried.Text) == known)
                { heard = tried; lang = known; via = known; goto done; }
                Log.Debug($"local: the {known} model is unsure (logprob {tried?.LogProb:F2}, script {Languages.ScriptLanguage(tried?.Text ?? "") ?? "-"}), checking the language");
            }
            else if (known == "en")
            {
                tried = await With(local, "auto", wav, "en", timeout, cancel, names: names);
                if (tried is null) return null;
                if (Pick(tried, allowed, "en") == "en") { heard = tried; lang = "en"; goto done; }
            }
            Result? detected = tried is { Probabilities.Count: > 0 } && known == "en" ? tried
                : await With(local, "auto", wav, "auto", timeout, cancel, detectOnly: true);
            if (detected is null) return null;
            lang = Pick(detected, allowed, known);
            Log.Debug($"local: language {string.Join(" ", allowed.Select(l => $"{l} {detected.Probabilities.GetValueOrDefault(l):F2}"))} (meeting {known ?? "-"}) -> {lang}");
            if (detected.Probabilities.Count > 0 && allowed.Max(l => detected.Probabilities.GetValueOrDefault(l)) < 0.3)
            {
                Result? best = null;
                foreach (var l in allowed)
                {
                    var model = l != "en" && local.SpeechModel(l) is not null ? l : "auto";
                    if (model == "auto" && l != "en") continue;
                    var r = await With(local, model, wav, l, timeout, cancel, names: l == "en" ? names : null, languages: false);
                    if (r is not { Text.Length: > 0 } || Languages.ScriptLanguage(r.Text) is { } sc && sc != l) continue;
                    if (best is null || r.LogProb > best.LogProb) { best = r with { Lang = l }; via = model; }
                }
                Log.Debug($"local: no meeting language stood out, the surest model was {best?.Lang ?? "none"} ({best?.LogProb:F2})");
                if (best is null) return null;
                heard = best with { LangProbability = detected.Probabilities.GetValueOrDefault(best.Lang!) };
                lang = best.Lang!;
                goto done;
            }
            if (lang == known && tried is { Text.Length: > 0 }) { heard = tried; via = local.SpeechModel(lang) is not null && lang != "en" ? lang : "auto"; }
            else if (lang != "en" && local.SpeechModel(lang) is not null) { heard = await With(local, lang, wav, lang, timeout, cancel, languages: false); via = lang; }
            else heard = await With(local, "auto", wav, lang, timeout, cancel, names: names, languages: false);
            if (lang == "en" && heard is not null && !Confident(heard, "en")
                && allowed.Where(l => l != "en" && local.SpeechModel(l) is not null).OrderByDescending(l => detected.Probabilities.GetValueOrDefault(l)).FirstOrDefault() is { } other
                && detected.Probabilities.GetValueOrDefault(other) >= 0.05)
            {
                var again = await With(local, other, wav, other, timeout, cancel, languages: false);
                if (again is { Text.Length: > 0 } && again.LogProb > heard.LogProb && Languages.ScriptLanguage(again.Text) == other)
                {
                    Log.Debug($"local: English sounded wrong (logprob {heard.LogProb:F2}), {other} fits better ({again.LogProb:F2})");
                    heard = again; lang = other; via = other;
                }
            }
            if (heard is not null) heard = heard with { LangProbability = detected.Probabilities.GetValueOrDefault(lang) };
        }
    done:
        if (heard is null) return null;
        var text = heard.Text.Trim();
        Log.Debug($"local: heard {seconds:F1} s as {lang} (p {heard.LangProbability:F2}, logprob {heard.LogProb:F2}, no speech {heard.NoSpeech:F2}) via {via} in {(DateTime.UtcNow - started).TotalMilliseconds:F0} ms");
        if (LooksMadeUp(text, seconds, heard.NoSpeech, heard.LogProb)) { Log.Debug("local: noise or a made-up line, dropped"); return null; }
        return new Heard(lang, text, lang == target ? text : null);
    }

    static async Task<(string Base, LocalAI.Lease Lease)> Start(LocalAI local, string lang, CancellationToken cancel)
    {
        try { return await local.Speech(lang, cancel); }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { throw; }
        catch (LingException) { throw; }
        catch (Exception e)
        {
            Log.Debug($"local: speech model {lang} did not start ({e.Message})");
            throw new LingException(LingException.Kind.Network);
        }
    }
}
