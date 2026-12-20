using SkiaSharp;

namespace RooMee.Services;

// Yüklenen fotoğrafları güvenli hale getirir:
// 1. Dosyanın gerçekten JPG, PNG veya WEBP resmi olduğunu içeriğinden (sadece uzantısından değil) kontrol eder.
//    Adı ".jpg" yapılmış bir script, PDF ya da bozuk dosya reddedilir.
// 2. Aşırı büyük çözünürlüklü "resim bombalarını" açmadan reddeder.
// 3. Resmi yeniden kaydeder. Böylece EXIF/XMP bilgileri silinir: telefonun eklediği GPS konumu
//    (ev adresi!), çekim tarihi, cihaz modeli gibi bilgiler sunucuya hiç kaydedilmez.
// 4. Telefonun "döndür" bilgisi silinmeden önce resme uygulanır; fotoğraflar yan durmaz.
// 5. Uzun kenarı 2000 pikselden büyükse küçültür (yer ve hız için).
public static class ResimIsleyici
{
    public const int MaxKenar = 2000;
    private const long MaxPiksel = 50_000_000; // ~ 8000 x 6000
    private const int Kalite = 85;

    public sealed record Sonuc(bool Basarili, string? Hata, byte[]? Veri, string? Uzanti);

    private static Sonuc Hata(string mesaj) => new(false, mesaj, null, null);

    public static async Task<Sonuc> IsleAsync(IFormFile dosya)
    {
        await using var akis = dosya.OpenReadStream();
        return Isle(akis);
    }

    public static Sonuc Isle(Stream girdi)
    {
        using var bellek = new MemoryStream();
        girdi.CopyTo(bellek);
        bellek.Position = 0;

        using var codec = SKCodec.Create(bellek);
        if (codec == null)
            return Hata("geçerli bir resim dosyası değil.");

        var (bicim, uzanti) = codec.EncodedFormat switch
        {
            SKEncodedImageFormat.Jpeg => (SKEncodedImageFormat.Jpeg, ".jpg"),
            SKEncodedImageFormat.Png => (SKEncodedImageFormat.Png, ".png"),
            SKEncodedImageFormat.Webp => (SKEncodedImageFormat.Webp, ".webp"),
            _ => (default(SKEncodedImageFormat?), (string?)null)
        };
        if (bicim == null)
            return Hata("sadece JPG, PNG veya WEBP resimleri yüklenebilir.");

        var bilgi = codec.Info;
        if (bilgi.Width <= 0 || bilgi.Height <= 0 || (long)bilgi.Width * bilgi.Height > MaxPiksel)
            return Hata("resmin çözünürlüğü çok büyük.");

        using var cozulmus = SKBitmap.Decode(codec, bilgi.WithColorType(SKColorType.Rgba8888).WithAlphaType(SKAlphaType.Premul));
        if (cozulmus == null)
            return Hata("resim okunamadı, dosya bozuk olabilir.");

        using var duz = Yonlendir(cozulmus, codec.EncodedOrigin);
        using var son = Kucult(duz);

        using var cikti = new MemoryStream();
        if (!son.Encode(cikti, bicim.Value, Kalite))
            return Hata("resim kaydedilemedi.");
        return new Sonuc(true, null, cikti.ToArray(), uzanti);
    }

    // EXIF yön bilgisini resmin kendisine uygular (sonra bu bilgi silineceği için)
    private static SKBitmap Yonlendir(SKBitmap kaynak, SKEncodedOrigin yon)
    {
        if (yon is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
            return kaynak.Copy();

        int w = kaynak.Width, h = kaynak.Height;
        bool yanYatik = yon is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        int yeniW = yanYatik ? h : w, yeniH = yanYatik ? w : h;

        var hedef = new SKBitmap(new SKImageInfo(yeniW, yeniH, kaynak.ColorType, kaynak.AlphaType));
        using var tuval = new SKCanvas(hedef);
        switch (yon)
        {
            case SKEncodedOrigin.TopRight:     // yatay ayna
                tuval.Translate(w, 0); tuval.Scale(-1, 1); break;
            case SKEncodedOrigin.BottomRight:  // 180°
                tuval.Translate(w, h); tuval.RotateDegrees(180); break;
            case SKEncodedOrigin.BottomLeft:   // dikey ayna
                tuval.Translate(0, h); tuval.Scale(1, -1); break;
            case SKEncodedOrigin.LeftTop:      // köşegen ayna
                tuval.RotateDegrees(90); tuval.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop:     // 90° saat yönü
                tuval.Translate(yeniW, 0); tuval.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom:  // ters köşegen ayna
                tuval.Translate(yeniW, yeniH); tuval.RotateDegrees(90); tuval.Scale(-1, 1); break;
            case SKEncodedOrigin.LeftBottom:   // 90° saat yönünün tersi
                tuval.Translate(0, yeniH); tuval.RotateDegrees(-90); break;
        }
        tuval.DrawBitmap(kaynak, 0, 0);
        tuval.Flush();
        return hedef;
    }

    private static SKBitmap Kucult(SKBitmap kaynak)
    {
        int enUzun = Math.Max(kaynak.Width, kaynak.Height);
        if (enUzun <= MaxKenar) return kaynak.Copy();

        double oran = (double)MaxKenar / enUzun;
        var boyut = new SKImageInfo(
            Math.Max(1, (int)Math.Round(kaynak.Width * oran)),
            Math.Max(1, (int)Math.Round(kaynak.Height * oran)),
            kaynak.ColorType, kaynak.AlphaType);
        return kaynak.Resize(boyut, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
               ?? kaynak.Copy();
    }
}
