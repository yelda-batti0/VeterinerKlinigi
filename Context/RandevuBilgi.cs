using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Context
{
    public static class RandevuBilgi
    {
        public static string Metin(RandevuDurum durum) => durum switch
        {
            RandevuDurum.Bekliyor => "Onay Bekliyor",
            RandevuDurum.Onaylandi => "Onaylandı",
            RandevuDurum.Reddedildi => "Reddedildi",
            RandevuDurum.Tamamlandi => "Tamamlandı",
            _ => "İptal Edildi"
        };

        public static string Sinif(RandevuDurum durum) => durum switch
        {
            RandevuDurum.Bekliyor => "bekliyor",
            RandevuDurum.Onaylandi => "onaylandi",
            RandevuDurum.Reddedildi => "reddedildi",
            RandevuDurum.Tamamlandi => "tamamlandi",
            _ => "iptal"
        };

        public static string Ikon(RandevuDurum durum) => durum switch
        {
            RandevuDurum.Bekliyor => "hourglass_top",
            RandevuDurum.Onaylandi => "event_available",
            RandevuDurum.Reddedildi => "block",
            RandevuDurum.Tamamlandi => "task_alt",
            _ => "event_busy"
        };

        public static string Ucret(decimal ucret) => ucret % 1 == 0 ? ucret.ToString("N0") : ucret.ToString("N2");

        // Üye tarafından güncellenebilir / iptal edilebilir mi?
        // Yalnızca bekleyen veya onaylı ve saati henüz gelmemiş randevular.
        public static bool DegistirilebilirMi(RandevuDurum durum, DateTime baslangic) =>
            (durum == RandevuDurum.Bekliyor || durum == RandevuDurum.Onaylandi) && baslangic > DateTime.Now;
    }
}