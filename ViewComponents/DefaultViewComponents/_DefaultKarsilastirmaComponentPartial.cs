using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.ViewComponents.DefaultViewComponents
{
    // Ana sayfa: "VetKlinik ile / Geleneksel yöntemlerle" karşılaştırma bölümü
    public class _DefaultKarsilastirmaComponentPartial : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}