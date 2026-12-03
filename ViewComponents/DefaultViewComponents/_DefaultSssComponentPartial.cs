using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.ViewComponents.DefaultViewComponents
{
    public class _DefaultSssComponentPartial : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}