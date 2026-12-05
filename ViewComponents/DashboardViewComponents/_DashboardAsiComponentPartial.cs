using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardAsiComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardAsiComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var bugun = DateTime.Today;
            var son = bugun.AddDays(30);

            var asilar = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan).ThenInclude(h => h!.AppUser)
                .Where(a => a.SonrakiDozTarihi >= bugun && a.SonrakiDozTarihi <= son)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Take(6)
                .ToListAsync();

            // Gecikmiş: sonraki doz tarihi geçmiş ve aynı aşı sonradan tekrar yapılmamış
            ViewBag.Gecikmis = await _context.AsiKayitlari.CountAsync(a =>
                a.SonrakiDozTarihi < bugun &&
                !_context.AsiKayitlari.Any(b => b.EvcilHayvanId == a.EvcilHayvanId
                                             && b.AsiAdi == a.AsiAdi
                                             && b.YapilmaTarihi > a.YapilmaTarihi));

            return View(asilar);
        }
    }
}