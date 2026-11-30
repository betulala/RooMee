using RooMee.Models;

namespace RooMee.Services;

// İlan arama kriterleri. Hem İlanlar sayfası hem kayıtlı aramalar aynı kuralları kullanır.
// Çoklu seçimlerde (oda tipi, ilan türü, ev tipi) grup içi VEYA, gruplar arası VE uygulanır.
public class IlanAramaKriteri
{
    public string? Sehir { get; set; }
    public string? Ilce { get; set; }
    public int? KiraMin { get; set; }
    public int? KiraMax { get; set; }

    // Eski kayıtlı aramalar için tek seçim (yeni aramalar Oda listesini kullanır)
    public OdaTipi? OdaTipi { get; set; }
    public List<OdaTipi> Oda { get; set; } = new();
    public List<IlanTuru> Tur { get; set; } = new();
    public List<string> EvTipi { get; set; } = new();

    // Arayanın cinsiyeti: bu cinsiyete açık (ya da "fark etmez" diyen) ilanlar
    public Cinsiyet? Cinsiyetim { get; set; }

    public bool Esyali { get; set; }
    public bool FaturalarDahil { get; set; }
    public bool InternetVar { get; set; }

    public bool SadeceOgrenci { get; set; }
    public bool SigaraIcmeyen { get; set; }
    public bool Sessiz { get; set; }
    public bool EvcilHayvanKabul { get; set; }
    public bool SadeceDogrulanmis { get; set; }

    // Eski tek seçimle yenisini birleştirir
    public List<OdaTipi> OdaTipleri => Oda.Count > 0 ? Oda : OdaTipi.HasValue ? new List<OdaTipi> { OdaTipi.Value } : new();

    public bool BosMu =>
        string.IsNullOrWhiteSpace(Sehir) && string.IsNullOrWhiteSpace(Ilce) && !KiraMin.HasValue && !KiraMax.HasValue &&
        OdaTipleri.Count == 0 && Tur.Count == 0 && EvTipi.Count == 0 && !Cinsiyetim.HasValue &&
        !Esyali && !FaturalarDahil && !InternetVar &&
        !SadeceOgrenci && !SigaraIcmeyen && !Sessiz && !EvcilHayvanKabul && !SadeceDogrulanmis;

    // Sadece kriter alanlarını kopyalar (sıralama, sayfa gibi alanlar hariç)
    public IlanAramaKriteri Kopya() => new()
    {
        Sehir = Sehir?.Trim(), Ilce = Ilce?.Trim(), KiraMin = KiraMin, KiraMax = KiraMax,
        Oda = OdaTipleri.Distinct().ToList(), Tur = Tur.Distinct().ToList(), EvTipi = EvTipi.Distinct().ToList(),
        Cinsiyetim = Cinsiyetim, Esyali = Esyali, FaturalarDahil = FaturalarDahil, InternetVar = InternetVar,
        SadeceOgrenci = SadeceOgrenci, SigaraIcmeyen = SigaraIcmeyen, Sessiz = Sessiz,
        EvcilHayvanKabul = EvcilHayvanKabul, SadeceDogrulanmis = SadeceDogrulanmis
    };

    // "Konya · Selçuklu · 5.000₺'ye kadar · Tek kişilik oda" gibi okunur özet
    public string Ozet()
    {
        var tr = new System.Globalization.CultureInfo("tr-TR");
        var p = new List<string>();
        if (!string.IsNullOrWhiteSpace(Sehir)) p.Add(Sehir.Trim());
        if (!string.IsNullOrWhiteSpace(Ilce)) p.Add(Ilce.Trim());
        if (KiraMin.HasValue && KiraMax.HasValue) p.Add($"{KiraMin.Value.ToString("N0", tr)}–{KiraMax.Value.ToString("N0", tr)}₺");
        else if (KiraMax.HasValue) p.Add($"{KiraMax.Value.ToString("N0", tr)}₺'ye kadar");
        else if (KiraMin.HasValue) p.Add($"{KiraMin.Value.ToString("N0", tr)}₺ ve üzeri");
        if (OdaTipleri.Count > 0) p.Add(string.Join(" / ", OdaTipleri.Select(o => o.GorunenAd())));
        if (Tur.Count == 1) p.Add(Tur[0] == IlanTuru.BirlikteEvAriyorum ? "birlikte ev arayanlar" : "evi olanlar");
        if (EvTipi.Count > 0) p.Add(string.Join(" / ", EvTipi));
        if (Cinsiyetim.HasValue) p.Add($"{Cinsiyetim.Value.GorunenAd().ToLower(tr)} için uygun");
        if (Esyali) p.Add("eşyalı");
        if (FaturalarDahil) p.Add("faturalar dahil");
        if (InternetVar) p.Add("internet var");
        if (SadeceOgrenci) p.Add("öğrenci arayan");
        if (SigaraIcmeyen) p.Add("sigara içmeyen");
        if (Sessiz) p.Add("sessiz");
        if (EvcilHayvanKabul) p.Add("evcil hayvan kabul");
        if (SadeceDogrulanmis) p.Add("doğrulanmış öğrenci");
        return p.Count == 0 ? "Tüm ilanlar" : string.Join(" · ", p);
    }

