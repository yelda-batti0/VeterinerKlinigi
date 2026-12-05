namespace VeterinerKlinigi.Dtos.AsiKaydiDtos
{
    public class DeleteAsiKaydiDto
    {
        public int AsiKaydiId { get; set; }
        public string AsiAdi { get; set; } = "";
        public DateTime YapilmaTarihi { get; set; }
        public DateTime? SonrakiDozTarihi { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAd { get; set; } = "";
    }
}