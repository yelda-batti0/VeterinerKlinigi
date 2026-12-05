using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardKpiComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;

        public _DashboardKpiComponentPartial(VeterinerContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            var buAyBas = new DateTime(bugun.Year, bugun.Month, 1);
            var gecenAyBas = buAyBas.AddMonths(-1);
            var sonrakiAyBas = buAyBas.AddMonths(1);

            // İptal ve reddedilenler sayılmaz
            var aktif = _context.Randevular.Where(r => r.Durum != RandevuDurum.IptalEdildi && r.Durum != RandevuDurum.Reddedildi);

            ViewBag.BuAyRandevu = await aktif.CountAsync(r => r.BaslangicZamani >= buAyBas && r.BaslangicZamani < sonrakiAyBas);
            ViewBag.GecenAyRandevu = await aktif.CountAsync(r => r.BaslangicZamani >= gecenAyBas && r.BaslangicZamani < buAyBas);
            ViewBag.BugunRandevu = await aktif.CountAsync(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin);

            ViewBag.Bekleyen = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurum.Bekliyor && r.BaslangicZamani > DateTime.Now);

            var tamamlanan = _context.Randevular.Where(r => r.Durum == RandevuDurum.Tamamlandi);
            ViewBag.BuAyCiro = await tamamlanan.Where(r => r.BaslangicZamani >= buAyBas && r.BaslangicZamani < sonrakiAyBas).SumAsync(r => (decimal?)r.Ucret) ?? 0m;
            ViewBag.GecenAyCiro = await tamamlanan.Where(r => r.BaslangicZamani >= gecenAyBas && r.BaslangicZamani < buAyBas).SumAsync(r => (decimal?)r.Ucret) ?? 0m;

            var uyeRolId = await _context.Roles.Where(r => r.Name == Roller.Uye).Select(r => r.Id).FirstOrDefaultAsync();
            ViewBag.UyeSayisi = uyeRolId == null ? 0 : await _context.UserRoles.CountAsync(ur => ur.RoleId == uyeRolId);
            ViewBag.HayvanSayisi = await _context.EvcilHayvanlar.CountAsync();

            return View();
        }
    }
}