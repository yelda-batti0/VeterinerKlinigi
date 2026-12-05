using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.KlinikDtos;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/klinikler")]
    [Produces("application/json")]
    public class KliniklerApiController : ControllerBase
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public KliniklerApiController(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        /// <summary>Klinikleri listeler. Ad veya adreste arama yapılabilir.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<ResultKlinikDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Listele([FromQuery] string? arama)
        {
            var sorgu = _context.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .AsSplitQuery()
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var a = arama.Trim();
                sorgu = sorgu.Where(k => k.Ad.Contains(a) || (k.Adres ?? "").Contains(a));
            }

            var klinikler = await sorgu.OrderBy(k => k.Ad).ToListAsync();
            return Ok(_mapper.Map<List<ResultKlinikDto>>(klinikler));
        }

        /// <summary>Tek bir kliniği getirir.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResultKlinikDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Getir(int id)
        {
            var klinik = await _context.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.KlinikId == id);

            if (klinik == null)
                return NotFound(new { mesaj = $"{id} numaralı klinik bulunamadı." });

            return Ok(_mapper.Map<ResultKlinikDto>(klinik));
        }
    }
}