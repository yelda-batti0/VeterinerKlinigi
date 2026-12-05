using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Entities;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Uye)]
    public class RandevuController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevuController(VeterinerContext context, IMapper mapper,
            UserManager<AppUser> userManager, IRandevuService randevuService)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        private string KullaniciId => _userManager.GetUserId(User)!;

        // ================= RANDEVULARIM =================
        public async Task<IActionResult> RandevuList()
        {
            var randevular = await _randevuService.KullaniciRandevulariAsync(KullaniciId);
            return View(_mapper.Map<List<ResultRandevuDto>>(randevular));
        }

        // ================= DETAY =================
        public async Task<IActionResult> RandevuDetail(int id)
        {
            var randevu = await _randevuService.KullaniciRandevusuAsync(KullaniciId, id);
            if (randevu == null)
                return BulunamadiYonlendir();

            return View(_mapper.Map<ResultRandevuDto>(randevu));
        }

        // ================= RANDEVU AL =================
        [HttpGet]
        public async Task<IActionResult> CreateRandevu(int? veterinerId, int? evcilHayvanId)
        {
            var kullaniciId = KullaniciId;

            if (!await _context.EvcilHayvanlar.AnyAsync(x => x.AppUserId == kullaniciId))
            {
                TempData["Hata"] = "Randevu alabilmek için önce evcil hayvanınızı eklemelisiniz.";
                return RedirectToAction("CreateEvcilHayvan", "EvcilHayvan");
            }

            await SihirbazVerisiniYukleAsync(kullaniciId);
            ViewBag.OnSeciliVeteriner = veterinerId;

            return View(new CreateRandevuDto { EvcilHayvanId = evcilHayvanId ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRandevu(CreateRandevuDto dto)
        {
            if (ModelState.IsValid)
            {
                var sonuc = await _randevuService.RandevuOlusturAsync(KullaniciId, dto);
                if (sonuc.Basarili)
                {
                    var r = sonuc.Veri!;
                    TempData["Basari"] = $"Randevunuz oluşturuldu: {r.BaslangicZamani.ToString("dd MMMM yyyy HH:mm")}. Hekim onayı bekleniyor.";
                    return RedirectToAction(nameof(RandevuDetail), new { id = r.RandevuId });
                }

                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            await SihirbazVerisiniYukleAsync(KullaniciId);
            return View(dto);
        }

        // ================= GÜNCELLE =================
        [HttpGet]
        public async Task<IActionResult> UpdateRandevu(int id)
        {
            var randevu = await _randevuService.KullaniciRandevusuAsync(KullaniciId, id);
            if (randevu == null)
                return BulunamadiYonlendir();

            if (!RandevuBilgi.DegistirilebilirMi(randevu.Durum, randevu.BaslangicZamani))
            {
                TempData["Hata"] = "Bu randevu artık güncellenemez.";
                return RedirectToAction(nameof(RandevuDetail), new { id });
            }

            await SihirbazVerisiniYukleAsync(KullaniciId);
            ViewBag.Randevu = _mapper.Map<ResultRandevuDto>(randevu);

            return View(_mapper.Map<UpdateRandevuDto>(randevu));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRandevu(UpdateRandevuDto dto)
        {
            var mevcut = await _randevuService.KullaniciRandevusuAsync(KullaniciId, dto.RandevuId);
            if (mevcut == null)
                return BulunamadiYonlendir();

            if (ModelState.IsValid)
            {
                var sonuc = await _randevuService.RandevuGuncelleAsync(KullaniciId, dto);
                if (sonuc.Basarili)
                {
                    TempData["Basari"] = "Randevunuz güncellendi ve tekrar hekim onayına gönderildi.";
                    return RedirectToAction(nameof(RandevuDetail), new { id = dto.RandevuId });
                }

                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            await SihirbazVerisiniYukleAsync(KullaniciId);
            ViewBag.Randevu = _mapper.Map<ResultRandevuDto>(mevcut);
            return View(dto);
        }

        // ================= İPTAL =================
        [HttpGet]
        public async Task<IActionResult> IptalRandevu(int id)
        {
            var randevu = await _randevuService.KullaniciRandevusuAsync(KullaniciId, id);
            if (randevu == null)
                return BulunamadiYonlendir();

            if (!RandevuBilgi.DegistirilebilirMi(randevu.Durum, randevu.BaslangicZamani))
            {
                TempData["Hata"] = "Bu randevu artık iptal edilemez.";
                return RedirectToAction(nameof(RandevuDetail), new { id });
            }

            return View(_mapper.Map<ResultRandevuDto>(randevu));
        }

        [HttpPost, ActionName("IptalRandevu")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalRandevuOnay(int id)
        {
            var sonuc = await _randevuService.RandevuIptalEtAsync(KullaniciId, id);

            if (sonuc.Basarili)
                TempData["Basari"] = "Randevunuz iptal edildi.";
            else
                TempData["Hata"] = sonuc.Hata;

            return RedirectToAction(nameof(RandevuDetail), new { id });
        }

        // ================= UYGUN SAATLER (AJAX) =================
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int veterinerId, int hizmetId, DateTime tarih, int? haricRandevuId)
        {
            // Hariç tutulacak randevu (güncelleme sırasında kendi saati) sadece kendi randevusuysa dikkate alınır
            if (haricRandevuId != null && await _randevuService.KullaniciRandevusuAsync(KullaniciId, haricRandevuId.Value) == null)
                haricRandevuId = null;

            var saatler = await _randevuService.UygunSaatleriGetirAsync(veterinerId, hizmetId, tarih, haricRandevuId);
            return Json(saatler.Select(s => s.ToString(@"hh\:mm")));
        }

        // ================= YARDIMCILAR =================
        private IActionResult BulunamadiYonlendir()
        {
            TempData["Hata"] = "Randevu bulunamadı.";
            return RedirectToAction(nameof(RandevuList));
        }

        private async Task SihirbazVerisiniYukleAsync(string kullaniciId)
        {
            ViewBag.Hayvanlar = await _context.EvcilHayvanlar
                .Where(x => x.AppUserId == kullaniciId)
                .OrderBy(x => x.Ad)
                .ToListAsync();

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .Include(v => v.Hizmetler)
                .Include(v => v.UzmanlikAlanlari)
                .Where(v => v.Musaitlikler.Any())
                .AsSplitQuery()
                .OrderBy(v => v.Ad)
                .ToListAsync();

            var hizmetIdleri = veterinerler.SelectMany(v => v.Hizmetler.Select(h => h.HizmetId)).Distinct().ToList();
            var hizmetler = await _context.Hizmetler
                .Where(h => hizmetIdleri.Contains(h.HizmetId))
                .OrderBy(h => h.Ad)
                .ToListAsync();

            var klinikIdleri = hizmetler.Select(h => h.KlinikId).Distinct().ToList();
            var klinikler = await _context.Klinikler
                .Where(k => klinikIdleri.Contains(k.KlinikId))
                .OrderBy(k => k.Ad)
                .ToListAsync();

            ViewBag.SihirbazVerisi = new
            {
                gunSayisi = 21,
                klinikler = klinikler.Select(k => new
                {
                    id = k.KlinikId,
                    ad = k.Ad,
                    adres = k.Adres,
                    saat = k.AcilisSaati.ToString(@"hh\:mm") + " – " + k.KapanisSaati.ToString(@"hh\:mm")
                }),
                hizmetler = hizmetler.Select(h => new
                {
                    id = h.HizmetId,
                    ad = h.Ad,
                    klinikId = h.KlinikId,
                    sure = h.SureDakika,
                    ucret = h.Ucret
                }),
                veterinerler = veterinerler.Select(v => new
                {
                    id = v.VeterinerId,
                    adSoyad = $"Vet. Hek. {v.Ad} {v.Soyad}",
                    klinikId = v.KlinikId,
                    hizmetIds = v.Hizmetler.Select(h => h.HizmetId),
                    uzmanliklar = v.UzmanlikAlanlari.Select(u => u.Ad),
                    gunler = v.Musaitlikler.Select(m => (int)m.Gun).Distinct()
                })
            };
        }
    }
}