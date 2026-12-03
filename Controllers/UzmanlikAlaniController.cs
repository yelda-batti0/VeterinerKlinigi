using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.UzmanlikAlaniDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class UzmanlikAlaniController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public UzmanlikAlaniController(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // ================= LİSTE =================
        public async Task<IActionResult> UzmanlikAlaniList()
        {
            var uzmanliklar = await _context.UzmanlikAlanlari
                .Include(x => x.Veterinerler)
                .OrderBy(x => x.Ad)
                .ToListAsync();

            // Kartlarda hekimlerin baş harflerini göstermek için
            ViewBag.HekimAdlari = uzmanliklar.ToDictionary(
                x => x.UzmanlikAlaniId,
                x => x.Veterinerler.OrderBy(v => v.Ad).Select(v => $"{v.Ad} {v.Soyad}").ToList());

            var values = _mapper.Map<List<ResultUzmanlikAlaniDto>>(uzmanliklar);
            return View(values);
        }

        // ================= EKLE =================
        [HttpGet]
        public IActionResult CreateUzmanlikAlani()
        {
            return View(new CreateUzmanlikAlaniDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUzmanlikAlani(CreateUzmanlikAlaniDto dto)
        {
            await AdKontrolAsync(dto.Ad, null);

            if (!ModelState.IsValid)
                return View(dto);

            var uzmanlik = _mapper.Map<UzmanlikAlani>(dto);
            uzmanlik.Ad = dto.Ad.Trim();

            _context.UzmanlikAlanlari.Add(uzmanlik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{uzmanlik.Ad}\" uzmanlık alanı eklendi.";
            return RedirectToAction(nameof(UzmanlikAlaniList));
        }

        // ================= GÜNCELLE =================
        [HttpGet]
        public async Task<IActionResult> UpdateUzmanlikAlani(int id)
        {
            var uzmanlik = await _context.UzmanlikAlanlari
                .Include(x => x.Veterinerler).ThenInclude(v => v.Klinik)
                .FirstOrDefaultAsync(x => x.UzmanlikAlaniId == id);

            if (uzmanlik == null)
            {
                TempData["Hata"] = "Uzmanlık alanı bulunamadı.";
                return RedirectToAction(nameof(UzmanlikAlaniList));
            }

            ViewBag.Hekimler = uzmanlik.Veterinerler.OrderBy(v => v.Ad).ToList();

            var dto = _mapper.Map<UpdateUzmanlikAlaniDto>(uzmanlik);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUzmanlikAlani(UpdateUzmanlikAlaniDto dto)
        {
            var uzmanlik = await _context.UzmanlikAlanlari
                .Include(x => x.Veterinerler).ThenInclude(v => v.Klinik)
                .FirstOrDefaultAsync(x => x.UzmanlikAlaniId == dto.UzmanlikAlaniId);

            if (uzmanlik == null)
            {
                TempData["Hata"] = "Uzmanlık alanı bulunamadı.";
                return RedirectToAction(nameof(UzmanlikAlaniList));
            }

            await AdKontrolAsync(dto.Ad, dto.UzmanlikAlaniId);

            if (!ModelState.IsValid)
            {
                ViewBag.Hekimler = uzmanlik.Veterinerler.OrderBy(v => v.Ad).ToList();
                return View(dto);
            }

            var eskiAd = uzmanlik.Ad;
            uzmanlik.Ad = dto.Ad.Trim();
            await _context.SaveChangesAsync();

            TempData["Basari"] = eskiAd == uzmanlik.Ad
                ? $"\"{uzmanlik.Ad}\" güncellendi."
                : $"\"{eskiAd}\" adı \"{uzmanlik.Ad}\" olarak değiştirildi.";
            return RedirectToAction(nameof(UzmanlikAlaniList));
        }

        // ================= SİL =================
        [HttpGet]
        public async Task<IActionResult> DeleteUzmanlikAlani(int id)
        {
            var uzmanlik = await _context.UzmanlikAlanlari
                .Include(x => x.Veterinerler).ThenInclude(v => v.Klinik)
                .FirstOrDefaultAsync(x => x.UzmanlikAlaniId == id);

            if (uzmanlik == null)
            {
                TempData["Hata"] = "Uzmanlık alanı bulunamadı.";
                return RedirectToAction(nameof(UzmanlikAlaniList));
            }

            ViewBag.Hekimler = uzmanlik.Veterinerler.OrderBy(v => v.Ad).ToList();

            var dto = _mapper.Map<DeleteUzmanlikAlaniDto>(uzmanlik);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUzmanlikAlani(DeleteUzmanlikAlaniDto dto)
        {
            var uzmanlik = await _context.UzmanlikAlanlari
                .Include(x => x.Veterinerler)
                .FirstOrDefaultAsync(x => x.UzmanlikAlaniId == dto.UzmanlikAlaniId);

            if (uzmanlik == null)
            {
                TempData["Hata"] = "Uzmanlık alanı bulunamadı.";
                return RedirectToAction(nameof(UzmanlikAlaniList));
            }

            int hekimSayisi = uzmanlik.Veterinerler.Count;

            // Hekimler silinmez; sadece bu uzmanlık etiketi üzerlerinden kalkar
            uzmanlik.Veterinerler.Clear();
            _context.UzmanlikAlanlari.Remove(uzmanlik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = hekimSayisi > 0
                ? $"\"{uzmanlik.Ad}\" silindi ve {hekimSayisi} hekimden kaldırıldı."
                : $"\"{uzmanlik.Ad}\" silindi.";
            return RedirectToAction(nameof(UzmanlikAlaniList));
        }

        // ================= YARDIMCI =================
        private async Task AdKontrolAsync(string? ad, int? haricId)
        {
            if (string.IsNullOrWhiteSpace(ad))
                return;

            var temizAd = ad.Trim();
            bool ayniIsimVar = await _context.UzmanlikAlanlari
                .AnyAsync(x => x.Ad == temizAd && (haricId == null || x.UzmanlikAlaniId != haricId));

            if (ayniIsimVar)
                ModelState.AddModelError("Ad", "Bu isimde bir uzmanlık alanı zaten var.");
        }
    }
}