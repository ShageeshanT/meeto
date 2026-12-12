# Meeto

Private AI meeting notes that run on your own Windows laptop. Meeto records a call, writes a live transcript that tells the voices apart, and when the call ends gives you a summary, the decisions, and who does what. Say "Hey Meeto" and a spoken thought becomes a clean email. Everything runs locally (whisper for speech, Qwen for notes); nothing is uploaded and there is no subscription.

## What's inside

| Folder | What it is |
|---|---|
| `cicada/` | App source. Meeto is built on the open-source [Cicada](https://github.com/wquguru/cicada) project (Apache 2.0, see `cicada/LICENSE`). |
| `report-source/` | Scripts and assets that generate the pitch PDF report. |

### Where the Meeto work lives in `cicada/`

- `windows/`: the Windows app (WPF in code, .NET 10, no NuGet packages). Build steps: `cicada/windows/README.md`.
- `windows/src/Cicada.Core/LocalAI.cs`: runs llama.cpp (Qwen 3.5) for notes and translation and whisper.cpp for speech, starting them when needed and stopping them when idle.
- `windows/src/Cicada.Core/LocalHearing.cs`: on-device speech to text; Sinhala and Tamil pieces are heard again by models fine-tuned for those languages.
- `windows/src/Cicada.Core/Meeto.cs`: contacts, "who does what" (finding each task's owner) and sharing.
- `windows/src/Cicada/PeopleView.cs`: tasks grouped by person, with one-click Copy, Email and WhatsApp.
- `windows/src/Cicada/EmailWindow.cs`: the Hey Meeto email draft, written from a dictation or a meeting's notes, then opened in Gmail, Outlook or WhatsApp.
- `windows/src/Cicada/PillWindow.cs`: the minimised meeting pill.
- `windows/scripts/local-setup.ps1` and `docs/local-ai.md`: setting up the local models.

## Not in this repo

- Promo videos and demo audio.
- Windows builds (`.exe`) and build output (`bin/`, `obj/`, `windows/build/`): build from source.
