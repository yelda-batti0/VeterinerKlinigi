using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.KlinikDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class KlinikController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public KlinikController(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // ================= LİSTE =================
        public async Task<IActionResult> KlinikList()
        {
            var klinikler = await _context.Klinikler
                .Include(x => x.Hizmetler)
                .Include(x => x.Veterinerler)
                .AsSplitQuery()
                .OrderBy(x => x.Ad)
                .ToListAsync();

            var values = _mapper.Map<List<ResultKlinikDto>>(klinikler);
            return View(values);
        }

        // ================= EKLE =================
        [HttpGet]
        public IActionResult CreateKlinik()
        {
            return View(new CreateKlinikDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateKlinik(CreateKlinikDto dto)
        {
            await KlinikKontrolAsync(dto.Ad, dto.AcilisSaati, dto.KapanisSaati, null);

            if (!ModelState.IsValid)
                return View(dto);

            var klinik = _mapper.Map<Klinik>(dto);
            klinik.Ad = dto.Ad.Trim();
            klinik.Adres = dto.Adres.Trim();
            klinik.Telefon = string.IsNullOrWhiteSpace(dto.Telefon) ? null : dto.Telefon.Trim();

            _context.Klinikler.Add(klinik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{klinik.Ad}\" başarıyla eklendi.";
            return RedirectToAction(nameof(KlinikList));
        }

        // ================= GÜNCELLE =================
        [HttpGet]
        public async Task<IActionResult> UpdateKlinik(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                TempData["Hata"] = "Klinik bulunamadı.";
                return RedirectToAction(nameof(KlinikList));
            }

            var dto = _mapper.Map<UpdateKlinikDto>(klinik);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateKlinik(UpdateKlinikDto dto)
        {
            var klinik = await _context.Klinikler.FindAsync(dto.KlinikId);
            if (klinik == null)
            {
                TempData["Hata"] = "Klinik bulunamadı.";
                return RedirectToAction(nameof(KlinikList));
            }

            await KlinikKontrolAsync(dto.Ad, dto.AcilisSaati, dto.KapanisSaati, dto.KlinikId);

            // Saatler daraltılırsa, bu klinikteki hekimlerin müsaitlikleri dışarıda kalmamalı
            if (dto.KapanisSaati > dto.AcilisSaati)
            {
                bool disardaKalanVar = await _context.Musaitlikler.AnyAsync(m =>
                    m.Veteriner!.KlinikId == dto.KlinikId &&
                    (m.BaslangicSaati < dto.AcilisSaati || m.BitisSaati > dto.KapanisSaati));

                if (disardaKalanVar)
                    ModelState.AddModelError(string.Empty,
                        "Bu klinikteki bazı veterinerlerin müsaitlik saatleri yeni çalışma saatlerinin dışında kalıyor. Önce o müsaitlikleri düzenleyin.");
            }

            if (!ModelState.IsValid)
                return View(dto);

            _mapper.Map(dto, klinik);
            klinik.Ad = dto.Ad.Trim();
            klinik.Adres = dto.Adres.Trim();
            klinik.Telefon = string.IsNullOrWhiteSpace(dto.Telefon) ? null : dto.Telefon.Trim();

            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{klinik.Ad}\" güncellendi.";
            return RedirectToAction(nameof(KlinikList));
        }

        // ================= SİL =================
        [HttpGet]
        public async Task<IActionResult> DeleteKlinik(int id)
        {
            var klinik = await _context.Klinikler
                .Include(x => x.Hizmetler)
                .Include(x => x.Veterinerler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.KlinikId == id);

            if (klinik == null)
            {
                TempData["Hata"] = "Klinik bulunamadı.";
                return RedirectToAction(nameof(KlinikList));
            }

            var dto = _mapper.Map<DeleteKlinikDto>(klinik);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteKlinik(DeleteKlinikDto dto)
        {
            var klinik = await _context.Klinikler.FindAsync(dto.KlinikId);
            if (klinik == null)
            {
                TempData["Hata"] = "Klinik bulunamadı.";
                return RedirectToAction(nameof(KlinikList));
            }

            // Bağlı hizmet veya veteriner varsa silinemez (veritabanında Restrict)
            bool hizmetVar = await _context.Hizmetler.AnyAsync(x => x.KlinikId == dto.KlinikId);
            bool veterinerVar = await _context.Veterinerler.AnyAsync(x => x.KlinikId == dto.KlinikId);

            if (hizmetVar || veterinerVar)
            {
                TempData["Hata"] = $"\"{klinik.Ad}\" silinemez. Önce bu kliniğe bağlı hizmet ve veterinerleri kaldırın.";
                return RedirectToAction(nameof(DeleteKlinik), new { id = dto.KlinikId });
            }

            _context.Klinikler.Remove(klinik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{klinik.Ad}\" silindi.";
            return RedirectToAction(nameof(KlinikList));
        }

        // ================= ORTAK KONTROLLER =================
        private async Task KlinikKontrolAsync(string? ad, TimeSpan acilis, TimeSpan kapanis, int? haricId)
        {
            if (kapanis <= acilis)
                ModelState.AddModelError("KapanisSaati", "Kapanış saati, açılış saatinden sonra olmalıdır.");

            if (!string.IsNullOrWhiteSpace(ad))
            {
                var temizAd = ad.Trim();
                bool ayniIsimVar = await _context.Klinikler
                    .AnyAsync(x => x.Ad == temizAd && (haricId == null || x.KlinikId != haricId));

                if (ayniIsimVar)
                    ModelState.AddModelError("Ad", "Bu isimde bir klinik zaten kayıtlı.");
            }
        }
    }
}