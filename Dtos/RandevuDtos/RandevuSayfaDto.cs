namespace VeterinerKlinigi.Dtos.RandevuDtos
{
    // API liste cevabı: kayıtlar + sayfalama + durum sayıları
    public class RandevuSayfaDto
    {
        public int Toplam { get; set; }
        public int Sayfa { get; set; }
        public int SayfaBoyutu { get; set; }
        public int SayfaSayisi { get; set; }
        public Dictionary<string, int> DurumSayilari { get; set; } = new();
        public List<ResultRandevuDto> Kayitlar { get; set; } = new();
    }
}