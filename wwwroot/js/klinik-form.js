// Klinik ekleme / düzenleme formu: canlı önizleme + hazır saat seçenekleri
$(function () {
    var $ad = $('#Ad'),
        $adres = $('#Adres'),
        $tel = $('#Telefon'),
        $acilis = $('#AcilisSaati'),
        $kapanis = $('#KapanisSaati');

    // "09:30" -> 570 dakika
    function dakika(deger) {
        if (!deger) return null;
        var p = deger.split(':');
        return parseInt(p[0], 10) * 60 + parseInt(p[1], 10);
    }

    function guncelle() {
        $('#onizAd').text($.trim($ad.val()) || 'Klinik adı');
        $('#onizAdres').text($.trim($adres.val()) || 'Adres bilgisi');
        $('#onizTel').text($.trim($tel.val()) || 'Telefon eklenmedi');

        var ac = ($acilis.val() || '').substring(0, 5);
        var kp = ($kapanis.val() || '').substring(0, 5);
        $('#onizSaat').text((ac || '--:--') + ' – ' + (kp || '--:--'));

        var a = dakika(ac), k = dakika(kp);
        var gecerli = a !== null && k !== null && k > a;

        // Hatalı saat uyarısı
        $('#saatUyari').toggleClass('d-none', gecerli || a === null || k === null);

        if (gecerli) {
            var fark = k - a, saat = Math.floor(fark / 60), dk = fark % 60;
            $('#sureBilgi').text(saat + ' saat' + (dk ? ' ' + dk + ' dk' : ''));
            $('#onizBar').removeClass('d-none').css({
                left: (a / 1440 * 100) + '%',
                width: (fark / 1440 * 100) + '%'
            });
        } else {
            $('#sureBilgi').text('—');
            $('#onizBar').addClass('d-none');
        }

        // Seçili hazır saat çipini işaretle
        $('[data-saat]').each(function () {
            $(this).toggleClass('active', $(this).data('saat') === ac + '-' + kp);
        });
    }

    $('[data-saat]').on('click', function () {
        var parcalar = String($(this).data('saat')).split('-');
        $acilis.val(parcalar[0]);
        $kapanis.val(parcalar[1]);
        guncelle();
    });

    $ad.add($adres).add($tel).add($acilis).add($kapanis).on('input change', guncelle);

    guncelle();
});