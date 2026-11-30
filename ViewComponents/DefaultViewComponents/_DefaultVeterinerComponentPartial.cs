using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.VeterinerDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DefaultViewComponents
{
    public class _DefaultVeterinerComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public _DefaultVeterinerComponentPartial(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // tumu = false -> ana sayfa (6 hekim), tumu = true -> tüm veterinerler sayfası
        public async Task<IViewComponentResult> InvokeAsync(bool tumu = false)
        {
            IQueryable<Veteriner> sorgu = _context.Veterinerler
                .Include(x => x.Klinik)
                .Include(x => x.UzmanlikAlanlari)
                .AsSplitQuery()
                .OrderBy(x => x.Ad)
                .ThenBy(x => x.Soyad);

            if (!tumu)
                sorgu = sorgu.Take(6);

            var veterinerler = await sorgu.ToListAsync();

            ViewBag.Tumu = tumu;
            ViewBag.Toplam = await _context.Veterinerler.CountAsync();

            return View(_mapper.Map<List<ResultVeterinerDto>>(veterinerler));
        }
    }
}