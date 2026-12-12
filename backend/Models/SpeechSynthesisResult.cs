namespace AiAvatar.Backend.Models;

public sealed record SpeechSynthesisResult(
    byte[] Audio,
    long SynthesisDurationMs,
    string Model,
    string VoiceSource);
