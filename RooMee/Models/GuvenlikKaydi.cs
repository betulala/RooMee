using System.ComponentModel.DataAnnotations;

namespace RooMee.Models;

// Güvenlikle ilgili olayların kaydı (giriş denemeleri, hesap kilitlenmeleri, yönetici işlemleri).
// Yönetim > Güvenlik kayıtları sayfasında görünür; 90 günden eski kayıtlar otomatik silinir.
public class GuvenlikKaydi
{
    public int Id { get; set; }

    public DateTime Tarih { get; set; } = DateTime.UtcNow;

    [StringLength(40)]
    public string Tur { get; set; } = "";

    // Olayın ilgili olduğu hesap (kullanıcı silinse de kayıt kalsın diye yabancı anahtar yok)
    [StringLength(450)]
    public string? KullaniciId { get; set; }

    [StringLength(256)]
    public string? Eposta { get; set; }

    // İşlemi yapan yönetici (yönetici işlemlerinde)
    [StringLength(256)]
    public string? Yapan { get; set; }

    [StringLength(45)]
    public string? IpAdresi { get; set; }

    [StringLength(500)]
    public string? Detay { get; set; }
}

public static class GuvenlikOlaylari
{
    public const string GirisBasarili = "GirisBasarili";
    public const string GirisBasarisiz = "GirisBasarisiz";
    public const string HesapKilitlendi = "HesapKilitlendi";
    public const string AskidakiHesapGirisi = "AskidakiHesapGirisi";
    public const string SifreDegisti = "SifreDegisti";
    public const string HesapSilindi = "HesapSilindi";
    public const string AskiyaAlindi = "AskiyaAlindi";
    public const string AskiKaldirildi = "AskiKaldirildi";
    public const string IlanYayinDegisti = "IlanYayinDegisti";
    public const string SikayetSonuclandi = "SikayetSonuclandi";
    public const string YoneticiYapildi = "YoneticiYapildi";

    public static string Ad(string tur) => tur switch
    {
        GirisBasarili => "Başarılı giriş",
        GirisBasarisiz => "Hatalı giriş denemesi",
        HesapKilitlendi => "Hesap kilitlendi",
        AskidakiHesapGirisi => "Askıdaki hesapla giriş denemesi",
        SifreDegisti => "Şifre değiştirildi",
        HesapSilindi => "Hesap silindi",
        AskiyaAlindi => "Kullanıcı askıya alındı",
        AskiKaldirildi => "Askı kaldırıldı",
        IlanYayinDegisti => "İlan yayın durumu değişti (yönetici)",
        SikayetSonuclandi => "Şikayet sonuçlandırıldı",
        YoneticiYapildi => "Yönetici yetkisi verildi",
        _ => tur
    };

    // Dikkat gerektiren olaylar listede kırmızı görünür
    public static bool Uyari(string tur) => tur is GirisBasarisiz or HesapKilitlendi or AskidakiHesapGirisi;
}
