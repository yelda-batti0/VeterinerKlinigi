using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardHizmetComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardHizmetComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Aynı ad farklı kliniklerde de olabilir: ada göre topla
            var liste = await _context.Randevular
                .Where(r => r.Durum != RandevuDurum.IptalEdildi && r.Durum != RandevuDurum.Reddedildi)
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new { Ad = g.Key, Sayi = g.Count() })
                .OrderByDescending(x => x.Sayi)
                .Take(6)
                .ToListAsync();

            ViewBag.Toplam = liste.Sum(x => x.Sayi);
            ViewBag.Veri = JsonSerializer.Serialize(new
            {
                seri = "Randevu",
                etiketler = liste.Select(x => x.Ad),
                degerler = liste.Select(x => x.Sayi)
            });

            return View();
        }
    }
}