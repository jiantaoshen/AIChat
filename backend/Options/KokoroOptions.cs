namespace AiAvatar.Backend.Options;

public sealed class KokoroOptions
{
    public const string SectionName = "Kokoro";

    public string ChineseModelPath { get; set; } = "../tools/kokoro/models/kokoro-zh.onnx";
    public string EnglishModelPath { get; set; } = "../tools/kokoro/models/kokoro.onnx";
    public string ChineseVoice { get; set; } = "zf_001";
    public string EnglishVoice { get; set; } = "af_heart";
    public int SynthesisTimeoutSeconds { get; set; } = 180;
    public int MaxTextCharacters { get; set; } = 800;
}
