/*using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles ="Uye")]
    public class EvcilHayvanController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;   // wwwroot klasörünün yolunu almak için

        //fotoğraf kuralları. kullanıcı html uzantılı bir dosya koyup sayfanın bozulmasına neden olabilir. bunu engellemek için uzantı sınırları koydum
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFotoBoyutu = 2 * 1024 * 1024;   // 2 MB

        public EvcilHayvanController(AppDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _db = db;
            _userManager = userManager;
            _env=env;
        }

        // Giriş yapan üyenin Id'si
        private string KullaniciId => _userManager.GetUserId(User)!;

        // SAHİPLİK KONTROLÜ: hayvan yalnızca giriş yapan üyeye aitse döner.
        // Başkasının hayvanının id'si yazılırsa null döner ve metotlar NotFound() verir.
        private Task<EvcilHayvan?> KendiHayvaniGetir(int id) =>
            _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == KullaniciId);

        // Doğum tarihi gelecekte olamaz
        private void TarihKontrol(EvcilHayvan model)
        {
            if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        }
        // Yüklenen fotoğrafı kontrol eder, sorun varsa forma hata ekler. Fotoğraf isteğe bağlıdır.
        private void FotoKontrol(IFormFile? foto)
        {
            if (foto == null || foto.Length == 0) return;

            var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError("fotoDosyasi", "Yalnızca JPG, PNG veya WEBP dosyası yükleyebilirsiniz.");

            if (!foto.ContentType.StartsWith("image/"))
                ModelState.AddModelError("fotoDosyasi", "Seçilen dosya bir resim değil.");

            if (foto.Length > MaxFotoBoyutu)
                ModelState.AddModelError("fotoDosyasi", "Fotoğraf en fazla 2 MB olabilir.");
        }

        // Fotoğrafı wwwroot/uploads/hayvanlar içine kaydeder, veritabanına yazılacak web yolunu döner
        private async Task<string> FotoKaydet(IFormFile foto)
        {
            var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";   // rastgele ad: çakışma ve güvenlik için

            var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);            // klasör yoksa oluştur

            using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
            {
                await foto.CopyToAsync(akis);
            }
            return $"/uploads/hayvanlar/{dosyaAdi}";
        }

        // Eski fotoğraf dosyasını diskten siler (hayvan silinince ya da fotoğraf değişince)
        private void FotoSil(string? fotoYolu)
        {
            if (string.IsNullOrEmpty(fotoYolu)) return;

            var tamYol = Path.Combine(_env.WebRootPath, fotoYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(tamYol))
                System.IO.File.Delete(tamYol);
        }

        // READ: yalnızca kendi hayvanları
        public async Task<IActionResult> Index()
        {
            var liste = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == KullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();
            return View(liste);
        }

        // CREATE
        [HttpGet]
        public IActionResult Create() => View(new EvcilHayvan());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan model)
        {
            // SahipId formdan gelmez, sunucuda atanır; bu yüzden doğrulamadan çıkarıyoruz
            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            ModelState.Remove(nameof(EvcilHayvan.Sahip));
            TarihKontrol(model);
            FotoKontrol(fotoDosyasi);


            if (!ModelState.IsValid) return View(model);

            model.SahipId = KullaniciId;   // sahibi her zaman giriş yapan üye

            if (fotoDosyasi != null && fotoDosyasi.Length > 0)
                model.FotoYolu = await FotoKaydet(fotoDosyasi);

            _db.EvcilHayvanlar.Add(model);
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"{model.Ad} eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await KendiHayvaniGetir(id);
            if (hayvan == null) return NotFound();
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan model)
        {
            if (id != model.Id) return NotFound();

            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            ModelState.Remove(nameof(EvcilHayvan.Sahip));
            TarihKontrol(model);

            var hayvan = await KendiHayvaniGetir(id);
            if (hayvan == null) return NotFound();

            if (!ModelState.IsValid) return View(model);

            hayvan.Ad = model.Ad;
            hayvan.Tur = model.Tur;
            hayvan.Irk = model.Irk;
            hayvan.DogumTarihi = model.DogumTarihi;
            hayvan.Kilo = model.Kilo;
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"{hayvan.Ad} güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: randevusu olan hayvan silinemez (geçmiş randevu ve ciro kayıtları korunur)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await KendiHayvaniGetir(id);
            if (hayvan == null) return NotFound();

            if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            {
                TempData["Hata"] = $"{hayvan.Ad} için randevu kayıtları bulunduğundan silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _db.EvcilHayvanlar.Remove(hayvan);   // aşı kayıtları hayvanla birlikte silinir
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"{hayvan.Ad} silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}*/

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;

namespace Veteriner_Klinik.Controllers
{
    // Bu controller'a yalnızca "Uye" rolündeki kullanıcılar girebilir
    [Authorize(Roles = "Uye")]
    public class EvcilHayvanController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;   // wwwroot klasörünün yolunu almak için

        // Fotoğraf kuralları
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFotoBoyutu = 2 * 1024 * 1024;   // 2 MB

        public EvcilHayvanController(AppDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _db = db;
            _userManager = userManager;
            _env = env;
        }

