using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardTurComponentPartial : ViewComponent
    {
        // Renk körlüğü testinden geçmiş, sabit sıralı renkler (en fazla 6 + "Diğer")
        private static readonly string[] Renkler = { "#0d9488", "#f47230", "#257de0", "#f2a600", "#ee7fac", "#6a4ce2" };
        private const string DigerRengi = "#94a3b8";

        private readonly VeterinerContext _context;

        public _DashboardTurComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var turler = await _context.EvcilHayvanlar
                .GroupBy(h => h.Tur)
                .Select(g => new { Tur = g.Key, Sayi = g.Count() })
                .OrderByDescending(x => x.Sayi)
                .ToListAsync();

            // İlk 5 tür ayrı, kalanlar "Diğer" diliminde
            var dilimler = turler.Take(5)
                .Select((t, i) => (Ad: t.Tur, Sayi: t.Sayi, Renk: Renkler[i]))
                .ToList();

            int diger = turler.Skip(5).Sum(t => t.Sayi);
            if (diger > 0)
                dilimler.Add((Ad: "Diğer", Sayi: diger, Renk: DigerRengi));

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