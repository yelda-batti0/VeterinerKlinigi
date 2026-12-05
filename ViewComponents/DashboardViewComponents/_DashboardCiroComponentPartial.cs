using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardCiroComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardCiroComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var bugun = DateTime.Today;
            var buAyBas = new DateTime(bugun.Year, bugun.Month, 1);
            var bas = buAyBas.AddMonths(-5);
            var son = buAyBas.AddMonths(1);

            var aylik = await _context.Randevular
                .Where(r => r.Durum == RandevuDurum.Tamamlandi && r.BaslangicZamani >= bas && r.BaslangicZamani < son)
                .GroupBy(r => new { r.BaslangicZamani.Year, r.BaslangicZamani.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Toplam = g.Sum(r => r.Ucret) })
                .ToListAsync();

            var aylar = Enumerable.Range(0, 6).Select(i => bas.AddMonths(i)).ToList();
            var degerler = aylar
                .Select(a => aylik.FirstOrDefault(x => x.Year == a.Year && x.Month == a.Month)?.Toplam ?? 0m)
                .ToList();

            ViewBag.Toplam = degerler.Sum();
            ViewBag.Veri = JsonSerializer.Serialize(new
            {
                seri = "Ciro",
                birim = "₺",
                renk = "#257de0",
                hoverRenk = "#1b64be",
                etiketler = aylar.Select(a => a.ToString("MMM yy")),
                degerler
            });

            return View();
        }
    }
}