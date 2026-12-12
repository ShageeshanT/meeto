# Sets up the on-device AI for Cicada Local: the speech engine (whisper.cpp), the speech models
# (Whisper small, Sinhala and Tamil fine-tunes, Silero VAD) and the notes model (Qwen3.5-4B, llama.cpp).
# Every download is resumable and checked against its SHA-256 before it is used. Files that are
# already on this PC (an existing llama.cpp build or Qwen model) are linked or copied, not downloaded.
param(
    [string]$Root = (Join-Path $env:LOCALAPPDATA "Cicada\local"),
    [string]$ExistingLlama = "",
    [string]$ExistingQwen = ""
)
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$models = Join-Path $Root "models"
$engine = Join-Path $Root "engine"
New-Item -ItemType Directory -Force $models, $engine | Out-Null

$downloads = @(
    @{ Dir = $models; Name = "ggml-small-q8_0.bin"; Size = 264464607
       Url = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q8_0.bin"
       Sha = "49c8fb02b65e6049d5fa6c04f81f53b867b5ec9540406812c643f177317f779f" },
    @{ Dir = $models; Name = "ggml-silero-v6.2.0.bin"; Size = 885098
       Url = "https://huggingface.co/ggml-org/whisper-vad/resolve/main/ggml-silero-v6.2.0.bin"
       Sha = "2aa269b785eeb53a82983a20501ddf7c1d9c48e33ab63a41391ac6c9f7fb6987" },
    @{ Dir = $models; Name = "ggml-small-sinhala-q8_0.bin"; Size = 264464624
       Url = "https://huggingface.co/ceylonailabs/whisper-small-sinhala-ggml/resolve/main/ggml-small-sinhala-q8_0.bin"
       Sha = "31cd2b148cbc883e842a42754952a20068b2df70c9230721bfdf197add5fbda8" },
    @{ Dir = $models; Name = "ggml-tamil-small-vasista22.bin"; Size = 487601967
       Url = "https://huggingface.co/Reggie/whisper-tamil-small-ft-gguf/resolve/main/ggml-tamil-small-vasista22.bin"
       Sha = "e5e8287757295ec0e955c243630ba441e88222e2e14e9f8d5f3b9d7b42a26306" },
    @{ Dir = $engine; Name = "whisper-blas-bin-x64.zip"; Size = 21955392
       Url = "https://github.com/ggml-org/whisper.cpp/releases/download/b5907/whisper-blas-bin-x64.zip"
       Sha = "98a4691eb23a3a2afe91b0773bea5b2b4bcd5e7432a49e588724e84268711f11" }
)

function Test-Sha($path, $sha) { (Get-FileHash -Algorithm SHA256 $path).Hash.ToLowerInvariant() -eq $sha }

foreach ($d in $downloads) {
    $dest = Join-Path $d.Dir $d.Name
    if ((Test-Path $dest) -and (Test-Sha $dest $d.Sha)) { "ok (already here): $($d.Name)"; continue }
    $part = "$dest.part"
    for ($try = 1; $try -le 5; $try++) {
        & curl.exe -L --fail --retry 3 --retry-delay 2 -C - -s -S -o $part $d.Url
        if ($LASTEXITCODE -eq 0 -and (Get-Item $part).Length -eq $d.Size) { break }
        "retry $try for $($d.Name) (curl exit $LASTEXITCODE)"
        Start-Sleep -Seconds 3
    }
    if (-not (Test-Sha $part $d.Sha)) { Remove-Item $part -Force; throw "checksum mismatch: $($d.Name)" }
    Move-Item -Force $part $dest
    "ok (downloaded, checksum verified): $($d.Name) $([math]::Round($d.Size / 1MB, 1)) MB"
}

$whisper = Join-Path $engine "whisper"
if (-not (Test-Path (Join-Path $whisper "whisper-server.exe"))) {
    $tmp = Join-Path $engine "whisper-unzip"
    Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
    Expand-Archive -Force (Join-Path $engine "whisper-blas-bin-x64.zip") $tmp
    $server = Get-ChildItem $tmp -Recurse -Filter "whisper-server.exe" | Select-Object -First 1
    if (-not $server) { throw "whisper-server.exe not in the zip" }
    Remove-Item -Recurse -Force $whisper -ErrorAction SilentlyContinue
    Move-Item $server.Directory.FullName $whisper
    Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
    "ok: whisper.cpp unpacked to $whisper"
}

