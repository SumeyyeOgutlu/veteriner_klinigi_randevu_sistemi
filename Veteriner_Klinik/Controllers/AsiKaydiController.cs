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
        /*private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AsiKaydiController(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // Giriş yapan üyenin Id'si
        private string KullaniciId => _userManager.GetUserId(User)!;

        // Üyenin kendi hayvanları (açılır liste ve sahiplik kontrolü için)
        private Task<List<EvcilHayvan>> KendiHayvanlari() =>
            _db.EvcilHayvanlar.Where(h => h.SahipId == KullaniciId).OrderBy(h => h.Ad).ToListAsync();

        // SAHİPLİK KONTROLÜ: aşı kaydı, ancak hayvanı giriş yapan üyeye aitse döner.
        // Başkasının kaydının id'si yazılırsa null döner ve metotlar NotFound() verir.
        private Task<AsiKaydi?> KendiAsisiniGetir(int id) =>
            _db.AsiKayitlari
               .Include(a => a.EvcilHayvan)
               .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan!.SahipId == KullaniciId);

        // Tarih mantık kontrolleri
        private void TarihKontrol(AsiKaydi model, EvcilHayvan hayvan)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            if (model.YapilmaTarihi > bugun)
                ModelState.AddModelError(nameof(model.YapilmaTarihi), "Aşı tarihi gelecekte olamaz.");
            else if (model.YapilmaTarihi < hayvan.DogumTarihi)
                ModelState.AddModelError(nameof(model.YapilmaTarihi), "Aşı tarihi hayvanın doğum tarihinden önce olamaz.");

            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value <= model.YapilmaTarihi)
                ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz tarihi aşının yapıldığı tarihten sonra olmalıdır.");
        }

        // READ: üyenin tüm hayvanlarının aşıları (isteğe bağlı olarak tek hayvana filtrelenir)
        public async Task<IActionResult> Index(int? hayvanId)
        {
            var sorgu = _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan!.SahipId == KullaniciId);

            if (hayvanId.HasValue)
                sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId.Value);

            var liste = await sorgu.OrderByDescending(a => a.YapilmaTarihi).ToListAsync();

            ViewBag.Hayvanlar = new SelectList(await KendiHayvanlari(), "Id", "Ad", hayvanId);
            return View(liste);
        }

        // CREATE
        [HttpGet]
        public async Task<IActionResult> Create(int? hayvanId)
        {
            var hayvanlar = await KendiHayvanlari();
            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Aşı kaydı eklemek için önce bir evcil hayvan eklemelisiniz.";
                return RedirectToAction("Index", "EvcilHayvan");
            }

            // Adres çubuğundan gelen hayvanId başkasına aitse yok sayılır
            int? secili = hayvanlar.Any(h => h.Id == hayvanId) ? hayvanId : null;

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", secili);
            return View(new AsiKaydi
            {
                EvcilHayvanId = secili ?? 0,
                YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi model)
        {
            // Seçilen hayvan gerçekten bu üyenin mi? (forma elle başka id yazılmasına karşı)
            var hayvanlar = await KendiHayvanlari();
            var hayvan = hayvanlar.FirstOrDefault(h => h.Id == model.EvcilHayvanId);
            if (hayvan == null) return NotFound();

            TarihKontrol(model, hayvan);

            if (!ModelState.IsValid)
            {
                ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", model.EvcilHayvanId);
                return View(model);
            }

            _db.AsiKayitlari.Add(model);
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"{hayvan.Ad} için \"{model.AsiAdi}\" aşısı eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE (aşının hangi hayvana ait olduğu değiştirilemez)
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var asi = await KendiAsisiniGetir(id);
            if (asi == null) return NotFound();
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi model)
        {
            if (id != model.Id) return NotFound();

            // Önce sahiplik kontrolü: başkasının kaydıysa burada durur
            var asi = await KendiAsisiniGetir(id);
            if (asi == null) return NotFound();

            TarihKontrol(model, asi.EvcilHayvan!);

            if (!ModelState.IsValid)
            {
                // Formda hayvan adı gösterildiği için bağlı hayvanı geri koyuyoruz
                model.EvcilHayvanId = asi.EvcilHayvanId;
                model.EvcilHayvan = asi.EvcilHayvan;
                return View(model);
            }

            asi.AsiAdi = model.AsiAdi;
            asi.YapilmaTarihi = model.YapilmaTarihi;
            asi.SonrakiDozTarihi = model.SonrakiDozTarihi;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await KendiAsisiniGetir(id);
            if (asi == null) return NotFound();

            _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();

            TempData["Basarili"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }*/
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

        // READ: üyenin hayvanlarının aşıları (isteğe bağlı olarak tek hayvana filtrelenir)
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


