using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Entities;
using VeterinerKlinigi.Mcp;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = Roller.Uye)]
    public class McpErisimController : Controller
    {
        private readonly UserManager<AppUser> _userManager;

        public McpErisimController(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var kullanici = await _userManager.GetUserAsync(User);
            if (kullanici == null)
                return RedirectToAction("Login", "Hesap");

            ViewBag.TokenVar = !string.IsNullOrEmpty(kullanici.McpTokenHash);
            ViewBag.Olusturma = kullanici.McpTokenOlusturma;
            ViewBag.YeniToken = TempData["YeniToken"] as string;   // yalnızca oluşturulduğu anda bir kez gösterilir
            ViewBag.McpAdres = $"{Request.Scheme}://{Request.Host}/mcp";

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TokenOlustur()
        {
            var kullanici = await _userManager.GetUserAsync(User);
            if (kullanici == null)
                return RedirectToAction("Login", "Hesap");

            var token = McpTokenHandler.YeniTokenUret();
            kullanici.McpTokenHash = McpTokenHandler.Hashle(token);   // veritabanına yalnızca hash yazılır
            kullanici.McpTokenOlusturma = DateTime.Now;
            await _userManager.UpdateAsync(kullanici);

            TempData["YeniToken"] = token;
            TempData["Basari"] = "Yeni erişim anahtarınız oluşturuldu. Eski anahtar artık geçersiz.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TokenIptal()
        {
            var kullanici = await _userManager.GetUserAsync(User);
            if (kullanici == null)
                return RedirectToAction("Login", "Hesap");

            kullanici.McpTokenHash = null;
            kullanici.McpTokenOlusturma = null;
            await _userManager.UpdateAsync(kullanici);

            TempData["Basari"] = "Erişim anahtarınız iptal edildi.";
            return RedirectToAction(nameof(Index));
        }
    }
}