/* İlan formu: fotoğraf seçimi, önizleme, kapak seçimi ve silme işaretleme.
   - Dosya seçici her açılışta önceki seçimi silmesin diye seçilenler biriktirilir (DataTransfer).
   - Yeni fotoğraflar için kapak değeri "y:<sıra>", mevcutlar için "m:<id>" olarak gönderilir.
   - En fazla 5 fotoğraf (mevcut - silinecekler + yeniler). */
(function () {
  "use strict";
  const EN_FAZLA = 5, MAX_BOYUT = 3 * 1024 * 1024;
  const IZINLI = ["image/jpeg", "image/png", "image/webp"];

  const girdi = document.getElementById("YeniFotolar");
  const onizleme = document.getElementById("fotoOnizleme");
  const uyari = document.getElementById("fotoUyari");
  if (!girdi || !onizleme) return;

  let secilenler = [];

  const mevcutKalan = () =>
    document.querySelectorAll("[data-mevcut-foto]").length - document.querySelectorAll("[data-sil]:checked").length;

  // Mevcut fotoğraf "Sil" işaretlenince soluklaştır; kapak seçiliyse kapağı başka fotoğrafa geçir
  document.querySelectorAll("[data-sil]").forEach((kutu) => {
    kutu.addEventListener("change", () => {
      const kart = kutu.closest(".foto-kart");
      kart.classList.toggle("silinecek", kutu.checked);
      const kapak = kart.querySelector('input[name="Kapak"]');
      kapak.disabled = kutu.checked;
      if (kutu.checked && kapak.checked) {
        kapak.checked = false;
        ilkUygunKapagiSec();
      }
      uyariGuncelle();
    });
  });

  function ilkUygunKapagiSec() {
    const aday = [...document.querySelectorAll('input[name="Kapak"]')].find((r) => !r.disabled);
    if (aday) aday.checked = true;
  }

  function uyariGuncelle(ekMesaj) {
    const toplam = mevcutKalan() + secilenler.length;
    uyari.textContent = ekMesaj || (toplam > EN_FAZLA ? `En fazla ${EN_FAZLA} fotoğraf olabilir (şu an ${toplam}).` : "");
  }

  function girdiyiGuncelle() {
    const dt = new DataTransfer();
    secilenler.forEach((f) => dt.items.add(f));
    girdi.files = dt.files;
  }

  function ciz() {
    const seciliKapak = document.querySelector('input[name="Kapak"]:checked')?.value;
    onizleme.innerHTML = "";
    secilenler.forEach((dosya, i) => {
      const kart = document.createElement("div");
      kart.className = "foto-kart";
      const url = URL.createObjectURL(dosya);
      kart.innerHTML = `
        <img src="${url}" alt="" />
        <div class="foto-arac">
          <input type="radio" class="btn-check" name="Kapak" value="y:${i}" id="kapak-y${i}" ${seciliKapak === "y:" + i ? "checked" : ""} />
          <label class="btn btn-sm btn-light" for="kapak-y${i}" title="Kapak fotoğrafı yap">⭐ Kapak</label>
          <button type="button" class="btn btn-sm btn-light text-danger" title="Seçimden çıkar">✕</button>
        </div>`;
      kart.querySelector("button").addEventListener("click", () => {
        secilenler.splice(i, 1);
        girdiyiGuncelle();
        ciz();
      });
      onizleme.appendChild(kart);
    });
    if (!document.querySelector('input[name="Kapak"]:checked')) ilkUygunKapagiSec();
    uyariGuncelle();
  }

  girdi.addEventListener("change", () => {
    const hatalar = [];
    for (const f of girdi.files) {
      if (!IZINLI.includes(f.type)) { hatalar.push(`${f.name}: sadece JPG, PNG veya WEBP.`); continue; }
      if (f.size > MAX_BOYUT) { hatalar.push(`${f.name}: en fazla 3 MB olabilir.`); continue; }
      if (mevcutKalan() + secilenler.length >= EN_FAZLA) { hatalar.push(`En fazla ${EN_FAZLA} fotoğraf ekleyebilirsin.`); break; }
      if (!secilenler.some((s) => s.name === f.name && s.size === f.size)) secilenler.push(f);
    }
    girdiyiGuncelle();
    ciz();
    if (hatalar.length) uyariGuncelle(hatalar.join(" "));
  });

  if (!document.querySelector('input[name="Kapak"]:checked')) ilkUygunKapagiSec();
})();
