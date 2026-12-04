using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Admin")]//veteriner kısmında 
    public class VeterinerController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerController(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        //read kısmı. önce aktifler, sonra pasifler listelenir. descending azalan sırada listeler
        // hesaplanan AdSoyad alanı SQL'e çevrilemediği için sorgunun içinde kullanılmaz.
        public async Task<IActionResult> Index()
        {
            var liste = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.User)
                .OrderByDescending(v => v.Aktif)
                .ThenBy(v => v.Ad)
                .ThenBy(v => v.Soyad)
                .ToListAsync();
            return View(liste);
        }
        //formdaki hizmet kutucuklarını listeler. aktif hizmetler ve hekimin seçili olanları listeler.
        private async Task<List<HizmetSecenekVM>> HizmetSecenekleriGetir(List<int>? seciliIds = null)
        {
            seciliIds ??= new List<int>();
            var hizmetler = await _db.Hizmetler
                .Where(h => h.Aktif || seciliIds.Contains(h.Id))
                .OrderBy(h => h.HizmetAdi)
                .ToListAsync();

            return hizmetler
                .Select(h => new HizmetSecenekVM { Id = h.Id, Ad = h.HizmetAdi, Secili = seciliIds.Contains(h.Id) })
                .ToList();
        }
        //create kısmı
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new VeterinerFormVM { Hizmetler = await HizmetSecenekleriGetir() };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinerFormVM model)
        {
            if (!ModelState.IsValid) return View(model);

            // 1) Giriş hesabını oluştur
            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                EmailConfirmed = true,
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim()
            };

            var sonuc = await _userManager.CreateAsync(user, model.Password);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError("", hata.Description);
                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Veteriner");

            // 2) Hekim kaydını oluştur ve hesaba bağla
            var seciliIds = model.Hizmetler.Where(h => h.Secili).Select(h => h.Id).ToList();
            var hizmetler = await _db.Hizmetler.Where(h => h.Aktif && seciliIds.Contains(h.Id)).ToListAsync();

            var vet = new Veteriner
            {
                Ad = model.Ad.Trim(),
                Soyad = model.Soyad.Trim(),
                Uzmanlik = model.Uzmanlik,
                Aktif = true,
                UserId = user.Id,
                Hizmetler = hizmetler
            };

            try
            {
                _db.Veterinerler.Add(vet);
                await _db.SaveChangesAsync();
            }
            catch
            {
                // Hekim kaydı başarısız olursa yetim kalan giriş hesabını sil
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError("", "Hekim kaydedilemedi. Lütfen tekrar deneyin.");
                return View(model);
            }

            TempData["Basarili"] = "Veteriner hekim eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            var seciliIds = vet.Hizmetler.Select(h => h.Id).ToList();
            var vm = new VeterinerFormVM
            {
                Id = vet.Id,
                Ad = vet.Ad,
                Soyad = vet.Soyad,
                Uzmanlik = vet.Uzmanlik,
                Aktif = vet.Aktif,
                Email = vet.User?.Email ?? "",
                Hizmetler = await HizmetSecenekleriGetir(seciliIds)
            };
            return View(vm);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinerFormVM model)
        {
            if (id != model.Id) return NotFound();

            // Düzenlemede e-posta ve şifre alınmaz, bu alanların zorunluluğunu doğrulamadan çıkarıyoruz
            ModelState.Remove(nameof(model.Email));
            ModelState.Remove(nameof(model.Password));

            var vet = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.Email = vet.User?.Email ?? ""; // formda salt okunur gösterilen alan
                return View(model);
            }

            vet.Ad = model.Ad.Trim();
            vet.Soyad = model.Soyad.Trim();
            vet.Uzmanlik = model.Uzmanlik;
            vet.Aktif = model.Aktif;

            // Hizmet seçimlerini güncelle
            var seciliIds = model.Hizmetler.Where(h => h.Secili).Select(h => h.Id).ToList();
            var hizmetler = await _db.Hizmetler.Where(h => seciliIds.Contains(h.Id)).ToListAsync();
            vet.Hizmetler.Clear();
            foreach (var h in hizmetler) vet.Hizmetler.Add(h);

            // Giriş hesabındaki ad ve soyadı da eşitle
            if (vet.User != null)
            {
                vet.User.Ad = vet.Ad;
                vet.User.Soyad = vet.Soyad;
            }

            await _db.SaveChangesAsync();

            TempData["Basarili"] = "Veteriner hekim güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        // DELETE: kaydı silmez, pasife alır (geçmiş randevular ve ciro korunur)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pasifle(int id)
        {
            var vet = await _db.Veterinerler.FindAsync(id);
            if (vet == null) return NotFound();

            vet.Aktif = false;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"{vet.AdSoyad} pasife alındı. Yeni randevu alamaz ve giriş yapamaz.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Aktifle(int id)
        {
            var vet = await _db.Veterinerler.FindAsync(id);
            if (vet == null) return NotFound();

            vet.Aktif = true;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"{vet.AdSoyad} tekrar aktif edildi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
