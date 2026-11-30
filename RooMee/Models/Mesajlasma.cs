using System.ComponentModel.DataAnnotations;

namespace RooMee.Models;

// İki kullanıcı arasındaki tek konuşma.
// Kullanici1Id her zaman alfabetik olarak küçük olan id'dir, böylece aynı ikili için tek kayıt olur.
public class Konusma
{
    public int Id { get; set; }

    public string Kullanici1Id { get; set; } = "";
    public ApplicationUser? Kullanici1 { get; set; }

    public string Kullanici2Id { get; set; } = "";
    public ApplicationUser? Kullanici2 { get; set; }

    // Konuşmanın başladığı ilan (ilan silinirse boş kalır)
    public int? IlanId { get; set; }
    public Ilan? Ilan { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
    public DateTime SonMesajTarihi { get; set; } = DateTime.UtcNow;

    public List<Mesaj> Mesajlar { get; set; } = new();

    // Her iki kişi için ayrı: arşivde mi, en son ne zaman "sohbeti sil" dedi
    // (silme sadece silen kişi için geçerli; o tarihten önceki mesajlar ona gösterilmez)
    public bool Kullanici1Arsiv { get; set; }
    public bool Kullanici2Arsiv { get; set; }
    public DateTime? Kullanici1SilmeTarihi { get; set; }
    public DateTime? Kullanici2SilmeTarihi { get; set; }

    public bool ArsivdeMi(string benimId) => Kullanici1Id == benimId ? Kullanici1Arsiv : Kullanici2Arsiv;
    public DateTime? SilmeTarihi(string benimId) => Kullanici1Id == benimId ? Kullanici1SilmeTarihi : Kullanici2SilmeTarihi;

    public void ArsivAyarla(string kimin, bool arsiv)
    {
        if (Kullanici1Id == kimin) Kullanici1Arsiv = arsiv; else Kullanici2Arsiv = arsiv;
    }

    public void SilmeTarihiAyarla(string kimin, DateTime tarih)
    {
        if (Kullanici1Id == kimin) Kullanici1SilmeTarihi = tarih; else Kullanici2SilmeTarihi = tarih;
    }

    public string KarsiTarafId(string benimId) => Kullanici1Id == benimId ? Kullanici2Id : Kullanici1Id;
    public ApplicationUser? KarsiTaraf(string benimId) => Kullanici1Id == benimId ? Kullanici2 : Kullanici1;

    public static (string, string) Sirala(string a, string b) =>
        string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a);
}

public class Mesaj
{
    public int Id { get; set; }

    public int KonusmaId { get; set; }
    public Konusma? Konusma { get; set; }

    public string GonderenId { get; set; } = "";
    public ApplicationUser? Gonderen { get; set; }

    [Required, StringLength(1000)]
    public string Metin { get; set; } = "";

    public DateTime Tarih { get; set; } = DateTime.UtcNow;
    public bool Okundu { get; set; }
}
