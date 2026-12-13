using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Veteriner_Klinik.Services;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers.Api
{

    [ApiController]
    [Route("api/hayvanlar")]
    [Authorize]
    public class HayvanlarApiController : ControllerBase
    {
        private readonly IAsiService _asiService;

        public HayvanlarApiController(IAsiService asiService)
        {
            _asiService = asiService;
        }

        // GET: /api/hayvanlar/5/asilar
        [HttpGet("{id:int}/asilar")]
        public async Task<IActionResult> Asilar(int id)
        {
            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            bool adminMi = User.IsInRole("Admin");
            bool veterinerMi = User.IsInRole("Veteriner");

            var sonuc = await _asiService.HayvanAsiGecmisiGetirAsync(id, kullaniciId, adminMi, veterinerMi);

            if (sonuc == null)
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });

            return Ok(sonuc);
        }
    }
}
