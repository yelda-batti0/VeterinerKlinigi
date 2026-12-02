using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.MusaitlikDtos;
using VeterinerKlinigi.Dtos.VeterinerDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class VeterinerController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;

        public VeterinerController(VeterinerContext context, IMapper mapper, UserManager<AppUser> userManager)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
        }

        // ================= LİSTE =================
        public async Task<IActionResult> VeterinerList()
        {
            var veterinerler = await _context.Veterinerler
                .Include(x => x.Klinik)
                .Include(x => x.AppUser)
                .Include(x => x.UzmanlikAlanlari)
                .Include(x => x.Hizmetler)
                .Include(x => x.Musaitlikler)
                .Include(x => x.Randevular)
                .AsSplitQuery()
                .OrderBy(x => x.Ad)
                .ThenBy(x => x.Soyad)
                .ToListAsync();

            var values = _mapper.Map<List<ResultVeterinerDto>>(veterinerler);
            return View(values);
        }

        // ================= EKLE =================
        [HttpGet]
        public async Task<IActionResult> CreateVeteriner()
        {
            await FormVerileriniYukleAsync();
            return View(new CreateVeterinerDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVeteriner(CreateVeterinerDto dto)
        {
            dto.SeciliUzmanlikIds ??= new List<int>();
            dto.SeciliHizmetIds ??= new List<int>();

            await KlinikVeHizmetKontrolAsync(dto.KlinikId, dto.SeciliHizmetIds);

            if (!string.IsNullOrWhiteSpace(dto.Email) && await _userManager.FindByEmailAsync(dto.Email.Trim()) != null)
                ModelState.AddModelError("Email", "Bu e-posta adresiyle kayıtlı bir hesap zaten var.");

            if (!ModelState.IsValid)
            {
                await FormVerileriniYukleAsync();
                return View(dto);
            }

            // 1) Giriş hesabı (Veteriner rolü)
            var email = dto.Email.Trim();
            var kullanici = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Ad = dto.Ad.Trim(),
                Soyad = dto.Soyad.Trim()
            };

            var sonuc = await _userManager.CreateAsync(kullanici, dto.Sifre);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);

                await FormVerileriniYukleAsync();
                return View(dto);
            }

            await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

            // 2) Veteriner kaydı
            try
            {
                var veteriner = new Veteriner
                {
                    Ad = dto.Ad.Trim(),
                    Soyad = dto.Soyad.Trim(),
                    KlinikId = dto.KlinikId,
                    AppUserId = kullanici.Id,
                    UzmanlikAlanlari = await _context.UzmanlikAlanlari
                        .Where(x => dto.SeciliUzmanlikIds.Contains(x.UzmanlikAlaniId))
                        .ToListAsync(),
                    Hizmetler = await _context.Hizmetler
                        .Where(x => dto.SeciliHizmetIds.Contains(x.HizmetId) && x.KlinikId == dto.KlinikId)
                        .ToListAsync()
                };

                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();
            }
            catch
            {
                // Veteriner kaydedilemezse açılan hesap boşta kalmasın
                await _userManager.DeleteAsync(kullanici);
                throw;
            }

            TempData["Basari"] = $"Vet. Hek. {kullanici.Ad} {kullanici.Soyad} eklendi. Giriş: {email}";
            return RedirectToAction(nameof(VeterinerList));
        }

        // ================= GÜNCELLE =================
        [HttpGet]
        public async Task<IActionResult> UpdateVeteriner(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(x => x.AppUser)
                .Include(x => x.UzmanlikAlanlari)
                .Include(x => x.Hizmetler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.VeterinerId == id);

            if (veteriner == null)
            {
                TempData["Hata"] = "Veteriner bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            await FormVerileriniYukleAsync();
            ViewBag.KlinikKilitli = await _context.Randevular.AnyAsync(x => x.VeterinerId == id);
            ViewBag.HesapVar = veteriner.AppUserId != null;

            var dto = _mapper.Map<UpdateVeterinerDto>(veteriner);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateVeteriner(UpdateVeterinerDto dto)
        {
            dto.SeciliUzmanlikIds ??= new List<int>();
            dto.SeciliHizmetIds ??= new List<int>();

            var veteriner = await _context.Veterinerler
                .Include(x => x.AppUser)
                .Include(x => x.UzmanlikAlanlari)
                .Include(x => x.Hizmetler)
                .Include(x => x.Musaitlikler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.VeterinerId == dto.VeterinerId);

            if (veteriner == null)
            {
                TempData["Hata"] = "Veteriner bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            bool randevuVar = await _context.Randevular.AnyAsync(x => x.VeterinerId == dto.VeterinerId);

            // Klinik değişikliği kuralları
            if (veteriner.KlinikId != dto.KlinikId)
            {
                if (randevuVar)
                    ModelState.AddModelError("KlinikId", "Randevusu olan hekimin kliniği değiştirilemez.");

                var yeniKlinik = await _context.Klinikler.FindAsync(dto.KlinikId);
                if (yeniKlinik != null && veteriner.Musaitlikler.Any(m =>
                        m.BaslangicSaati < yeniKlinik.AcilisSaati || m.BitisSaati > yeniKlinik.KapanisSaati))
                {
                    ModelState.AddModelError("KlinikId",
                        "Hekimin bazı müsaitlik saatleri yeni kliniğin çalışma saatleri dışında kalıyor.");
                }
            }

            await KlinikVeHizmetKontrolAsync(dto.KlinikId, dto.SeciliHizmetIds);

            // E-posta kontrolü (hesabı varsa)
            var yeniEmail = dto.Email?.Trim();
            if (veteriner.AppUser != null)
            {
                if (string.IsNullOrWhiteSpace(yeniEmail))
                {
                    ModelState.AddModelError("Email", "E-posta adresi boş bırakılamaz.");
                }
                else if (!string.Equals(yeniEmail, veteriner.AppUser.Email, StringComparison.OrdinalIgnoreCase))
                {
                    var baskaHesap = await _userManager.FindByEmailAsync(yeniEmail);
                    if (baskaHesap != null && baskaHesap.Id != veteriner.AppUser.Id)
                        ModelState.AddModelError("Email", "Bu e-posta adresiyle kayıtlı başka bir hesap var.");
                }
            }

            if (!ModelState.IsValid)
            {
                await FormVerileriniYukleAsync();
                ViewBag.KlinikKilitli = randevuVar;
                ViewBag.HesapVar = veteriner.AppUserId != null;
                return View(dto);
            }

            // Temel bilgiler
            veteriner.Ad = dto.Ad.Trim();
            veteriner.Soyad = dto.Soyad.Trim();
            veteriner.KlinikId = dto.KlinikId;

            // Uzmanlıklar ve hizmetler (çoka-çok): temizle ve yeniden ekle
            veteriner.UzmanlikAlanlari.Clear();
            veteriner.UzmanlikAlanlari.AddRange(await _context.UzmanlikAlanlari
                .Where(x => dto.SeciliUzmanlikIds.Contains(x.UzmanlikAlaniId))
                .ToListAsync());

            veteriner.Hizmetler.Clear();
            veteriner.Hizmetler.AddRange(await _context.Hizmetler
                .Where(x => dto.SeciliHizmetIds.Contains(x.HizmetId) && x.KlinikId == dto.KlinikId)
                .ToListAsync());

            // Giriş hesabı bilgileri
            if (veteriner.AppUser != null)
            {
                var kullanici = veteriner.AppUser;
                kullanici.Ad = veteriner.Ad;
                kullanici.Soyad = veteriner.Soyad;
                kullanici.Email = yeniEmail;
                kullanici.UserName = yeniEmail;

                var sonuc = await _userManager.UpdateAsync(kullanici);
                if (!sonuc.Succeeded)
                {
                    foreach (var hata in sonuc.Errors)
                        ModelState.AddModelError(string.Empty, hata.Description);

                    await FormVerileriniYukleAsync();
                    ViewBag.KlinikKilitli = randevuVar;
                    ViewBag.HesapVar = true;
                    return View(dto);
                }
            }

            await _context.SaveChangesAsync();

            TempData["Basari"] = $"Vet. Hek. {veteriner.Ad} {veteriner.Soyad} güncellendi.";
            return RedirectToAction(nameof(VeterinerList));
        }

        // ================= SİL =================
        [HttpGet]
        public async Task<IActionResult> DeleteVeteriner(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(x => x.Klinik)
                .Include(x => x.AppUser)
                .Include(x => x.Hizmetler)
                .Include(x => x.Musaitlikler)
                .Include(x => x.Randevular)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.VeterinerId == id);

            if (veteriner == null)
            {
                TempData["Hata"] = "Veteriner bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            ViewBag.HizmetSayisi = veteriner.Hizmetler.Count;
            ViewBag.MusaitlikSayisi = veteriner.Musaitlikler.Count;

            var dto = _mapper.Map<DeleteVeterinerDto>(veteriner);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVeteriner(DeleteVeterinerDto dto)
        {
            var veteriner = await _context.Veterinerler.FindAsync(dto.VeterinerId);
            if (veteriner == null)
            {
                TempData["Hata"] = "Veteriner bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            // Randevusu olan hekim silinemez (randevu geçmişi bozulmasın)
            if (await _context.Randevular.AnyAsync(x => x.VeterinerId == dto.VeterinerId))
            {
                TempData["Hata"] = "Bu hekime ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(DeleteVeteriner), new { id = dto.VeterinerId });
            }

            var hesapId = veteriner.AppUserId;
            var adSoyad = $"{veteriner.Ad} {veteriner.Soyad}";

            // Müsaitlikler ve uzmanlık/hizmet bağlantıları veritabanında otomatik silinir
            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();

            // Hekimin giriş hesabını da sil
            if (hesapId != null)
            {
                var kullanici = await _userManager.FindByIdAsync(hesapId);
                if (kullanici != null)
                    await _userManager.DeleteAsync(kullanici);
            }

            TempData["Basari"] = $"Vet. Hek. {adSoyad} ve giriş hesabı silindi.";
            return RedirectToAction(nameof(VeterinerList));
        }


        // ================= MÜSAİTLİK =================
        [HttpGet]
        public async Task<IActionResult> VeterinerMusaitlik(int id)
        {
            var veteriner = await MusaitlikVeterineriGetirAsync(id);
            if (veteriner == null)
            {
                TempData["Hata"] = "Veteriner bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            ViewBag.Veteriner = veteriner;

            // Form varsayılanı: kliniğin çalışma saatleri
            var dto = new CreateMusaitlikDto
            {
                VeterinerId = id,
                BaslangicSaati = veteriner.Klinik!.AcilisSaati,
                BitisSaati = veteriner.Klinik!.KapanisSaati
            };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMusaitlik(CreateMusaitlikDto dto)
        {
            dto.Gunler ??= new List<DayOfWeek>();

            var veteriner = await MusaitlikVeterineriGetirAsync(dto.VeterinerId);
            if (veteriner == null)
            {
                TempData["Hata"] = "Veteriner bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            var gunler = dto.Gunler.Distinct().ToList();
            if (!gunler.Any())
                ModelState.AddModelError("Gunler", "En az bir gün seçmelisiniz.");

            foreach (var hata in MusaitlikKontrol(veteriner, gunler, dto.BaslangicSaati, dto.BitisSaati, null))
                ModelState.AddModelError(string.Empty, hata);

            if (!ModelState.IsValid)
            {
                ViewBag.Veteriner = veteriner;
                return View("VeterinerMusaitlik", dto);
            }

            foreach (var gun in gunler)
            {
                _context.Musaitlikler.Add(new Musaitlik
                {
                    Gun = gun,
                    BaslangicSaati = dto.BaslangicSaati,
                    BitisSaati = dto.BitisSaati,
                    VeterinerId = dto.VeterinerId
                });
            }
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{gunler.Count} gün için {dto.BaslangicSaati.ToString(@"hh\:mm")} – {dto.BitisSaati.ToString(@"hh\:mm")} müsaitliği eklendi.";
            return RedirectToAction(nameof(VeterinerMusaitlik), new { id = dto.VeterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMusaitlik(UpdateMusaitlikDto dto)
        {
            var veteriner = await MusaitlikVeterineriGetirAsync(dto.VeterinerId);
            var musaitlik = veteriner?.Musaitlikler.FirstOrDefault(x => x.MusaitlikId == dto.MusaitlikId);

            if (veteriner == null || musaitlik == null)
            {
                TempData["Hata"] = "Müsaitlik kaydı bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            var hatalar = MusaitlikKontrol(veteriner, new List<DayOfWeek> { dto.Gun }, dto.BaslangicSaati, dto.BitisSaati, dto.MusaitlikId);
            if (hatalar.Any())
            {
                TempData["Hata"] = string.Join(" ", hatalar);
                return RedirectToAction(nameof(VeterinerMusaitlik), new { id = dto.VeterinerId });
            }

            musaitlik.Gun = dto.Gun;
            musaitlik.BaslangicSaati = dto.BaslangicSaati;
            musaitlik.BitisSaati = dto.BitisSaati;
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{GunAdi(dto.Gun)} müsaitliği güncellendi.";
            return RedirectToAction(nameof(VeterinerMusaitlik), new { id = dto.VeterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMusaitlik(int id)
        {
            var musaitlik = await _context.Musaitlikler.FindAsync(id);
            if (musaitlik == null)
            {
                TempData["Hata"] = "Müsaitlik kaydı bulunamadı.";
                return RedirectToAction(nameof(VeterinerList));
            }

            var veterinerId = musaitlik.VeterinerId;
            _context.Musaitlikler.Remove(musaitlik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{GunAdi(musaitlik.Gun)} {musaitlik.BaslangicSaati.ToString(@"hh\:mm")} – {musaitlik.BitisSaati.ToString(@"hh\:mm")} müsaitliği silindi.";
            return RedirectToAction(nameof(VeterinerMusaitlik), new { id = veterinerId });
        }

        private Task<Veteriner?> MusaitlikVeterineriGetirAsync(int veterinerId)
        {
            return _context.Veterinerler
                .Include(x => x.Klinik)
                .Include(x => x.Musaitlikler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.VeterinerId == veterinerId);
        }

        // Müsaitlik kuralları: saat sırası, en az 15 dk, klinik saatleri içinde, aynı günde çakışma yok
        private static List<string> MusaitlikKontrol(Veteriner veteriner, List<DayOfWeek> gunler,
            TimeSpan baslangic, TimeSpan bitis, int? haricMusaitlikId)
        {
            var hatalar = new List<string>();

            if (bitis <= baslangic)
            {
                hatalar.Add("Bitiş saati, başlangıç saatinden sonra olmalıdır.");
                return hatalar;
            }

            if ((bitis - baslangic).TotalMinutes < 15)
                hatalar.Add("Müsaitlik aralığı en az 15 dakika olmalıdır.");

            var klinik = veteriner.Klinik!;
            if (baslangic < klinik.AcilisSaati || bitis > klinik.KapanisSaati)
                hatalar.Add($"Saatler kliniğin çalışma saatleri ({klinik.AcilisSaati.ToString(@"hh\:mm")} – {klinik.KapanisSaati.ToString(@"hh\:mm")}) içinde olmalıdır.");

            foreach (var gun in gunler)
            {
                var cakisan = veteriner.Musaitlikler.FirstOrDefault(m =>
                    m.Gun == gun &&
                    m.MusaitlikId != haricMusaitlikId &&
                    baslangic < m.BitisSaati && bitis > m.BaslangicSaati);

                if (cakisan != null)
                    hatalar.Add($"{GunAdi(gun)} günündeki {cakisan.BaslangicSaati.ToString(@"hh\:mm")} – {cakisan.BitisSaati.ToString(@"hh\:mm")} aralığıyla çakışıyor.");
            }

            return hatalar;
        }

        private static string GunAdi(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            _ => "Pazar"
        };

        // ================= YARDIMCILAR =================
        private async Task FormVerileriniYukleAsync()
        {
            ViewBag.Klinikler = await _context.Klinikler
                .OrderBy(x => x.Ad)
                .Select(x => new SelectListItem { Value = x.KlinikId.ToString(), Text = x.Ad })
                .ToListAsync();

            ViewBag.Uzmanliklar = await _context.UzmanlikAlanlari
                .OrderBy(x => x.Ad)
                .ToListAsync();

            ViewBag.Hizmetler = await _context.Hizmetler
                .OrderBy(x => x.Ad)
                .ToListAsync();
        }

        private async Task KlinikVeHizmetKontrolAsync(int klinikId, List<int> hizmetIds)
        {
            if (!await _context.Klinikler.AnyAsync(x => x.KlinikId == klinikId))
            {
                ModelState.AddModelError("KlinikId", "Lütfen bir klinik seçin.");
                return;
            }

            // Seçilen hizmetlerin hepsi bu kliniğe ait olmalı
            var idler = hizmetIds.Distinct().ToList();
            if (idler.Any())
            {
                int uygunSayi = await _context.Hizmetler.CountAsync(x => idler.Contains(x.HizmetId) && x.KlinikId == klinikId);
                if (uygunSayi != idler.Count)
                    ModelState.AddModelError("SeciliHizmetIds", "Seçilen hizmetler hekimin kliniğine ait olmalıdır.");
            }
        }
    }
}