using System.Data;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Services
{
    public class RandevuService : IRandevuService
    {
        public const int SaatAraligiDakika = 15;
        public const int MaksGunIleri = 60;

        private readonly VeterinerContext _context;

        public RandevuService(VeterinerContext context)
        {
            _context = context;
        }

        // =====================================================
        // ORTAK
        // =====================================================
        public async Task<List<TimeSpan>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih, int? haricRandevuId = null)
        {
            var sonuc = new List<TimeSpan>();
            var gun = tarih.Date;
            var bugun = DateTime.Today;

            if (gun < bugun || gun > bugun.AddDays(MaksGunIleri))
                return sonuc;

            var veteriner = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .Include(v => v.Hizmetler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.VeterinerId == veterinerId);

            var hizmet = veteriner?.Hizmetler.FirstOrDefault(h => h.HizmetId == hizmetId);
            if (veteriner == null || hizmet == null)
                return sonuc;

            var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
            var gunSonu = gun.AddDays(1);

            var doluAraliklar = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.BaslangicZamani < gunSonu && r.BitisZamani > gun
                         && (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi)
                         && (haricRandevuId == null || r.RandevuId != haricRandevuId))
                .Select(r => new { r.BaslangicZamani, r.BitisZamani })
                .ToListAsync();

            var simdi = DateTime.Now;

            foreach (var m in veteriner.Musaitlikler.Where(m => m.Gun == gun.DayOfWeek).OrderBy(m => m.BaslangicSaati))
            {
                for (var bas = m.BaslangicSaati; bas + sure <= m.BitisSaati; bas = bas.Add(TimeSpan.FromMinutes(SaatAraligiDakika)))
                {
                    var baslangic = gun + bas;
                    var bitis = baslangic + sure;

                    if (baslangic <= simdi)
                        continue;

                    bool cakisiyor = doluAraliklar.Any(r => baslangic < r.BitisZamani && bitis > r.BaslangicZamani);
                    if (!cakisiyor)
                        sonuc.Add(bas);
                }
            }

            return sonuc.Distinct().OrderBy(s => s).ToList();
        }

        // =====================================================
        // ÜYE
        // =====================================================
        public async Task<ServisSonucu<Randevu>> RandevuOlusturAsync(string kullaniciId, CreateRandevuDto dto)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.EvcilHayvanId == dto.EvcilHayvanId && h.AppUserId == kullaniciId);
            if (hayvan == null)
                return ServisSonucu<Randevu>.Basarisiz("Lütfen kendi evcil hayvanlarınızdan birini seçin.");

            var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.HizmetId == dto.HizmetId);
            if (hizmet == null)
                return ServisSonucu<Randevu>.Basarisiz("Lütfen geçerli bir hizmet seçin.");

            if (!await HekimHizmetiVeriyorMuAsync(dto.VeterinerId, dto.HizmetId))
                return ServisSonucu<Randevu>.Basarisiz("Seçilen hekim bu hizmeti vermiyor.");

            var baslangic = dto.Tarih.Date + dto.Saat;
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);

            await using var islem = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var uygunSaatler = await UygunSaatleriGetirAsync(dto.VeterinerId, dto.HizmetId, dto.Tarih);
            if (!uygunSaatler.Contains(dto.Saat))
                return ServisSonucu<Randevu>.Basarisiz(SaatUygunDegilMesaji);

            if (await HayvanMesgulMuAsync(hayvan.EvcilHayvanId, baslangic, bitis, null))
                return ServisSonucu<Randevu>.Basarisiz($"{hayvan.Ad} için bu saatle çakışan başka bir randevu var.");

            var randevu = new Randevu
            {
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurum.Bekliyor,
                OlusturulmaTarihi = DateTime.Now,
                EvcilHayvanId = hayvan.EvcilHayvanId,
                HizmetId = hizmet.HizmetId,
                VeterinerId = dto.VeterinerId
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();
            await islem.CommitAsync();

            return ServisSonucu<Randevu>.Tamam(randevu);
        }

        public async Task<ServisSonucu<Randevu>> RandevuGuncelleAsync(string kullaniciId, UpdateRandevuDto dto)
        {
            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.RandevuId == dto.RandevuId && r.EvcilHayvan!.AppUserId == kullaniciId);
            if (randevu == null)
                return ServisSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            // Üye başka bir hayvanını seçebilir ama yalnızca kendi hayvanını
            bool hayvanKendisinin = await _context.EvcilHayvanlar
                .AnyAsync(h => h.EvcilHayvanId == dto.EvcilHayvanId && h.AppUserId == kullaniciId);
            if (!hayvanKendisinin)
                return ServisSonucu<Randevu>.Basarisiz("Lütfen kendi evcil hayvanlarınızdan birini seçin.");

            // Üye güncellemesi: randevu yeniden onaya düşer
            return await GuncelleCekirdekAsync(randevu, dto.EvcilHayvanId, dto, tekrarOnayaGonder: true, ayniKlinikZorunlu: false);
        }

        public async Task<ServisSonucu<Randevu>> RandevuIptalEtAsync(string kullaniciId, int randevuId)
        {
            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.RandevuId == randevuId && r.EvcilHayvan!.AppUserId == kullaniciId);
            if (randevu == null)
                return ServisSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            if (!RandevuBilgi.DegistirilebilirMi(randevu.Durum, randevu.BaslangicZamani))
                return ServisSonucu<Randevu>.Basarisiz("Bu randevu artık iptal edilemez.");

            randevu.Durum = RandevuDurum.IptalEdildi;
            await _context.SaveChangesAsync();

            return ServisSonucu<Randevu>.Tamam(randevu);
        }

        public Task<List<Randevu>> KullaniciRandevulariAsync(string kullaniciId)
        {
            return RandevuSorgusu()
                .Where(r => r.EvcilHayvan!.AppUserId == kullaniciId)
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
        }

        public Task<Randevu?> KullaniciRandevusuAsync(string kullaniciId, int randevuId)
        {
            return RandevuSorgusu()
                .FirstOrDefaultAsync(r => r.RandevuId == randevuId && r.EvcilHayvan!.AppUserId == kullaniciId);
        }

        // =====================================================
        // YÖNETİM (admin / veteriner)
        // =====================================================

        // LINQ ile filtreleme + sayfalama
        public async Task<RandevuFiltreSonucu> RandevulariFiltreleAsync(RandevuFiltreDto f)
        {
            IQueryable<Randevu> sorgu = _context.Randevular;

            if (f.KlinikId.HasValue)
                sorgu = sorgu.Where(r => r.Hizmet!.KlinikId == f.KlinikId.Value);

            if (f.VeterinerId.HasValue)
                sorgu = sorgu.Where(r => r.VeterinerId == f.VeterinerId.Value);

            if (f.Baslangic.HasValue)
            {
                var bas = f.Baslangic.Value.Date;
                sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
            }

            if (f.Bitis.HasValue)
            {
                var son = f.Bitis.Value.Date.AddDays(1);
                sorgu = sorgu.Where(r => r.BaslangicZamani < son);
            }

            if (!string.IsNullOrWhiteSpace(f.Arama))
            {
                var a = f.Arama.Trim();
                sorgu = sorgu.Where(r =>
                    r.EvcilHayvan!.Ad.Contains(a) ||
                    r.EvcilHayvan.AppUser!.Ad.Contains(a) ||
                    r.EvcilHayvan.AppUser.Soyad.Contains(a) ||
                    r.EvcilHayvan.AppUser.Email!.Contains(a) ||
                    r.Hizmet!.Ad.Contains(a) ||
                    r.Veteriner!.Ad.Contains(a) ||
                    r.Veteriner.Soyad.Contains(a));
            }

            // Sekmelerdeki sayılar: durum filtresi uygulanmadan önce
            var durumSayilari = await sorgu
                .GroupBy(r => r.Durum)
                .Select(g => new { Durum = g.Key, Sayi = g.Count() })
                .ToDictionaryAsync(x => x.Durum, x => x.Sayi);

            if (f.Durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == f.Durum.Value);

            int toplam = await sorgu.CountAsync();
            int boyut = Math.Clamp(f.SayfaBoyutu, 5, 100);
            int sayfaSayisi = Math.Max(1, (int)Math.Ceiling(toplam / (double)boyut));
            int sayfa = Math.Clamp(f.Sayfa, 1, sayfaSayisi);

            sorgu = f.Siralama == "eski"
                ? sorgu.OrderBy(r => r.BaslangicZamani)
                : sorgu.OrderByDescending(r => r.BaslangicZamani);

            var kayitlar = await sorgu
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.AppUser)
                .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)
                .Include(r => r.Veteriner)
                .AsSplitQuery()
                .Skip((sayfa - 1) * boyut)
                .Take(boyut)
                .ToListAsync();

            return new RandevuFiltreSonucu
            {
                Kayitlar = kayitlar,
                Toplam = toplam,
                Sayfa = sayfa,
                SayfaSayisi = sayfaSayisi,
                DurumSayilari = durumSayilari
            };
        }

        public Task<Randevu?> RandevuGetirAsync(int randevuId)
        {
            return RandevuSorgusu().FirstOrDefaultAsync(r => r.RandevuId == randevuId);
        }

        public async Task<ServisSonucu<Randevu>> DurumGuncelleAsync(int randevuId, RandevuDurum yeniDurum, int? veterinerId = null)
        {
            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.RandevuId == randevuId && (veterinerId == null || r.VeterinerId == veterinerId));
            if (randevu == null)
                return ServisSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            bool gelecekte = randevu.BaslangicZamani > DateTime.Now;

            switch (yeniDurum)
            {
                case RandevuDurum.Onaylandi:
                    if (randevu.Durum != RandevuDurum.Bekliyor || !gelecekte)
                        return ServisSonucu<Randevu>.Basarisiz("Yalnızca bekleyen ve saati gelmemiş randevular onaylanabilir.");
                    break;

                case RandevuDurum.Reddedildi:
                    if (!RandevuBilgi.DegistirilebilirMi(randevu.Durum, randevu.BaslangicZamani))
                        return ServisSonucu<Randevu>.Basarisiz("Yalnızca bekleyen veya onaylı ve saati gelmemiş randevular reddedilebilir.");
                    break;

                default:
                    return ServisSonucu<Randevu>.Basarisiz("Geçersiz işlem.");
            }

            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();

            return ServisSonucu<Randevu>.Tamam(randevu);
        }

        public async Task<ServisSonucu<Randevu>> RandevuGuncelleYoneticiAsync(UpdateRandevuDto dto)
        {
            var randevu = await _context.Randevular.FirstOrDefaultAsync(r => r.RandevuId == dto.RandevuId);
            if (randevu == null)
                return ServisSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            // Admin hayvanı değiştiremez (randevu başka birinin hayvanına taşınamaz)
            return await GuncelleCekirdekAsync(randevu, randevu.EvcilHayvanId, dto, tekrarOnayaGonder: false, ayniKlinikZorunlu: true);
        }

        public async Task<ServisSonucu<bool>> RandevuSilAsync(int randevuId)
        {
            var randevu = await _context.Randevular.FindAsync(randevuId);
            if (randevu == null)
                return ServisSonucu<bool>.Basarisiz("Randevu bulunamadı.");

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();

            return ServisSonucu<bool>.Tamam(true);
        }

        public async Task<ServisSonucu<Randevu>> MuayeneTamamlaAsync(int veterinerId, MuayeneNotuDto dto)
        {
            // Hekim yalnızca kendi randevusunda işlem yapabilir
            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.RandevuId == dto.RandevuId && r.VeterinerId == veterinerId);
            if (randevu == null)
                return ServisSonucu<Randevu>.Basarisiz("Randevu bulunamadı.");

            var not = (dto.MuayeneNotu ?? "").Trim();
            if (string.IsNullOrWhiteSpace(not))
                return ServisSonucu<Randevu>.Basarisiz("Muayene notu boş bırakılamaz.");

            // Zaten tamamlanmışsa sadece not güncellenir
            if (randevu.Durum == RandevuDurum.Tamamlandi)
            {
                randevu.MuayeneNotu = not;
                await _context.SaveChangesAsync();
                return ServisSonucu<Randevu>.Tamam(randevu);
            }

            if (randevu.Durum != RandevuDurum.Onaylandi)
                return ServisSonucu<Randevu>.Basarisiz("Yalnızca onaylanmış randevular tamamlanabilir.");

            if (randevu.BaslangicZamani.Date > DateTime.Today)
                return ServisSonucu<Randevu>.Basarisiz("İleri tarihli bir randevu henüz tamamlanamaz.");

            randevu.Durum = RandevuDurum.Tamamlandi;
            randevu.MuayeneNotu = not;
            await _context.SaveChangesAsync();

            return ServisSonucu<Randevu>.Tamam(randevu);
        }


        // =====================================================
        // YARDIMCILAR
        // =====================================================
        private const string SaatUygunDegilMesaji =
            "Seçilen saat artık uygun değil (başka bir randevuyla çakışıyor ya da hekimin müsaitlik saatleri dışında). Lütfen başka bir saat seçin.";

        // Üye ve admin güncellemesinin ortak kısmı
        private async Task<ServisSonucu<Randevu>> GuncelleCekirdekAsync(Randevu randevu, int evcilHayvanId,
            UpdateRandevuDto dto, bool tekrarOnayaGonder, bool ayniKlinikZorunlu)
        {
            if (!RandevuBilgi.DegistirilebilirMi(randevu.Durum, randevu.BaslangicZamani))
                return ServisSonucu<Randevu>.Basarisiz("Bu randevu artık güncellenemez (tamamlanmış, reddedilmiş, iptal edilmiş ya da saati geçmiş).");

            var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.HizmetId == dto.HizmetId);
            if (hizmet == null)
                return ServisSonucu<Randevu>.Basarisiz("Lütfen geçerli bir hizmet seçin.");

            if (ayniKlinikZorunlu)
            {
                var eskiKlinikId = await _context.Hizmetler
                    .Where(h => h.HizmetId == randevu.HizmetId)
                    .Select(h => h.KlinikId)
                    .FirstOrDefaultAsync();
                if (hizmet.KlinikId != eskiKlinikId)
                    return ServisSonucu<Randevu>.Basarisiz("Randevunun kliniği değiştirilemez; aynı klinikten bir hizmet seçin.");
            }

            if (!await HekimHizmetiVeriyorMuAsync(dto.VeterinerId, dto.HizmetId))
                return ServisSonucu<Randevu>.Basarisiz("Seçilen hekim bu hizmeti vermiyor.");

            var baslangic = dto.Tarih.Date + dto.Saat;
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);

            await using var islem = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            // Çakışma kontrolü yeniden; randevunun kendi eski saati dolu sayılmaz
            var uygunSaatler = await UygunSaatleriGetirAsync(dto.VeterinerId, dto.HizmetId, dto.Tarih, randevu.RandevuId);
            if (!uygunSaatler.Contains(dto.Saat))
                return ServisSonucu<Randevu>.Basarisiz(SaatUygunDegilMesaji);

            if (await HayvanMesgulMuAsync(evcilHayvanId, baslangic, bitis, randevu.RandevuId))
                return ServisSonucu<Randevu>.Basarisiz("Bu hayvan için seçilen saatle çakışan başka bir randevu var.");

            // Hizmet aynı kaldıysa ilk ücret korunur
            if (randevu.HizmetId != hizmet.HizmetId)
                randevu.Ucret = hizmet.Ucret;

            randevu.EvcilHayvanId = evcilHayvanId;
            randevu.HizmetId = hizmet.HizmetId;
            randevu.VeterinerId = dto.VeterinerId;
            randevu.BaslangicZamani = baslangic;
            randevu.BitisZamani = bitis;
            randevu.SureDakika = hizmet.SureDakika;

            if (tekrarOnayaGonder)
                randevu.Durum = RandevuDurum.Bekliyor;

            await _context.SaveChangesAsync();
            await islem.CommitAsync();

            return ServisSonucu<Randevu>.Tamam(randevu);
        }

        private IQueryable<Randevu> RandevuSorgusu()
        {
            return _context.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.AppUser)
                .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)
                .Include(r => r.Veteriner)
                .AsSplitQuery();
        }

        private Task<bool> HekimHizmetiVeriyorMuAsync(int veterinerId, int hizmetId)
        {
            return _context.Veterinerler
                .AnyAsync(v => v.VeterinerId == veterinerId && v.Hizmetler.Any(h => h.HizmetId == hizmetId));
        }

        private Task<bool> HayvanMesgulMuAsync(int evcilHayvanId, DateTime baslangic, DateTime bitis, int? haricRandevuId)
        {
            return _context.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == evcilHayvanId
                && (haricRandevuId == null || r.RandevuId != haricRandevuId)
                && (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi)
                && baslangic < r.BitisZamani && bitis > r.BaslangicZamani);
        }
    }
}