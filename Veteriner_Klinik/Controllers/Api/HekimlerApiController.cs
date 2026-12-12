using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Dtos;
using Veteriner_Klinik.Services;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers.Api
{
    [ApiController]
    [Route("api/hekimler")]
    [Authorize]
    public class HekimlerApiController : ControllerBase
    {
        private readonly IRandevuService _randevuService;
        private readonly IHizmetService _hizmetService;
        private readonly AppDbContext _db;

        public HekimlerApiController(
            IRandevuService randevuService,
            IHizmetService hizmetService,
            AppDbContext db)
        {
            _randevuService = randevuService;
            _hizmetService = hizmetService;
            _db = db;
        }

        // GET: /api/hekimler/uygun?hizmetId=1&tarih=2026-12-15
        [HttpGet("uygun")]
        public async Task<IActionResult> UygunHekimler([FromQuery] int? hizmetId, [FromQuery] string? tarih)
        {
            // 1) Parametre ve tarih doğrulaması -> 400 Bad Request
            if (!hizmetId.HasValue || hizmetId.Value <= 0)
                return BadRequest(new { mesaj = "Geçerli bir hizmetId parametresi zorunludur." });

            if (string.IsNullOrWhiteSpace(tarih) ||
                !DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
            {
                return BadRequest(new { mesaj = "Tarih zorunludur ve yyyy-MM-dd biçiminde olmalıdır (Örn: 2026-12-15)." });
            }

            if (seciliTarih < DateOnly.FromDateTime(DateTime.Today))
                return BadRequest(new { mesaj = "Geçmiş bir tarih için uygunluk sorgulanamaz." });

            // 2) Hizmet var mı ve aktif mi? -> 404 Not Found
            if (!await _hizmetService.HizmetVarVeAktifMiAsync(hizmetId.Value))
                return NotFound(new { mesaj = "Belirtilen hizmet bulunamadı veya şu anda aktif değil." });

            // 3) Servis katmanından uygun slotları al (uygun saati olmayan hekimler zaten dönmez)
            var uygunSlotlar = await _randevuService.UygunSaatleriGetirAsync(hizmetId.Value, seciliTarih);

            if (uygunSlotlar.Count == 0)
                return Ok(new List<UygunHekimDto>());

            // Hekimlerin uzmanlık bilgisini tek sorguda sözlüğe al
            var hekimIds = uygunSlotlar.Select(s => s.VeterinerId).Distinct().ToList();
            var uzmanlikSozlugu = await _db.Veterinerler
                .Where(v => hekimIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => v.Uzmanlik);

            // 4) Hekime göre grupla ve DTO'ya dönüştür -> 200 OK
            var sonuc = uygunSlotlar
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
                .Select(g => new UygunHekimDto
                {
                    VeterinerId = g.Key.VeterinerId,
                    AdSoyad = g.Key.VeterinerAdSoyad,
                    Uzmanlik = uzmanlikSozlugu.GetValueOrDefault(g.Key.VeterinerId),
                    Saatler = g.Select(s => new UygunSaatDto
                    {
                        Baslangic = s.Baslangic.ToString("HH:mm", CultureInfo.InvariantCulture),
                        Bitis = s.Bitis.ToString("HH:mm", CultureInfo.InvariantCulture)
                    }).ToList()
                })
                .ToList();

            return Ok(sonuc);
        }
    }
}
