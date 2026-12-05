using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.ViewComponents.DashboardViewComponents
{
    public class _DashboardBekleyenComponentPartial : ViewComponent
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public _DashboardBekleyenComponentPartial(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var simdi = DateTime.Now;
            var sorgu = _context.Randevular.Where(r => r.Durum == RandevuDurum.Bekliyor && r.BaslangicZamani > simdi);

            ViewBag.ToplamBekleyen = await sorgu.CountAsync();

            var randevular = await sorgu
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.AppUser)
                .Include(r => r.Hizmet).ThenInclude(h => h!.Klinik)
                .Include(r => r.Veteriner)
                .AsSplitQuery()
                .OrderBy(r => r.BaslangicZamani)
                .Take(5)
                .ToListAsync();

            return View(_mapper.Map<List<ResultRandevuDto>>(randevular));
        }
    }
}