using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.HizmetDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class HizmetController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public HizmetController(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // ================= LİSTE =================
        public async Task<IActionResult> HizmetList()
        {
            var hizmetler = await _context.Hizmetler
                .Include(x => x.Klinik)
                .Include(x => x.Veterinerler)
                .Include(x => x.Randevular)
                .AsSplitQuery()
                .OrderBy(x => x.Klinik!.Ad)
                .ThenBy(x => x.Ad)
                .ToListAsync();

            var values = _mapper.Map<List<ResultHizmetDto>>(hizmetler);
            return View(values);
        }

        // ================= EKLE =================
        [HttpGet]
        public async Task<IActionResult> CreateHizmet()
        {
            await KlinikleriYukleAsync();
            return View(new CreateHizmetDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateHizmet(CreateHizmetDto dto)
        {
            await HizmetKontrolAsync(dto.Ad, dto.KlinikId, null);

            if (!ModelState.IsValid)
            {
                await KlinikleriYukleAsync();
                return View(dto);
            }

            var hizmet = _mapper.Map<Hizmet>(dto);
            hizmet.Ad = dto.Ad.Trim();
            hizmet.Aciklama = string.IsNullOrWhiteSpace(dto.Aciklama) ? null : dto.Aciklama.Trim();

            _context.Hizmetler.Add(hizmet);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
            return RedirectToAction(nameof(HizmetList));
        }

        // ================= GÜNCELLE =================
        [HttpGet]
        public async Task<IActionResult> UpdateHizmet(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                TempData["Hata"] = "Hizmet bulunamadı.";
                return RedirectToAction(nameof(HizmetList));
            }

            await KlinikleriYukleAsync();
            ViewBag.KlinikKilitli = await KlinikKilitliMiAsync(id);

            var dto = _mapper.Map<UpdateHizmetDto>(hizmet);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateHizmet(UpdateHizmetDto dto)
        {
            var hizmet = await _context.Hizmetler.FindAsync(dto.HizmetId);
            if (hizmet == null)
            {
                TempData["Hata"] = "Hizmet bulunamadı.";
                return RedirectToAction(nameof(HizmetList));
            }

            bool klinikKilitli = await KlinikKilitliMiAsync(dto.HizmetId);

            // Hekim atanmış veya randevusu olan hizmetin kliniği değiştirilemez
            if (klinikKilitli && hizmet.KlinikId != dto.KlinikId)
                ModelState.AddModelError("KlinikId",
                    "Bu hizmete bağlı veteriner veya randevu olduğu için kliniği değiştirilemez.");

            await HizmetKontrolAsync(dto.Ad, dto.KlinikId, dto.HizmetId);

            if (!ModelState.IsValid)
            {
                await KlinikleriYukleAsync();
                ViewBag.KlinikKilitli = klinikKilitli;
                return View(dto);
            }

            _mapper.Map(dto, hizmet);
            hizmet.Ad = dto.Ad.Trim();
            hizmet.Aciklama = string.IsNullOrWhiteSpace(dto.Aciklama) ? null : dto.Aciklama.Trim();

            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{hizmet.Ad}\" güncellendi.";
            return RedirectToAction(nameof(HizmetList));
        }

        // ================= SİL =================
        [HttpGet]
        public async Task<IActionResult> DeleteHizmet(int id)
        {
            var hizmet = await _context.Hizmetler
                .Include(x => x.Klinik)
                .Include(x => x.Veterinerler)
                .Include(x => x.Randevular)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.HizmetId == id);

            if (hizmet == null)
            {
                TempData["Hata"] = "Hizmet bulunamadı.";
                return RedirectToAction(nameof(HizmetList));
            }

            ViewBag.VeterinerSayisi = hizmet.Veterinerler.Count;
            ViewBag.Ucret = hizmet.Ucret;
            ViewBag.SureDakika = hizmet.SureDakika;

            var dto = _mapper.Map<DeleteHizmetDto>(hizmet);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteHizmet(DeleteHizmetDto dto)
        {
            var hizmet = await _context.Hizmetler.FindAsync(dto.HizmetId);
            if (hizmet == null)
            {
                TempData["Hata"] = "Hizmet bulunamadı.";
                return RedirectToAction(nameof(HizmetList));
            }

            // Randevusu olan hizmet silinemez (randevu geçmişi bozulmasın)
            bool randevuVar = await _context.Randevular.AnyAsync(x => x.HizmetId == dto.HizmetId);
            if (randevuVar)
            {
                TempData["Hata"] = $"\"{hizmet.Ad}\" silinemez çünkü bu hizmete ait randevular var.";
                return RedirectToAction(nameof(DeleteHizmet), new { id = dto.HizmetId });
            }

            // Veteriner bağlantıları (VeterinerHizmetleri) veritabanında otomatik silinir
            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{hizmet.Ad}\" silindi.";
            return RedirectToAction(nameof(HizmetList));
        }

        // ================= YARDIMCILAR =================
        private async Task KlinikleriYukleAsync()
        {
            ViewBag.Klinikler = await _context.Klinikler
                .OrderBy(x => x.Ad)
                .Select(x => new SelectListItem
                {
                    Value = x.KlinikId.ToString(),
                    Text = x.Ad
                })
                .ToListAsync();
        }

        private Task<bool> KlinikKilitliMiAsync(int hizmetId)
        {
            return _context.Hizmetler
                .Where(x => x.HizmetId == hizmetId)
                .AnyAsync(x => x.Veterinerler.Any() || x.Randevular.Any());
        }

        private async Task HizmetKontrolAsync(string? ad, int klinikId, int? haricId)
        {
            bool klinikVar = await _context.Klinikler.AnyAsync(x => x.KlinikId == klinikId);
            if (!klinikVar)
            {
                ModelState.AddModelError("KlinikId", "Lütfen bir klinik seçin.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(ad))
            {
                var temizAd = ad.Trim();
                bool ayniIsimVar = await _context.Hizmetler.AnyAsync(x =>
                    x.KlinikId == klinikId &&
                    x.Ad == temizAd &&
                    (haricId == null || x.HizmetId != haricId));

                if (ayniIsimVar)
                    ModelState.AddModelError("Ad", "Bu klinikte aynı isimde bir hizmet zaten var.");
            }
        }
    }
}