# On-device AI (Windows): private meeting notes with no cloud

Cicada for Windows can run every AI step on the laptop: speech to text, meeting notes, the final summary and translation. Nothing is sent anywhere, and no key or account is needed. Choose **Settings › AI Service › On this computer (private)**. A new install picks it by itself when the models are present.

## Set up once

```powershell
powershell -ExecutionPolicy Bypass -File windows\scripts\local-setup.ps1
```

The script downloads into `%LOCALAPPDATA%\Cicada\local` and checks every file's SHA-256 before it is used. Total: about 3.8 GB, or 1.04 GB if you already have llama.cpp and the Qwen model (pass `-ExistingLlama <folder> -ExistingQwen <file>`, which are linked, not copied).

| File | Size | Job |
|---|---|---|
| Qwen3.5-4B-Q4_K_M.gguf | 2.74 GB | Notes, summary, translation, speaker names |
| llama.cpp b12927 (Vulkan build) | 38 MB | Runs Qwen on a graphics chip or the processor |
| whisper.cpp b5907 (BLAS build) | 22 MB | Runs the speech models |
| ggml-small-q8_0.bin | 264 MB | English and language detection (Whisper small) |
| ggml-small-sinhala-q8_0.bin | 264 MB | Sinhala (SinhaSpeech fine-tune) |
| ggml-tamil-small-vasista22.bin, made 8-bit locally | 488 MB, then 264 MB | Tamil (vasista22 fine-tune) |
| ggml-silero-v6.2.0.bin | 0.9 MB | Speech detector |

## How it works

- `LocalAI` (Cicada.Core) starts `llama-server` and `whisper-server` on 127.0.0.1 the first time they are needed. Requests to them never go through a proxy.
- They stop 60 s after the last use when no meeting is running (Settings › Free memory after). They stop when Cicada quits, and a Windows job object kills them even if Cicada crashes.
- Qwen runs fully on a dedicated graphics chip (NVIDIA, Radeon RX, Arc) when there is one. If that fails it lets llama.cpp fit it, and otherwise uses the processor. Integrated graphics are skipped, because the processor wrote faster in tests.
- Speech (`LocalHearing`): each ≤ 8 s piece goes through one Whisper call at a time.
  - Once the meeting's language is known, a Sinhala or Tamil piece goes straight to its fine-tuned model, and is checked with Whisper small only when that model sounds unsure.
  - English pieces use Whisper small, whose free language scores catch a switch.
  - A shortened audio window (`-ac 512`) makes it about 3× faster for about 1 point of accuracy.
- Names from **Settings › Word list** are given to Whisper (English) and to the notes, so team names come out right.
- Notes keep Cicada's prompts. On the laptop they refresh every 75 s (graphics chip) or 120 s (processor), and get one extra rule asking for every agreed task as a to-do.

## Measured on the development laptop

i7-1165G7, 16 GB, NVIDIA T500 4 GB.

**Speech to text, real recordings:**

| | Word errors | Letter errors | Speed |
|---|---|---|---|
| English (FLEURS, 6 clips) | 15.7% | 4.4% | 2.3× real time |
| Tamil (FLEURS, 12 clips) | 10.1% | 7.9% | 2.2× real time |
| Sinhala (OpenSLR 30, 24 clips; may overlap the model's training data) | 7.4% | 2.2% | about 1.1× real time |

**Notes model (Qwen3.5-4B):**
- On the T500: reads 190–200 tokens/s, writes 10–13 tokens/s.
- On the processor: writes about 4–10 tokens/s.
- A 2.5-minute English meeting, run live:
  - transcript in real time
  - live notes every 75 s
  - final notes 3.8–4.2 min after the end
  - title, topics, all three to-dos with owners and deadlines, and a fishbone diagram of the survey's causes
  - two speakers told apart by voice

**Memory:**
- Both models loaded: about 4.1 GB (Qwen 3.7 GB, Whisper 0.45 GB each).
- Idle: about 160 MB.
- Quitting during a meeting freed 4.2 GB within a second.

## Known limits

- **8 GB laptops:** 4 GB for the models leaves little for Windows and a meeting app. Qwen3.5-2B (1.3 GB) would halve that, but it is not downloaded yet.
- **Speed:** Sinhala speech only just keeps up on a 4-core processor. When the laptop is busy, subtitles fall behind and catch up after the meeting; nothing is lost.
- **Tamil meetings** (synthetic Sri Lankan Tamil voices, 1.7 min):
  - transcript 1% letter errors
  - translations mostly right
  - all three to-dos with the right owners and deadlines
- **Sinhala meetings:**
  - The transcript gets key words wrong (rent, twelve, names).
  - Qwen3.5-4B misreads Sinhala numbers written as words, even from a perfect transcript (March 15 became "March 5", 450,000 became "1.55 million").
  - Topics and owners are right; numbers and dates are not reliable.
  - Next steps:
    - a Sinhala number-word normaliser before the notes
    - or a larger multilingual notes model (Gemma 4 E4B, 5 GB) on 16 GB laptops
- **Mixed English, Sinhala and Tamil meetings:**
  - every language is routed to its model
  - pieces under a second (for example "சரி") can land in the wrong language
  - choosing the meeting language in Settings avoids wrong-language pieces at the start of a meeting
- **Glossary noise:** names from the Word list can appear in a meeting's glossary even when no one said them.
- **Quiet audio:** speech below the segmenter's loudness threshold (RMS 0.01) is ignored, as it is in the cloud mode.
- **Off in this mode:** Share (uploads to the web) and update checks (contact GitHub).

## Test it

```powershell
dotnet build windows/src/Cicada.Cli -o windows/build/cli
windows/build/cli/cicada-cli localhear clip.wav --provider local            # speech only
windows/build/cli/cicada-cli listen meeting.wav --provider local --target en --notes --words "Priya,Nimal"
dotnet run --project windows/tests/Cicada.Tests                              # unit tests
```

In the dev app (`Cicada.exe --dev`), `scripts/cicadactl.ps1` adds these commands: `local` (what is loaded and how much memory it uses), `localstop`, `localidle <seconds>` and `spoken <auto|en|si|ta>`.
