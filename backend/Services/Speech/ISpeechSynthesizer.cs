using AiAvatar.Backend.Models;

namespace AiAvatar.Backend.Services.Speech;

public interface ISpeechSynthesizer
{
    bool IsModelInstalled(string language);

    Task<SpeechSynthesisResult> SynthesizeAsync(
        SpeechSynthesisInput input, CancellationToken cancellationToken);
}
