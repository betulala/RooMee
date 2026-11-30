// RooMee: tüm sayfalarda çalışan küçük yardımcılar
(function () {
    'use strict';

    // ---------- Şifre alanlarına göz ikonu (göster / gizle) ----------
    const GOZ = '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/></svg>';
    const GOZ_KAPALI = '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M17.94 17.94A10.1 10.1 0 0 1 12 19c-6.5 0-10-7-10-7a18.4 18.4 0 0 1 5.06-5.94"/><path d="M9.9 4.24A9.1 9.1 0 0 1 12 4c6.5 0 10 7 10 7a18.5 18.5 0 0 1-2.16 3.19"/><path d="M14.12 14.12a3 3 0 1 1-4.24-4.24"/><line x1="2" y1="2" x2="22" y2="22"/></svg>';

    function gozEkle(input) {
        if (input.dataset.gozVar) return;
        input.dataset.gozVar = '1';

        // Yüzen etiketli alanlarda kapsayıcıya, diğerlerinde input'u saran kutuya eklenir
        let kutu = input.parentElement;
        if (!kutu.classList.contains('form-floating')) {
            kutu = document.createElement('div');
            input.parentNode.insertBefore(kutu, input);
            kutu.appendChild(input);
        }
        kutu.classList.add('sifre-kutu');

        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'sifre-goz';
        btn.innerHTML = GOZ;
        btn.setAttribute('aria-label', 'Şifreyi göster');
        btn.addEventListener('click', function () {
            const gizli = input.type === 'password';
            input.type = gizli ? 'text' : 'password';
            btn.innerHTML = gizli ? GOZ_KAPALI : GOZ;
            btn.setAttribute('aria-label', gizli ? 'Şifreyi gizle' : 'Şifreyi göster');
            input.focus();
        });
        kutu.appendChild(btn);
    }

    document.querySelectorAll('input[type="password"]').forEach(gozEkle);

    // ---------- Geri butonu: önceki sayfa bu siteden geldiyse ona döner ----------
    document.querySelectorAll('[data-geri]').forEach(function (a) {
        a.addEventListener('click', function (e) {
            try {
                if (document.referrer && new URL(document.referrer).origin === location.origin && history.length > 1) {
                    e.preventDefault();
                    history.back();
                }
            } catch (_) { /* adres okunamazsa normal bağlantı çalışır */ }
        });
    });
})();
