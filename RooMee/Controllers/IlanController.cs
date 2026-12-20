using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RooMee.Data;
using RooMee.Services;

namespace RooMee.Controllers;

[Authorize]
public class IlanController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxFotoBoyutu = 3 * 1024 * 1024; // 3 MB
    private const int MaxFotoSayisi = 5;

    private readonly RooMee.Services.AramaUyarilari _aramaUyarilari;

    public IlanController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env,
        RooMee.Services.AramaUyarilari aramaUyarilari)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
        _aramaUyarilari = aramaUyarilari;
    }

    // Tüm yayındaki ilanlar (giriş yapmadan da görülebilir)
    [AllowAnonymous]
    public async Task<IActionResult> Index([FromQuery] IlanAramaViewModel f)
    {
        const int SayfaBoyutu = 12;

        var q = RooMee.Services.IlanFiltresi.Uygula(_db.Ilanlar.Where(i => i.Aktif), f);

        q = f.Siralama switch
        {
            "ucuz" => q.OrderBy(i => i.Kira),
            "pahali" => q.OrderByDescending(i => i.Kira),
            "eski" => q.OrderBy(i => i.OlusturmaTarihi),
            _ => q.OrderByDescending(i => i.OlusturmaTarihi)
        };

        f.ToplamSayi = await q.CountAsync();
        f.ToplamSayfa = Math.Max(1, (int)Math.Ceiling(f.ToplamSayi / (double)SayfaBoyutu));
        f.Sayfa = Math.Clamp(f.Sayfa, 1, f.ToplamSayfa);

        f.Sonuclar = await q
            .Include(i => i.Kullanici)
            .Include(i => i.Fotolar)
            .Skip((f.Sayfa - 1) * SayfaBoyutu)
            .Take(SayfaBoyutu)
            .ToListAsync();

        // Harita görünümü: filtreye uyan tüm ilanlar şehir merkezinde gruplanır
        if (f.Gorunum == "harita")
        {
            var hepsi = await q
                .Select(i => new { i.Id, i.Baslik, i.Sehir, i.Ilce, i.Kira })
                .Take(1000)
                .ToListAsync();
            foreach (var grup in hepsi.GroupBy(i => i.Sehir.Trim().ToUpper(new System.Globalization.CultureInfo("tr-TR"))))
            {
                var konum = RooMee.Services.SehirKonumlari.Bul(grup.Key);
                if (konum == null) { f.HaritadaGosterilemeyen += grup.Count(); continue; }
                f.HaritaNoktalari.Add(new HaritaNoktasi
                {
                    Sehir = grup.First().Sehir.Trim(),
                    Enlem = konum.Value.Enlem,
                    Boylam = konum.Value.Boylam,
                    Sayi = grup.Count(),
                    Ilanlar = grup.Take(8).Select(i => new HaritaIlani(i.Id, i.Baslik, i.Ilce, i.Kira)).ToList()
                });
            }
        }

        // Giriş yapmış kullanıcının favorileri (kartlardaki kalp butonu için)
        var benimId = _userManager.GetUserId(User);
        if (benimId != null)
        {
            ViewData["BenimId"] = benimId;
            ViewData["FavoriIdleri"] = (await _db.Favoriler
                .Where(x => x.KullaniciId == benimId)
                .Select(x => x.IlanId)
                .ToListAsync()).ToHashSet();
        }

        return View(f);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Detay(int id)
    {
        var ilan = await _db.Ilanlar
            .Include(i => i.Kullanici).ThenInclude(u => u!.Profil)
            .Include(i => i.Fotolar)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (ilan == null) return NotFound();

        var benimId = _userManager.GetUserId(User);
        var yonetici = User.IsInRole(Roller.Yonetici);
        // Yayında olmayan ya da sahibi askıya alınmış ilanı sadece sahibi ve yöneticiler görebilir
        if ((!ilan.Aktif || ilan.Kullanici!.AskiyaAlindi) && ilan.KullaniciId != benimId && !yonetici) return NotFound();

        ViewBag.Sahibi = ilan.KullaniciId == benimId;
        ViewBag.Favoride = benimId != null &&
    await _db.Favoriler.AnyAsync(f => f.KullaniciId == benimId && f.IlanId == id);
        return View(ilan);
    }

    public async Task<IActionResult> Ilanlarim()
    {
        var benimId = _userManager.GetUserId(User);
        var ilanlar = await _db.Ilanlar
            .Where(i => i.KullaniciId == benimId)
            .Include(i => i.Kullanici)
            .Include(i => i.Fotolar)
            .OrderByDescending(i => i.OlusturmaTarihi)
            .ToListAsync();
        return View(ilanlar);
    }

    [HttpGet]
    public IActionResult Olustur() => View("Form", new IlanFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(IlanFormViewModel vm)
    {
        var hazir = await FotolariHazirla(vm, mevcutSayi: 0);
        KatKontrolEt(vm);
        if (!ModelState.IsValid) return View("Form", vm);

        var ilan = new Ilan { KullaniciId = _userManager.GetUserId(User)! };
        FormdanAktar(vm, ilan);
        ilan.Aktif = true;
        _db.Ilanlar.Add(ilan);
        var yeniler = await FotolariKaydet(hazir, ilan);
        KapagiAyarla(ilan, vm.Kapak, yeniler);
        await _db.SaveChangesAsync();

        // Bu ilana uyan kayıtlı araması olanlara e-posta ile haber ver
        await _aramaUyarilari.YeniIlanIcinAsync(ilan.Id,
            i => Url.Action(nameof(Detay), "Ilan", new { id = i.Id }, Request.Scheme)!,
            a => Url.Action("Ac", "KayitliArama", new { id = a.Id }, Request.Scheme)!);

        TempData["Mesaj"] = "İlanın yayınlandı.";
        return RedirectToAction(nameof(Detay), new { id = ilan.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var ilan = await SahibiOlunanIlan(id);
        if (ilan == null) return NotFound();

        return View("Form", new IlanFormViewModel
        {
            Id = ilan.Id,
            Baslik = ilan.Baslik,
            Sehir = ilan.Sehir,
            Ilce = ilan.Ilce,
            Kira = ilan.Kira,
            OdaTipi = ilan.OdaTipi,
            Aciklama = ilan.Aciklama,
            SadeceOgrenci = ilan.SadeceOgrenci,
            SigaraIcmeyen = ilan.SigaraIcmeyen,
            Sessiz = ilan.Sessiz,
            EvcilHayvanKabul = ilan.EvcilHayvanKabul,
            Aktif = ilan.Aktif,
            IlanTuru = ilan.IlanTuru,
            EvTipi = ilan.EvTipi,
            EvdekiKisiSayisi = ilan.EvdekiKisiSayisi,
            CinsiyetTercihi = ilan.CinsiyetTercihi,
            Esyali = ilan.Esyali,
            FaturalarDahil = ilan.FaturalarDahil,
            InternetVar = ilan.InternetVar,
            MusaitlikTarihi = ilan.MusaitlikTarihi,
            Metrekare = ilan.Metrekare,
            BinaYasi = ilan.BinaYasi,
            KatSayisi = ilan.KatSayisi,
            BulunduguKat = ilan.BulunduguKat,
            Isitma = ilan.Isitma,
            BanyoSayisi = ilan.BanyoSayisi,
            TuvaletSayisi = ilan.TuvaletSayisi,
            Balkon = ilan.Balkon,
            Asansor = ilan.Asansor,
            Otopark = ilan.Otopark,
            SiteIcerisinde = ilan.SiteIcerisinde,
            MevcutFotolar = ilan.SiraliFotolar,
            Kapak = ilan.SiraliFotolar.FirstOrDefault() is IlanFoto k ? $"m:{k.Id}" : null
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, IlanFormViewModel vm)
    {
        var ilan = await SahibiOlunanIlan(id);
        if (ilan == null) return NotFound();

        var silinecekler = ilan.Fotolar.Where(f => vm.SilinecekFotolar.Contains(f.Id)).ToList();
        var hazir = await FotolariHazirla(vm, mevcutSayi: ilan.Fotolar.Count - silinecekler.Count);
        KatKontrolEt(vm);

        if (!ModelState.IsValid)
        {
            vm.Id = id;
            vm.MevcutFotolar = ilan.SiraliFotolar;
            return View("Form", vm);
        }

        FormdanAktar(vm, ilan);
        ilan.Aktif = vm.Aktif;
        foreach (var f in silinecekler) ilan.Fotolar.Remove(f);
        _db.IlanFotolari.RemoveRange(silinecekler);
        var yeniler = await FotolariKaydet(hazir, ilan);
        KapagiAyarla(ilan, vm.Kapak, yeniler);
        await _db.SaveChangesAsync();

        foreach (var foto in silinecekler) DosyaSil(foto.Yol);

        TempData["Mesaj"] = "İlanın güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var ilan = await SahibiOlunanIlan(id);
        if (ilan == null) return NotFound();

        var yollar = ilan.Fotolar.Select(f => f.Yol).ToList();
        _db.Ilanlar.Remove(ilan);
        await _db.SaveChangesAsync();
        foreach (var yol in yollar) DosyaSil(yol);

        TempData["Mesaj"] = "İlan silindi.";
        return RedirectToAction(nameof(Ilanlarim));
    }

    // ---------- Yardımcılar ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> YayinDurumu(int id)
    {
        var ilan = await SahibiOlunanIlan(id);
        if (ilan == null) return NotFound();

        ilan.Aktif = !ilan.Aktif;
        await _db.SaveChangesAsync();

        TempData["Mesaj"] = ilan.Aktif ? "İlan tekrar yayında." : "İlan yayından kaldırıldı.";
        return RedirectToAction(nameof(Ilanlarim));
    }
    private async Task<Ilan?> SahibiOlunanIlan(int id)
    {
        var benimId = _userManager.GetUserId(User);
        return await _db.Ilanlar
            .Include(i => i.Fotolar)
            .FirstOrDefaultAsync(i => i.Id == id && i.KullaniciId == benimId);
    }

    private static void FormdanAktar(IlanFormViewModel vm, Ilan ilan)
    {
        ilan.Baslik = vm.Baslik.Trim();
        ilan.Sehir = vm.Sehir.Trim();
        ilan.Ilce = vm.Ilce.Trim();
        ilan.Kira = vm.Kira ?? 0;
        ilan.OdaTipi = vm.OdaTipi;
        ilan.Aciklama = vm.Aciklama?.Trim();
        ilan.SadeceOgrenci = vm.SadeceOgrenci;
        ilan.SigaraIcmeyen = vm.SigaraIcmeyen;
        ilan.Sessiz = vm.Sessiz;
        ilan.EvcilHayvanKabul = vm.EvcilHayvanKabul;
        ilan.IlanTuru = vm.IlanTuru;
        ilan.EvTipi = EvTipleri.Liste.Contains(vm.EvTipi) ? vm.EvTipi : null;
        ilan.EvdekiKisiSayisi = vm.EvdekiKisiSayisi;
        ilan.CinsiyetTercihi = vm.CinsiyetTercihi;
        ilan.Esyali = vm.Esyali;
        ilan.FaturalarDahil = vm.FaturalarDahil;
        ilan.InternetVar = vm.InternetVar;
        ilan.MusaitlikTarihi = vm.MusaitlikTarihi;
        ilan.Metrekare = vm.Metrekare;
        ilan.BinaYasi = vm.BinaYasi;
        ilan.KatSayisi = vm.KatSayisi;
        ilan.BulunduguKat = EvOzellikleri.Katlar.Contains(vm.BulunduguKat) ? vm.BulunduguKat : null;
        ilan.Isitma = EvOzellikleri.Isitmalar.Contains(vm.Isitma) ? vm.Isitma : null;
        ilan.BanyoSayisi = vm.BanyoSayisi;
        ilan.TuvaletSayisi = vm.TuvaletSayisi;
        ilan.Balkon = vm.Balkon;
        ilan.Asansor = vm.Asansor;
        ilan.Otopark = vm.Otopark;
        ilan.SiteIcerisinde = vm.SiteIcerisinde;
    }

    // Bulunduğu kat, binadaki kat sayısından büyük olamaz
    private void KatKontrolEt(IlanFormViewModel vm)
    {
        if (EvOzellikleri.KatNumarasi(vm.BulunduguKat) is int kat && vm.KatSayisi is int katSayisi && kat > katSayisi)
            ModelState.AddModelError(nameof(vm.BulunduguKat), $"Bina {katSayisi} katlı; bulunduğu kat bundan yüksek olamaz.");
    }

    // Kapak: formda seçilen fotoğraf ("m:id" mevcut, "y:sıra" yeni); seçilen silindiyse ya da seçim yoksa
    // önceki kapak korunur, o da yoksa ilk fotoğraf kapak olur.
    private static void KapagiAyarla(Ilan ilan, string? secim, List<IlanFoto> yeniler)
    {
        if (ilan.Fotolar.Count == 0) return;

        IlanFoto? kapak = null;
        if (secim?.StartsWith("m:") == true && int.TryParse(secim[2..], out var mid))
            kapak = ilan.Fotolar.FirstOrDefault(f => f.Id == mid);
        else if (secim?.StartsWith("y:") == true && int.TryParse(secim[2..], out var sira) && sira >= 0 && sira < yeniler.Count)
            kapak = yeniler[sira];

        kapak ??= ilan.Fotolar.FirstOrDefault(f => f.Kapak) ?? ilan.Fotolar.OrderBy(f => f.Id == 0).ThenBy(f => f.Id).First();
        foreach (var f in ilan.Fotolar) f.Kapak = ReferenceEquals(f, kapak);
    }

    // Yeni fotoğrafları kontrol eder ve güvenli hale getirir (içerik kontrolü, konum bilgisini silme,
    // bkz. Services/ResimIsleyici.cs). Hatalar ModelState'e eklenir; başarılı olanlar formdaki sırayla döner.
    private async Task<List<ResimIsleyici.Sonuc>> FotolariHazirla(IlanFormViewModel vm, int mevcutSayi)
    {
        var yeniler = vm.YeniFotolar?.Where(f => f.Length > 0).ToList() ?? new();
        var hazir = new List<ResimIsleyici.Sonuc>();

        if (mevcutSayi + yeniler.Count > MaxFotoSayisi)
        {
            ModelState.AddModelError(nameof(vm.YeniFotolar), $"Bir ilanda en fazla {MaxFotoSayisi} fotoğraf olabilir.");
            return hazir;
        }

        foreach (var f in yeniler)
        {
            var ad = Path.GetFileName(f.FileName);
            var uzanti = Path.GetExtension(f.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
            {
                ModelState.AddModelError(nameof(vm.YeniFotolar), $"{ad}: sadece JPG, PNG veya WEBP yüklenebilir.");
                continue;
            }
            if (f.Length > MaxFotoBoyutu)
            {
                ModelState.AddModelError(nameof(vm.YeniFotolar), $"{ad}: en fazla 3 MB olabilir.");
                continue;
            }
            var sonuc = await ResimIsleyici.IsleAsync(f);
            if (!sonuc.Basarili)
                ModelState.AddModelError(nameof(vm.YeniFotolar), $"{ad}: {sonuc.Hata}");
            else
                hazir.Add(sonuc);
        }
        return hazir;
    }

    // Hazırlanan fotoğrafları kaydeder; formdaki sırayla eklenenleri döner (kapak seçimi için)
    private async Task<List<IlanFoto>> FotolariKaydet(List<ResimIsleyici.Sonuc> hazir, Ilan ilan)
    {
        var eklenenler = new List<IlanFoto>();
        if (hazir.Count == 0) return eklenenler;

        var klasor = Yuklemeler.Klasor("ilan");

        foreach (var resim in hazir)
        {
            var dosyaAdi = $"{Guid.NewGuid()}{resim.Uzanti}";
            await System.IO.File.WriteAllBytesAsync(Path.Combine(klasor, dosyaAdi), resim.Veri!);
            var foto = new IlanFoto { Yol = $"/uploads/ilan/{dosyaAdi}" };
            ilan.Fotolar.Add(foto);
            eklenenler.Add(foto);
        }
        return eklenenler;
    }

    private void DosyaSil(string? yol) => Yuklemeler.Sil(yol);

    // Fotoğrafların diskteki yeri (bkz. Services/Yuklemeler.cs)
    private RooMee.Services.Yuklemeler Yuklemeler =>
        HttpContext.RequestServices.GetRequiredService<RooMee.Services.Yuklemeler>();
}