using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Dtos.RandevuDtos
{
    public class ResultRandevuDto
    {
        public int RandevuId { get; set; }
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public RandevuDurum Durum { get; set; }
        public string? MuayeneNotu { get; set; }
        public DateTime OlusturulmaTarihi { get; set; }

        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAd { get; set; } = "";
        public string EvcilHayvanTur { get; set; } = "";
        public string? EvcilHayvanFotografUrl { get; set; }
        public string SahipAdSoyad { get; set; } = "";
        public string? SahipEmail { get; set; }
        public string? SahipTelefon { get; set; }

        public int HizmetId { get; set; }
        public string HizmetAd { get; set; } = "";

        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = "";

        public int KlinikId { get; set; }
        public string KlinikAd { get; set; } = "";
        public string KlinikAdres { get; set; } = "";
    }
}