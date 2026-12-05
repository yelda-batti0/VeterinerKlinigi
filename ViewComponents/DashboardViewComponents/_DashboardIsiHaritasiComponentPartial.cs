using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardIsiHaritasiComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardIsiHaritasiComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var zamanlar = await _context.Randevular
                .Where(r => r.Durum != RandevuDurum.IptalEdildi && r.Durum != RandevuDurum.Reddedildi)
                .Select(r => r.BaslangicZamani)
                .ToListAsync();

            // Saat aralığı: kliniklerin en erken açılış - en geç kapanış saati
            var saatler = await _context.Klinikler.Select(k => new { k.AcilisSaati, k.KapanisSaati }).ToListAsync();
            int ilkSaat = saatler.Any() ? saatler.Min(s => s.AcilisSaati.Hours) : 8;
            int sonSaat = saatler.Any() ? saatler.Max(s => s.KapanisSaati.Minutes > 0 ? s.KapanisSaati.Hours : s.KapanisSaati.Hours - 1) : 19;
            if (zamanlar.Any())
            {
                ilkSaat = Math.Min(ilkSaat, zamanlar.Min(z => z.Hour));
                sonSaat = Math.Max(sonSaat, zamanlar.Max(z => z.Hour));
            }
            ilkSaat = Math.Clamp(ilkSaat, 0, 23);
            sonSaat = Math.Clamp(sonSaat, ilkSaat, 23);

            int saatSayisi = sonSaat - ilkSaat + 1;
            var matris = new int[7][];
            for (int i = 0; i < 7; i++) matris[i] = new int[saatSayisi];

            foreach (var z in zamanlar)
            {
                int gun = ((int)z.DayOfWeek + 6) % 7;   // Pazartesi = 0
                int saat = z.Hour - ilkSaat;
                if (saat >= 0 && saat < saatSayisi) matris[gun][saat]++;
            }

            int enBuyuk = matris.SelectMany(x => x).DefaultIfEmpty(0).Max();

            ViewBag.Matris = matris;
            ViewBag.IlkSaat = ilkSaat;
            ViewBag.SaatSayisi = saatSayisi;
            ViewBag.EnBuyuk = enBuyuk;
            ViewBag.Toplam = zamanlar.Count;

            return View();
        }
    }
}