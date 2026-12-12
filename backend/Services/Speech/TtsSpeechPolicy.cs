namespace AiAvatar.Backend.Services.Speech;

public static class TtsSpeechPolicy
{
    public static bool IsSupportedLanguage(string? language) =>
        NormalizeLanguageCode(language) is "zh" or "en";

    public static string NormalizeLanguageCode(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return string.Empty;
        }

        var normalized = language.Trim().ToLowerInvariant().Replace('_', '-');
        var separator = normalized.IndexOf('-');
        return separator >= 0 ? normalized[..separator] : normalized;
    }

    public static double GetSpeed(string? emotion, double intensity)
    {
        var (baseSpeed, speedRange) = emotion?.Trim().ToLowerInvariant() switch
        {
            "happy" => (1.02, 0.05),
            "sad" => (0.95, -0.04),
            "angry" => (1.00, 0.04),
            "surprised" => (1.03, 0.04),
            "confused" => (0.98, -0.02),
            _ => (1.00, 0.00),
        };

        var boundedIntensity = double.IsFinite(intensity) ? Math.Clamp(intensity, 0, 1) : 0;
        return Math.Clamp(baseSpeed + speedRange * boundedIntensity, 0.88, 1.12);
    }

    public static bool IsSupportedEmotion(string? emotion)
    {
        if (string.IsNullOrWhiteSpace(emotion))
        {
            return false;
        }

        return emotion.Trim().ToLowerInvariant() is
            "neutral" or "happy" or "sad" or "angry" or "surprised" or "confused";
    }
}
