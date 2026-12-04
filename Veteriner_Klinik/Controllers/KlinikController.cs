using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Admin")] //bu controller'a sadece Admin girebilir
    public class KlinikController : Controller
    {
        private readonly AppDbContext _db;

        public KlinikController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle()
        {
            // Tek klinik olduğu için tablodaki ilk (ve tek) kaydı getiriyoruz
            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (klinik == null) return NotFound();
            return View(klinik);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(Klinik model)
        {
            //kapanış ve açılış saatleri ile ilgili kontrol kısmı.
            if (model.KapanisSaati <= model.AcilisSaati)
                ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (!ModelState.IsValid) return View(model);

            //formdan gelen nesneyi doğrudan kaydetmek yerine veri tabanındaki kaydı bulup alanları güncelliyorum
            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (klinik == null) return NotFound();

            klinik.Ad = model.Ad;
            klinik.Adres = model.Adres;
            klinik.Telefon = model.Telefon;
            klinik.AcilisSaati = model.AcilisSaati;
            klinik.KapanisSaati = model.KapanisSaati;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(Duzenle));
        }
    }
}
