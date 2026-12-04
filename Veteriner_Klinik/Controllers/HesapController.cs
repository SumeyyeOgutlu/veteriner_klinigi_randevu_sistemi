using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.ViewModels;


namespace Veteriner_Klinik.Controllers
{
    public class HesapController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;//kullanıcı bulma, rol kontrol etme gibi işlemlerini yapar.
        private readonly UserManager<ApplicationUser> _userManager;//şifre doğrulama, oturum kapatma işlemlerini yapar.
        private readonly AppDbContext _db;//identity dışındaki kendi tablolarıma erişmek için kullanıyorum.

        public HesapController(SignInManager<ApplicationUser> signInManager,
                         UserManager<ApplicationUser> userManager,
                         AppDbContext db)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _db = db;
        }
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;//kullanıcı giriş yapmadan yetki gerektiren sayfaya girmeye çalışırsa onu login sayfasına
            return View();                  //yönledirmeli. geldiği adresi de returnUrl de tutmalı ki giriş yaptıktan sonra tıkladığı sayfauya gitsin.
        }

        [HttpPost]
        [ValidateAntiForgeryToken]//formun gerçekten benim sitemden geldiğini doğrular. sahte istekleri engeller.
        public async Task<IActionResult> Login(LoginVM model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);//e-posta ya da kullanıcı adı yanlışsa direkt hata mesajı için model sınıdaki yere gönderir.

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError("", "E-posta veya şifre hatalı.");
                return View(model);
            }

            // Pasife alınmış hekim giriş yapamaz
            if (await _userManager.IsInRoleAsync(user, "Veteriner"))
            {
                bool pasif = await _db.Veterinerler.AnyAsync(v => v.UserId == user.Id && !v.Aktif);
                if (pasif)
                {       //!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
                    ModelState.AddModelError("", "Hesabınız pasif durumdadır. Giriş yapamazsınız.");//bu kısma daha sonra bak tekrardan
                    return View(model);
                }
            }

            var sonuc = await _signInManager.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, lockoutOnFailure: false);
            if (sonuc.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))//IsLocalUrl salgıranın giriş sayfasının sonuna sahte web sitesi 
                    return Redirect(returnUrl);             //koyup yanlış yönlendirme yapmasını önler. yani giriş sonrası yönlendirme sadece benim siteye olacak.
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()//çıkış yapma kısmı post olarak yazıldı çünkü adres çubuğuna çıkış sayfasının yazılıp
        {                                        //çıkış yapılmasını engellendi.
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
         
        public IActionResult AccessDenied() => View();
    }
}
