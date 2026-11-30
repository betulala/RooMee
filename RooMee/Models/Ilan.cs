using System.ComponentModel.DataAnnotations;

namespace RooMee.Models;

public class Ilan
{
    public int Id { get; set; }

    [Required]
    public string KullaniciId { get; set; } = "";
    public ApplicationUser? Kullanici { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur."), StringLength(100), Display(Name = "İlan başlığı")]
    public string Baslik { get; set; } = "";

    [Required(ErrorMessage = "Şehir zorunludur."), StringLength(50), Display(Name = "Şehir")]
    public string Sehir { get; set; } = "";

    [Required(ErrorMessage = "İlçe zorunludur."), StringLength(50), Display(Name = "İlçe")]
    public string Ilce { get; set; } = "";

    [Range(0, 200000), Display(Name = "Aylık kira (TL)")]
    public int Kira { get; set; }

    [Display(Name = "Oda tipi")]
    public OdaTipi OdaTipi { get; set; }

    [StringLength(2000), Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Aranan ev arkadaşı kriterleri
    [Display(Name = "Öğrenci olsun")]
    public bool SadeceOgrenci { get; set; } = true;

    [Display(Name = "Sigara içmesin")]
    public bool SigaraIcmeyen { get; set; }

    [Display(Name = "Sessiz olsun")]
    public bool Sessiz { get; set; }

    [Display(Name = "Evcil hayvan kabul")]
    public bool EvcilHayvanKabul { get; set; }

    // ---------- Ayrıntılar ----------
    [Display(Name = "İlan türü")]
    public IlanTuru IlanTuru { get; set; } = IlanTuru.EvArkadasiAriyorum;

    [StringLength(20), Display(Name = "Ev tipi")]
    public string? EvTipi { get; set; }

    [Range(0, 10), Display(Name = "Evde yaşayan kişi sayısı")]
    public int? EvdekiKisiSayisi { get; set; }

    // Boşsa "fark etmez"
    [Display(Name = "Ev arkadaşı cinsiyeti")]
    public Cinsiyet? CinsiyetTercihi { get; set; }

    [Display(Name = "Eşyalı")]
    public bool Esyali { get; set; }

    [Display(Name = "Faturalar kiraya dahil")]
    public bool FaturalarDahil { get; set; }

    [Display(Name = "İnternet var")]
    public bool InternetVar { get; set; }

    [Display(Name = "Müsait olma tarihi")]
    public DateOnly? MusaitlikTarihi { get; set; }

    public bool Aktif { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;

    public List<IlanFoto> Fotolar { get; set; } = new();

    // Kapak olarak işaretlenen fotoğraf; yoksa ilk fotoğraf
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? KapakYolu => (Fotolar.FirstOrDefault(f => f.Kapak) ?? Fotolar.OrderBy(f => f.Id).FirstOrDefault())?.Yol;

    // Kapak önce gelecek şekilde sıralı fotoğraflar
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public List<IlanFoto> SiraliFotolar => Fotolar.OrderByDescending(f => f.Kapak).ThenBy(f => f.Id).ToList();
}