function Get-Verified($d) {
    $dest = Join-Path $d.Dir $d.Name
    if ((Test-Path $dest) -and (Test-Sha $dest $d.Sha)) { return $dest }
    $part = "$dest.part"
    for ($try = 1; $try -le 5; $try++) {
        & curl.exe -L --fail --retry 3 --retry-delay 2 -C - -s -S -o $part $d.Url
        if ($LASTEXITCODE -eq 0 -and (Get-Item $part).Length -eq $d.Size) { break }
        Start-Sleep -Seconds 3
    }
    if (-not (Test-Sha $part $d.Sha)) { Remove-Item $part -Force; throw "checksum mismatch: $($d.Name)" }
    Move-Item -Force $part $dest
    "ok (downloaded, checksum verified): $($d.Name) $([math]::Round($d.Size / 1MB, 1)) MB" | Write-Host
    return $dest
}

$llama = Join-Path $engine "llama"
if (-not (Test-Path (Join-Path $llama "llama-server.exe"))) {
    if ($ExistingLlama) {
        Copy-Item -Recurse -Force $ExistingLlama $llama
        "ok: llama.cpp copied from $ExistingLlama"
    } else {
        $zip = Get-Verified @{ Dir = $engine; Name = "llama-b12927-bin-win-vulkan-x64.zip"; Size = 38095546
            Url = "https://github.com/ggml-org/llama.cpp/releases/download/b12927/llama-b12927-bin-win-vulkan-x64.zip"
            Sha = "c46118e5519f1b5f3718f6326cf3fb68bfc1b7e0dfd103ee70ace4a95f086ad8" }
        $tmp = Join-Path $engine "llama-unzip"
        Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
        Expand-Archive -Force $zip $tmp
        $server = Get-ChildItem $tmp -Recurse -Filter "llama-server.exe" | Select-Object -First 1
        if (-not $server) { throw "llama-server.exe not in the zip" }
        Move-Item $server.Directory.FullName $llama
        Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
        "ok: llama.cpp unpacked to $llama"
    }
}

$qwenSha = "00fe7986ff5f6b463e62455821146049db6f9313603938a70800d1fb69ef11a4"
$qwen = Join-Path $models "Qwen3.5-4B-Q4_K_M.gguf"
if (-not (Test-Path $qwen)) {
    if ($ExistingQwen) {
        try { New-Item -ItemType HardLink -Path $qwen -Target $ExistingQwen | Out-Null; "ok: Qwen linked (no extra disk space)" }
        catch { Copy-Item $ExistingQwen $qwen; "ok: Qwen copied" }
    } else {
        Get-Verified @{ Dir = $models; Name = "Qwen3.5-4B-Q4_K_M.gguf"; Size = 2740937888
            Url = "https://huggingface.co/unsloth/Qwen3.5-4B-GGUF/resolve/main/Qwen3.5-4B-Q4_K_M.gguf"; Sha = $qwenSha } | Out-Null
    }
}
if (-not (Test-Sha $qwen $qwenSha)) { throw "Qwen checksum mismatch" }

$whisperQuantize = Join-Path $engine "whisper\whisper-quantize.exe"
$tamil = Join-Path $models "ggml-tamil-small-q8_0.bin"
if (-not (Test-Path $tamil) -and (Test-Path $whisperQuantize)) {
    & $whisperQuantize (Join-Path $models "ggml-tamil-small-vasista22.bin") $tamil q8_0 | Out-Null
    "ok: Tamil model made 8-bit (faster, half the size)"
}

foreach ($need in @((Join-Path $llama "llama-server.exe"), (Join-Path $engine "whisper\whisper-server.exe"), $qwen, (Join-Path $models "ggml-small-q8_0.bin"))) {
    if (-not (Test-Path $need)) { throw "setup incomplete: $need is missing" }
}

"done: $Root"
Get-ChildItem $models | Select-Object Name, @{ n = "MB"; e = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table -AutoSize | Out-String
