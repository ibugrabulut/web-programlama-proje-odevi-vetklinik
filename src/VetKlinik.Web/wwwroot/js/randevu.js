// Randevu formu: hizmet/tarih/veteriner değiştikçe REST API'den uygun saatleri çeker (jQuery + AJAX).
$(function () {
    const $hizmet = $('#HizmetId'), $tarih = $('#Tarih'), $vet = $('#VeterinerId'), $saat = $('#Saat');
    const $slotlar = $('#slotlar'), $bilgi = $('#slotBilgi');

    // Seçilen hizmeti verebilen veterinerleri doldurur.
    function veterinerleriYukle() {
        const hizmetId = $hizmet.val();
        const secili = String($vet.data('secili') || $vet.val() || '0');
        $vet.empty().append('<option value="0">Seçin...</option>');
        if (hizmetId === '0') return $.Deferred().resolve();
        return $.getJSON('/api/veterinerler', { hizmetId: hizmetId }).done(function (liste) {
            liste.forEach(function (v) {
                $vet.append($('<option>').val(v.id).text(v.adSoyad + ' (' + v.uzmanlik + ')'));
            });
            if ($vet.find('option[value="' + secili + '"]').length) $vet.val(secili);
            $vet.data('secili', '');
        });
    }

    // Seçilen gün için boş saatleri buton olarak listeler.
    function saatleriYukle() {
        const hizmetId = $hizmet.val(), tarih = $tarih.val(), vetId = $vet.val();
        if (hizmetId === '0' || !tarih) {
            $slotlar.html('<p class="text-muted mb-0">Hizmet ve tarih seçin.</p>');
            return;
        }
        $slotlar.html('<div class="spinner-border spinner-border-sm"></div> Yükleniyor...');
        const params = { hizmetId: hizmetId, tarih: tarih };
        if (vetId && vetId !== '0') params.veterinerId = vetId;
        $.getJSON('/api/randevular/uygun-saatler', params)
            .done(function (slotlar) {
                $bilgi.text('(' + slotlar.length + ' uygun saat)');
                if (!slotlar.length) {
                    $slotlar.html('<p class="text-danger mb-0">Bu gün için uygun saat yok. Başka bir tarih deneyin.</p>');
                    return;
                }
                const gruplar = {};
                slotlar.forEach(function (s) { (gruplar[s.veterinerAd] = gruplar[s.veterinerAd] || []).push(s); });
                $slotlar.empty();
                Object.keys(gruplar).forEach(function (ad) {
                    const $grup = $('<div class="mb-3">').append($('<div class="fw-semibold mb-1">').text(ad));
                    const $butonlar = $('<div class="d-flex flex-wrap gap-1">');
                    gruplar[ad].forEach(function (s) {
                        const saat = s.baslangic.substring(11, 16);
                        $('<button type="button" class="btn btn-sm btn-outline-success slot-btn">')
                            .text(saat)
                            .on('click', function () {
                                $('.slot-btn').removeClass('active');
                                $(this).addClass('active');
                                $vet.val(String(s.veterinerId));
                                $saat.val(saat).trigger('change');
                            })
                            .appendTo($butonlar);
                    });
                    $slotlar.append($grup.append($butonlar));
                });
            })
            .fail(function (xhr) {
                $slotlar.html('<p class="text-danger mb-0">' + (xhr.responseJSON?.hata || 'Saatler alınamadı.') + '</p>');
            });
    }

    $hizmet.on('change', function () { veterinerleriYukle().always(saatleriYukle); });
    $tarih.on('change', saatleriYukle);
    $vet.on('change', saatleriYukle);
    veterinerleriYukle().always(saatleriYukle);
});
