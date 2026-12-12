using AiAvatar.Backend.Services.Speech;

namespace AiAvatar.Backend.Tests;

public sealed class TtsSpeechPolicyTests
{
    [Theory]
    [InlineData("neutral", 1.0)]
    [InlineData("happy", 1.07)]
    [InlineData("sad", 0.91)]
    [InlineData("angry", 1.04)]
    [InlineData("surprised", 1.07)]
    [InlineData("confused", 0.96)]
    public void GetSpeed_MapsEmotionToDeterministicBoundedSpeed(
        string emotion,
        double expectedSpeed)
    {
        var speed = TtsSpeechPolicy.GetSpeed(emotion, 1.0);
        Assert.Equal(expectedSpeed, speed, precision: 10);
        Assert.InRange(speed, 0.88, 1.12);
    }

    [Fact]
    public void GetSpeed_UnknownEmotionFallsBackToNeutral()
    {
        Assert.Equal(1.0, TtsSpeechPolicy.GetSpeed("ecstatic", double.PositiveInfinity));
    }

    [Theory]
    [InlineData("zh")]
    [InlineData("zh-CN")]
    [InlineData("en")]
    [InlineData("EN-us")]
    [InlineData(" EN_us ")]
    public void IsSupportedLanguage_AcceptsBackendOwnedSupportedLanguages(string value)
    {
        Assert.True(TtsSpeechPolicy.IsSupportedLanguage(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("sv")]
    [InlineData("sv-SE")]
    [InlineData("und")]
    [InlineData("ja_JP")]
    [InlineData("ru")]
    public void IsSupportedLanguage_RejectsUnsupportedLanguages(string value)
    {
        Assert.False(TtsSpeechPolicy.IsSupportedLanguage(value));
    }

    [Theory]
    [InlineData("neutral")]
    [InlineData(" HAPPY ")]
    [InlineData("confused")]
    public void IsSupportedEmotion_AcceptsKnownValues(string value)
    {
        Assert.True(TtsSpeechPolicy.IsSupportedEmotion(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ecstatic")]
    public void IsSupportedEmotion_RejectsUnknownValues(string value)
    {
        Assert.False(TtsSpeechPolicy.IsSupportedEmotion(value));
    }
}
