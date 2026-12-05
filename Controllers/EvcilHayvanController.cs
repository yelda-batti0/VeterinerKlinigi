using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.EvcilHayvanDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Uye)]
    public class EvcilHayvanController : Controller
    {
        private const long MaksFotografBoyutu = 2 * 1024 * 1024; // 2 MB
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(VeterinerContext context, IMapper mapper,
            UserManager<AppUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _env = env;
        }

        // Giriş yapan üyenin Id'si (sahiplik kontrolünün temeli)
        private string KullaniciId => _userManager.GetUserId(User)!;

        // ================= LİSTE =================
        public async Task<IActionResult> EvcilHayvanList()
        {
            var kullaniciId = KullaniciId;

            var hayvanlar = await _context.EvcilHayvanlar
                .Where(x => x.AppUserId == kullaniciId)
                .Include(x => x.AppUser)
                .Include(x => x.AsiKayitlari)
                .AsSplitQuery()
                .OrderBy(x => x.Ad)
                .ToListAsync();

            return View(_mapper.Map<List<ResultEvcilHayvanDto>>(hayvanlar));
        }

        // ================= EKLE =================
        [HttpGet]
        public IActionResult CreateEvcilHayvan()
        {
            return View(new CreateEvcilHayvanDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEvcilHayvan(CreateEvcilHayvanDto dto)
        {
            BilgiKontrol(dto.Tur, dto.DogumTarihi, dto.Fotograf);

            if (!ModelState.IsValid)
                return View(dto);

            var hayvan = new EvcilHayvan
            {
                Ad = dto.Ad.Trim(),
                Tur = dto.Tur,
                Irk = string.IsNullOrWhiteSpace(dto.Irk) ? null : dto.Irk.Trim(),
                DogumTarihi = dto.DogumTarihi.Date,
                Kilo = dto.Kilo,
                AppUserId = KullaniciId   // sahip formdan değil, oturumdan alınır
            };

            if (dto.Fotograf != null && dto.Fotograf.Length > 0)
                hayvan.FotografUrl = await FotografKaydetAsync(dto.Fotograf);

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} ailenize katıldı! 🐾";
            return RedirectToAction(nameof(EvcilHayvanList));
        }

        // ================= GÜNCELLE =================
        [HttpGet]
        public async Task<IActionResult> UpdateEvcilHayvan(int id)
        {
            var hayvan = await KendiHayvaniniGetirAsync(id);
            if (hayvan == null)
                return BulunamadiYonlendir();

            return View(_mapper.Map<UpdateEvcilHayvanDto>(hayvan));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEvcilHayvan(UpdateEvcilHayvanDto dto, bool fotografiKaldir = false)
        {
            var hayvan = await KendiHayvaniniGetirAsync(dto.EvcilHayvanId);
            if (hayvan == null)
                return BulunamadiYonlendir();

            BilgiKontrol(dto.Tur, dto.DogumTarihi, dto.Fotograf);

            if (!ModelState.IsValid)
            {
                dto.FotografUrl = hayvan.FotografUrl;
                return View(dto);
            }

            hayvan.Ad = dto.Ad.Trim();
            hayvan.Tur = dto.Tur;
            hayvan.Irk = string.IsNullOrWhiteSpace(dto.Irk) ? null : dto.Irk.Trim();
            hayvan.DogumTarihi = dto.DogumTarihi.Date;
            hayvan.Kilo = dto.Kilo;

            if (dto.Fotograf != null && dto.Fotograf.Length > 0)
            {
                FotografSil(hayvan.FotografUrl);
                hayvan.FotografUrl = await FotografKaydetAsync(dto.Fotograf);
            }
            else if (fotografiKaldir)
            {
                FotografSil(hayvan.FotografUrl);
                hayvan.FotografUrl = null;
            }

            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} bilgileri güncellendi.";
            return RedirectToAction(nameof(EvcilHayvanList));
        }

        // ================= SİL =================
        [HttpGet]
        public async Task<IActionResult> DeleteEvcilHayvan(int id)
        {
            var kullaniciId = KullaniciId;
            var hayvan = await _context.EvcilHayvanlar
                .Include(x => x.AsiKayitlari)
                .Include(x => x.Randevular)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.EvcilHayvanId == id && x.AppUserId == kullaniciId);

            if (hayvan == null)
                return BulunamadiYonlendir();

            return View(_mapper.Map<DeleteEvcilHayvanDto>(hayvan));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEvcilHayvan(DeleteEvcilHayvanDto dto)
        {
            var hayvan = await KendiHayvaniniGetirAsync(dto.EvcilHayvanId);
            if (hayvan == null)
                return BulunamadiYonlendir();

            // Randevu geçmişi bozulmasın
            if (await _context.Randevular.AnyAsync(x => x.EvcilHayvanId == hayvan.EvcilHayvanId))
            {
                TempData["Hata"] = $"{hayvan.Ad} için alınmış randevular olduğu için silinemez.";
                return RedirectToAction(nameof(DeleteEvcilHayvan), new { id = hayvan.EvcilHayvanId });
            }

            var fotograf = hayvan.FotografUrl;
            var ad = hayvan.Ad;

            // Aşı kayıtları veritabanında otomatik silinir (Cascade)
            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            FotografSil(fotograf);

            TempData["Basari"] = $"{ad} kaydı silindi.";
            return RedirectToAction(nameof(EvcilHayvanList));
        }

        // ================= YARDIMCILAR =================

        // Sadece giriş yapan üyenin hayvanını getirir; başkasınınki "bulunamadı" sayılır
        private Task<EvcilHayvan?> KendiHayvaniniGetirAsync(int id)
        {
            var kullaniciId = KullaniciId;
            return _context.EvcilHayvanlar
                .FirstOrDefaultAsync(x => x.EvcilHayvanId == id && x.AppUserId == kullaniciId);
        }

        private IActionResult BulunamadiYonlendir()
        {
            TempData["Hata"] = "Evcil hayvan bulunamadı.";
            return RedirectToAction(nameof(EvcilHayvanList));
        }

        private void BilgiKontrol(string? tur, DateTime dogumTarihi, IFormFile? fotograf)
        {
            if (!string.IsNullOrEmpty(tur) && !HayvanBilgi.Turler.Any(t => t.Ad == tur))
                ModelState.AddModelError("Tur", "Lütfen listeden bir tür seçin.");

            if (dogumTarihi.Date > DateTime.Today)
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden ileri olamaz.");
            else if (dogumTarihi.Date < DateTime.Today.AddYears(-50))
                ModelState.AddModelError("DogumTarihi", "Lütfen geçerli bir doğum tarihi girin.");

            if (fotograf != null && fotograf.Length > 0)
            {
                var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
                if (!IzinliUzantilar.Contains(uzanti) || !fotograf.ContentType.StartsWith("image/"))
                    ModelState.AddModelError("Fotograf", "Fotoğraf JPG, PNG veya WEBP formatında olmalıdır.");
                else if (fotograf.Length > MaksFotografBoyutu)
                    ModelState.AddModelError("Fotograf", "Fotoğraf en fazla 2 MB olabilir.");
            }
        }

        // wwwroot/uploads/hayvanlar/ altına benzersiz adla kaydeder
        private async Task<string> FotografKaydetAsync(IFormFile fotograf)
        {
            var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = $"{Guid.NewGuid():N}{Path.GetExtension(fotograf.FileName).ToLowerInvariant()}";
            using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
            {
                await fotograf.CopyToAsync(akis);
            }

            return $"/uploads/hayvanlar/{dosyaAdi}";
        }

        private void FotografSil(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/hayvanlar/"))
                return;

            var yol = Path.Combine(_env.WebRootPath, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(yol))
                System.IO.File.Delete(yol);
        }
    }
}