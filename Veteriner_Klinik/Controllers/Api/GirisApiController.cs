using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Veteriner_Klinik.Models;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers.Api
{
    [ApiController]
    [Route("api/giris")]
    public class GirisApiController : ControllerBase
    {
        private readonly SignInManager<ApplicationUser> _signInManager;

        public GirisApiController(SignInManager<ApplicationUser> signInManager)
        {
            _signInManager = signInManager;
        }

        public class GirisIstegi
        {
            public string Email { get; set; } = "";
            public string Sifre { get; set; } = "";
        }

        [HttpPost]
        public async Task<IActionResult> GirisYap([FromBody] GirisIstegi istek)
        {
            if (string.IsNullOrWhiteSpace(istek.Email) || string.IsNullOrWhiteSpace(istek.Sifre))
                return BadRequest(new { mesaj = "E-posta ve şifre zorunludur." });

            // ASP.NET Core Identity'nin standart Bearer token yanıtı üretmesini sağlar
            _signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;

            var sonuc = await _signInManager.PasswordSignInAsync(
                istek.Email.Trim(),
                istek.Sifre,
                isPersistent: false,
                lockoutOnFailure: false);

            if (!sonuc.Succeeded)
                return Unauthorized(new { mesaj = "E-posta veya şifre hatalı." });

            // SignInManager token JSON yanıtını doğrudan HttpContext.Response içine yazar
            return new EmptyResult();
        }
    }
}
