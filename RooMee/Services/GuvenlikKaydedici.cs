using Microsoft.EntityFrameworkCore;
using RooMee.Data;
using RooMee.Models;

namespace RooMee.Services;

// Güvenlik olaylarını veritabanına yazar (Models/GuvenlikKaydi.cs).
// Kayıt yazılamazsa (ör. veritabanı geçici olarak yok) asıl işlem bozulmasın diye hata yutulur ve loga yazılır.
public class GuvenlikKaydedici
{
    public const int SaklamaGunu = 90;

    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<GuvenlikKaydedici> _log;

    public GuvenlikKaydedici(ApplicationDbContext db, IHttpContextAccessor http, ILogger<GuvenlikKaydedici> log)
    {
        _db = db;
        _http = http;
        _log = log;
    }

    public async Task KaydetAsync(string tur, ApplicationUser? kullanici = null, string? eposta = null, string? detay = null)
    {
        var ctx = _http.HttpContext;
        var kayit = new GuvenlikKaydi
        {
            Tur = tur,
            KullaniciId = kullanici?.Id,
            Eposta = Kisalt(kullanici?.Email ?? eposta, 256),
            // "Yapan" sadece başkası adına yapılan (yönetici) işlemlerde anlamlı; giriş olaylarında boş kalır
            Yapan = GirisOlayi(tur) ? null
                : Kisalt(ctx?.User.Identity?.IsAuthenticated == true ? ctx.User.Identity.Name : null, 256),
            IpAdresi = Kisalt(ctx?.Connection.RemoteIpAddress?.ToString(), 45),
            Detay = Kisalt(detay, 500),
        };
        _log.LogInformation("Güvenlik olayı: {Tur} {Eposta} {Ip} {Detay}", tur, kayit.Eposta, kayit.IpAdresi, detay);
        try
        {
            // Not: aynı veritabanı bağlamını kullanır; asıl işlem kaydedildikten SONRA çağrılmalı
            _db.GuvenlikKayitlari.Add(kayit);
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _db.Entry(kayit).State = EntityState.Detached;
            _log.LogError(ex, "Güvenlik kaydı yazılamadı.");
        }
    }

    // 90 günden eski kayıtları siler (kişisel veri gereğinden uzun saklanmasın)
    public static Task<int> EskileriSilAsync(ApplicationDbContext db)
    {
        var sinir = DateTime.UtcNow.AddDays(-SaklamaGunu);
        return db.GuvenlikKayitlari.Where(k => k.Tarih < sinir).ExecuteDeleteAsync();
    }

    private static bool GirisOlayi(string tur) => tur is GuvenlikOlaylari.GirisBasarili or GuvenlikOlaylari.GirisBasarisiz
        or GuvenlikOlaylari.HesapKilitlendi or GuvenlikOlaylari.AskidakiHesapGirisi or GuvenlikOlaylari.YoneticiYapildi;

    private static string? Kisalt(string? s, int max) => s == null ? null : s.Length <= max ? s : s[..max];
}
