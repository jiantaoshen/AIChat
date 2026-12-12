<!-- This is the canonical Windows installation document. Keep shared prerequisites, versions, setup commands, startup, and verification here instead of copying them into other docs. -->
# Windows 11 setup

This file is the **single canonical Windows setup document** for the project.

`README.md` should only link here for installation. `VOICE_TTS_SETUP_WINDOWS.md` contains TTS-specific operation and troubleshooting after installation; it does not duplicate the general setup sequence.

## Required software

Install:

- Windows 11 x64
- .NET 10 SDK x64
- Node.js 24 or newer, including npm
- Ollama
- Git

Verify from PowerShell:

```powershell
dotnet --version
node --version
npm --version
ollama --version
git --version
```

The pinned Qwen model used by the application is:

```text
qwen3:4b-instruct-2507-q4_K_M
```

Kokoro model and voice settings are covered in [VOICE_TTS_SETUP_WINDOWS.md](VOICE_TTS_SETUP_WINDOWS.md).

## First-time setup

Run commands from the repository root.

### 1. Install the Kokoro models

Download the Kokoro models for Mandarin and English.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-kokoro.ps1
```

### 2. Install the application dependencies

```powershell
.\SETUP_WINDOWS.cmd
```

The setup script:

- validates the required .NET, Node/npm, and Ollama tools
- starts Ollama when necessary
- pulls the pinned Qwen model when it is missing
- restores and builds the .NET backend
- creates `frontend/.env.local` from the example when required
- installs frontend dependencies from `frontend/package-lock.json` with `npm ci`
- runs frontend type checking and linting

The committed lockfile is authoritative for frontend dependency installation. `npm install` is only a fallback in development when the lockfile is absent; reproducible verification requires the lockfile.

## Start

```powershell
.\RUN_WINDOWS.cmd
```

Local services:

```text
Frontend:   http://localhost:3000
Backend:    http://localhost:5191
Ollama:     http://localhost:11434
```

Kokoro runs inside the backend and loads each speech model on its first use.

This build intentionally contains no microphone, Push-to-Talk, Whisper, or ASR input path.

## Verify

Run the repository verification pipeline with:

```powershell
.\VERIFY_WINDOWS.cmd
```

Verification performs:

```text
.NET restore
.NET Release build
npm ci from package-lock.json
TypeScript typecheck
ESLint
Next.js production build
```

`package-lock.json` is required by the verification script so CI-style checks are reproducible instead of depending on an existing `node_modules` directory.

## Manual recovery commands

Use these only when diagnosing the normal root scripts.

Backend:

```powershell
cd backend
dotnet restore
dotnet build -c Release
dotnet run
```

Frontend in a second PowerShell window:

```powershell
cd frontend
npm ci
Copy-Item .env.local.example .env.local -ErrorAction SilentlyContinue
npm run dev
```

If `frontend/.env.local` already exists, keep the existing file instead of overwriting local configuration.

For model paths, voice configuration, and speech troubleshooting, see [VOICE_TTS_SETUP_WINDOWS.md](VOICE_TTS_SETUP_WINDOWS.md).

## Database

The local SQLite database is:

```text
backend/data/avatar.db
```

EF Core migrations are committed to the repository. Apply pending migrations from `backend/` with:

```powershell
dotnet ef database update
```

The database file itself is local runtime state and should not be committed.

## Troubleshooting

### Ollama is not ready

Open the Ollama Windows application, confirm `http://localhost:11434` is available, and rerun the setup or start script.

If the pinned Qwen model is missing, rerun `SETUP_WINDOWS.cmd`; it checks the local Ollama model list and pulls the model named above when required.

### Frontend dependency state is inconsistent

Do not repair a lockfile-based install with a casual `npm install` first. From `frontend/`, prefer:

```powershell
npm ci
```

This removes the existing install and recreates it from `package-lock.json`.

### Speech is unavailable

Check the Kokoro model status and backend logs using [VOICE_TTS_SETUP_WINDOWS.md](VOICE_TTS_SETUP_WINDOWS.md).
