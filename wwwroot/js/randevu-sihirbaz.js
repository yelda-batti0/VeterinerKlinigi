// Randevu alma: Klinik → Hizmet → Hekim → Tarih → Saat
$(function () {
    var $form = $('#randevuForm');
    if (!$form.length) return;

    var veri = JSON.parse($('#sihirbazVeri').text());
    var saatUrl = $form.data('saat-url');
    var gunKisa = ['Paz', 'Pzt', 'Sal', 'Çar', 'Per', 'Cum', 'Cmt'];
    var gunUzun = ['Pazar', 'Pazartesi', 'Salı', 'Çarşamba', 'Perşembe', 'Cuma', 'Cumartesi'];
    var ayKisa = ['Oca', 'Şub', 'Mar', 'Nis', 'May', 'Haz', 'Tem', 'Ağu', 'Eyl', 'Eki', 'Kas', 'Ara'];

    var secim = { klinik: null, hizmet: null, veteriner: null, tarih: null, saat: null };

    // Hata sonrası geri dönüşte ya da hekim kartından gelindiğinde otomatik seçilecekler
    var hedef = {
        hizmet: parseInt($form.data('secili-hizmet'), 10) || null,
        veteriner: parseInt($form.data('secili-veteriner'), 10) || null,
        tarih: $form.data('secili-tarih') || null,
        saat: $form.data('secili-saat') || null
    };

    // ---------- Yardımcılar ----------
    function bul(liste, id) {
        for (var i = 0; i < liste.length; i++) if (liste[i].id === id) return liste[i];
        return null;
    }
    function esc(s) { return $('<div>').text(s == null ? '' : s).html(); }
    function para(x) { return Number(x).toLocaleString('tr-TR', { maximumFractionDigits: 2 }) + ' ₺'; }
    function iso(d) { return d.getFullYear() + '-' + ('0' + (d.getMonth() + 1)).slice(-2) + '-' + ('0' + d.getDate()).slice(-2); }
    function bilgi(metin, ikon) {
        return '<div class="bos-bilgi"><span class="material-symbols-outlined">' + (ikon || 'info') + '</span>' + esc(metin) + '</div>';
    }
    function kart(ad, deger, ikon, baslik, altSatirlar, sag) {
        var html = '<label class="secim-kart"><input type="radio" name="' + ad + '" value="' + deger + '" />' +
            '<span class="ic"><span class="ikon"><span class="material-symbols-outlined">' + ikon + '</span></span>' +
            '<span class="metin"><strong>' + esc(baslik) + '</strong>';
        altSatirlar.forEach(function (s) { if (s) html += '<small>' + esc(s) + '</small>'; });
        html += '</span>' + (sag ? '<span class="fiyat">' + esc(sag) + '</span>' : '') +
            '<span class="material-symbols-outlined tik">check_circle</span></span></label>';
        return html;
    }
    function sec(ad, deger) {
        $form.find('input[name="' + ad + '"][value="' + deger + '"]').prop('checked', true).trigger('change');
    }

    // ---------- Listeleri çiz ----------
    function klinikleriCiz() {
        var $l = $('#klinikListe').empty();
        if (!veri.klinikler.length) { $l.html(bilgi('Şu anda randevu verilebilen klinik bulunmuyor.')); return; }
        veri.klinikler.forEach(function (k) {
            $l.append(kart('KlinikSecim', k.id, 'local_hospital', k.ad, [k.adres, 'Çalışma saatleri: ' + k.saat]));
        });
    }

    function hizmetleriCiz() {
        var $l = $('#hizmetListe').empty();
        if (!secim.klinik) { $l.html(bilgi('Önce bir klinik seçin.', 'arrow_upward')); return; }
        veri.hizmetler
            .filter(function (h) { return h.klinikId === secim.klinik; })
            .forEach(function (h) {
                $l.append(kart('HizmetId', h.id, 'medical_services', h.ad, [h.sure + ' dakika'], para(h.ucret)));
            });
    }

    function veterinerleriCiz() {
        var $l = $('#veterinerListe').empty();
        if (!secim.hizmet) { $l.html(bilgi('Önce bir hizmet seçin.', 'arrow_upward')); return; }

        var liste = veri.veterinerler.filter(function (v) {
            return v.klinikId === secim.klinik && v.hizmetIds.indexOf(secim.hizmet) > -1;
        });
        if (!liste.length) { $l.html(bilgi('Bu hizmeti veren müsait hekim bulunamadı.')); return; }

        liste.forEach(function (v) {
            // Günleri Pazartesi'den başlayarak sırala
            var gunler = v.gunler.slice()
                .sort(function (a, b) { return ((a + 6) % 7) - ((b + 6) % 7); })
                .map(function (g) { return gunKisa[g]; }).join(', ');
            $l.append(kart('VeterinerId', v.id, 'stethoscope', v.adSoyad,
                [v.uzmanliklar.length ? v.uzmanliklar.join(', ') : null, 'Çalışma günleri: ' + gunler]));
        });
    }

    function tarihleriCiz() {
        var $t = $('#tarihListe').empty();
        var $s = $('#saatListe').empty();
        if (!secim.veteriner) { $t.html(bilgi('Önce bir hekim seçin.', 'arrow_upward')); return; }

        var v = bul(veri.veterinerler, secim.veteriner);
        var bugun = new Date(); bugun.setHours(0, 0, 0, 0);

        for (var i = 0; i < veri.gunSayisi; i++) {
            var d = new Date(bugun);
            d.setDate(d.getDate() + i);
            var calisiyor = v.gunler.indexOf(d.getDay()) > -1;
            $t.append('<button type="button" class="tarih-cip" data-tarih="' + iso(d) + '"' +
                (calisiyor ? '' : ' disabled title="Hekim bu gün çalışmıyor"') + '>' +
                '<span>' + (i === 0 ? 'Bugün' : gunKisa[d.getDay()]) + '</span>' +
                '<strong>' + d.getDate() + '</strong>' +
                '<span>' + ayKisa[d.getMonth()] + '</span></button>');
        }
        $s.html(bilgi('Uygun saatleri görmek için bir gün seçin.', 'calendar_month'));
    }

    var istekNo = 0;
    function saatleriYukle() {
        var $s = $('#saatListe').html(bilgi('Uygun saatler yükleniyor...', 'hourglass_top'));
        var no = ++istekNo;

        var parametreler = { veterinerId: secim.veteriner, hizmetId: secim.hizmet, tarih: secim.tarih };
        var haric = $form.data('haric-randevu');
        if (haric) parametreler.haricRandevuId = haric;

        $.getJSON(saatUrl, parametreler)
            .done(function (saatler) {
                if (no !== istekNo) return;   // daha yeni bir istek varsa eskisini yok say
                $s.empty();
                if (!saatler.length) {
                    $s.html(bilgi('Bu gün için uygun saat kalmadı. Lütfen başka bir gün seçin.', 'event_busy'));
                    return;
                }
                saatler.forEach(function (saat) {
                    $s.append('<label class="saat-cip"><input type="radio" name="Saat" value="' + saat + '" /><span>' + saat + '</span></label>');
                });
                if (hedef.saat && saatler.indexOf(hedef.saat) > -1) sec('Saat', hedef.saat);
                hedef.saat = null;
            })
            .fail(function () {
                if (no === istekNo) $s.html(bilgi('Saatler yüklenemedi. Lütfen tekrar deneyin.', 'error'));
            });
    }

    // ---------- Özet ve adım durumları ----------
    function ozetiGuncelle() {
        var $h = $form.find('input[name="EvcilHayvanId"]:checked');
        var k = bul(veri.klinikler, secim.klinik);
        var hz = bul(veri.hizmetler, secim.hizmet);
        var v = bul(veri.veterinerler, secim.veteriner);

        $('#ozetHayvan').text($h.length ? $h.data('ad') : '—');
        $('#ozetKlinik').text(k ? k.ad : '—');
        $('#ozetHizmet').text(hz ? hz.ad + ' · ' + hz.sure + ' dk' : '—');
        $('#ozetHekim').text(v ? v.adSoyad : '—');
        $('#ozetUcret').text(hz ? para(hz.ucret) : '—');

        if (secim.tarih) {
            var d = new Date(secim.tarih + 'T00:00:00');
            $('#ozetTarih').text(d.getDate() + ' ' + ayKisa[d.getMonth()] + ' ' + gunUzun[d.getDay()] + (secim.saat ? ', ' + secim.saat : ''));
        } else {
            $('#ozetTarih').text('—');
        }

        $('[data-adim="1"]').toggleClass('tamam', $h.length > 0);
        $('[data-adim="2"]').toggleClass('tamam', !!secim.klinik);
        $('[data-adim="3"]').toggleClass('kilitli', !secim.klinik).toggleClass('tamam', !!secim.hizmet);
        $('[data-adim="4"]').toggleClass('kilitli', !secim.hizmet).toggleClass('tamam', !!secim.veteriner);
        $('[data-adim="5"]').toggleClass('kilitli', !secim.veteriner).toggleClass('tamam', !!(secim.tarih && secim.saat));

        $('#randevuGonder').prop('disabled', !($h.length && secim.hizmet && secim.veteriner && secim.tarih && secim.saat));
    }

    // ---------- Olaylar ----------
    $form.on('change', 'input[name="EvcilHayvanId"]', ozetiGuncelle);

    $form.on('change', 'input[name="KlinikSecim"]', function () {
        secim.klinik = parseInt(this.value, 10);
        secim.hizmet = secim.veteriner = secim.tarih = secim.saat = null;
        $('#Tarih').val('');
        hizmetleriCiz(); veterinerleriCiz(); tarihleriCiz();

        if (hedef.hizmet) { var h = hedef.hizmet; hedef.hizmet = null; sec('HizmetId', h); }
        ozetiGuncelle();
    });

    $form.on('change', 'input[name="HizmetId"]', function () {
        secim.hizmet = parseInt(this.value, 10);
        secim.veteriner = secim.tarih = secim.saat = null;
        $('#Tarih').val('');
        veterinerleriCiz(); tarihleriCiz();

        var $hekimler = $('#veterinerListe input[name="VeterinerId"]');
        if (hedef.veteriner && $hekimler.filter('[value="' + hedef.veteriner + '"]').length) {
            var v = hedef.veteriner; hedef.veteriner = null; sec('VeterinerId', v);
        } else if ($hekimler.length === 1) {
            $hekimler.prop('checked', true).trigger('change');   // tek hekim varsa otomatik seç
        }
        ozetiGuncelle();
    });

    $form.on('change', 'input[name="VeterinerId"]', function () {
        secim.veteriner = parseInt(this.value, 10);
        secim.tarih = secim.saat = null;
        $('#Tarih').val('');
        tarihleriCiz();

        if (hedef.tarih) {
            $('#tarihListe [data-tarih="' + hedef.tarih + '"]:not(:disabled)').trigger('click');
            hedef.tarih = null;
        }
        ozetiGuncelle();
    });

    $form.on('click', '.tarih-cip', function () {
        if (this.disabled) return;
        $('.tarih-cip').removeClass('active');
        $(this).addClass('active');
        secim.tarih = $(this).data('tarih');
        secim.saat = null;
        $('#Tarih').val(secim.tarih);
        saatleriYukle();
        ozetiGuncelle();
    });

    $form.on('change', 'input[name="Saat"]', function () {
        secim.saat = this.value;
        ozetiGuncelle();
    });

    // ---------- Başlangıç ----------
    klinikleriCiz(); hizmetleriCiz(); veterinerleriCiz(); tarihleriCiz();

    // Kliniği önceden seçilecek hizmetten ya da hekimden bul
    var baslangicKlinik = null;
    if (hedef.hizmet) {
        var hz = bul(veri.hizmetler, hedef.hizmet);
        if (hz) baslangicKlinik = hz.klinikId;
    } else if (hedef.veteriner) {
        var vt = bul(veri.veterinerler, hedef.veteriner);
        if (vt) baslangicKlinik = vt.klinikId;
    }
    if (baslangicKlinik) sec('KlinikSecim', baslangicKlinik);

    ozetiGuncelle();
});