        // Giriş yapan üyenin Id'si
        private string KullaniciId => _userManager.GetUserId(User)!;

        // SAHİPLİK KONTROLÜ: hayvan yalnızca giriş yapan üyeye aitse döner.
        // Başkasının hayvanının id'si yazılırsa null döner ve metotlar NotFound() verir.
        private Task<EvcilHayvan?> KendiHayvaniGetir(int id) =>
            _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == KullaniciId);

        // Doğum tarihi gelecekte olamaz
        private void TarihKontrol(EvcilHayvan model)
        {
            if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        }

        // Yüklenen fotoğrafı kontrol eder, sorun varsa forma hata ekler. Fotoğraf isteğe bağlıdır.
        private void FotoKontrol(IFormFile? foto)
        {
            if (foto == null || foto.Length == 0) return;

            var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                ModelState.AddModelError("fotoDosyasi", "Yalnızca JPG, PNG veya WEBP dosyası yükleyebilirsiniz.");

            if (!foto.ContentType.StartsWith("image/"))
                ModelState.AddModelError("fotoDosyasi", "Seçilen dosya bir resim değil.");

            if (foto.Length > MaxFotoBoyutu)
                ModelState.AddModelError("fotoDosyasi", "Fotoğraf en fazla 2 MB olabilir.");
        }

        // Fotoğrafı wwwroot/uploads/hayvanlar içine kaydeder, veritabanına yazılacak web yolunu döner
        private async Task<string> FotoKaydet(IFormFile foto)
        {
            var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";   // rastgele ad: çakışma ve güvenlik için

            var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);            // klasör yoksa oluştur

            using (var akis = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
            {
                await foto.CopyToAsync(akis);
            }
            return $"/uploads/hayvanlar/{dosyaAdi}";
        }

        // Eski fotoğraf dosyasını diskten siler (hayvan silinince ya da fotoğraf değişince)
        private void FotoSil(string? fotoYolu)
        {
            if (string.IsNullOrEmpty(fotoYolu)) return;

            var tamYol = Path.Combine(_env.WebRootPath, fotoYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(tamYol))
                System.IO.File.Delete(tamYol);
        }

        // READ: yalnızca kendi hayvanları
        public async Task<IActionResult> Index()
        {
            var liste = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == KullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();
            return View(liste);
        }

        // CREATE
        [HttpGet]
        public IActionResult Create() => View(new EvcilHayvan());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan model, IFormFile? fotoDosyasi)
        {
            // SahipId formdan gelmez, sunucuda atanır; bu yüzden doğrulamadan çıkarıyoruz
            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            ModelState.Remove(nameof(EvcilHayvan.Sahip));
            TarihKontrol(model);
            FotoKontrol(fotoDosyasi);

            if (!ModelState.IsValid) return View(model);

            model.SahipId = KullaniciId;   // sahibi her zaman giriş yapan üye

            if (fotoDosyasi != null && fotoDosyasi.Length > 0)
                model.FotoYolu = await FotoKaydet(fotoDosyasi);

            _db.EvcilHayvanlar.Add(model);
            await _db.SaveChangesAsync();

            TempData["Basarili"] = $"{model.Ad} eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // UPDATE
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await KendiHayvaniGetir(id);
            if (hayvan == null) return NotFound();
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan model, IFormFile? fotoDosyasi)
        {
            if (id != model.Id) return NotFound();

            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            ModelState.Remove(nameof(EvcilHayvan.Sahip));
            TarihKontrol(model);
            FotoKontrol(fotoDosyasi);

            // Önce sahiplik kontrolü: başkasının hayvanıysa burada durur
            var hayvan = await KendiHayvaniGetir(id);
            if (hayvan == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.FotoYolu = hayvan.FotoYolu;   // hata sayfasında mevcut fotoğraf kaybolmasın
                return View(model);
            }

            hayvan.Ad = model.Ad;
            hayvan.Tur = model.Tur;
            hayvan.Irk = model.Irk;
            hayvan.DogumTarihi = model.DogumTarihi;
            hayvan.Kilo = model.Kilo;

            // Yeni fotoğraf seçildiyse: yenisini kaydet, kayıt başarılı olunca eskisini sil
            string? eskiFoto = null;
            if (fotoDosyasi != null && fotoDosyasi.Length > 0)
            {
                eskiFoto = hayvan.FotoYolu;
                hayvan.FotoYolu = await FotoKaydet(fotoDosyasi);
            }

            await _db.SaveChangesAsync();
            FotoSil(eskiFoto);

            TempData["Basarili"] = $"{hayvan.Ad} güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // DELETE: randevusu olan hayvan silinemez (geçmiş randevu ve ciro kayıtları korunur)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await KendiHayvaniGetir(id);
            if (hayvan == null) return NotFound();

            if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            {
                TempData["Hata"] = $"{hayvan.Ad} için randevu kayıtları bulunduğundan silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var foto = hayvan.FotoYolu;
            _db.EvcilHayvanlar.Remove(hayvan);   // aşı kayıtları hayvanla birlikte silinir
            await _db.SaveChangesAsync();
            FotoSil(foto);                       // fotoğraf dosyasını da diskten kaldır

            TempData["Basarili"] = $"{hayvan.Ad} silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}

