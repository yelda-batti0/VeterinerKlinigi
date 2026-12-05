using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.AsiKaydiDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Uye)]
    public class AsiKaydiController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;

        public AsiKaydiController(VeterinerContext context, IMapper mapper, UserManager<AppUser> userManager)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
        }

        private string KullaniciId => _userManager.GetUserId(User)!;

        // ================= AŞI TAKVİMİ (id = EvcilHayvanId) =================
        public async Task<IActionResult> AsiKaydiList(int id)
        {
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null)
                return HayvanBulunamadi();

            var kayitlar = await _context.AsiKayitlari
                .Where(x => x.EvcilHayvanId == id)
                .Include(x => x.EvcilHayvan)
                .OrderByDescending(x => x.YapilmaTarihi)
                .ThenByDescending(x => x.AsiKaydiId)
                .ToListAsync();

            ViewBag.Hayvan = hayvan;
            return View(_mapper.Map<List<ResultAsiKaydiDto>>(kayitlar));
        }

        // ================= EKLE (id = EvcilHayvanId) =================
        [HttpGet]
        public async Task<IActionResult> CreateAsiKaydi(int id)
        {
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null)
                return HayvanBulunamadi();

            ViewBag.Hayvan = hayvan;
            return View(new CreateAsiKaydiDto { EvcilHayvanId = id, YapilmaTarihi = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAsiKaydi(CreateAsiKaydiDto dto)
        {
            // Formdan gelen hayvan id'si de sahiplik kontrolünden geçer
            var hayvan = await KendiHayvaniniGetirAsync(dto.EvcilHayvanId);
            if (hayvan == null)
                return HayvanBulunamadi();

            TarihKontrol(hayvan, dto.YapilmaTarihi, dto.SonrakiDozTarihi);

            if (!ModelState.IsValid)
            {
                ViewBag.Hayvan = hayvan;
                return View(dto);
            }

            _context.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = dto.AsiAdi.Trim(),
                YapilmaTarihi = dto.YapilmaTarihi.Date,
                SonrakiDozTarihi = dto.SonrakiDozTarihi?.Date,
                EvcilHayvanId = hayvan.EvcilHayvanId
            });
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} için \"{dto.AsiAdi.Trim()}\" kaydı eklendi.";
            return RedirectToAction(nameof(AsiKaydiList), new { id = hayvan.EvcilHayvanId });
        }

        // ================= GÜNCELLE (id = AsiKaydiId) =================
        [HttpGet]
        public async Task<IActionResult> UpdateAsiKaydi(int id)
        {
            var kayit = await KendiKaydiniGetirAsync(id);
            if (kayit == null)
                return KayitBulunamadi();

            ViewBag.Hayvan = kayit.EvcilHayvan;
            return View(_mapper.Map<UpdateAsiKaydiDto>(kayit));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAsiKaydi(UpdateAsiKaydiDto dto)
        {
            var kayit = await KendiKaydiniGetirAsync(dto.AsiKaydiId);
            if (kayit == null)
                return KayitBulunamadi();

            TarihKontrol(kayit.EvcilHayvan!, dto.YapilmaTarihi, dto.SonrakiDozTarihi);

            if (!ModelState.IsValid)
            {
                dto.EvcilHayvanId = kayit.EvcilHayvanId;
                ViewBag.Hayvan = kayit.EvcilHayvan;
                return View(dto);
            }

            // Kaydın hangi hayvana ait olduğu değiştirilemez
            kayit.AsiAdi = dto.AsiAdi.Trim();
            kayit.YapilmaTarihi = dto.YapilmaTarihi.Date;
            kayit.SonrakiDozTarihi = dto.SonrakiDozTarihi?.Date;
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{kayit.AsiAdi}\" kaydı güncellendi.";
            return RedirectToAction(nameof(AsiKaydiList), new { id = kayit.EvcilHayvanId });
        }

        // ================= SİL (id = AsiKaydiId) =================
        [HttpGet]
        public async Task<IActionResult> DeleteAsiKaydi(int id)
        {
            var kayit = await KendiKaydiniGetirAsync(id);
            if (kayit == null)
                return KayitBulunamadi();

            ViewBag.Hayvan = kayit.EvcilHayvan;
            return View(_mapper.Map<DeleteAsiKaydiDto>(kayit));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAsiKaydi(DeleteAsiKaydiDto dto)
        {
            var kayit = await KendiKaydiniGetirAsync(dto.AsiKaydiId);
            if (kayit == null)
                return KayitBulunamadi();

            var hayvanId = kayit.EvcilHayvanId;
            var asiAdi = kayit.AsiAdi;

            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"\"{asiAdi}\" kaydı silindi.";
            return RedirectToAction(nameof(AsiKaydiList), new { id = hayvanId });
        }

        // ================= YARDIMCILAR =================

        private Task<EvcilHayvan?> KendiHayvaniniGetirAsync(int evcilHayvanId)
        {
            var kullaniciId = KullaniciId;
            return _context.EvcilHayvanlar
                .FirstOrDefaultAsync(x => x.EvcilHayvanId == evcilHayvanId && x.AppUserId == kullaniciId);
        }

        // Aşı kaydı, ancak giriş yapan üyenin hayvanına aitse gelir
        private Task<AsiKaydi?> KendiKaydiniGetirAsync(int asiKaydiId)
        {
            var kullaniciId = KullaniciId;
            return _context.AsiKayitlari
                .Include(x => x.EvcilHayvan)
                .FirstOrDefaultAsync(x => x.AsiKaydiId == asiKaydiId && x.EvcilHayvan!.AppUserId == kullaniciId);
        }

        private IActionResult HayvanBulunamadi()
        {
            TempData["Hata"] = "Evcil hayvan bulunamadı.";
            return RedirectToAction("EvcilHayvanList", "EvcilHayvan");
        }

        private IActionResult KayitBulunamadi()
        {
            TempData["Hata"] = "Aşı kaydı bulunamadı.";
            return RedirectToAction("EvcilHayvanList", "EvcilHayvan");
        }

        private void TarihKontrol(EvcilHayvan hayvan, DateTime yapilma, DateTime? sonraki)
        {
            if (yapilma.Date > DateTime.Today)
                ModelState.AddModelError("YapilmaTarihi", "Yapılma tarihi bugünden ileri olamaz.");
            else if (yapilma.Date < hayvan.DogumTarihi.Date)
                ModelState.AddModelError("YapilmaTarihi", $"Yapılma tarihi, {hayvan.Ad} adlı hayvanın doğum tarihinden ({hayvan.DogumTarihi:dd.MM.yyyy}) önce olamaz.");

            if (sonraki != null)
            {
                if (sonraki.Value.Date <= yapilma.Date)
                    ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi, yapılma tarihinden sonra olmalıdır.");
                else if (sonraki.Value.Date > yapilma.Date.AddYears(5))
                    ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi en fazla 5 yıl sonrası olabilir.");
            }
        }
    }
}