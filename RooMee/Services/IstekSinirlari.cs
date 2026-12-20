using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace RooMee.Services;

// İstek sınırlama (rate limiting): kısa sürede çok fazla form gönderen kişi geçici olarak durdurulur.
// Spam (toplu mesaj, şikayet, ilan), e-posta bombardımanı (kayıt, şifre sıfırlama, doğrulama kodu)
// ve kod/şifre tahmin denemelerine karşı. Sadece POST istekleri (form gönderimleri) sayılır;
// sayfa gezmek sınırlanmaz.
//
// Giriş yapmış kullanıcılar hesaplarına göre, giriş yapmamışlar IP adreslerine göre sayılır.
public static class IstekSinirlari
{
    // (yol başlangıcı, grup adı, izin verilen istek sayısı, süre)
    private static readonly (string Yol, string Grup, int Sayi, TimeSpan Sure)[] Kurallar =
    {
        // E-posta gönderen hesap işlemleri: 15 dakikada 5
        ("/identity/account/register", "eposta", 5, TimeSpan.FromMinutes(15)),
        ("/identity/account/forgotpassword", "eposta", 5, TimeSpan.FromMinutes(15)),
        ("/identity/account/resendemailconfirmation", "eposta", 5, TimeSpan.FromMinutes(15)),
        ("/profil/kodgonder", "eposta", 5, TimeSpan.FromMinutes(15)),
        // Tahmin denemeleri: giriş dakikada 10 (ayrıca hesap 5 hatalı denemede kilitlenir),
        // öğrenci doğrulama kodu 10 dakikada 5
        ("/identity/account/login", "giris", 10, TimeSpan.FromMinutes(1)),
        ("/profil/koddogrula", "kod", 5, TimeSpan.FromMinutes(10)),
        ("/identity/account/manage/changepassword", "sifre", 5, TimeSpan.FromMinutes(10)),
        ("/profil/hesapsil", "sifre", 5, TimeSpan.FromMinutes(10)),
        // İçerik oluşturma
        ("/mesaj/", "mesaj", 30, TimeSpan.FromMinutes(1)),
        ("/sikayet/olustur", "sikayet", 5, TimeSpan.FromMinutes(10)),
        ("/ilan/olustur", "ilan", 10, TimeSpan.FromHours(1)),
        ("/degerlendirme/", "degerlendirme", 10, TimeSpan.FromMinutes(10)),
    };

    // Diğer tüm form gönderimleri: dakikada 60
    private const int GenelSayi = 60;

    public static IServiceCollection AddIstekSinirlari(this IServiceCollection services)
    {
        services.AddRateLimiter(o =>
        {
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            {
                if (!HttpMethods.IsPost(ctx.Request.Method))
                    return RateLimitPartition.GetNoLimiter("serbest");

                var yol = (ctx.Request.Path.Value ?? "").ToLowerInvariant();
                var kim = Kim(ctx);
                foreach (var k in Kurallar)
                {
                    if (yol.StartsWith(k.Yol))
                        return RateLimitPartition.GetFixedWindowLimiter($"{k.Grup}:{kim}",
                            _ => new FixedWindowRateLimiterOptions { PermitLimit = k.Sayi, Window = k.Sure, QueueLimit = 0 });
                }
                return RateLimitPartition.GetFixedWindowLimiter($"genel:{kim}",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = GenelSayi, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
            });

            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = async (baglam, iptal) =>
            {
                var ctx = baglam.HttpContext;
                ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RooMee.IstekSinirlari")
                    .LogWarning("İstek sınırı aşıldı: {Yol} ({Kim})", ctx.Request.Path, Kim(ctx));

                if (baglam.Lease.TryGetMetadata(MetadataName.RetryAfter, out var bekle))
                    ctx.Response.Headers.RetryAfter = ((int)Math.Ceiling(bekle.TotalSeconds)).ToString();

                ctx.Response.ContentType = "text/html; charset=utf-8";
                await ctx.Response.WriteAsync(
                    "<!DOCTYPE html><html lang=\"tr\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
                    "<title>Çok fazla istek - RooMee</title></head>" +
                    "<body style=\"font-family:system-ui,sans-serif;max-width:520px;margin:15vh auto;padding:0 16px;text-align:center;color:#1f2933\">" +
                    "<h1 style=\"font-size:1.4rem\">Biraz yavaşla 🙂</h1>" +
                    "<p>Kısa sürede çok fazla işlem yaptın. Güvenlik için birkaç dakika bekleyip tekrar dene.</p>" +
                    "<p><a href=\"javascript:history.back()\">← Geri dön</a></p></body></html>", iptal);
            };
        });
        return services;
    }

    private static string Kim(HttpContext ctx)
    {
        var id = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return id != null ? "u:" + id : "ip:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor");
    }
}
