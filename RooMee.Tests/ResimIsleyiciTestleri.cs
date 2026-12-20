using System.Text;
using RooMee.Services;
using SkiaSharp;

namespace RooMee.Tests;

// Yüklenen fotoğrafların güvenli hale getirilmesi (Services/ResimIsleyici.cs)
public class ResimIsleyiciTestleri
{
    private static byte[] Resim(int w, int h, SKEncodedImageFormat bicim)
    {
        using var bmp = new SKBitmap(w, h);
        using (var tuval = new SKCanvas(bmp)) tuval.Clear(SKColors.SteelBlue);
        using var ms = new MemoryStream();
        bmp.Encode(ms, bicim, 90);
        return ms.ToArray();
    }

    // JPEG'in başına telefonların eklediği gibi bir EXIF bloğu ekler (yön bilgisi = 6: 90° döndür)
    private static byte[] ExifliJpeg(int w, int h)
    {
        var jpeg = Resim(w, h, SKEncodedImageFormat.Jpeg);
        byte[] tiff =
        {
            0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00, // "II*", IFD0 8. baytta
            0x01, 0x00,                                     // 1 kayıt
            0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, 0x06, 0x00, 0x00, 0x00, // Orientation = 6
            0x00, 0x00, 0x00, 0x00                          // sonraki IFD yok
        };
        var exif = Encoding.ASCII.GetBytes("Exif\0\0").Concat(tiff).ToArray();
        var uzunluk = exif.Length + 2;
        var app1 = new byte[] { 0xFF, 0xE1, (byte)(uzunluk >> 8), (byte)(uzunluk & 0xFF) }.Concat(exif);
        return jpeg.Take(2).Concat(app1).Concat(jpeg.Skip(2)).ToArray(); // SOI'den hemen sonra
    }

    private static bool Iceriyor(byte[] veri, string metin)
    {
        var aranan = Encoding.ASCII.GetBytes(metin);
        for (int i = 0; i <= veri.Length - aranan.Length; i++)
            if (veri.AsSpan(i, aranan.Length).SequenceEqual(aranan)) return true;
        return false;
    }

    [Fact]
    public void Resim_olmayan_dosya_uzantisi_jpg_olsa_da_reddedilir()
    {
        var sahte = Encoding.UTF8.GetBytes("<html><script>alert('x')</script></html>");
        var sonuc = ResimIsleyici.Isle(new MemoryStream(sahte));
        Assert.False(sonuc.Basarili);
        Assert.Null(sonuc.Veri);
    }

    [Fact]
    public void Exif_bilgileri_silinir_ama_yon_bilgisi_resme_uygulanir()
    {
        var girdi = ExifliJpeg(40, 20);
        Assert.True(Iceriyor(girdi, "Exif"));

        var sonuc = ResimIsleyici.Isle(new MemoryStream(girdi));

        Assert.True(sonuc.Basarili);
        Assert.Equal(".jpg", sonuc.Uzanti);
        Assert.False(Iceriyor(sonuc.Veri!, "Exif"));
        using var codec = SKCodec.Create(new MemoryStream(sonuc.Veri!));
        // 90° döndürülmüş: 40x20 -> 20x40, artık ayrıca döndürme bilgisi yok
        Assert.Equal(20, codec.Info.Width);
        Assert.Equal(40, codec.Info.Height);
        Assert.Equal(SKEncodedOrigin.TopLeft, codec.EncodedOrigin);
    }

    [Fact]
    public void Cok_buyuk_resim_uzun_kenari_2000_piksele_kucultulur()
    {
        var sonuc = ResimIsleyici.Isle(new MemoryStream(Resim(3000, 1000, SKEncodedImageFormat.Png)));

        Assert.True(sonuc.Basarili);
        Assert.Equal(".png", sonuc.Uzanti);
        using var codec = SKCodec.Create(new MemoryStream(sonuc.Veri!));
        Assert.Equal(ResimIsleyici.MaxKenar, codec.Info.Width);
        Assert.Equal(667, codec.Info.Height);
    }
}
