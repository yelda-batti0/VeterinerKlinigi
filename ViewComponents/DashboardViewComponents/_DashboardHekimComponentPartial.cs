using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardHekimComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardHekimComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var liste = await _context.Randevular
                .Where(r => r.Durum == RandevuDurum.Onaylandi || r.Durum == RandevuDurum.Tamamlandi)
                .GroupBy(r => new { r.VeterinerId, r.Veteriner!.Ad, r.Veteriner.Soyad, KlinikAd = r.Veteriner.Klinik!.Ad })
                .Select(g => new
                {
                    g.Key.Ad,
                    g.Key.Soyad,
                    g.Key.KlinikAd,
                    Sayi = g.Count(),
                    Tamamlanan = g.Count(r => r.Durum == RandevuDurum.Tamamlandi)
                })
                .OrderByDescending(x => x.Sayi)
                .Take(5)
                .ToListAsync();

            ViewBag.Hekimler = liste
                .Select(x => (AdSoyad: $"{x.Ad} {x.Soyad}", Klinik: x.KlinikAd, Sayi: x.Sayi, Tamamlanan: x.Tamamlanan))
                .ToList();

            return View();
        }
    }
}