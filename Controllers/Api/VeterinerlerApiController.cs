using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.VeterinerDtos;
using VeterinerKlinigi.Entities;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/veterinerler")]
    [Produces("application/json")]
    public class VeterinerlerApiController : ControllerBase
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;

        public VeterinerlerApiController(VeterinerContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        /// <summary>
        /// Hekimleri listeler. Klinik, verdiği hizmet ve uzmanlık alanına göre filtrelenebilir;
        /// ad-soyadda arama yapılabilir. Filtreler birlikte kullanılabilir.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<ResultVeterinerDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Listele(
            [FromQuery] int? klinikId,
            [FromQuery] int? hizmetId,
            [FromQuery] int? uzmanlikId,
            [FromQuery] string? arama)
        {
            if (klinikId <= 0 || hizmetId <= 0 || uzmanlikId <= 0)
                return BadRequest(new { mesaj = "Filtre id değerleri pozitif sayı olmalıdır." });

            if (klinikId.HasValue && !await _context.Klinikler.AnyAsync(k => k.KlinikId == klinikId))
                return NotFound(new { mesaj = $"{klinikId} numaralı klinik bulunamadı." });

            if (hizmetId.HasValue && !await _context.Hizmetler.AnyAsync(h => h.HizmetId == hizmetId))
                return NotFound(new { mesaj = $"{hizmetId} numaralı hizmet bulunamadı." });

            // LINQ ile adım adım filtre
            IQueryable<Veteriner> sorgu = HekimSorgusu();

            if (klinikId.HasValue)
                sorgu = sorgu.Where(v => v.KlinikId == klinikId);

            if (hizmetId.HasValue)
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId));

            if (uzmanlikId.HasValue)
                sorgu = sorgu.Where(v => v.UzmanlikAlanlari.Any(u => u.UzmanlikAlaniId == uzmanlikId));

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var a = arama.Trim();
                sorgu = sorgu.Where(v => (v.Ad + " " + v.Soyad).Contains(a));
            }

            var hekimler = await sorgu.OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ToListAsync();
            return Ok(_mapper.Map<List<ResultVeterinerDto>>(hekimler));
        }

        /// <summary>Tek bir hekimi getirir.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResultVeterinerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Getir(int id)
        {
            var hekim = await HekimSorgusu().FirstOrDefaultAsync(v => v.VeterinerId == id);
            if (hekim == null)
                return NotFound(new { mesaj = $"{id} numaralı hekim bulunamadı." });

            return Ok(_mapper.Map<ResultVeterinerDto>(hekim));
        }

        private IQueryable<Veteriner> HekimSorgusu()
        {
            return _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.AppUser)
                .Include(v => v.Hizmetler)
                .Include(v => v.UzmanlikAlanlari)
                .AsSplitQuery()
                .AsNoTracking();
        }
    }
}