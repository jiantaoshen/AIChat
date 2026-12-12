using AiAvatar.Backend.Errors;
using AiAvatar.Backend.Models;
using AiAvatar.Backend.Options;
using AiAvatar.Backend.Services.Persistence;
using AiAvatar.Backend.Services.Speech;
using Microsoft.Extensions.Logging.Abstractions;
using NAudio.Wave;

namespace AiAvatar.Backend.Tests;

public sealed class SpeechSynthesisServiceTests
{
    [Fact]
    public void SpeechSynthesisRequest_ContainsOnlyPersistedMessageId()
    {
        var property = Assert.Single(typeof(SpeechSynthesisRequest).GetProperties());
        Assert.Equal(nameof(SpeechSynthesisRequest.MessageId), property.Name);
        Assert.Equal(typeof(Guid), property.PropertyType);
    }

    [Fact]
    public async Task SynthesizeAsync_UsesPersistedAssistantSemanticsAndQueuesWavTelemetry()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var messageId = Guid.NewGuid();
        var repository = new FakeSpeechRepository(new("  persisted speech  ", " EN_us ", "sad", 1.0));
        var telemetrySink = new CapturingTelemetrySink();
        using var wavStream = new MemoryStream();
        using (var wav = new WaveFileWriter(wavStream, new WaveFormat(24000, 16, 1)))
        {
            wav.Write(new byte[48000], 0, 48000);
        }

        var audio = wavStream.ToArray();
        var synthesizer = new CapturingSynthesizer(audio);
        var service = CreateService(synthesizer, repository, telemetrySink);

        var result = await service.SynthesizeAsync(messageId, cancellationToken);

        Assert.Equal(audio, result.Audio);
        Assert.Equal(new SpeechSynthesisInput("persisted speech", "en", "sad", 1.0), synthesizer.Input);
        Assert.Equal(messageId, telemetrySink.MessageId);
        Assert.NotNull(telemetrySink.Telemetry);
        Assert.Equal("af_heart", telemetrySink.Telemetry.VoiceSource);
        Assert.Equal(250, telemetrySink.Telemetry.SynthesisDurationMs);
        Assert.Equal(1000, telemetrySink.Telemetry.AudioDurationMs);
        Assert.Equal(0.25, telemetrySink.Telemetry.RealTimeFactor);
        Assert.Equal(0, repository.TelemetrySaveCalls);
    }

    [Fact]
    public async Task SynthesizeAsync_ReturnsAudioWhenTelemetryQueueCannotAcceptRecord()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = new FakeSpeechRepository(new("hello", "en", "neutral", 0.2));
        var telemetrySink = new CapturingTelemetrySink(accept: false);
        var synthesizer = new CapturingSynthesizer([1, 2, 3]);
        var service = CreateService(synthesizer, repository, telemetrySink);

        var result = await service.SynthesizeAsync(Guid.NewGuid(), cancellationToken);

        Assert.Equal(new byte[] { 1, 2, 3 }, result.Audio);
        Assert.NotNull(synthesizer.Input);
        Assert.Equal(1, telemetrySink.RecordCalls);
        Assert.Null(telemetrySink.Telemetry?.RealTimeFactor);
        Assert.Equal(0, repository.TelemetrySaveCalls);
    }

    [Theory]
    [InlineData("ja-JP", "hello", "language")]
    [InlineData("sv", "hello", "language")]
    [InlineData("en", "123456", "character")]
    public async Task SynthesizeAsync_RejectsInvalidPersistedSourceBeforeInference(
        string language, string text, string expectedMessage)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = new FakeSpeechRepository(new(text, language, "neutral", 0.2));
        var telemetrySink = new CapturingTelemetrySink();
        var synthesizer = new CapturingSynthesizer([]);
        var service = CreateService(synthesizer, repository, telemetrySink, maxTextCharacters: 5);

        var exception = await Assert.ThrowsAsync<SpeechSynthesisRejectedException>(
            () => service.SynthesizeAsync(Guid.NewGuid(), cancellationToken));

        Assert.Contains(expectedMessage, exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(synthesizer.Input);
        Assert.Equal(0, telemetrySink.RecordCalls);
        Assert.Equal(0, repository.TelemetrySaveCalls);
    }

    private static SpeechSynthesisService CreateService(
        ISpeechSynthesizer synthesizer,
        ISpeechRepository repository,
        ITtsTelemetrySink telemetrySink,
        int maxTextCharacters = 800) =>
        new(synthesizer, repository, telemetrySink,
            Microsoft.Extensions.Options.Options.Create(new KokoroOptions { MaxTextCharacters = maxTextCharacters }),
            NullLogger<SpeechSynthesisService>.Instance);

    private sealed class CapturingSynthesizer(byte[] audio) : ISpeechSynthesizer
    {
        public SpeechSynthesisInput? Input { get; private set; }

        public bool IsModelInstalled(string language) => true;

        public Task<SpeechSynthesisResult> SynthesizeAsync(
            SpeechSynthesisInput input, CancellationToken cancellationToken)
        {
            Input = input;
            return Task.FromResult(new SpeechSynthesisResult(audio, 250, "kokoro", "af_heart"));
        }
    }

    private sealed class FakeSpeechRepository(AssistantSpeechSource source) : ISpeechRepository
    {
        public int TelemetrySaveCalls { get; private set; }

        public Task<AssistantSpeechSource?> GetAssistantSpeechSourceAsync(
            Guid messageId, CancellationToken cancellationToken) =>
            Task.FromResult<AssistantSpeechSource?>(source);

        public Task SaveTtsTelemetryAsync(
            Guid messageId, TtsTelemetryRecord telemetry, CancellationToken cancellationToken)
        {
            TelemetrySaveCalls += 1;
            throw new InvalidOperationException("Request-path speech synthesis must not write telemetry directly.");
        }
    }

    private sealed class CapturingTelemetrySink(bool accept = true) : ITtsTelemetrySink
    {
        public int RecordCalls { get; private set; }
        public Guid? MessageId { get; private set; }
        public TtsTelemetryRecord? Telemetry { get; private set; }

        public bool TryRecord(Guid messageId, TtsTelemetryRecord telemetry)
        {
            RecordCalls += 1;
            MessageId = messageId;
            Telemetry = telemetry;
            return accept;
        }
    }
}
