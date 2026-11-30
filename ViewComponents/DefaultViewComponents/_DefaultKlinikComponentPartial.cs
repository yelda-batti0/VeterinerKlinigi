using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.KlinikDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DefaultViewComponents
{
    public class _DefaultKlinikComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public _DefaultKlinikComponentPartial(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // tumu = false -> ana sayfa (6 klinik), tumu = true -> tüm klinikler sayfası
        public async Task<IViewComponentResult> InvokeAsync(bool tumu = false)
        {
            IQueryable<Klinik> sorgu = _context.Klinikler
                .Include(x => x.Hizmetler)
                .Include(x => x.Veterinerler)
                .AsSplitQuery();

            if (tumu)
            {
                sorgu = sorgu.OrderBy(x => x.Ad);
            }
            else
            {
                // Ana sayfada en çok hekimi olan klinikler öne çıksın
                sorgu = sorgu
                    .OrderByDescending(x => x.Veterinerler.Count)
                    .ThenBy(x => x.Ad)
                    .Take(6);
            }

            var klinikler = await sorgu.ToListAsync();

            ViewBag.Tumu = tumu;
            ViewBag.Toplam = await _context.Klinikler.CountAsync();

            return View(_mapper.Map<List<ResultKlinikDto>>(klinikler));
        }
    }
}