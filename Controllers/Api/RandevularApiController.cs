using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Entities;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/randevular")]
    [Produces("application/json")]
    [Authorize]
    public class RandevularApiController : ControllerBase
    {
        private readonly VeterinerContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevularApiController(VeterinerContext context, IMapper mapper,
            UserManager<AppUser> userManager, IRandevuService randevuService)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        // =====================================================================
        // UYGUN SAATLER (herkese açık)
        // =====================================================================

        /// <summary>Seçilen hekim, hizmet ve gün için boş randevu saatlerini döndürür.</summary>
        [HttpGet("uygun-saatler")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UygunSaatler([FromQuery] int veterinerId, [FromQuery] int hizmetId, [FromQuery] DateTime tarih)
        {
            if (veterinerId <= 0 || hizmetId <= 0)
                return BadRequest(new { mesaj = "veterinerId ve hizmetId zorunludur." });

            if (tarih.Date < DateTime.Today)
                return BadRequest(new { mesaj = "Geçmiş bir tarih için uygun saat sorgulanamaz." });

            if (!await _context.Veterinerler.AnyAsync(v => v.VeterinerId == veterinerId))
                return NotFound(new { mesaj = $"{veterinerId} numaralı hekim bulunamadı." });

            if (!await _context.Hizmetler.AnyAsync(h => h.HizmetId == hizmetId))
                return NotFound(new { mesaj = $"{hizmetId} numaralı hizmet bulunamadı." });

            var saatler = await _randevuService.UygunSaatleriGetirAsync(veterinerId, hizmetId, tarih.Date);

            return Ok(new
            {
                veterinerId,
                hizmetId,
                tarih = tarih.ToString("yyyy-MM-dd"),
                adet = saatler.Count,
                saatler = saatler.Select(s => s.ToString(@"hh\:mm"))
            });
        }

        // =====================================================================
        // LİSTE (LINQ filtreleme, rol bazlı)
        // =====================================================================

        /// <summary>
        /// Randevuları filtreleyerek listeler. Üye yalnızca kendi hayvanlarının, hekim yalnızca kendi
        /// randevularını görür; admin tümünü görür ve klinik/hekim filtresi kullanabilir.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(RandevuSayfaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Listele([FromQuery] RandevuFiltreDto filtre)
        {
            if (filtre.Baslangic.HasValue && filtre.Bitis.HasValue && filtre.Baslangic > filtre.Bitis)
                return BadRequest(new { mesaj = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });

            if (filtre.Sayfa < 1)
                return BadRequest(new { mesaj = "Sayfa numarası 1 veya daha büyük olmalıdır." });

            // ---- Üye: kendi randevuları üzerinde LINQ ----
            if (User.IsInRole(Roller.Uye) && !User.IsInRole(Roller.Admin))
                return Ok(await UyeListesiAsync(filtre));

            // ---- Hekim: yalnızca kendisi ----
            if (User.IsInRole(Roller.Veteriner) && !User.IsInRole(Roller.Admin))
            {
                var hekimId = await GirisYapanHekimIdAsync();
                if (hekimId == null)
                    return NotFound(new { mesaj = "Hesabınıza bağlı bir veteriner kaydı bulunamadı." });

                filtre.VeterinerId = hekimId;
                filtre.KlinikId = null;
            }
            else if (!User.IsInRole(Roller.Admin))
            {
                return Forbid();
            }

            // ---- Admin / Hekim: servisteki LINQ filtre metodu (MVC ile aynı) ----
            var sonuc = await _randevuService.RandevulariFiltreleAsync(filtre);

            return Ok(new RandevuSayfaDto
            {
                Toplam = sonuc.Toplam,
                Sayfa = sonuc.Sayfa,
                SayfaBoyutu = filtre.SayfaBoyutu,
                SayfaSayisi = sonuc.SayfaSayisi,
                DurumSayilari = sonuc.DurumSayilari.ToDictionary(d => d.Key.ToString(), d => d.Value),
                Kayitlar = _mapper.Map<List<ResultRandevuDto>>(sonuc.Kayitlar)
            });
        }

        // =====================================================================
        // DETAY
        // =====================================================================

        /// <summary>Tek bir randevuyu getirir. Kullanıcı yalnızca yetkili olduğu randevuyu görebilir.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResultRandevuDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Getir(int id)
        {
            var randevu = await YetkiliRandevuAsync(id);
            if (randevu == null)
                return NotFound(new { mesaj = $"{id} numaralı randevu bulunamadı." });

            return Ok(_mapper.Map<ResultRandevuDto>(randevu));
        }

        // =====================================================================
        // OLUŞTUR (üye)
        // =====================================================================

        /// <summary>Giriş yapan üye adına yeni randevu oluşturur. Randevu "Bekliyor" durumunda başlar.</summary>
        [HttpPost]
        [Authorize(Roles = Roller.Uye)]
        [ProducesResponseType(typeof(ResultRandevuDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Olustur([FromBody] CreateRandevuDto dto)
        {
            // Model doğrulaması [ApiController] tarafından otomatik yapılır (hatalıysa 400)
            var kullaniciId = _userManager.GetUserId(User)!;

            var sonuc = await _randevuService.RandevuOlusturAsync(kullaniciId, dto);
            if (!sonuc.Basarili)
                return BadRequest(new { mesaj = sonuc.Hata });

            var olusan = await _randevuService.KullaniciRandevusuAsync(kullaniciId, sonuc.Veri!.RandevuId);
            var cevap = _mapper.Map<ResultRandevuDto>(olusan ?? sonuc.Veri);

            return CreatedAtAction(nameof(Getir), new { id = cevap.RandevuId }, cevap);
        }

        // =====================================================================
        // GÜNCELLE (üye)
        // =====================================================================

        /// <summary>Üyenin kendi randevusunu günceller. Randevu tekrar onaya düşer.</summary>
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roller.Uye)]
        [ProducesResponseType(typeof(ResultRandevuDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Guncelle(int id, [FromBody] UpdateRandevuDto dto)
        {
            if (dto.RandevuId != 0 && dto.RandevuId != id)
                return BadRequest(new { mesaj = "Adresteki id ile gövdedeki RandevuId uyuşmuyor." });
            dto.RandevuId = id;

            var kullaniciId = _userManager.GetUserId(User)!;
            if (await _randevuService.KullaniciRandevusuAsync(kullaniciId, id) == null)
                return NotFound(new { mesaj = $"{id} numaralı randevu bulunamadı." });

            var sonuc = await _randevuService.RandevuGuncelleAsync(kullaniciId, dto);
            if (!sonuc.Basarili)
                return BadRequest(new { mesaj = sonuc.Hata });

            var guncel = await _randevuService.KullaniciRandevusuAsync(kullaniciId, id);
            return Ok(_mapper.Map<ResultRandevuDto>(guncel ?? sonuc.Veri));
        }

        // =====================================================================
        // İPTAL (üye)
        // =====================================================================

        /// <summary>Üyenin kendi randevusunu iptal eder.</summary>
        [HttpPost("{id:int}/iptal")]
        [Authorize(Roles = Roller.Uye)]
        [ProducesResponseType(typeof(ResultRandevuDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> IptalEt(int id)
        {
            var kullaniciId = _userManager.GetUserId(User)!;
            if (await _randevuService.KullaniciRandevusuAsync(kullaniciId, id) == null)
                return NotFound(new { mesaj = $"{id} numaralı randevu bulunamadı." });

            var sonuc = await _randevuService.RandevuIptalEtAsync(kullaniciId, id);
            if (!sonuc.Basarili)
                return BadRequest(new { mesaj = sonuc.Hata });

            var guncel = await _randevuService.KullaniciRandevusuAsync(kullaniciId, id);
            return Ok(_mapper.Map<ResultRandevuDto>(guncel ?? sonuc.Veri));
        }

        // =====================================================================
        // ONAYLA / REDDET (admin, veteriner)
        // =====================================================================

        /// <summary>Randevuyu onaylar. Hekim yalnızca kendi randevusunu onaylayabilir.</summary>
        [HttpPost("{id:int}/onayla")]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ProducesResponseType(typeof(ResultRandevuDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> Onayla(int id) => DurumDegistirAsync(id, RandevuDurum.Onaylandi);

        /// <summary>Randevuyu reddeder. Hekim yalnızca kendi randevusunu reddedebilir.</summary>
        [HttpPost("{id:int}/reddet")]
        [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
        [ProducesResponseType(typeof(ResultRandevuDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public Task<IActionResult> Reddet(int id) => DurumDegistirAsync(id, RandevuDurum.Reddedildi);

        // =====================================================================
        // YARDIMCILAR
        // =====================================================================

        private async Task<IActionResult> DurumDegistirAsync(int id, RandevuDurum yeniDurum)
        {
            var randevu = await YetkiliRandevuAsync(id);
            if (randevu == null)
                return NotFound(new { mesaj = $"{id} numaralı randevu bulunamadı." });

            int? hekimId = User.IsInRole(Roller.Admin) ? null : await GirisYapanHekimIdAsync();

            var sonuc = await _randevuService.DurumGuncelleAsync(id, yeniDurum, hekimId);
            if (!sonuc.Basarili)
                return BadRequest(new { mesaj = sonuc.Hata });

            var guncel = await _randevuService.RandevuGetirAsync(id);
            return Ok(_mapper.Map<ResultRandevuDto>(guncel ?? sonuc.Veri));
        }

        // Kullanıcının rolüne göre görmeye yetkili olduğu randevuyu döndürür, yoksa null
        private async Task<Randevu?> YetkiliRandevuAsync(int id)
        {
            if (User.IsInRole(Roller.Admin))
                return await _randevuService.RandevuGetirAsync(id);

            if (User.IsInRole(Roller.Veteriner))
            {
                var hekimId = await GirisYapanHekimIdAsync();
                var randevu = await _randevuService.RandevuGetirAsync(id);
                return randevu != null && randevu.VeterinerId == hekimId ? randevu : null;
            }

            if (User.IsInRole(Roller.Uye))
                return await _randevuService.KullaniciRandevusuAsync(_userManager.GetUserId(User)!, id);

            return null;
        }

        private async Task<int?> GirisYapanHekimIdAsync()
        {
            var kullaniciId = _userManager.GetUserId(User);
            return await _context.Veterinerler
                .Where(v => v.AppUserId == kullaniciId)
                .Select(v => (int?)v.VeterinerId)
                .FirstOrDefaultAsync();
        }

        // Üyenin kendi randevuları üzerinde LINQ ile filtre, sıralama ve sayfalama
        private async Task<RandevuSayfaDto> UyeListesiAsync(RandevuFiltreDto f)
        {
            var kullaniciId = _userManager.GetUserId(User)!;
            var tumu = _mapper.Map<List<ResultRandevuDto>>(await _randevuService.KullaniciRandevulariAsync(kullaniciId));

            IEnumerable<ResultRandevuDto> sorgu = tumu;

            if (f.Baslangic.HasValue)
                sorgu = sorgu.Where(r => r.BaslangicZamani >= f.Baslangic.Value.Date);

            if (f.Bitis.HasValue)
                sorgu = sorgu.Where(r => r.BaslangicZamani < f.Bitis.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(f.Arama))
            {
                var a = f.Arama.Trim();
                sorgu = sorgu.Where(r =>
                    (r.EvcilHayvanAd ?? "").Contains(a, StringComparison.OrdinalIgnoreCase) ||
                    (r.HizmetAd ?? "").Contains(a, StringComparison.OrdinalIgnoreCase) ||
                    (r.VeterinerAdSoyad ?? "").Contains(a, StringComparison.OrdinalIgnoreCase) ||
                    (r.KlinikAd ?? "").Contains(a, StringComparison.OrdinalIgnoreCase));
            }

            var filtreli = sorgu.ToList();

            // Durum sayıları, durum filtresinden önceki listeye göre hesaplanır (sekme sayıları gibi)
            var durumSayilari = filtreli
                .GroupBy(r => r.Durum)
                .ToDictionary(g => g.Key.ToString(), g => g.Count());

            if (f.Durum.HasValue)
                filtreli = filtreli.Where(r => r.Durum == f.Durum.Value).ToList();

            filtreli = f.Siralama == "eski"
                ? filtreli.OrderBy(r => r.BaslangicZamani).ToList()
                : filtreli.OrderByDescending(r => r.BaslangicZamani).ToList();

            int boyut = Math.Clamp(f.SayfaBoyutu, 5, 100);
            int sayfaSayisi = Math.Max(1, (int)Math.Ceiling(filtreli.Count / (double)boyut));
            int sayfa = Math.Min(f.Sayfa, sayfaSayisi);

            return new RandevuSayfaDto
            {
                Toplam = filtreli.Count,
                Sayfa = sayfa,
                SayfaBoyutu = boyut,
                SayfaSayisi = sayfaSayisi,
                DurumSayilari = durumSayilari,
                Kayitlar = filtreli.Skip((sayfa - 1) * boyut).Take(boyut).ToList()
            };
        }
    }
}