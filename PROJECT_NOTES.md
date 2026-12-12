<!-- This file summarizes current engineering scope, invariants, and code ownership. Installation instructions belong in WINDOWS_SETUP.md. Keep ownership entries synchronized with the implementation when responsibilities move between files. -->
# Project notes

The current build is a **text-input local AI Avatar MVP**.

## Responsibility split

```text
Qwen
→ dialogue semantics
→ response language
→ emotion
→ gesture intent

ASP.NET Core / C#
→ validation
→ server-authoritative conversation state and model context budget
→ chat-turn orchestration, serialization, idempotency, and atomic persistence
→ motion policy
→ server-authoritative TTS capability and synthesis policy
→ in-process Kokoro speech synthesis

Next.js / React
→ avatar rendering
→ dialogue UI
→ browser session lifecycle
→ consumption of backend speech capability
→ browser WAV playback and replay
→ conversation log
```

## Core invariants

- SQLite is the authoritative source of persisted conversation history and assistant speech source data.
- The frontend sends references and intent (`conversationId`, stable `turnId`, current message, or assistant `messageId`); it does not supply authoritative conversation history or TTS text/emotion/language policy inputs.
- The backend owns model-context construction. The current user message is kept intact, and persisted history is added as recent contiguous complete turns within the configured context window and output reserve.
- `ConversationContextPolicy` owns the deterministic context budget. `ConversationHistoryReader` selects complete turns. The configured chat provider consumes the selected model context.
- LLamaSharp retains one in-memory KV context. It reuses only the exact token prefix of the latest committed prompt for the same conversation. It builds each prompt from SQLite-selected history and clears or trims the native context before inference.
- A completed chat turn is persisted atomically. Retrying the same logical operation reuses its `turnId` and must not duplicate the turn.
- Different turns for the same conversation are serialized by the backend so a later turn cannot generate from history that excludes an earlier in-flight turn. Different conversations remain independent.
- Reset creates a new browser session lifecycle; stale LLM, TTS, timer, or audio callbacks from an older session/generation cannot update the new one.
- Text generation is single-flight per browser session. A new accepted text send may interrupt TTS, but it must not preempt an active LLM turn.
- Backend `TtsSpeechPolicy` is the single authority for speech-language capability. The frontend consumes `speechCapability`; `/api/speech` independently revalidates the persisted assistant language before synthesis.
- `backend/appsettings.json` holds the LLamaSharp and Kokoro configuration.
- TTS is an enhancement layer. Text remains successful when speech is unsupported, synthesis fails, or the local speech dependency is unavailable.
- Deterministic policy, parser, transaction/idempotency, concurrency, context-budget, and async lifecycle behavior must have automated regression coverage before additional feature work expands those paths.

## Code ownership

```text
frontend/components/ChatPanel.tsx
→ page composition only

frontend/components/ChatComposer.tsx
→ text input + send UI only

frontend/hooks/chatSessionState.ts
→ reducer state + browser-session transitions

frontend/hooks/useChatSession.ts
→ high-level browser chat/session orchestration

frontend/hooks/useChatTurnTransport.ts
→ React adapter for the chat request lifecycle

frontend/hooks/chatTurnTransportController.ts
→ deterministic text single-flight + AbortController + retry turnId state machine

frontend/hooks/avatarSpeechController.ts
→ deterministic speech synthesis/playback lifecycle, generation invalidation, abort, stale-audio guards, and replay ownership

frontend/hooks/useAvatarSpeech.ts
→ React adapter around AvatarSpeechController; exposes controller state/actions to hooks/components

frontend/hooks/chatSpeechLifecyclePolicy.ts
→ turn-identity guard for speech-hold completion

frontend/hooks/useChatSpeechLifecycle.ts
→ coordinates speech/replay completion with current-turn expression/unsupported-state hold behavior

frontend/hooks/useNeutralDecisionTimer.ts
→ identity-aware expression reset timing

frontend/lib/operationalState.ts
→ operational busy-state semantics and unsupported-status hold policy

backend/Endpoints/*
→ HTTP route binding/response behavior; application policy stays in services

backend/Services/ChatTurnService.cs
→ one logical chat-turn application boundary, including idempotency flow and response speech capability

backend/Services/Concurrency/ConversationTurnGate.cs
→ process-local serialization of turns for the same conversation

backend/Services/Persistence/ChatTurnRepository.cs
→ completed-turn lookup/idempotency recovery + atomic conversation/user/assistant/LLM-telemetry commit

backend/Services/Persistence/ConversationHistoryReader.cs
→ SQLite-backed recent contiguous complete-turn selection for model context

backend/Services/Persistence/SpeechRepository.cs
→ authoritative persisted assistant speech source + TTS telemetry persistence

backend/Services/Persistence/ConversationTitlePolicy.cs
→ deterministic conversation-title formatting policy

backend/Services/LocalModel/ConversationContextPolicy.cs
→ deterministic conservative context-budget calculation and message-cost estimation

backend/Services/AvatarDecisionOutput.cs
→ shared avatar JSON parsing, semantic validation, and motion policy

backend/Services/LocalModel/LLamaSharpChatDecisionGenerator.cs
→ in-process GGUF inference, chat templating, and constrained JSON generation

backend/Services/LocalModel/ConversationPromptCache.cs
→ commit-bound conversation ownership and exact token-prefix matching for the single KV context

backend/Services/Speech/TtsSpeechPolicy.cs
→ canonical supported-language capability + bounded TTS semantic policy

backend/Services/Speech/SpeechSynthesisService.cs
→ validates persisted speech inputs, invokes synthesis, and records synthesis time and WAV-based RTF

backend/Services/Speech/KokoroSpeechSynthesizer.cs
→ in-process KokoroSharp inference, cached ONNX sessions, and WAV encoding

scripts/project-config.ps1
→ reads canonical committed runtime defaults from backend/appsettings.json for launcher scripts

scripts/setup-kokoro.ps1
→ downloads the Kokoro models to the configured project paths

tests/AiAvatar.Backend.Tests/*
→ backend policy/parser + real SQLite atomicity/idempotency/context/concurrency/TTS regression tests

frontend/tests/*
→ frontend single-flight/reset/retry/reducer/speech-lifecycle/stale-callback regression tests
```

## Documentation ownership

Do not duplicate installation steps or runtime policy lists here.

- `README.md` — overview, architecture, quick start, and links.
- `WINDOWS_SETUP.md` — canonical Windows prerequisites, installation, startup, verification, and recovery.
- `VOICE_TTS_SETUP_WINDOWS.md` — TTS-specific setup, operation, service-discovery behavior, and troubleshooting; implementation-owned policy lists must be referenced rather than copied.
- `PROJECT_NOTES.md` — current engineering boundaries, invariants, and code ownership. When an ownership boundary moves in code, update this file in the same change.

Future areas may include RAG, long-term memory, LoRA/preference tuning, and Live2D/3D rendering.
