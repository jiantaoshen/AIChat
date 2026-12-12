// Small immutable observability payload queued after successful TTS synthesis.
// Audio bytes are intentionally excluded so telemetry buffering never retains WAV data.
using AiAvatar.Backend.Services.Speech;

namespace AiAvatar.Backend.Models;

public sealed record TtsTelemetryRecord(
    long SynthesisDurationMs,
    string Model,
    string VoiceSource,
    long? AudioDurationMs = null,
    double? RealTimeFactor = null)
{
    public const string ProviderName = "Kokoro";

    public static TtsTelemetryRecord FromResult(SpeechSynthesisResult result)
    {
        var duration = WavAudioDuration.ReadMilliseconds(result.Audio);
        return new(
            result.SynthesisDurationMs,
            result.Model,
            result.VoiceSource,
            duration is double milliseconds ? (long)Math.Round(milliseconds) : null,
            duration is double positiveDuration ? result.SynthesisDurationMs / positiveDuration : null);
    }
}
