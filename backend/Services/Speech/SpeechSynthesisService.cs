// This service owns one speech operation: load authoritative assistant semantics,
// validate them, synthesize speech, then publish best-effort telemetry out of band.
using AiAvatar.Backend.Errors;
using AiAvatar.Backend.Models;
using AiAvatar.Backend.Options;
using AiAvatar.Backend.Services.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiAvatar.Backend.Services.Speech;

public sealed class SpeechSynthesisService(
    ISpeechSynthesizer synthesizer,
    ISpeechRepository speechRepository,
    ITtsTelemetrySink telemetrySink,
    IOptions<KokoroOptions> kokoroOptions,
    ILogger<SpeechSynthesisService> logger)
{
    public async Task<SpeechSynthesisResult> SynthesizeAsync(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        var source = await speechRepository.GetAssistantSpeechSourceAsync(
            messageId,
            cancellationToken);

        if (source is null)
        {
            throw new ResourceNotFoundException(
                $"Assistant message '{messageId}' was not found in the local database.");
        }

        var input = BuildValidatedInput(source, kokoroOptions.Value.MaxTextCharacters);
        var result = await synthesizer.SynthesizeAsync(input, cancellationToken);
        var telemetry = TtsTelemetryRecord.FromResult(result);
        logger.LogInformation(
            "TTS {Provider} model={Model} voice={Voice} language={Language} message={MessageId} synthesisMs={DurationMs} audioMs={AudioMs} rtf={RTF:F3}",
            TtsTelemetryRecord.ProviderName, telemetry.Model, telemetry.VoiceSource, input.Language, messageId,
            telemetry.SynthesisDurationMs, telemetry.AudioDurationMs, telemetry.RealTimeFactor);
        if (!telemetrySink.TryRecord(messageId, telemetry))
        {
            logger.LogWarning(
                "TTS telemetry queue is full; dropping telemetry for assistant message {MessageId}. Audio synthesis remains successful.",
                messageId);
        }

        return result;
    }

    private static SpeechSynthesisInput BuildValidatedInput(
        AssistantSpeechSource source, int maxTextCharacters)
    {
        if (string.IsNullOrWhiteSpace(source.Text))
        {
            throw new SpeechSynthesisRejectedException(
                "The persisted assistant message has no speech text to synthesize.");
        }

        if (source.Text.Length > maxTextCharacters)
        {
            throw new SpeechSynthesisRejectedException(
                $"The persisted assistant message exceeds the configured {maxTextCharacters} character TTS limit.");
        }

        if (!TtsSpeechPolicy.IsSupportedLanguage(source.Language))
        {
            throw new SpeechSynthesisRejectedException(
                "The persisted assistant message language is not supported for speech.");
        }

        if (!TtsSpeechPolicy.IsSupportedEmotion(source.Emotion))
        {
            throw new SpeechSynthesisRejectedException(
                "The persisted assistant message contains an unsupported speech emotion.");
        }

        if (source.EmotionIntensity is null ||
            double.IsNaN(source.EmotionIntensity.Value) ||
            double.IsInfinity(source.EmotionIntensity.Value) ||
            source.EmotionIntensity.Value < 0 ||
            source.EmotionIntensity.Value > 1)
        {
            throw new SpeechSynthesisRejectedException(
                "The persisted assistant message contains an invalid speech emotion intensity.");
        }

        return new SpeechSynthesisInput(
            source.Text.Trim(),
            TtsSpeechPolicy.NormalizeLanguageCode(source.Language),
            source.Emotion!,
            source.EmotionIntensity.Value);
    }
}
