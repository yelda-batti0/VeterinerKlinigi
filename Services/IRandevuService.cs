using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Services
{
    public interface IRandevuService
    {
        // ---------- Ortak ----------
        Task<List<TimeSpan>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih, int? haricRandevuId = null);

        // ---------- Üye ----------
        Task<ServisSonucu<Randevu>> RandevuOlusturAsync(string kullaniciId, CreateRandevuDto dto);
        Task<ServisSonucu<Randevu>> RandevuGuncelleAsync(string kullaniciId, UpdateRandevuDto dto);
        Task<ServisSonucu<Randevu>> RandevuIptalEtAsync(string kullaniciId, int randevuId);
        Task<List<Randevu>> KullaniciRandevulariAsync(string kullaniciId);
        Task<Randevu?> KullaniciRandevusuAsync(string kullaniciId, int randevuId);

        // ---------- Yönetim (admin / veteriner) ----------
        Task<RandevuFiltreSonucu> RandevulariFiltreleAsync(RandevuFiltreDto filtre);
        Task<Randevu?> RandevuGetirAsync(int randevuId);

        // Onayla / reddet. veterinerId verilirse yalnızca o hekimin randevusunda işlem yapılır.
        Task<ServisSonucu<Randevu>> DurumGuncelleAsync(int randevuId, RandevuDurum yeniDurum, int? veterinerId = null);

        // Admin düzenlemesi: hayvan değişmez, klinik aynı kalır, durum korunur
        Task<ServisSonucu<Randevu>> RandevuGuncelleYoneticiAsync(UpdateRandevuDto dto);

        Task<ServisSonucu<bool>> RandevuSilAsync(int randevuId);

        // Hekim: onaylı randevuyu muayene notuyla tamamlar (tamamlanmışsa yalnızca notu günceller)
        Task<ServisSonucu<Randevu>> MuayeneTamamlaAsync(int veterinerId, MuayeneNotuDto dto);
    }
}