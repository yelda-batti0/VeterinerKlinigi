using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.HizmetDtos;

namespace VeterinerKlinigi.ViewComponents.DefaultViewComponents
{
    public class _DefaultHizmetComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public _DefaultHizmetComponentPartial(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // Hizmetler ada göre gruplandığı için 6'ya sınırlama görünümde yapılıyor
        public async Task<IViewComponentResult> InvokeAsync(bool tumu = false)
        {
            var hizmetler = await _context.Hizmetler
                .Include(x => x.Klinik)
                .OrderBy(x => x.Ad)
                .ToListAsync();

            ViewBag.Tumu = tumu;

            return View(_mapper.Map<List<ResultHizmetDto>>(hizmetler));
        }
    }
}