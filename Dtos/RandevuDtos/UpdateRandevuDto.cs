using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Dtos.RandevuDtos
{
    public class UpdateRandevuDto
    {
        public int RandevuId { get; set; }

        [Display(Name = "Evcil Hayvan")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir evcil hayvan seçin.")]
        public int EvcilHayvanId { get; set; }

        [Display(Name = "Hizmet")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçin.")]
        public int HizmetId { get; set; }

        [Display(Name = "Veteriner Hekim")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner hekim seçin.")]
        public int VeterinerId { get; set; }

        [Display(Name = "Tarih")]
        [Required(ErrorMessage = "Lütfen bir tarih seçin.")]
        [DataType(DataType.Date)]
        public DateTime Tarih { get; set; }

        [Display(Name = "Saat")]
        [Required(ErrorMessage = "Lütfen bir saat seçin.")]
        [DataType(DataType.Time)]
        public TimeSpan Saat { get; set; }
    }
}