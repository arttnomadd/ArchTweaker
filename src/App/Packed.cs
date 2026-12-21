// Reader for the packed texts in src/Generated (language tables, changelog): 15 bits per character, deflate, UTF-8 (3.53).
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ArchTweaker
{
    // Written by tools/packtext.py. The first two characters are the number of compressed bytes.
    public static class Packed
    {
        const int First = 0x3400;
        public static string Text(string packed)
        {
            var data = new byte[((packed[0] - First) << 15) | (packed[1] - First)];
            int acc = 0, bits = 0, at = 0;
            for (int i = 2; i < packed.Length && at < data.Length; i++)
            {
                acc = (acc << 15) | (packed[i] - First); bits += 15;
                while (bits >= 8 && at < data.Length) { bits -= 8; data[at++] = (byte)(acc >> bits); }
                acc &= (1 << bits) - 1;
            }
            using (var s = new StreamReader(new DeflateStream(new MemoryStream(data), CompressionMode.Decompress), new UTF8Encoding(false))) return s.ReadToEnd();
        }
    }
}
