using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.HizmetDtos;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/hizmetler")]
    [Produces("application/json")]
    public class HizmetlerApiController : ControllerBase
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public HizmetlerApiController(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        /// <summary>Hizmetleri listeler. Kliniğe göre filtrelenebilir, adda arama yapılabilir.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<ResultHizmetDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Listele([FromQuery] int? klinikId, [FromQuery] string? arama)
        {
            if (klinikId.HasValue)
            {
                if (klinikId <= 0)
                    return BadRequest(new { mesaj = "klinikId pozitif bir sayı olmalıdır." });
                if (!await _context.Klinikler.AnyAsync(k => k.KlinikId == klinikId))
                    return NotFound(new { mesaj = $"{klinikId} numaralı klinik bulunamadı." });
            }

            var sorgu = _context.Hizmetler
                .Include(h => h.Klinik)
                .Include(h => h.Veterinerler)
                .AsSplitQuery()
                .AsNoTracking()
                .AsQueryable();

            if (klinikId.HasValue)
                sorgu = sorgu.Where(h => h.KlinikId == klinikId);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var a = arama.Trim();
                sorgu = sorgu.Where(h => h.Ad.Contains(a));
            }

            var hizmetler = await sorgu.OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.Ad).ToListAsync();
            return Ok(_mapper.Map<List<ResultHizmetDto>>(hizmetler));
        }

        /// <summary>Tek bir hizmeti getirir.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResultHizmetDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Getir(int id)
        {
            var hizmet = await _context.Hizmetler
                .Include(h => h.Klinik)
                .Include(h => h.Veterinerler)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.HizmetId == id);

            if (hizmet == null)
                return NotFound(new { mesaj = $"{id} numaralı hizmet bulunamadı." });

            return Ok(_mapper.Map<ResultHizmetDto>(hizmet));
        }
    }
}