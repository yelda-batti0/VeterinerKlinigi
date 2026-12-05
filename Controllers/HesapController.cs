using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.HesapDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public HesapController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // ---------- GİRİŞ ----------
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // Zaten giriş yapmışsa giriş sayfasını göstermeye gerek yok
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Default");

            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto loginDto, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return View(loginDto);

            var kullanici = await _userManager.FindByEmailAsync(loginDto.Email);
            if (kullanici == null)
            {
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(loginDto);
            }

            var sonuc = await _signInManager.PasswordSignInAsync(kullanici, loginDto.Sifre, loginDto.BeniHatirla, lockoutOnFailure: false);
            if (!sonuc.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(loginDto);
            }

            // Kişi giriş yapmadan önce bir sayfaya gitmeye çalıştıysa oraya geri dön
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return await RoleGoreYonlendir(kullanici);
        }

        // ---------- KAYIT ----------
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Default");

            return View(new RegisterDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto registerDto)
        {
            if (await _userManager.FindByEmailAsync(registerDto.Email) != null)
                ModelState.AddModelError(nameof(registerDto.Email), "Bu e-posta adresiyle kayıtlı bir hesap zaten var.");

            if (!ModelState.IsValid)
                return View(registerDto);

            var kullanici = new AppUser
            {
                UserName = registerDto.Email,
                Email = registerDto.Email,
                EmailConfirmed = true,
                PhoneNumber = registerDto.Telefon,
                Ad = registerDto.Ad.Trim(),
                Soyad = registerDto.Soyad.Trim()
            };

            var sonuc = await _userManager.CreateAsync(kullanici, registerDto.Sifre);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);

                return View(registerDto);
            }

            // Kayıt olan herkes "Uye" (hayvan sahibi) rolünü alır
            await _userManager.AddToRoleAsync(kullanici, Roller.Uye);

            // Kayıttan sonra otomatik giriş
            await _signInManager.SignInAsync(kullanici, isPersistent: false);

            TempData["Basari"] = $"Hoş geldiniz {kullanici.Ad}! İlk dostunuzu ekleyerek başlayın.";
            return RedirectToAction("EvcilHayvanList", "EvcilHayvan");
        }

        // ---------- ÇIKIŞ ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            TempData["Basari"] = "Çıkış yapıldı.";
            return RedirectToAction("Index", "Default");
        }

        // Giriş yapan kişiyi rolüne göre ilgili sayfaya gönderir
        private async Task<IActionResult> RoleGoreYonlendir(AppUser kullanici)
        {
            if (await _userManager.IsInRoleAsync(kullanici, Roller.Admin))
                return RedirectToAction("Index", "Dashboard");

            TempData["Basari"] = $"Hoş geldiniz {kullanici.Ad}!";

            if (await _userManager.IsInRoleAsync(kullanici, Roller.Veteriner))
                return RedirectToAction("Index", "VeterinerPanel");

            if (await _userManager.IsInRoleAsync(kullanici, Roller.Uye))
                return RedirectToAction("EvcilHayvanList", "EvcilHayvan");

            return RedirectToAction("Index", "Default");
        }
    }
}