// Hizmet ekleme / düzenleme formu: canlı önizleme + hazır süre seçenekleri
$(function () {
    var $ad = $('#Ad'),
        $aciklama = $('#Aciklama'),
        $sure = $('#SureDakika'),
        $ucret = $('#Ucret');

    function ikon(ad) {
        var a = (ad || '').toLocaleLowerCase('tr-TR');
        if (a.indexOf('aşı') > -1) return 'bi-shield-plus';
        if (a.indexOf('muayene') > -1 || a.indexOf('kontrol') > -1) return 'bi-heart-pulse';
        if (a.indexOf('kısır') > -1 || a.indexOf('cerrahi') > -1 || a.indexOf('ameliyat') > -1) return 'bi-bandaid';
        if (a.indexOf('diş') > -1) return 'bi-emoji-smile';
        if (a.indexOf('tıraş') > -1 || a.indexOf('bakım') > -1) return 'bi-scissors';
        if (a.indexOf('acil') > -1) return 'bi-lightning-charge';
        if (a.indexOf('tahlil') > -1 || a.indexOf('laboratuvar') > -1 || a.indexOf('kan') > -1) return 'bi-droplet';
        return 'bi-clipboard2-pulse';
    }

    // "1.250,50" -> 1250.5
    function sayi(deger) {
        var s = String(deger || '').trim().replace(/\./g, '').replace(',', '.');
        var n = parseFloat(s);
        return isNaN(n) ? null : n;
    }

    function guncelle() {
        var ad = $.trim($ad.val());
        $('#onizAd').text(ad || 'Hizmet adı');
        $('#onizIkon').attr('class', 'bi ' + ikon(ad));

        var aciklama = $.trim($aciklama.val());
        $('#onizAciklama').text(aciklama || 'Hizmet açıklaması burada görünecek.');
        $('#aciklamaSayac').text(($aciklama.val() || '').length);

        var $klinik = $('input[data-ad]:checked');
        $('#onizKlinik').text($klinik.length ? $klinik.data('ad') : 'Klinik seçilmedi');

        var sure = parseInt($sure.val(), 10);
        $('#onizSure').text(isNaN(sure) ? '—' : sure + ' dk');

        var ucret = sayi($ucret.val());
        $('#onizUcret').html(ucret === null
            ? '—'
            : ucret.toLocaleString('tr-TR', { maximumFractionDigits: 2 }) + ' <small>₺</small>');

        $('[data-sure]').each(function () {
            $(this).toggleClass('active', parseInt($(this).data('sure'), 10) === sure);
        });
    }

    $('[data-sure]').on('click', function () {
        $sure.val($(this).data('sure')).trigger('change');
    });

    $ad.add($aciklama).add($sure).add($ucret).on('input change', guncelle);
    $(document).on('change', 'input[name="KlinikId"]', guncelle);

    guncelle();
});