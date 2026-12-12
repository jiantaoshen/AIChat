# Local AI Avatar with voice

***************
## Dicisions
### TTS choice
Hardware: GTX 1650 4GB + Ryzen 5 4600G + 32GB RAM

| TTS | Real time factor (include cold and hot load, medeltime of 10 conversations) |
| --- | --- |
| Kokoro TTS | 0.287 |
| Cosyvocie 3 | 2.507 |

This project prioritizes low latency for the character’s spoken replies. On our current hardware and configuration, Kokoro achieved a median real-time factor (RTF) of 0.287, compared with 2.507 for CosyVoice3. We’re comfortable using preset voices and retaining some emotional expression through subtle adjustments to speaking rate.

CosyVoice3’s ability to clone a voice from a reference recording, follow explicit emotion instructions, and synthesize speech in languages beyond Chinese and English falls outside the project’s current core requirements. We switched to Kokoro and removed CosyVoice3’s Python inference service and its dependencies to simplify deployment and reduce maintenance.
*****************

**A local AI avatar powered by Qwen, Ollama, and Kokoro.**

Chat with an expressive visual-novel-style character that remembers conversations, reacts with emotions and gestures, and speaks responses.

![AI Avatar UI](assets/avatar-ui.png)

## Why AI Avatar?

- **Local Qwen AI** - powered by Qwen through Ollama
- **Expressions and gestures** - replies include emotion and character behavior
- **Local voice** - Kokoro speaks Mandarin and English replies
- **Conversation memory** - chats are stored locally with SQLite
- **Local-first** - no cloud API is required for the main chat and speech path
- **Responsive interaction** - new messages can interrupt old speech safely
- **Built for Windows 11** - one-command startup after setup

## Quick Start

First time here?

**[Follow the Windows 11 setup guide](WINDOWS_SETUP.md)**

Then start AI Avatar:

```powershell
.\RUN_WINDOWS.cmd
```

Open:

```text
http://localhost:3000
```

## How It Works

```text
You type a message
        ↓
Qwen understands and replies
        ↓
AI Avatar chooses emotion + gesture
        ↓
Conversation is saved locally
        ↓
Kokoro speaks the reply when supported
        ↓
Your avatar responds on screen
```

The model decides **what to say and how to express it**.  
The application controls **memory, validation, retries, timing, and speech behavior**.

> **LLM for semantic decisions. Deterministic code for control.**

## Built With

| Area | Technology |
| --- | --- |
| AI model | Qwen + Ollama |
| Voice | KokoroSharp.CPU |
| Frontend | Next.js + React + TypeScript |
| Backend | ASP.NET Core + C# |
| Memory | SQLite + EF Core |
| Platform | Windows 11 |

## Verify Your Setup

Run the full verification pipeline:

```powershell
.\VERIFY_WINDOWS.cmd
```

## Documentation

- **[Windows Setup](WINDOWS_SETUP.md)** - installation, prerequisites, startup, and recovery
- **[Voice & TTS Setup](VOICE_TTS_SETUP_WINDOWS.md)** - Kokoro configuration, troubleshooting, and RTF
- **[Project Notes](PROJECT_NOTES.md)** - architecture, engineering decisions, and implementation details

## Like the Project?

If AI Avatar gives you ideas for your own local AI character, **star the repository** and follow the project as it evolves.
