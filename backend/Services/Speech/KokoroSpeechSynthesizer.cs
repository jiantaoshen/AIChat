using System.Diagnostics;
using AiAvatar.Backend.Errors;
using AiAvatar.Backend.Models;
using AiAvatar.Backend.Options;
using KokoroSharp;
using KokoroSharp.Processing;
using Microsoft.Extensions.Options;
using NAudio.Wave;

namespace AiAvatar.Backend.Services.Speech;

public sealed class KokoroSpeechSynthesizer(
    IOptions<KokoroOptions> options,
    IHostEnvironment environment,
    ILogger<KokoroSpeechSynthesizer> logger) : ISpeechSynthesizer, IDisposable
{
    private readonly KokoroOptions _options = options.Value;
    private readonly SemaphoreSlim _inferenceGate = new(1, 1);
    private readonly Dictionary<string, KokoroWavSynthesizer> _models = new();

    public bool IsModelInstalled(string language) => File.Exists(GetModelPath(language));

    public async Task<SpeechSynthesisResult> SynthesizeAsync(
        SpeechSynthesisInput input,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.SynthesisTimeoutSeconds));

        try
        {
            return await RunSynthesisAsync(input, timeout.Token).WaitAsync(timeout.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new LocalDependencyTimeoutException(
                "Kokoro",
                "Local Kokoro synthesis timed out.",
                $"Kokoro exceeded the configured {_options.SynthesisTimeoutSeconds} second timeout.",
                exception);
        }
    }

    private async Task<SpeechSynthesisResult> RunSynthesisAsync(
        SpeechSynthesisInput input,
        CancellationToken cancellationToken)
    {
        await _inferenceGate.WaitAsync(cancellationToken);
        try
        {
            // A canceled HTTP request can stop waiting, but the SDK's active job still owns the gate.
            return await Task.Run(async () =>
            {
                var path = GetModelPath(input.Language);
                var voiceName = input.Language == "zh" ? _options.ChineseVoice : _options.EnglishVoice;
                var synth = GetModel(path);
                var voice = KokoroVoiceManager.GetVoice(voiceName)
                    ?? throw new InvalidOperationException($"Kokoro voice '{voiceName}' was not found.");
                var speed = TtsSpeechPolicy.GetSpeed(input.Emotion, input.EmotionIntensity);
                cancellationToken.ThrowIfCancellationRequested();

                var stopwatch = Stopwatch.StartNew();
                var pcm = await synth.SynthesizeAsync(
                    input.Text, voice, new KokoroTTSPipelineConfig { Speed = (float)speed });
                if (pcm.Length == 0 || pcm.Length % 2 != 0)
                {
                    throw new InvalidDataException("Kokoro returned no complete PCM samples.");
                }

                using var output = new MemoryStream();
                using (var wav = new WaveFileWriter(output, new WaveFormat(24000, 16, 1)))
                {
                    wav.Write(pcm, 0, pcm.Length);
                }

                return new SpeechSynthesisResult(
                    output.ToArray(), stopwatch.ElapsedMilliseconds, Path.GetFileNameWithoutExtension(path),
                    voiceName);
            }, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "A Kokoro synthesis job failed after its request ended.");
                cancellationToken.ThrowIfCancellationRequested();
            }

            throw new LocalDependencyUnavailableException(
                "Kokoro",
                "Local Kokoro could not synthesize speech. Check the configured model and voice.",
                $"Kokoro synthesis failed: {exception.Message}",
                exception);
        }
        finally
        {
            _inferenceGate.Release();
        }
    }

    private KokoroWavSynthesizer GetModel(string path)
    {
        if (_models.TryGetValue(path, out var synth))
        {
            return synth;
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Kokoro model is missing. Download the matching ONNX file listed in README.md.", path);
        }

        var stopwatch = Stopwatch.StartNew();
        synth = new KokoroWavSynthesizer(path);
        _models.Add(path, synth);
        logger.LogInformation("Loaded Kokoro model {Model} in {DurationMs} ms.", Path.GetFileName(path), stopwatch.ElapsedMilliseconds);
        return synth;
    }

    private string GetModelPath(string language) =>
        Path.GetFullPath(
            language == "zh" ? _options.ChineseModelPath : _options.EnglishModelPath,
            environment.ContentRootPath);

    public void Dispose()
    {
        _inferenceGate.Wait();
        try
        {
            foreach (var model in _models.Values)
            {
                model.Dispose();
            }
        }
        finally
        {
            _inferenceGate.Release();
        }
    }
}
