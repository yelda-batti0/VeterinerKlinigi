// Aşı ekleme / düzenleme formu: öneriler, sonraki doz kısayolları, bilgi kutusu
$(function () {
    var $ad = $('#AsiAdi'), $yapilma = $('#YapilmaTarihi'), $sonraki = $('#SonrakiDozTarihi');

    function oku(deger) { return deger ? new Date(deger + 'T00:00:00') : null; }

    function yaz(tarih) {
        var a = ('0' + (tarih.getMonth() + 1)).slice(-2), g = ('0' + tarih.getDate()).slice(-2);
        return tarih.getFullYear() + '-' + a + '-' + g;
    }

    function bilgiGuncelle() {
        var $kutu = $('#dozBilgi');
        var yapilma = oku($yapilma.val()), sonraki = oku($sonraki.val());

        $('[data-oneri]').each(function () {
            $(this).toggleClass('active', $(this).data('oneri') === $.trim($ad.val()));
        });

        if (!sonraki) {
            $kutu.html('<span class="material-symbols-outlined">info</span><span>Sonraki doz tarihi girilmedi; kayıt tek doz olarak saklanır.</span>');
            return;
        }
        if (yapilma && sonraki <= yapilma) {
            $kutu.html('<span class="material-symbols-outlined">error</span><span>Sonraki doz, yapılma tarihinden sonra olmalıdır.</span>');
            return;
        }

        var bugun = new Date(); bugun.setHours(0, 0, 0, 0);
        var gun = Math.round((sonraki - bugun) / 86400000);
        var metin = gun > 0 ? gun + ' gün sonra' : gun === 0 ? 'bugün' : Math.abs(gun) + ' gün önceydi';

        $kutu.html('<span class="material-symbols-outlined">event</span><span>Sonraki doz: <b>' +
            sonraki.toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', year: 'numeric' }) +
            '</b> · ' + metin + '</span>');
    }

    // Aşı adı önerileri
    $('[data-oneri]').on('click', function () {
        $ad.val($(this).data('oneri')).trigger('input').focus();
    });

    // +1 ay, +3 ay ... / sonraki doz yok
    $('[data-ay]').on('click', function () {
        var ay = parseInt($(this).data('ay'), 10);
        if (ay === 0) {
            $sonraki.val('');
        } else {
            var temel = oku($yapilma.val()) || new Date();
            var hedef = new Date(temel);
            hedef.setMonth(hedef.getMonth() + ay);
            $sonraki.val(yaz(hedef));
        }
        $sonraki.trigger('change');
    });

    $ad.on('input', bilgiGuncelle);
    $yapilma.add($sonraki).on('input change', bilgiGuncelle);
    bilgiGuncelle();
});