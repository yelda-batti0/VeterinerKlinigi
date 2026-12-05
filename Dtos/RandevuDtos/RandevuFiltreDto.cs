using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Dtos.RandevuDtos
{
    // Randevu listesi filtreleri (admin paneli ve REST API ortak kullanır)
    public class RandevuFiltreDto
    {
        public RandevuDurum? Durum { get; set; }
        public int? KlinikId { get; set; }
        public int? VeterinerId { get; set; }
        public DateTime? Baslangic { get; set; }
        public DateTime? Bitis { get; set; }
        public string? Arama { get; set; }
        public string Siralama { get; set; } = "yeni";   // "yeni" | "eski"
        public int Sayfa { get; set; } = 1;
        public int SayfaBoyutu { get; set; } = 15;
    }
}