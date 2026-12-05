// Admin randevu düzenleme: hizmete göre hekim listesi + uygun saatler
$(function () {
    var $form = $('#adminRandevuForm');
    if (!$form.length) return;

    var veri = JSON.parse($('#adminRandevuVeri').text());
    var $hizmet = $('#HizmetId'), $hekim = $('#VeterinerId'), $tarih = $('#Tarih'), $saatler = $('#saatListe');

    var hedefHekim = String($form.data('secili-veteriner') || '');
    var hedefSaat = String($form.data('secili-saat') || '');
    var istekNo = 0;

    function bilgi(metin) { return '<div class="ap-saat-bilgi">' + metin + '</div>'; }

    function hekimleriDoldur() {
        var hizmetId = parseInt($hizmet.val(), 10);
        var onceki = $hekim.val() || hedefHekim;

        $hekim.empty().append('<option value="">Hekim seçin</option>');
        veri.veterinerler
            .filter(function (v) { return v.hizmetIds.indexOf(hizmetId) > -1; })
            .forEach(function (v) {
                $hekim.append($('<option>').val(v.id).text(v.adSoyad + ' (' + v.gunMetni + ')'));
            });

        if (onceki && $hekim.find('option[value="' + onceki + '"]').length) $hekim.val(onceki);
        hedefHekim = '';
        saatleriYukle();
    }

    function saatleriYukle() {
        var hekimId = $hekim.val(), hizmetId = $hizmet.val(), tarih = $tarih.val();
        if (!hekimId || !hizmetId || !tarih) {
            $saatler.html(bilgi('Saatleri görmek için hizmet, hekim ve tarih seçin.'));
            return;
        }

        $saatler.html(bilgi('Uygun saatler yükleniyor...'));
        var no = ++istekNo;

        $.getJSON($form.data('saat-url'), {
            veterinerId: hekimId,
            hizmetId: hizmetId,
            tarih: tarih,
            haricRandevuId: $form.data('randevu-id')
        })
            .done(function (saatler) {
                if (no !== istekNo) return;
                $saatler.empty();
                if (!saatler.length) {
                    $saatler.html(bilgi('Bu gün için uygun saat yok (hekim çalışmıyor ya da saatler dolu).'));
                    return;
                }
                saatler.forEach(function (s) {
                    $saatler.append('<label class="ap-saat"><input type="radio" name="Saat" value="' + s + '" /><span>' + s + '</span></label>');
                });
                if (hedefSaat && saatler.indexOf(hedefSaat) > -1) {
                    $saatler.find('input[value="' + hedefSaat + '"]').prop('checked', true);
                }
                hedefSaat = '';
            })
            .fail(function () {
                if (no === istekNo) $saatler.html(bilgi('Saatler yüklenemedi. Lütfen tekrar deneyin.'));
            });
    }

    $hizmet.on('change', hekimleriDoldur);
    $hekim.on('change', saatleriYukle);
    $tarih.on('change', saatleriYukle);

    hekimleriDoldur();
});