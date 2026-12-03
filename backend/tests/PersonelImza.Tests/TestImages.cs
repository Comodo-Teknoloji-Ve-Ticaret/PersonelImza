using System.IO.Compression;
using System.Text;

namespace PersonelImza.Tests;

public static class TestImages
{
    /// <summary>Sıkıştırmasız (büyük) geçerli PNG: boyut sınırını ve fotoğraf işlemeyi gerçekçi dener.</summary>
    public static byte[] Png(int w, int h)
    {
        var raw = new byte[(w * 3 + 1) * h];
        new Random(7).NextBytes(raw);
        for (var y = 0; y < h; y++) raw[y * (w * 3 + 1)] = 0; // filtre baytı
        using var z = new MemoryStream();
        using (var zs = new ZLibStream(z, CompressionLevel.NoCompression, true)) zs.Write(raw);
        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        void Chunk(string type, byte[] data)
        {
            var t = Encoding.ASCII.GetBytes(type);
            png.Write(BitConverter.GetBytes(System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(data.Length)));
            png.Write(t);
            png.Write(data);
            png.Write(BitConverter.GetBytes(System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(Crc(t.Concat(data).ToArray()))));
        }
        var ihdr = new byte[13];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr, w);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), h);
        ihdr[8] = 8; ihdr[9] = 2;
        Chunk("IHDR", ihdr);
        Chunk("IDAT", z.ToArray());
        Chunk("IEND", []);
        return png.ToArray();
    }

    private static uint Crc(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return ~crc;
    }


    /// <summary>Telefonda çizilmiş imzayı taklit eden PNG (data URL).</summary>
    public static string SignatureDataUrl => "data:image/png;base64," + Convert.ToBase64String(Png(240, 80));
}
