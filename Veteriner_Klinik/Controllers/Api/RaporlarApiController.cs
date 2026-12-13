using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Veteriner_Klinik.Services;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers.Api
{
    [ApiController]
    [Route("api/raporlar")]
    [Authorize(Roles = "Admin")]
    public class RaporlarApiController : ControllerBase
    {
        private readonly IRaporService _raporService;

        public RaporlarApiController(IRaporService raporService)
        {
            _raporService = raporService;
        }

        // GET: /api/raporlar/hizmet-ozet?baslangic=2026-12-01&bitis=2026-12-31
        [HttpGet("hizmet-ozet")]
        public async Task<IActionResult> HizmetOzet([FromQuery] string? baslangic, [FromQuery] string? bitis)
        {
            DateTime? basTarih = null;
            DateTime? bitTarih = null;

            if (!string.IsNullOrWhiteSpace(baslangic))
            {
                if (!DateTime.TryParseExact(baslangic, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBas))
                    return BadRequest(new { mesaj = "Başlangıç tarihi yyyy-MM-dd biçiminde olmalıdır." });

                basTarih = parsedBas;
            }

            if (!string.IsNullOrWhiteSpace(bitis))
            {
                if (!DateTime.TryParseExact(bitis, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedBit))
                    return BadRequest(new { mesaj = "Bitiş tarihi yyyy-MM-dd biçiminde olmalıdır." });

                bitTarih = parsedBit;
            }

            if (basTarih.HasValue && bitTarih.HasValue && bitTarih.Value.Date < basTarih.Value.Date)
                return BadRequest(new { mesaj = "Bitiş tarihi başlangıç tarihinden önce olamaz." });

            var rapor = await _raporService.HizmetCiroRaporuGetirAsync(basTarih, bitTarih);
            return Ok(rapor);
        }
    }
}
