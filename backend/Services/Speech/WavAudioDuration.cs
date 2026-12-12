using System.Buffers.Binary;

namespace AiAvatar.Backend.Services.Speech;

internal static class WavAudioDuration
{
    public static double? ReadMilliseconds(ReadOnlySpan<byte> audio)
    {
        if (audio.Length < 12 ||
            !audio[..4].SequenceEqual("RIFF"u8) ||
            !audio.Slice(8, 4).SequenceEqual("WAVE"u8))
        {
            return null;
        }

        var riffEnd = 8L + BinaryPrimitives.ReadUInt32LittleEndian(audio[4..]);
        if (riffEnd < 12 || riffEnd > audio.Length)
        {
            return null;
        }

        uint bytesPerSecond = 0;
        uint dataSize = 0;
        ushort bytesPerFrame = 0;
        for (long offset = 12; offset + 8 <= riffEnd;)
        {
            var chunk = audio[(int)offset..];
            var size = BinaryPrimitives.ReadUInt32LittleEndian(chunk[4..]);
            var next = offset + 8 + size + (size & 1);
            if (next > riffEnd)
            {
                return null;
            }

            if (chunk[..4].SequenceEqual("fmt "u8) && size >= 16)
            {
                var format = BinaryPrimitives.ReadUInt16LittleEndian(chunk[8..]);
                if (format is not (1 or 3 or 0xfffe))
                {
                    return null;
                }

                var sampleRate = BinaryPrimitives.ReadUInt32LittleEndian(chunk[12..]);
                bytesPerSecond = BinaryPrimitives.ReadUInt32LittleEndian(chunk[16..]);
                bytesPerFrame = BinaryPrimitives.ReadUInt16LittleEndian(chunk[20..]);
                if ((long)sampleRate * bytesPerFrame != bytesPerSecond)
                {
                    return null;
                }
            }
            else if (chunk[..4].SequenceEqual("data"u8))
            {
                dataSize = size;
            }

            offset = next;
        }

        return bytesPerSecond > 0 && bytesPerFrame > 0 && dataSize > 0 && dataSize % bytesPerFrame == 0
            ? 1000.0 * dataSize / bytesPerSecond
            : null;
    }
}
