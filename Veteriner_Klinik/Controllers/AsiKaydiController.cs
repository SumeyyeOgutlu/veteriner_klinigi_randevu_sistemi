using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Uye")]//aşı kaydına uye girebilir sadece
    public class AsiKaydiController : Controller
    {
        //aşı kaydını üye sadece görebilir. aşı kaydı ekle, sil, güncelle veteriner yapacak.
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AsiKaydiController(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // Giriş yapan üyenin Id'si
        private string KullaniciId => _userManager.GetUserId(User)!;

        // read kısmı: üyenin hayvanlarının aşıları (isteğe bağlı olarak tek hayvana filtrelenir)
        public async Task<IActionResult> Index(int? hayvanId)
        {
            // Sahiplik filtresi: yalnızca hayvanı bu üyeye ait aşı kayıtları gelir
            var sorgu = _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan!.SahipId == KullaniciId);

            if (hayvanId.HasValue)
                sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId.Value);

            var liste = await sorgu.OrderByDescending(a => a.YapilmaTarihi).ToListAsync();

            // Filtre listesinde yalnızca üyenin kendi hayvanları görünür
            var hayvanlar = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == KullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", hayvanId);

            return View(liste);
        }
    }
}