    // İlanlar sayfası adresi için (/Ilan?Sehir=Konya&Oda=TekKisilik&Oda=OrtakOda ...).
    // Çoklu seçimler aynı anahtarla birden fazla kez yer alır.
    public List<KeyValuePair<string, string>> RotaDegerleri()
    {
        var d = new List<KeyValuePair<string, string>>();
        void Ekle(string k, string v) => d.Add(new(k, v));
        if (!string.IsNullOrWhiteSpace(Sehir)) Ekle("Sehir", Sehir);
        if (!string.IsNullOrWhiteSpace(Ilce)) Ekle("Ilce", Ilce);
        if (KiraMin.HasValue) Ekle("KiraMin", KiraMin.Value.ToString());
        if (KiraMax.HasValue) Ekle("KiraMax", KiraMax.Value.ToString());
        foreach (var o in OdaTipleri.Distinct()) Ekle("Oda", o.ToString());
        foreach (var t in Tur.Distinct()) Ekle("Tur", t.ToString());
        foreach (var e in EvTipi.Distinct()) Ekle("EvTipi", e);
        if (Cinsiyetim.HasValue) Ekle("Cinsiyetim", Cinsiyetim.Value.ToString());
        if (Esyali) Ekle("Esyali", "true");
        if (FaturalarDahil) Ekle("FaturalarDahil", "true");
        if (InternetVar) Ekle("InternetVar", "true");
        if (SadeceOgrenci) Ekle("SadeceOgrenci", "true");
        if (SigaraIcmeyen) Ekle("SigaraIcmeyen", "true");
        if (Sessiz) Ekle("Sessiz", "true");
        if (EvcilHayvanKabul) Ekle("EvcilHayvanKabul", "true");
        if (SadeceDogrulanmis) Ekle("SadeceDogrulanmis", "true");
        return d;
    }

    // "?Sehir=Konya&Oda=TekKisilik" (boşsa "")
    public string SorguMetni()
    {
        var d = RotaDegerleri();
        return d.Count == 0 ? "" : "?" + string.Join("&", d.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
    }
}

public static class IlanFiltresi
{
    // Sadece yayındaki ilanlara uygulanmalı (çağıran taraf Aktif filtresini ekler)
    public static IQueryable<Ilan> Uygula(IQueryable<Ilan> q, IlanAramaKriteri f)
    {
        // Askıya alınmış kullanıcıların ilanları hiçbir aramada çıkmaz
        q = q.Where(i => !i.Kullanici!.AskiyaAlindi);

        if (!string.IsNullOrWhiteSpace(f.Sehir))
        {
            var sehir = f.Sehir.Trim();
            q = q.Where(i => i.Sehir.Contains(sehir));
        }
        if (!string.IsNullOrWhiteSpace(f.Ilce))
        {
            var ilce = f.Ilce.Trim();
            q = q.Where(i => i.Ilce.Contains(ilce));
        }
        if (f.KiraMin.HasValue)
        {
            var min = f.KiraMin.Value;
            q = q.Where(i => i.Kira >= min);
        }
        if (f.KiraMax.HasValue)
        {
            var max = f.KiraMax.Value;
            q = q.Where(i => i.Kira <= max);
        }
        var odalar = f.OdaTipleri;
        if (odalar.Count > 0) q = q.Where(i => odalar.Contains(i.OdaTipi));
        if (f.Tur.Count > 0)
        {
            var turler = f.Tur;
            q = q.Where(i => turler.Contains(i.IlanTuru));
        }
        if (f.EvTipi.Count > 0)
        {
            var evTipleri = f.EvTipi;
            q = q.Where(i => i.EvTipi != null && evTipleri.Contains(i.EvTipi));
        }
        if (f.Cinsiyetim.HasValue)
        {
            var c = f.Cinsiyetim.Value;
            q = q.Where(i => i.CinsiyetTercihi == null || i.CinsiyetTercihi == c);
        }
        if (f.Esyali) q = q.Where(i => i.Esyali);
        if (f.FaturalarDahil) q = q.Where(i => i.FaturalarDahil);
        if (f.InternetVar) q = q.Where(i => i.InternetVar);
        if (f.SadeceOgrenci) q = q.Where(i => i.SadeceOgrenci);
        if (f.SigaraIcmeyen) q = q.Where(i => i.SigaraIcmeyen);
        if (f.Sessiz) q = q.Where(i => i.Sessiz);
        if (f.EvcilHayvanKabul) q = q.Where(i => i.EvcilHayvanKabul);
        if (f.SadeceDogrulanmis) q = q.Where(i => i.Kullanici!.OgrenciDogrulandi);
        return q;
    }
}
