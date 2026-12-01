// Veteriner ekleme / düzenleme formu
$(function () {
    var $ad = $('#Ad'), $soyad = $('#Soyad'), $email = $('#Email');

    function seciliKlinikId() {
        return $('input.klinik-radio:checked').val() || $('#kilitliKlinik').val() || '';
    }

    // Seçilen kliniğin hizmetlerini göster, diğerlerini gizle ve seçimlerini kaldır
    function klinikDegisti() {
        var klinikId = seciliKlinikId();
        var gorunen = 0;

        $('[data-hizmet-klinik]').each(function () {
            var ayni = klinikId !== '' && String($(this).data('hizmet-klinik')) === String(klinikId);
            $(this).toggleClass('d-none', !ayni);
            if (!ayni) $(this).find('input').prop('checked', false);
            else gorunen++;
        });

        $('#hizmetKlinikSec').toggleClass('d-none', klinikId !== '');
        $('#hizmetBos').toggleClass('d-none', klinikId === '' || gorunen > 0);
        $('#tumHizmetleriSec').toggleClass('d-none', gorunen === 0);

        guncelle();
    }

    function guncelle() {
        var ad = $.trim($ad.val() || ''), soyad = $.trim($soyad.val() || '');
        $('#onizAd').text('Vet. Hek. ' + ((ad + ' ' + soyad).trim() || 'Ad Soyad'));
        $('#onizHarf').text(((ad.charAt(0) || '') + (soyad.charAt(0) || '')).toLocaleUpperCase('tr-TR') || '?');

        if ($email.length) {
            $('#onizEmail').text($.trim($email.val()) || 'e-posta adresi');
        }

        var $klinik = $('input.klinik-radio:checked');
        $('#onizKlinik').text($klinik.length ? $klinik.data('ad') : 'Klinik seçilmedi');

        var $uzmanliklar = $('input[name="SeciliUzmanlikIds"]:checked');
        var $oniz = $('#onizUzmanlik').empty();
        $uzmanliklar.each(function () {
            $oniz.append($('<span class="ap-tag">').text($(this).data('ad')));
        });
        if (!$uzmanliklar.length) {
            $oniz.append('<span class="ap-tag amber"><i class="bi bi-exclamation-circle"></i> Uzmanlık seçilmedi</span>');
        }

        var hizmetSayisi = $('input[name="SeciliHizmetIds"]:checked').length;
        $('#onizHizmet, #hizmetSayac').text(hizmetSayisi);
        $('#uzmanlikSayac').text($uzmanliklar.length);
    }

    $(document).on('change', 'input.klinik-radio', klinikDegisti);
    $(document).on('change', 'input[name="SeciliUzmanlikIds"], input[name="SeciliHizmetIds"]', guncelle);
    $ad.add($soyad).add($email).on('input', guncelle);

    $('#tumHizmetleriSec').on('click', function () {
        $('[data-hizmet-klinik]:not(.d-none) input').prop('checked', true);
        guncelle();
    });

    // Şifreyi göster / gizle
    $(document).on('click', '[data-sifre-goster]', function () {
        var $input = $('#' + $(this).data('sifre-goster'));
        var gizli = $input.attr('type') === 'password';
        $input.attr('type', gizli ? 'text' : 'password');
        $(this).find('i').toggleClass('bi-eye bi-eye-slash');
    });

    // Rastgele 8 karakterli şifre oluştur (karışan harfler yok: l, 1, o, 0)
    $('#sifreOlustur').on('click', function () {
        var karakterler = 'abcdefghjkmnpqrstuvwxyz23456789';
        var sifre = '';
        for (var i = 0; i < 8; i++) {
            sifre += karakterler.charAt(Math.floor(Math.random() * karakterler.length));
        }
        $('#Sifre').attr('type', 'text').val(sifre).trigger('change');
        $('[data-sifre-goster="Sifre"] i').removeClass('bi-eye').addClass('bi-eye-slash');
    });

    // Sayfa açılışında (veya hata sonrası geri dönüşte) seçimleri koru
    var klinikId = seciliKlinikId();
    var $kayitliSecimler = $('input[name="SeciliHizmetIds"]:checked');
    $('[data-hizmet-klinik]').each(function () {
        $(this).toggleClass('d-none', klinikId === '' || String($(this).data('hizmet-klinik')) !== String(klinikId));
    });
    $('#hizmetKlinikSec').toggleClass('d-none', klinikId !== '');
    var ilkGorunen = $('[data-hizmet-klinik]:not(.d-none)').length;
    $('#hizmetBos').toggleClass('d-none', klinikId === '' || ilkGorunen > 0);
    $('#tumHizmetleriSec').toggleClass('d-none', ilkGorunen === 0);
    guncelle();
});