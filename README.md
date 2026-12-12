# Local AI Avatar with voice

***************
## Dicisions
### Migrating from Next.js to React + Vite
Since this project won’t be published online, I’m going to migrate it from Next.js to React with Vite to simplify the architecture. We don’t need server-side rendering (SSR) or Next.js’s SEO features.

**************
### TTS choice
Hardware: GTX 1650 4GB + Ryzen 5 4600G + 32GB RAM

| TTS | Real time factor (include cold and hot load, medeltime of 10 conversations) |
| --- | --- |
| Kokoro TTS | 0.287 |
| Cosyvocie 3 | 2.507 |

This project prioritizes low latency for the character’s spoken replies. On our current hardware and configuration, Kokoro achieved a median real-time factor (RTF) of 0.287, compared with 2.507 for CosyVoice3. We’re comfortable using preset voices and retaining some emotional expression through subtle adjustments to speaking rate.

CosyVoice3’s ability to clone a voice from a reference recording, follow explicit emotion instructions, and synthesize speech in languages beyond Chinese and English falls outside the project’s current core requirements. We switched to Kokoro and removed CosyVoice3’s Python inference service and its dependencies to simplify deployment and reduce maintenance.

***************
### Migrating from Ollama to LLamaSharp

#### Why this change?

Using LLamaSharp as a NuGet package instead of requiring a separate Ollama installation simplifies dependency management and makes the C# project easier to maintain.

#### What changed

AIChat still uses the same Qwen3 4B Q4_K_M GGUF model. Inference now runs inside the .NET backend through LLamaSharp.

#### What went wrong

The initial LLamaSharp implementation kept the model weights in memory but created a fresh inference context for every turn. It recomputed the system prompt and conversation history each time. Ollama reused the KV cache for the shared prompt prefix, which gave it a noticeably lower time to first token in follow-up turns.

#### How fixed

LLamaSharp now reuses the exact token prefix from the last committed prompt in the same conversation. When older history falls out of the context window, only the matching prefix is retained. Switching conversations or canceling inference invalidates the cache.

With the model already loaded, reusing **583 of 611 prompt tokens** reduced time to first token from **11.49 s to 0.77 s**.

#### Benchmark results

Both providers ran the same four-turn conversation twice on CPU. The values below are medians. Playback was measured when the browser started playing the Kokoro audio.

| Scenario | Metric | LLamaSharp | Ollama |
| --- | --- | ---: | ---: |
| Cold start | Full reply received | 17.43 s | **16.98 s** |
| Cold start | Playback started | 20.89 s | **20.74 s** |
| Follow-up turns | Full reply received | **5.27 s** | 5.89 s |
| Follow-up turns | Playback started | **8.05 s** | 8.77 s |

#### Outcome

Both providers delivered similar end-to-end responsiveness on the current hardware and playback flow. The main benefit of the migration is simpler deployment because normal startup no longer requires a separate Ollama service. Context reuse resolved the biggest latency regression in the initial LLamaSharp integration.
*****************

**A local AI avatar powered by Qwen, LLamaSharp, and Kokoro.**

Chat with an expressive visual-novel-style character that remembers conversations, reacts with emotions and gestures, and speaks responses.

![AI Avatar UI](assets/avatar-ui.png)

## Why AI Avatar?

- **Local Qwen AI** - runs GGUF inference inside the .NET backend with LLamaSharp
- **Expressions and gestures** - replies include emotion and character behavior
- **Local voice** - Kokoro speaks Mandarin and English replies
- **Conversation memory** - chats are stored locally with SQLite
- **Local-first** - no cloud API is required for the main chat and speech path
- **Responsive interaction** - new messages can interrupt old speech safely
- **Built for Windows 11** - standard .NET and npm commands

## Quick Start

### Download the models

Download the model files manually and save them at the paths below, relative to the repository root. Create the model directories if needed.

| Model | Download | Save as |
| --- | --- | --- |
| Qwen3 4B Instruct 2507 Q4_K_M | [Hugging Face GGUF](https://huggingface.co/fzhnk/qwen3-4b-instruct-2507-gguf/blob/main/qwen3-4b-instruct-2507-q4_K_M.gguf) | `tools/llm/models/qwen3-4b-instruct-2507-q4_k_m.gguf` |
| Kokoro v1.1 Mandarin FP32 | [KokoroSharp release](https://github.com/Lyrcaxis/KokoroSharpBinaries/releases/download/v2.0.0/kokoro-zh.onnx) | `tools/kokoro/models/kokoro-zh.onnx` |
| Kokoro v1.0 English FP32 | [KokoroSharp release](https://github.com/Lyrcaxis/KokoroSharpBinaries/releases/download/v2.0.0/kokoro.onnx) | `tools/kokoro/models/kokoro.onnx` |

The `KokoroSharp.CPU` NuGet package includes the preset voices. The ONNX model weights are separate downloads. Use the linked KokoroSharp ONNX files for the default configuration.

### Start the app

For the first run, install the prerequisites and frontend dependencies in the [Windows 11 setup guide](WINDOWS_SETUP.md). Then start the backend and frontend in separate terminals from the repository root.

```powershell
cd backend
dotnet run
```

```powershell
cd frontend
npm run dev
```

Open the [local app](http://localhost:3000).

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
| AI model | Qwen GGUF + LLamaSharp |
| Voice | KokoroSharp.CPU |
| Frontend | React + Vite + TypeScript |
| Backend | ASP.NET Core + C# |
| Memory | SQLite + EF Core |
| Platform | Windows 11 |

## Verify Your Setup

Run the [backend tests and frontend checks](WINDOWS_SETUP.md#verify).

## Documentation

- **[Windows Setup](WINDOWS_SETUP.md)** - installation, prerequisites, startup, and recovery
- **[Voice & TTS Setup](VOICE_TTS_SETUP_WINDOWS.md)** - Kokoro configuration, troubleshooting, and RTF
- **[Project Notes](PROJECT_NOTES.md)** - architecture, engineering decisions, and implementation details