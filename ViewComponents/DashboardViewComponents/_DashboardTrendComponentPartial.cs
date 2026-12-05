using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardTrendComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardTrendComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var bugun = DateTime.Today;
            var bas = bugun.AddDays(-29);
            var son = bugun.AddDays(1);

            var gunluk = await _context.Randevular
                .Where(r => r.BaslangicZamani >= bas && r.BaslangicZamani < son && r.Durum != RandevuDurum.IptalEdildi)
                .GroupBy(r => r.BaslangicZamani.Date)
                .Select(g => new { Gun = g.Key, Sayi = g.Count() })
                .ToDictionaryAsync(x => x.Gun, x => x.Sayi);

            // Randevu olmayan günler de 0 olarak gösterilir
            var gunler = Enumerable.Range(0, 30).Select(i => bas.AddDays(i)).ToList();
            var degerler = gunler.Select(g => gunluk.TryGetValue(g, out var s) ? s : 0).ToList();

            ViewBag.Toplam = degerler.Sum();
            ViewBag.Ortalama = degerler.Average();
            ViewBag.Veri = JsonSerializer.Serialize(new
            {
                seri = "Randevu",
                etiketler = gunler.Select(g => g.ToString("d MMM")),
                degerler
            });

            return View();
        }
    }
}