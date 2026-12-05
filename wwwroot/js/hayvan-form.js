// Evcil hayvan ekleme / düzenleme formu: canlı önizleme + fotoğraf önizleme
$(function () {
    var $ad = $('#Ad'), $irk = $('#Irk'), $dogum = $('#DogumTarihi'), $kilo = $('#Kilo'), $foto = $('#Fotograf');
    var mevcutFoto = $('#fotoVeri').data('mevcut') || '';
    var yeniFoto = null;   // seçilen dosyanın geçici adresi

    function seciliTur() { return $('input[name="Tur"]:checked'); }
    function ikon() { return seciliTur().data('ikon') || 'pets'; }

    // Sunucudaki HayvanBilgi.Yas ile aynı mantık
    function yas(deger) {
        if (!deger) return '—';
        var d = new Date(deger + 'T00:00:00'), b = new Date();
        b.setHours(0, 0, 0, 0);
        if (isNaN(d) || d > b) return '—';
        var ay = (b.getFullYear() - d.getFullYear()) * 12 + b.getMonth() - d.getMonth();
        if (b.getDate() < d.getDate()) ay--;
        if (ay < 1) {
            var gun = Math.round((b - d) / 86400000);
            return gun <= 0 ? 'Yeni doğan' : gun + ' günlük';
        }
        if (ay < 12) return ay + ' aylık';
        var yil = Math.floor(ay / 12), kalan = ay % 12;
        return kalan ? yil + ' yaş ' + kalan + ' ay' : yil + ' yaş';
    }

    function fotoGoster(adres) {
        $('[data-foto-kutu]').each(function () {
            var $kutu = $(this).empty();
            if (adres) {
                $kutu.append($('<img>').attr('src', adres).attr('alt', ''));
            } else {
                $kutu.append($('<span class="material-symbols-outlined">').text(ikon()));
            }
        });
    }

    function guncelle() {
        $('#onizAd').text($.trim($ad.val()) || 'Dostunuzun adı');
        $('#onizIrk').text($.trim($irk.val()) || 'Irk belirtilmedi');
        $('#onizTur').text(seciliTur().val() || 'Tür');
        $('#onizTurIkon').text(ikon());
        $('#onizYas').text(yas($dogum.val()));

        var kilo = parseFloat(String($kilo.val() || '').replace(',', '.'));
        $('#onizKilo').text(isNaN(kilo) ? '—' : kilo.toLocaleString('tr-TR', { maximumFractionDigits: 2 }) + ' kg');

        var kaldir = $('#fotografiKaldir').is(':checked');
        fotoGoster(yeniFoto || (kaldir ? '' : mevcutFoto));
    }

    $foto.on('change', function () {
        var dosya = this.files && this.files[0];
        if (yeniFoto) { URL.revokeObjectURL(yeniFoto); yeniFoto = null; }
        $('#fotoHata').text('');

        if (dosya) {
            if (!/^image\/(jpeg|png|webp)$/.test(dosya.type)) {
                $('#fotoHata').text('Fotoğraf JPG, PNG veya WEBP formatında olmalıdır.');
                this.value = '';
                $('#fotoAdi').text('Dosya seçilmedi');
            } else if (dosya.size > 2 * 1024 * 1024) {
                $('#fotoHata').text('Fotoğraf en fazla 2 MB olabilir.');
                this.value = '';
                $('#fotoAdi').text('Dosya seçilmedi');
            } else {
                yeniFoto = URL.createObjectURL(dosya);
                $('#fotoAdi').text(dosya.name);
                $('#fotografiKaldir').prop('checked', false);
            }
        }
        guncelle();
    });

    $(document).on('change', 'input[name="Tur"]', guncelle);
    $('#fotografiKaldir').on('change', guncelle);
    $ad.add($irk).add($dogum).add($kilo).on('input change', guncelle);

    guncelle();
});