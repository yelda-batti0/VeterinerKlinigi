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
    [Authorize(Roles = Roller.Veteriner)]
    public class VeterinerPanelController : Controller
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;
        private readonly IRandevuService _randevuService;

        public VeterinerPanelController(VeterinerContext context, IMapper mapper,
            UserManager<AppUser> userManager, IRandevuService randevuService)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        // ================= PANEL =================
        public async Task<IActionResult> Index()
        {
            var hekim = await GirisYapanHekimAsync();
            if (hekim == null)
                return HekimKaydiYok();

            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            var simdi = DateTime.Now;
            var ayBas = new DateTime(bugun.Year, bugun.Month, 1);

            // Bugünün programı (iptal ve reddedilenler hariç)
            var bugunku = await HekimRandevulari(hekim.VeterinerId)
                .Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin
                         && (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi || r.Durum == RandevuDurum.Tamamlandi))
                .OrderBy(r => r.BaslangicZamani)
                .ToListAsync();

            // En yakın tarihli 5 bekleyen randevu
            var bekleyenler = await HekimRandevulari(hekim.VeterinerId)
                .Where(r => r.Durum == RandevuDurum.Bekliyor && r.BaslangicZamani > simdi)
                .OrderBy(r => r.BaslangicZamani)
                .Take(5)
                .ToListAsync();

            var benim = _context.Randevular.Where(r => r.VeterinerId == hekim.VeterinerId);
            ViewBag.BekleyenSayi = await benim.CountAsync(r => r.Durum == RandevuDurum.Bekliyor && r.BaslangicZamani > simdi);
            ViewBag.HaftaOnayli = await benim.CountAsync(r => r.Durum == RandevuDurum.Onaylandi && r.BaslangicZamani > simdi && r.BaslangicZamani < bugun.AddDays(8));
            ViewBag.AyTamamlanan = await benim.CountAsync(r => r.Durum == RandevuDurum.Tamamlandi && r.BaslangicZamani >= ayBas);

            ViewBag.Hekim = hekim;
            ViewBag.Bekleyenler = _mapper.Map<List<ResultRandevuDto>>(bekleyenler);

            return View(_mapper.Map<List<ResultRandevuDto>>(bugunku));
        }

        // ================= RANDEVULARIM =================
        public async Task<IActionResult> RandevuList([FromQuery] RandevuFiltreDto filtre)
        {
            var hekim = await GirisYapanHekimAsync();
            if (hekim == null)
                return HekimKaydiYok();

            // Hekim yalnızca kendi randevularını görür (adres çubuğundan değiştirilemez)
            filtre.VeterinerId = hekim.VeterinerId;
            filtre.KlinikId = null;
            filtre.SayfaBoyutu = 10;

            var sonuc = await _randevuService.RandevulariFiltreleAsync(filtre);

            ViewBag.Filtre = filtre;
            ViewBag.DurumSayilari = sonuc.DurumSayilari;
            ViewBag.Toplam = sonuc.Toplam;
            ViewBag.Sayfa = sonuc.Sayfa;
            ViewBag.SayfaSayisi = sonuc.SayfaSayisi;

            return View(_mapper.Map<List<ResultRandevuDto>>(sonuc.Kayitlar));
        }

        // ================= DETAY =================
        public async Task<IActionResult> RandevuDetail(int id)
        {
            var hekim = await GirisYapanHekimAsync();
            if (hekim == null)
                return HekimKaydiYok();

            var randevu = await _randevuService.RandevuGetirAsync(id);
            if (randevu == null || randevu.VeterinerId != hekim.VeterinerId)
            {
                TempData["Hata"] = "Randevu bulunamadı.";
                return RedirectToAction(nameof(RandevuList));
            }

            // Hayvanın aşı geçmişi ve önceki muayeneleri (hekim muayene öncesi görebilsin)
            ViewBag.Hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h => h.EvcilHayvanId == randevu.EvcilHayvanId);

            ViewBag.GecmisMuayeneler = await _context.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvanId == randevu.EvcilHayvanId
                         && r.RandevuId != id
                         && r.Durum == RandevuDurum.Tamamlandi)
                .OrderByDescending(r => r.BaslangicZamani)
                .Take(5)
                .ToListAsync();

            return View(_mapper.Map<ResultRandevuDto>(randevu));
        }

        // ================= ONAYLA / REDDET =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id, string? donus)
        {
            var hekim = await GirisYapanHekimAsync();
            if (hekim == null)
                return HekimKaydiYok();

            var sonuc = await _randevuService.DurumGuncelleAsync(id, RandevuDurum.Onaylandi, hekim.VeterinerId);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? "Randevu onaylandı." : sonuc.Hata;
            return GeriDon(donus, id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id, string? donus)
        {
            var hekim = await GirisYapanHekimAsync();
            if (hekim == null)
                return HekimKaydiYok();

            var sonuc = await _randevuService.DurumGuncelleAsync(id, RandevuDurum.Reddedildi, hekim.VeterinerId);
            TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Basarili ? "Randevu reddedildi." : sonuc.Hata;
            return GeriDon(donus, id);
        }

        // ================= MUAYENEYİ TAMAMLA =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneTamamla(MuayeneNotuDto dto)
        {
            var hekim = await GirisYapanHekimAsync();
            if (hekim == null)
                return HekimKaydiYok();

            if (!ModelState.IsValid)
            {
                TempData["Hata"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                                   ?? "Muayene notu geçersiz.";
                return RedirectToAction(nameof(RandevuDetail), new { id = dto.RandevuId });
            }

            var oncekiDurum = await _context.Randevular
                .Where(r => r.RandevuId == dto.RandevuId)
                .Select(r => r.Durum)
                .FirstOrDefaultAsync();

            var sonuc = await _randevuService.MuayeneTamamlaAsync(hekim.VeterinerId, dto);
            if (sonuc.Basarili)
                TempData["Basari"] = oncekiDurum == RandevuDurum.Tamamlandi ? "Muayene notu güncellendi." : "Muayene tamamlandı ve not kaydedildi.";
            else
                TempData["Hata"] = sonuc.Hata;

            return RedirectToAction(nameof(RandevuDetail), new { id = dto.RandevuId });
        }

        // ================= YARDIMCILAR =================
        private async Task<Veteriner?> GirisYapanHekimAsync()
        {
            var kullaniciId = _userManager.GetUserId(User);
            return await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.AppUserId == kullaniciId);
        }

        private IActionResult HekimKaydiYok()
        {
            TempData["Hata"] = "Hesabınıza bağlı bir veteriner kaydı bulunamadı.";
            return RedirectToAction("Index", "Default");
        }

        private IQueryable<Randevu> HekimRandevulari(int veterinerId)
        {
            return _context.Randevular
                .Where(r => r.VeterinerId == veterinerId)
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.AppUser)
                .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)
                .Include(r => r.Veteriner)
                .AsSplitQuery();
        }

        private IActionResult GeriDon(string? donus, int id)
        {
            if (!string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus))
                return LocalRedirect(donus);
            return RedirectToAction(nameof(RandevuDetail), new { id });
        }
    }
}