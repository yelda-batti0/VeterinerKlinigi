using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Services
{
    public class RandevuFiltreSonucu
    {
        public List<Randevu> Kayitlar { get; set; } = new();
        public int Toplam { get; set; }
        public int Sayfa { get; set; }
        public int SayfaSayisi { get; set; }

        // Durum filtresi hariç diğer filtrelere göre durum başına kayıt sayısı (sekmelerdeki sayılar)
        public Dictionary<RandevuDurum, int> DurumSayilari { get; set; } = new();
    }
}