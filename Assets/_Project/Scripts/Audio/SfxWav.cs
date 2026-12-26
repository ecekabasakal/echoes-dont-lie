using System;
using System.IO;

namespace Echoes.Audio
{
    // Float PCM -> a 16-bit mono WAV file (for the editor's sound preview export). Pure C#.
    public static class SfxWav
    {
        public static byte[] Encode(float[] samples, int sampleRate)
        {
            int dataBytes = samples.Length * 2;
            using (var stream = new MemoryStream(44 + dataBytes))
            using (var w = new BinaryWriter(stream))
            {
                w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
                w.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                w.Write(16);                 // fmt chunk size
                w.Write((short)1);           // PCM
                w.Write((short)1);           // mono
                w.Write(sampleRate);
                w.Write(sampleRate * 2);     // bytes per second
                w.Write((short)2);           // block align
                w.Write((short)16);          // bits per sample
                w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                w.Write(dataBytes);
                foreach (float s in samples)
                    w.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, s)) * short.MaxValue));
                w.Flush();
                return stream.ToArray();
            }
        }
    }
}
