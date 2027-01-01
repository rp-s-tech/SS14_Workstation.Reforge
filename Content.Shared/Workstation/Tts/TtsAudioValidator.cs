using System.Buffers.Binary;
using System.Text;

namespace Content.Shared.Workstation.Tts;

/// <summary>
/// Bound the encoded and decoded sizes before forwarding or playing a provider response.
/// Only single-stream mono Ogg Vorbis is supported. Packet decoding belongs to the audio backend.
/// </summary>
public static class TtsAudioValidator
{
    public const int SampleRate = 24000;

    private static readonly byte[] OggSignature = Encoding.ASCII.GetBytes("OggS");
    private static readonly byte[] VorbisId = Encoding.ASCII.GetBytes("\u0001vorbis");

    public static bool IsValid(byte[] audio)
    {
        // The first page must contain only the 30-byte Vorbis identification packet.
        if (audio.Length is < 58 or > TtsAudioEvent.MaxBytes)
            return false;

        ReadOnlySpan<byte> page = audio;
        if (page[5] != 2 || page[26] != 1 || page[27] != 30 ||
            !page.Slice(28, 7).SequenceEqual(VorbisId) ||
            BinaryPrimitives.ReadInt32LittleEndian(page.Slice(35)) != 0 ||
            page[39] != 1)
            return false;

        var sampleRate = BinaryPrimitives.ReadInt32LittleEndian(page.Slice(40));
        // nTTS chooses the sample rate per voice. Validate duration at the actual rate.
        if (sampleRate is not (16000 or 22050 or SampleRate or 32000 or 44100 or 48000))
            return false;

        var serial = BinaryPrimitives.ReadUInt32LittleEndian(page.Slice(14));
        var sequence = 0u;
        long samples = 0;
        while (page.Length >= 27)
        {
            if (!page.Slice(0, 4).SequenceEqual(OggSignature) || page[4] != 0 ||
                BinaryPrimitives.ReadUInt32LittleEndian(page.Slice(14)) != serial ||
                BinaryPrimitives.ReadUInt32LittleEndian(page.Slice(18)) != sequence++)
                return false;

            var segments = page[26];
            var size = 27 + segments;
            if (size > page.Length)
                return false;

            for (var i = 0; i < segments; i++)
                size += page[27 + i];
            if (size > page.Length)
                return false;

            // A continued packet may have no granule position until the next page.
            var position = BinaryPrimitives.ReadInt64LittleEndian(page.Slice(6));
            if (position != -1)
            {
                if (position < samples || position > sampleRate * TtsAudioEvent.MaxSeconds)
                    return false;
                samples = position;
            }

            if ((page[5] & 4) != 0)
                return position > 0 && size == page.Length;

            page = page.Slice(size);
        }

        return false;
    }
}
