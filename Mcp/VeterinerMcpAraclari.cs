using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Context;
using VeterinerKlinigi.Dtos.RandevuDtos;
using VeterinerKlinigi.Entities;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpAraclari
    {
        private readonly VeterinerContext _context;
        private readonly IRandevuService _randevuService;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHttpContextAccessor _http;
        private readonly IMapper _mapper;

        private static readonly JsonSerializerOptions JsonAyar = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // Türkçe karakterler bozulmasın
        };

        public VeterinerMcpAraclari(VeterinerContext context, IRandevuService randevuService,
            UserManager<AppUser> userManager, IHttpContextAccessor http, IMapper mapper)
        {
            _context = context;
            _randevuService = randevuService;
            _userManager = userManager;
            _http = http;
            _mapper = mapper;
        }

        // Token'ı doğrulanan kullanıcının id'si (yetkisiz istek buraya hiç ulaşmaz)
        private string KullaniciId => _userManager.GetUserId(_http.HttpContext!.User)!;

        // =====================================================================
        [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
        [Description("Giriş yapan kullanıcının kayıtlı evcil hayvanlarını listeler. Randevu oluşturmadan önce evcilHayvanId değerini öğrenmek için kullan.")]
        public async Task<string> Hayvanlarim()
        {
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.AppUserId == KullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            if (!hayvanlar.Any())
                return "Kayıtlı evcil hayvanınız yok. Önce web sitesinden hayvan eklemelisiniz.";

            return Json(hayvanlar.Select(h => new
            {
                evcilHayvanId = h.EvcilHayvanId,
                ad = h.Ad,
                tur = h.Tur,
                irk = h.Irk,
                yas = HayvanBilgi.Yas(h.DogumTarihi)
            }));
        }

        // =====================================================================
        [McpServerTool(Name = "hekim_ara", ReadOnly = true)]
        [Description("Randevu alınabilecek veteriner hekimleri ve verdikleri hizmetleri listeler. Klinik adı veya hizmet adıyla (örn. 'aşı', 'muayene') filtrelenebilir. veterinerId ve hizmetId değerlerini buradan al.")]
        public async Task<string> HekimAra(
            [Description("Klinik adının bir kısmı (isteğe bağlı)")] string? klinik = null,
            [Description("Hizmet adının bir kısmı (isteğe bağlı)")] string? hizmet = null)
        {
            var sorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Where(v => v.Musaitlikler.Any())   // yalnızca çalışma saati tanımlı (randevu verilebilir) hekimler
                .AsSplitQuery()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(klinik))
                sorgu = sorgu.Where(v => v.Klinik!.Ad.Contains(klinik.Trim()));

            if (!string.IsNullOrWhiteSpace(hizmet))
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Ad.Contains(hizmet.Trim())));

            var hekimler = await sorgu.OrderBy(v => v.Klinik!.Ad).ThenBy(v => v.Ad).Take(20).ToListAsync();

            if (!hekimler.Any())
                return "Bu kriterlere uyan hekim bulunamadı.";

            return Json(hekimler.Select(v => new
            {
                veterinerId = v.VeterinerId,
                hekim = $"Vet. Hek. {v.Ad} {v.Soyad}",
                klinik = v.Klinik?.Ad,
                hizmetler = v.Hizmetler
                    .Where(h => string.IsNullOrWhiteSpace(hizmet) || h.Ad.Contains(hizmet.Trim(), StringComparison.OrdinalIgnoreCase))
                    .Select(h => new { hizmetId = h.HizmetId, ad = h.Ad })
            }));
        }

        // =====================================================================
        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Belirli bir hekim, hizmet ve gün için boş randevu saatlerini döndürür. Randevu oluşturmadan önce mutlaka çağır.")]
        public async Task<string> UygunSaatler(
            [Description("Hekim id (hekim_ara aracından)")] int veterinerId,
            [Description("Hizmet id (hekim_ara aracından)")] int hizmetId,
            [Description("Tarih, yyyy-MM-dd biçiminde (örn. 2026-12-10)")] string tarih)
        {
            if (!TarihCoz(tarih, out var gun))
                return "Hata: Tarih yyyy-MM-dd biçiminde olmalıdır.";
            if (gun < DateTime.Today)
                return "Hata: Geçmiş bir tarih için uygun saat sorgulanamaz.";

            var hekim = await _context.Veterinerler.Include(v => v.Klinik).FirstOrDefaultAsync(v => v.VeterinerId == veterinerId);
            if (hekim == null)
                return "Hata: Hekim bulunamadı.";

            var saatler = await _randevuService.UygunSaatleriGetirAsync(veterinerId, hizmetId, gun);

            return Json(new
            {
                hekim = $"Vet. Hek. {hekim.Ad} {hekim.Soyad}",
                klinik = hekim.Klinik?.Ad,
                tarih = gun.ToString("yyyy-MM-dd dddd", new CultureInfo("tr-TR")),
                uygunSaatSayisi = saatler.Count,
                saatler = saatler.Select(s => s.ToString(@"hh\:mm")),
                not = saatler.Any() ? null : "Bu gün için boş saat yok; başka bir gün deneyin."
            });
        }

        // =====================================================================
        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Kullanıcının hayvanlarının aşı geçmişini ve yaklaşan / gecikmiş aşı dozlarını döndürür. Tek bir hayvan için evcilHayvanId verilebilir.")]
        public async Task<string> AsiTakvimi(
            [Description("Yalnızca bu hayvanın takvimi (isteğe bağlı)")] int? evcilHayvanId = null)
        {
            var bugun = DateTime.Today;

            var sorgu = _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .Where(h => h.AppUserId == KullaniciId);   // yalnızca kendi hayvanları

            if (evcilHayvanId.HasValue)
                sorgu = sorgu.Where(h => h.EvcilHayvanId == evcilHayvanId);

            var hayvanlar = await sorgu.OrderBy(h => h.Ad).ToListAsync();

            if (!hayvanlar.Any())
                return evcilHayvanId.HasValue ? "Hata: Bu evcil hayvan bulunamadı." : "Kayıtlı evcil hayvanınız yok.";

            return Json(hayvanlar.Select(h => new
            {
                evcilHayvanId = h.EvcilHayvanId,
                hayvan = h.Ad,
                tur = h.Tur,
                yaklasanVeGecikmisDozlar = h.AsiKayitlari
                    .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date <= bugun.AddDays(60))
                    .OrderBy(a => a.SonrakiDozTarihi)
                    .Select(a => new
                    {
                        asi = a.AsiAdi,
                        tarih = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                        durum = a.SonrakiDozTarihi.Value.Date < bugun
                            ? $"GECİKMİŞ ({(bugun - a.SonrakiDozTarihi.Value.Date).Days} gün)"
                            : $"{(a.SonrakiDozTarihi.Value.Date - bugun).Days} gün kaldı"
                    }),
                asiGecmisi = h.AsiKayitlari
                    .OrderByDescending(a => a.YapilmaTarihi)
                    .Select(a => new
                    {
                        asi = a.AsiAdi,
                        yapilma = a.YapilmaTarihi.ToString("yyyy-MM-dd"),
                        sonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd")
                    })
            }));
        }

        // =====================================================================
        [McpServerTool(Name = "randevularim", ReadOnly = true)]
        [Description("Kullanıcının randevularını listeler. Varsayılan olarak yalnızca yaklaşan (bekleyen/onaylı) randevuları getirir.")]
        public async Task<string> Randevularim(
            [Description("true: yalnızca yaklaşan randevular, false: tüm geçmiş dahil")] bool sadeceYaklasan = true)
        {
            var randevular = _mapper.Map<List<ResultRandevuDto>>(await _randevuService.KullaniciRandevulariAsync(KullaniciId));

            if (sadeceYaklasan)
                randevular = randevular
                    .Where(r => r.BaslangicZamani >= DateTime.Now &&
                                (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi))
                    .OrderBy(r => r.BaslangicZamani)
                    .ToList();
            else
                randevular = randevular.OrderByDescending(r => r.BaslangicZamani).Take(30).ToList();

            if (!randevular.Any())
                return sadeceYaklasan ? "Yaklaşan randevunuz yok." : "Hiç randevunuz yok.";

            return Json(randevular.Select(RandevuOzeti));
        }

        // =====================================================================
        [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
        [Description("Kullanıcının hayvanı için yeni randevu oluşturur (VERİ YAZAR). Önce hayvanlarim, hekim_ara ve uygun_saatler araçlarıyla geçerli değerleri bul; saati uygun_saatler sonucundan seç. Oluşturulan randevu hekim onayı bekler.")]
        public async Task<string> RandevuOlustur(
            [Description("Kullanıcının evcil hayvan id'si (hayvanlarim aracından)")] int evcilHayvanId,
            [Description("Hekim id")] int veterinerId,
            [Description("Hizmet id")] int hizmetId,
            [Description("Tarih, yyyy-MM-dd")] string tarih,
            [Description("Saat, HH:mm (örn. 10:30)")] string saat)
        {
            if (!TarihCoz(tarih, out var gun))
                return "Hata: Tarih yyyy-MM-dd biçiminde olmalıdır.";
            if (!TimeSpan.TryParseExact(saat, @"hh\:mm", CultureInfo.InvariantCulture, out var saatDegeri))
                return "Hata: Saat HH:mm biçiminde olmalıdır.";

            var dto = new CreateRandevuDto
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                Tarih = gun,
                Saat = saatDegeri
            };

            // MVC ve API ile aynı servis: sahiplik, çalışma saati ve çakışma kontrolleri burada yapılır
            var sonuc = await _randevuService.RandevuOlusturAsync(KullaniciId, dto);
            if (!sonuc.Basarili)
                return "Randevu oluşturulamadı: " + sonuc.Hata;

            var randevu = await _randevuService.KullaniciRandevusuAsync(KullaniciId, sonuc.Veri!.RandevuId);
            return "Randevu oluşturuldu ve hekim onayına gönderildi.\n" +
                   Json(RandevuOzeti(_mapper.Map<ResultRandevuDto>(randevu ?? sonuc.Veri)));
        }

        // ---------------- Yardımcılar ----------------
        private static object RandevuOzeti(ResultRandevuDto r) => new
        {
            randevuId = r.RandevuId,
            tarih = r.BaslangicZamani.ToString("yyyy-MM-dd dddd HH:mm", new CultureInfo("tr-TR")),
            bitis = r.BitisZamani.ToString("HH:mm"),
            durum = RandevuBilgi.Metin(r.Durum),
            hayvan = r.EvcilHayvanAd,
            hizmet = r.HizmetAd,
            hekim = r.VeterinerAdSoyad,
            klinik = r.KlinikAd,
            ucret = r.Ucret,
            muayeneNotu = r.MuayeneNotu
        };

        private static bool TarihCoz(string metin, out DateTime tarih) =>
            DateTime.TryParseExact(metin, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih);

        private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonAyar);
    }
}