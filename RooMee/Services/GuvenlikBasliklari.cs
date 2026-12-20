namespace RooMee.Services;

// Her yanıta eklenen HTTP güvenlik başlıkları.
// - Content-Security-Policy: sayfa sadece kendi sunucumuzdan ve izin verilen birkaç adresten
//   (harita için cdnjs ve OpenStreetMap) script, stil ve resim yükleyebilir; başka sitelerden
//   sokulmaya çalışılan kod çalışmaz, form başka bir adrese gönderilemez.
// - frame-ancestors / X-Frame-Options: site başka bir sitenin içinde çerçeveyle açılamaz (clickjacking).
// - X-Content-Type-Options: tarayıcı dosya türünü tahmin etmez; ".jpg" diye yüklenen bir dosya
//   script ya da HTML olarak çalıştırılamaz.
// - Referrer-Policy: başka siteye geçerken sadece alan adı gönderilir, sayfa adresi (ve içindeki
//   filtre/arama bilgileri) sızmaz.
// - Permissions-Policy: kamera, mikrofon, konum gibi özellikler sitede kapalıdır.
public static class GuvenlikBasliklari
{
    public static IApplicationBuilder UseGuvenlikBasliklari(this IApplicationBuilder app, bool gelistirme)
    {
        // Geliştirmede Visual Studio'nun canlı yenileme bağlantısı (ws://localhost) engellenmesin
        var baglanti = gelistirme ? "'self' ws: wss:" : "'self'";
        var csp = string.Join("; ",
            "default-src 'self'",
            // Sayfalardaki küçük satır içi scriptler için 'unsafe-inline' gerekli; dış kaynak sadece cdnjs (Leaflet)
            "script-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com",
            "style-src 'self' 'unsafe-inline' https://cdnjs.cloudflare.com",
            "img-src 'self' data: blob: https://*.tile.openstreetmap.org https://cdnjs.cloudflare.com",
            "font-src 'self' data:",
            $"connect-src {baglanti}",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");

        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var h = context.Response.Headers;
                h["Content-Security-Policy"] = csp;
                h["X-Content-Type-Options"] = "nosniff";
                h["X-Frame-Options"] = "DENY";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                return Task.CompletedTask;
            });
            await next();
        });
    }
}
