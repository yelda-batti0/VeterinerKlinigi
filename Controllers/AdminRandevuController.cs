using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Entities;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Admin)]
    public class AdminRandevuController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;
        private readonly IRandevuService _randevuService;

        public AdminRandevuController(VeterinerContext context, IMapper mapper, IRandevuService randevuService)
        {
            _context = context;
            _mapper = mapper;
            _randevuService = randevuService;
        }

        // ================= LİSTE (filtre + sayfalama) =================
        public async Task<IActionResult> RandevuList([FromQuery] RandevuFiltreDto filtre)
        {
            var sonuc = await _randevuService.RandevulariFiltreleAsync(filtre);

            ViewBag.Filtre = filtre;
            ViewBag.DurumSayilari = sonuc.DurumSayilari;
            ViewBag.Toplam = sonuc.Toplam;
            ViewBag.Sayfa = sonuc.Sayfa;
            ViewBag.SayfaSayisi = sonuc.SayfaSayisi;

            // Üst istatistikler (filtreden bağımsız)
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            ViewBag.ToplamRandevu = await _context.Randevular.CountAsync();
            ViewBag.BekleyenSayi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurum.Bekliyor && r.BaslangicZamani > DateTime.Now);
            ViewBag.BugunSayi = await _context.Randevular.CountAsync(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin
                && (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi || r.Durum == RandevuDurum.Tamamlandi));
            ViewBag.Ciro = await _context.Randevular.Where(r => r.Durum == RandevuDurum.Tamamlandi).SumAsync(r => (decimal?)r.Ucret) ?? 0;

            // Filtre seçim kutuları
            ViewBag.Klinikler = await _context.Klinikler
                .OrderBy(k => k.Ad)
                .Select(k => new SelectListItem { Value = k.KlinikId.ToString(), Text = k.Ad })
                .ToListAsync();
            ViewBag.Veterinerler = await _context.Veterinerler
                .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
                .Select(v => new SelectListItem { Value = v.VeterinerId.ToString(), Text = v.Ad + " " + v.Soyad + " (" + v.Klinik!.Ad + ")" })
                .ToListAsync();

            return View(_mapper.Map<List<ResultRandevuDto>>(sonuc.Kayitlar));
        }

        // ================= DETAY =================
        public async Task<IActionResult> RandevuDetail(int id)
        {
            var randevu = await _randevuService.RandevuGetirAsync(id);
            if (randevu == null)
                return BulunamadiYonlendir();

            return View(_mapper.Map<ResultRandevuDto>(randevu));
        }

        // ================= ONAYLA / REDDET =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id, string? donus)
        {
            var sonuc = await _randevuService.DurumGuncelleAsync(id, RandevuDurum.Onaylandi);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? $"Randevu #{id} onaylandı." : sonuc.Hata;
            return GeriDon(donus, id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id, string? donus)
        {
            var sonuc = await _randevuService.DurumGuncelleAsync(id, RandevuDurum.Reddedildi);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? $"Randevu #{id} reddedildi." : sonuc.Hata;
            return GeriDon(donus, id);
        }

        // ================= DÜZENLE =================
        [HttpGet]
        public async Task<IActionResult> UpdateRandevu(int id)
        {
            var randevu = await _randevuService.RandevuGetirAsync(id);
            if (randevu == null)
                return BulunamadiYonlendir();

            if (!RandevuBilgi.DegistirilebilirMi(randevu.Durum, randevu.BaslangicZamani))
            {
                TempData["Hata"] = "Bu randevu artık düzenlenemez (tamamlanmış, reddedilmiş, iptal edilmiş ya da saati geçmiş).";
                return RedirectToAction(nameof(RandevuDetail), new { id });
            }

            await DuzenlemeVerisiniYukleAsync(randevu);
            return View(_mapper.Map<UpdateRandevuDto>(randevu));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRandevu(UpdateRandevuDto dto)
        {
            var randevu = await _randevuService.RandevuGetirAsync(dto.RandevuId);
            if (randevu == null)
                return BulunamadiYonlendir();

            if (ModelState.IsValid)
            {
                var sonuc = await _randevuService.RandevuGuncelleYoneticiAsync(dto);
                if (sonuc.Basarili)
                {
                    TempData["Basari"] = $"Randevu #{dto.RandevuId} güncellendi.";
                    return RedirectToAction(nameof(RandevuDetail), new { id = dto.RandevuId });
                }
                ModelState.AddModelError(string.Empty, sonuc.Hata!);
            }

            await DuzenlemeVerisiniYukleAsync(randevu);
            return View(dto);
        }

        // ================= SİL =================
        [HttpGet]
        public async Task<IActionResult> DeleteRandevu(int id)
        {
            var randevu = await _randevuService.RandevuGetirAsync(id);
            if (randevu == null)
                return BulunamadiYonlendir();

            return View(_mapper.Map<ResultRandevuDto>(randevu));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRandevu(DeleteRandevuDto dto)
        {
            var sonuc = await _randevuService.RandevuSilAsync(dto.RandevuId);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? $"Randevu #{dto.RandevuId} silindi." : sonuc.Hata;
            return RedirectToAction(nameof(RandevuList));
        }

        // ================= UYGUN SAATLER (AJAX) =================
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int veterinerId, int hizmetId, DateTime tarih, int? haricRandevuId)
        {
            var saatler = await _randevuService.UygunSaatleriGetirAsync(veterinerId, hizmetId, tarih, haricRandevuId);
            return Json(saatler.Select(s => s.ToString(@"hh\:mm")));
        }

        // ================= YARDIMCILAR =================
        private IActionResult BulunamadiYonlendir()
        {
            TempData["Hata"] = "Randevu bulunamadı.";
            return RedirectToAction(nameof(RandevuList));
        }

        // Liste sayfasından gelindiyse filtreler korunarak geri dönülür
        private IActionResult GeriDon(string? donus, int id)
        {
            if (!string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus))
                return LocalRedirect(donus);
            return RedirectToAction(nameof(RandevuDetail), new { id });
        }

        private static readonly string[] GunKisa = { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };

        // Düzenleme ekranı: randevunun kliniğindeki hizmetler ve müsait hekimler
        private async Task DuzenlemeVerisiniYukleAsync(Randevu randevu)
        {
            var klinikId = randevu.Hizmet!.KlinikId;

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.Musaitlikler)
                .Where(v => v.KlinikId == klinikId && v.Musaitlikler.Any())
                .AsSplitQuery()
                .OrderBy(v => v.Ad)
                .ToListAsync();

            var hizmetIdleri = veterinerler.SelectMany(v => v.Hizmetler.Select(h => h.HizmetId)).Distinct().ToList();

            ViewBag.Hizmetler = await _context.Hizmetler
                .Where(h => h.KlinikId == klinikId && hizmetIdleri.Contains(h.HizmetId))
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.DuzenlemeVerisi = new
            {
                veterinerler = veterinerler.Select(v => new
                {
                    id = v.VeterinerId,
                    adSoyad = $"Vet. Hek. {v.Ad} {v.Soyad}",
                    hizmetIds = v.Hizmetler.Select(h => h.HizmetId),
                    gunMetni = string.Join(", ", v.Musaitlikler
                        .Select(m => m.Gun).Distinct()
                        .OrderBy(g => ((int)g + 6) % 7)
                        .Select(g => GunKisa[(int)g]))
                })
            };

            ViewBag.Randevu = _mapper.Map<ResultRandevuDto>(randevu);
        }
    }
}