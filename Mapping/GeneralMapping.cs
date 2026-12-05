using AutoMapper;
using VeterinerKlinigi.Dtos.AsiKaydiDtos;
using VeterinerKlinigi.Dtos.EvcilHayvanDtos;
using VeterinerKlinigi.Dtos.HizmetDtos;
using VeterinerKlinigi.Dtos.KlinikDtos;
using VeterinerKlinigi.Dtos.MusaitlikDtos;
using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Dtos.UzmanlikAlaniDtos;
using VeterinerKlinigi.Dtos.VeterinerDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Mapping
{
    public class GeneralMapping : Profile
    {
        public GeneralMapping()
        {
            // ---------- KLİNİK ----------
            CreateMap<Klinik, ResultKlinikDto>()
                .ForMember(dest => dest.HizmetSayisi, opt => opt.MapFrom(src => src.Hizmetler.Count))
                .ForMember(dest => dest.VeterinerSayisi, opt => opt.MapFrom(src => src.Veterinerler.Count));
            CreateMap<Klinik, CreateKlinikDto>().ReverseMap();
            CreateMap<Klinik, UpdateKlinikDto>().ReverseMap();
            CreateMap<Klinik, DeleteKlinikDto>()
                .ForMember(dest => dest.HizmetSayisi, opt => opt.MapFrom(src => src.Hizmetler.Count))
                .ForMember(dest => dest.VeterinerSayisi, opt => opt.MapFrom(src => src.Veterinerler.Count));

            // ---------- HİZMET ----------
            CreateMap<Hizmet, ResultHizmetDto>()
               .ForMember(dest => dest.KlinikAd, opt => opt.MapFrom(src => src.Klinik!.Ad))
               .ForMember(dest => dest.VeterinerSayisi, opt => opt.MapFrom(src => src.Veterinerler.Count))
               .ForMember(dest => dest.RandevuSayisi, opt => opt.MapFrom(src => src.Randevular.Count));

            CreateMap<Hizmet, CreateHizmetDto>().ReverseMap();
            CreateMap<Hizmet, UpdateHizmetDto>().ReverseMap();

            CreateMap<Hizmet, DeleteHizmetDto>()
                .ForMember(dest => dest.KlinikAd, opt => opt.MapFrom(src => src.Klinik!.Ad))
                .ForMember(dest => dest.RandevuSayisi, opt => opt.MapFrom(src => src.Randevular.Count));

            /// ---------- Uzmanlık Alanı ----------
            CreateMap<UzmanlikAlani, ResultUzmanlikAlaniDto>()
                .ForMember(dest => dest.VeterinerSayisi, opt => opt.MapFrom(src => src.Veterinerler.Count));

            CreateMap<UzmanlikAlani, CreateUzmanlikAlaniDto>().ReverseMap();
            CreateMap<UzmanlikAlani, UpdateUzmanlikAlaniDto>().ReverseMap();

            CreateMap<UzmanlikAlani, DeleteUzmanlikAlaniDto>()
                .ForMember(dest => dest.VeterinerSayisi, opt => opt.MapFrom(src => src.Veterinerler.Count));

            // ---------- Veteriner ----------
            CreateMap<Veteriner, ResultVeterinerDto>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.AppUser != null ? src.AppUser.Email : null))
                .ForMember(dest => dest.KlinikAd, opt => opt.MapFrom(src => src.Klinik!.Ad))
                .ForMember(dest => dest.Uzmanliklar, opt => opt.MapFrom(src => src.UzmanlikAlanlari.Select(u => u.Ad).ToList()))
                .ForMember(dest => dest.Hizmetler, opt => opt.MapFrom(src => src.Hizmetler.Select(h => h.Ad).ToList()))
                .ForMember(dest => dest.CalismaGunleri, opt => opt.MapFrom(src => src.Musaitlikler.Select(m => m.Gun).Distinct().ToList()))
                .ForMember(dest => dest.HaftalikCalismaDakika, opt => opt.MapFrom(src => (int)src.Musaitlikler.Sum(m => (m.BitisSaati - m.BaslangicSaati).TotalMinutes)))
                .ForMember(dest => dest.RandevuSayisi, opt => opt.MapFrom(src => src.Randevular.Count));

            CreateMap<Veteriner, UpdateVeterinerDto>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.AppUser != null ? src.AppUser.Email : null))
                .ForMember(dest => dest.SeciliUzmanlikIds, opt => opt.MapFrom(src => src.UzmanlikAlanlari.Select(u => u.UzmanlikAlaniId).ToList()))
                .ForMember(dest => dest.SeciliHizmetIds, opt => opt.MapFrom(src => src.Hizmetler.Select(h => h.HizmetId).ToList()));

            CreateMap<Veteriner, DeleteVeterinerDto>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.AppUser != null ? src.AppUser.Email : null))
                .ForMember(dest => dest.KlinikAd, opt => opt.MapFrom(src => src.Klinik!.Ad))
                .ForMember(dest => dest.RandevuSayisi, opt => opt.MapFrom(src => src.Randevular.Count));
            // ---------- MÜSAİTLİK ----------
            CreateMap<Musaitlik, ResultMusaitlikDto>();
            CreateMap<Musaitlik, UpdateMusaitlikDto>().ReverseMap();
            CreateMap<Musaitlik, DeleteMusaitlikDto>();

            // ---------- Evcil Hayvan ----------
            CreateMap<EvcilHayvan, ResultEvcilHayvanDto>()
                .ForMember(dest => dest.SahipAdSoyad, opt => opt.MapFrom(src => src.AppUser != null ? src.AppUser.Ad + " " + src.AppUser.Soyad : ""))
                .ForMember(dest => dest.AsiSayisi, opt => opt.MapFrom(src => src.AsiKayitlari.Count))
                .ForMember(dest => dest.YaklasanAsiTarihi, opt => opt.MapFrom(src => src.AsiKayitlari
                    .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= DateTime.Today)
                    .Min(a => a.SonrakiDozTarihi)));

            CreateMap<EvcilHayvan, UpdateEvcilHayvanDto>();

            CreateMap<EvcilHayvan, DeleteEvcilHayvanDto>()
                .ForMember(dest => dest.AsiSayisi, opt => opt.MapFrom(src => src.AsiKayitlari.Count))
                .ForMember(dest => dest.RandevuSayisi, opt => opt.MapFrom(src => src.Randevular.Count));

            // ---------- Aşı Kaydı ----------
            CreateMap<AsiKaydi, ResultAsiKaydiDto>()
                .ForMember(dest => dest.EvcilHayvanAd, opt => opt.MapFrom(src => src.EvcilHayvan != null ? src.EvcilHayvan.Ad : ""));

            CreateMap<AsiKaydi, UpdateAsiKaydiDto>();

            CreateMap<AsiKaydi, DeleteAsiKaydiDto>()
                .ForMember(dest => dest.EvcilHayvanAd, opt => opt.MapFrom(src => src.EvcilHayvan != null ? src.EvcilHayvan.Ad : ""));

            CreateMap<Randevu, ResultRandevuDto>()
     .ForMember(dest => dest.EvcilHayvanAd, opt => opt.MapFrom(src => src.EvcilHayvan!.Ad))
     .ForMember(dest => dest.EvcilHayvanTur, opt => opt.MapFrom(src => src.EvcilHayvan!.Tur))
     .ForMember(dest => dest.EvcilHayvanFotografUrl, opt => opt.MapFrom(src => src.EvcilHayvan!.FotografUrl))
     .ForMember(dest => dest.SahipAdSoyad, opt => opt.MapFrom(src => src.EvcilHayvan!.AppUser!.Ad + " " + src.EvcilHayvan!.AppUser!.Soyad))
     .ForMember(dest => dest.HizmetAd, opt => opt.MapFrom(src => src.Hizmet!.Ad))
     .ForMember(dest => dest.VeterinerAdSoyad, opt => opt.MapFrom(src => "Vet. Hek. " + src.Veteriner!.Ad + " " + src.Veteriner!.Soyad))
     .ForMember(dest => dest.KlinikId, opt => opt.MapFrom(src => src.Hizmet!.KlinikId))
     .ForMember(dest => dest.KlinikAd, opt => opt.MapFrom(src => src.Hizmet!.Klinik!.Ad))
     .ForMember(dest => dest.KlinikAdres, opt => opt.MapFrom(src => src.Hizmet!.Klinik!.Adres))
     .ForMember(dest => dest.SahipEmail, opt => opt.MapFrom(src => src.EvcilHayvan!.AppUser!.Email))
     .ForMember(dest => dest.SahipTelefon, opt => opt.MapFrom(src => src.EvcilHayvan!.AppUser!.PhoneNumber));
            CreateMap<Randevu, UpdateRandevuDto>()
                .ForMember(dest => dest.Tarih, opt => opt.MapFrom(src => src.BaslangicZamani.Date))
                .ForMember(dest => dest.Saat, opt => opt.MapFrom(src => src.BaslangicZamani.TimeOfDay));
            CreateMap<Randevu, MuayeneNotuDto>()
                .ForMember(dest => dest.MuayeneNotu, opt => opt.NullSubstitute(string.Empty));
            CreateMap<Randevu, DeleteRandevuDto>()
                .ForMember(dest => dest.EvcilHayvanAd, opt => opt.MapFrom(src => src.EvcilHayvan!.Ad))
                .ForMember(dest => dest.HizmetAd, opt => opt.MapFrom(src => src.Hizmet!.Ad))
                .ForMember(dest => dest.VeterinerAdSoyad, opt => opt.MapFrom(src => "Vet. Hek. " + src.Veteriner!.Ad + " " + src.Veteriner.Soyad));
        }
    }
}