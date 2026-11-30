using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    public class DefaultController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        // Tüm hizmetler sayfası
        public IActionResult Hizmetler()
        {
            return View();
        }

        // Tüm klinikler sayfası
        public IActionResult Klinikler()
        {
            return View();
        }

        // Tüm veteriner hekimler sayfası
        public IActionResult Veterinerler()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}