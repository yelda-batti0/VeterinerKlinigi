using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardDurumComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardDurumComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var sayilar = await _context.Randevular
                .GroupBy(r => r.Durum)
                .Select(g => new { Durum = g.Key, Sayi = g.Count() })
                .ToDictionaryAsync(x => x.Durum, x => x.Sayi);

            // Durum renkleri listedeki etiketlerle aynı
            var sira = new (RandevuDurum Durum, string Renk, string Ikon)[]
            {
                (RandevuDurum.Bekliyor, "#f59e0b", "bi-hourglass-split"),
                (RandevuDurum.Onaylandi, "#16a34a", "bi-check-circle"),
                (RandevuDurum.Tamamlandi, "#0284c7", "bi-clipboard2-check"),
                (RandevuDurum.Reddedildi, "#dc2626", "bi-x-circle"),
                (RandevuDurum.IptalEdildi, "#94a3b8", "bi-slash-circle")
            };

            var dilimler = sira
                .Select(s => (Ad: RandevuBilgi.Metin(s.Durum), Sayi: sayilar.GetValueOrDefault(s.Durum), Renk: s.Renk, Ikon: s.Ikon))
                .ToList();

            ViewBag.Dilimler = dilimler;
            ViewBag.Toplam = dilimler.Sum(d => d.Sayi);
            ViewBag.Veri = JsonSerializer.Serialize(new
            {
                etiketler = dilimler.Select(d => d.Ad),
                degerler = dilimler.Select(d => d.Sayi),
                renkler = dilimler.Select(d => d.Renk)
            });

            return View();
        }
    }
}