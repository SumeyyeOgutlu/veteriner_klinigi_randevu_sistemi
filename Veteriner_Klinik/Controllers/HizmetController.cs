using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Admin")]// adminin yetkisi var.
    public class HizmetController : Controller
    {
       
        private readonly AppDbContext _db;

        public HizmetController(AppDbContext db)
        {
            _db = db;
        }

        //crud'daki read kısmı. veritabanındaki hşzmetler tablosunda önce aktif olan hizmetleri listeler.
        public async Task<IActionResult> Index()
        {
            var liste = await _db.Hizmetler
                .OrderByDescending(h => h.Aktif)
                .ThenBy(h => h.HizmetAdi)
                .ToListAsync();
            return View(liste);
        }
        //create kısmı.
        [HttpGet]
        public IActionResult Create() => View(new Hizmet());//yeni hizmeti oluşturur

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("HizmetAdi,Sure,Ucret")] Hizmet model)
        {
            // Aynı adda hizmet zaten var mı?
            if (await _db.Hizmetler.AnyAsync(h => h.HizmetAdi.ToLower() == model.HizmetAdi.ToLower()))
                ModelState.AddModelError(nameof(model.HizmetAdi), "Bu adla bir hizmet zaten kayıtlı.");

            if (!ModelState.IsValid) return View(model);

            model.Aktif = true;
            _db.Hizmetler.Add(model);//hizmet eklenir. 
            await _db.SaveChangesAsync();//SaveChangesAsync ile ramde bakleyen tüm ekleme, sşlme gibi işlemler tek seferde veri tabanına kalıcı olarak kaydedilir.

            TempData["Basarili"] = "Hizmet eklendi.";
            return RedirectToAction(nameof(Index));
        }
        //update kısmı
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,HizmetAdi,Sure,Ucret,Aktif")] Hizmet model)//Bind formdan hangi alanların
        {                                                                     //alınacağını kısıtlar. hata oluşmasını önlemek amacıyla kullanıldı
            if (id != model.Id) return NotFound();

            //kendisi hariç aynı adda başka hizmet var mı diye kontrol eder. varsa uyarı mesajı gönderir.
            if (await _db.Hizmetler.AnyAsync(h => h.Id != model.Id && h.HizmetAdi.ToLower() == model.HizmetAdi.ToLower()))
                ModelState.AddModelError(nameof(model.HizmetAdi), "Bu isimle kayıtlı hizmet mevcuttur.");

            if (!ModelState.IsValid) return View(model);

            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            hizmet.HizmetAdi = model.HizmetAdi;
            hizmet.Sure = model.Sure;
            hizmet.Ucret = model.Ucret;
            hizmet.Aktif = model.Aktif;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = "Hizmet güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        //delete kısmı. fakat burada kayıtlar kalıcı olarak silinmiyor, padif duruma alınıyor. bu sayede ciro gibi işlemlerde aksaklık olmuyor
        [HttpPost]//silme kısmı post ile yapılıyor. güvenlik açısından ve sayfa yenilenirse tkrardan silme işlemini yapmayı önlemek amacıyla
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pasifle(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            hizmet.Aktif = false;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"\"{hizmet.HizmetAdi}\" pasife alındı.";//RedirectToAction sonrası bildirim mesajı taşıma işini
            return RedirectToAction(nameof(Index));             //TempData yapar.
        }

        //pasif hizmeti tekrar aktif yapma ksımı
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Aktifle(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            hizmet.Aktif = true;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"\"{hizmet.HizmetAdi}\" tekrar aktif edildi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
