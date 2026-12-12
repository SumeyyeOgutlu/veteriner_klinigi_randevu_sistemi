/*using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.Services;
using Veteriner_Klinik.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    // Üye tarafı: randevu alma, randevularını görme ve iptal etme
    [Authorize(Roles = "Uye")]
    public class RandevuController : Controller
    {
        private const string SaatBicimi = "yyyy-MM-dd'T'HH:mm";

        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevuController(AppDbContext db, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
        {
            _db = db;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        private string KullaniciId => _userManager.GetUserId(User)!;

        // READ: yalnızca kendi hayvanlarının randevuları
        public async Task<IActionResult> Index()
        {
            var liste = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvan!.SahipId == KullaniciId)
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
            return View(liste);
        }

        // Formdaki açılır listeleri doldurur: yalnızca üyenin hayvanları ve AKTİF hizmetler
        private async Task ListeleriDoldur(int? seciliHayvan = null, int? seciliHizmet = null)
        {
            var hayvanlar = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == KullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", seciliHayvan);

            var hizmetler = await _db.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.HizmetAdi).ToListAsync();
            ViewBag.Hizmetler = hizmetler
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.HizmetAdi} ({h.Sure} dk - {h.Ucret:N2} TL)",
                    Selected = h.Id == seciliHizmet
                })
                .ToList();
        }

        // CREATE
        [HttpGet]
        public async Task<IActionResult> Create(int? hayvanId)
        {
            bool hayvanVar = await _db.EvcilHayvanlar.AnyAsync(h => h.SahipId == KullaniciId);
            if (!hayvanVar)
            {
                TempData["Hata"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
                return RedirectToAction("Index", "EvcilHayvan");
            }

            // Adres çubuğundan gelen hayvanId başkasına aitse yok sayılır
            bool kendiHayvani = hayvanId.HasValue &&
                await _db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == KullaniciId);

            var model = new RandevuAlVM
            {
                EvcilHayvanId = kendiHayvani ? hayvanId : null,
                Tarih = DateOnly.FromDateTime(DateTime.Today)
            };
            await ListeleriDoldur(model.EvcilHayvanId);
            return View(model);
        }

        // Seçilen hizmet ve tarih için uygun saatleri JSON olarak döner (sayfadaki script çağırır)
        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int hizmetId, string tarih)
        {
            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return BadRequest("Geçersiz tarih.");

            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, gun);

            // Hekime göre gruplayıp sade bir yapı döndürüyoruz
            var sonuc = saatler
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
                .Select(g => new
                {
                    veterinerId = g.Key.VeterinerId,
                    ad = g.Key.VeterinerAdSoyad,
                    saatler = g.Select(s => new
                    {
                        saat = s.Baslangic.ToString("HH:mm", CultureInfo.InvariantCulture),
                        baslangic = s.Baslangic.ToString(SaatBicimi, CultureInfo.InvariantCulture)
                    })
                });

            return Json(sonuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RandevuAlVM model)
        {
            if (ModelState.IsValid &&
                !DateTime.TryParseExact(model.Baslangic, SaatBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                ModelState.AddModelError(nameof(model.Baslangic), "Seçilen saat geçersiz.");
            }

            if (!ModelState.IsValid)
            {
                await ListeleriDoldur(model.EvcilHayvanId, model.HizmetId);
                return View(model);
            }

            DateTime.TryParseExact(model.Baslangic, SaatBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic);

            // Tüm kurallar serviste kontrol edilir
            var sonuc = await _randevuService.RandevuOlusturAsync(
                KullaniciId, model.EvcilHayvanId!.Value, model.HizmetId!.Value, model.VeterinerId!.Value, baslangic);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                await ListeleriDoldur(model.EvcilHayvanId, model.HizmetId);
                return View(model);
            }

            TempData["Basarili"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // İPTAL: kaydı silmez, durumu "İptal Edildi" yapar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var sonuc = await _randevuService.UyeIptalAsync(KullaniciId, id);

            if (sonuc.Basarili) TempData["Basarili"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }
    }
}*/

using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.Services;
using Veteriner_Klinik.ViewModels;

namespace Veteriner_Klinik.Controllers
{
    // Üye tarafı: randevu alma, randevularını görme, yeniden planlama ve iptal etme
    [Authorize(Roles = "Uye")]
    public class RandevuController : Controller
    {
        private const string SaatBicimi = "yyyy-MM-dd'T'HH:mm";

        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public RandevuController(AppDbContext db, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
        {
            _db = db;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        private string KullaniciId => _userManager.GetUserId(User)!;

        // READ: yalnızca kendi hayvanlarının randevuları
        public async Task<IActionResult> Index()
        {
            var liste = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.EvcilHayvan!.SahipId == KullaniciId)
                .OrderByDescending(r => r.BaslangicZamani)
                .ToListAsync();
            return View(liste);
        }

        // Formdaki açılır listeleri doldurur: yalnızca üyenin hayvanları ve AKTİF hizmetler
        private async Task ListeleriDoldur(int? seciliHayvan = null, int? seciliHizmet = null)
        {
            var hayvanlar = await _db.EvcilHayvanlar
                .Where(h => h.SahipId == KullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", seciliHayvan);

            var hizmetler = await _db.Hizmetler.Where(h => h.Aktif).OrderBy(h => h.HizmetAdi).ToListAsync();
            ViewBag.Hizmetler = hizmetler
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.HizmetAdi} ({h.Sure} dk - {h.Ucret:N2} TL)",
                    Selected = h.Id == seciliHizmet
                })
                .ToList();
        }

        // CREATE
        [HttpGet]
        public async Task<IActionResult> Create(int? hayvanId)
        {
            bool hayvanVar = await _db.EvcilHayvanlar.AnyAsync(h => h.SahipId == KullaniciId);
            if (!hayvanVar)
            {
                TempData["Hata"] = "Randevu almak için önce bir evcil hayvan eklemelisiniz.";
                return RedirectToAction("Index", "EvcilHayvan");
            }

            // Adres çubuğundan gelen hayvanId başkasına aitse yok sayılır
            bool kendiHayvani = hayvanId.HasValue &&
                await _db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == KullaniciId);

            var model = new RandevuAlVM
            {
                EvcilHayvanId = kendiHayvani ? hayvanId : null,
                Tarih = DateOnly.FromDateTime(DateTime.Today)
            };
            await ListeleriDoldur(model.EvcilHayvanId);
            return View(model);
        }

        // GÜNCELLENDİ: Düzenleme ekranından çağrılırsa haricRandevuId ile mevcut randevuyu çakışmadan hariç tutar
        [HttpGet]
        /*public async Task<IActionResult> UygunSaatler(int hizmetId, string tarih, int? haricRandevuId = null)
        {
            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return BadRequest("Geçersiz tarih.");

            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, gun, haricRandevuId: haricRandevuId);

            // Hekime göre gruplayıp sade bir yapı döndürüyoruz
            var sonuc = saatler
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
                .Select(g => new
                {
                    veterinerId = g.Key.VeterinerId,
                    ad = g.Key.VeterinerAdSoyad,
                    saatler = g.Select(s => new
                    {
                        saat = s.Baslangic.ToString("HH:mm", CultureInfo.InvariantCulture),
                        baslangic = s.Baslangic.ToString(SaatBicimi, CultureInfo.InvariantCulture)
                    })
                });

            return Json(sonuc);
        }*/

        public async Task<IActionResult> UygunSaatler(int hizmetId, string tarih, int? haricRandevuId = null)
        {
            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return BadRequest("Geçersiz tarih.");

            int? dogrulanmisHaricId = null;
            if (haricRandevuId.HasValue)
            {
                bool kendiRandevusu = await _db.Randevular
                    .AnyAsync(r => r.Id == haricRandevuId.Value && r.EvcilHayvan!.SahipId == KullaniciId);

                if (kendiRandevusu)
                    dogrulanmisHaricId = haricRandevuId.Value;
            }

            var saatler = await _randevuService.UygunSaatleriGetirAsync(hizmetId, gun, haricRandevuId: dogrulanmisHaricId);

            var sonuc = saatler
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
                .Select(g => new
                {
                    veterinerId = g.Key.VeterinerId,
                    ad = g.Key.VeterinerAdSoyad,
                    saatler = g.Select(s => new
                    {
                        saat = s.Baslangic.ToString("HH:mm", CultureInfo.InvariantCulture),
                        baslangic = s.Baslangic.ToString(SaatBicimi, CultureInfo.InvariantCulture)
                    })
                });

            return Json(sonuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RandevuAlVM model)
        {
            if (ModelState.IsValid &&
                !DateTime.TryParseExact(model.Baslangic, SaatBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                ModelState.AddModelError(nameof(model.Baslangic), "Seçilen saat geçersiz.");
            }

            if (!ModelState.IsValid)
            {
                await ListeleriDoldur(model.EvcilHayvanId, model.HizmetId);
                return View(model);
            }

            DateTime.TryParseExact(model.Baslangic, SaatBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic);

            // Tüm kurallar serviste kontrol edilir
            var sonuc = await _randevuService.RandevuOlusturAsync(
                KullaniciId, model.EvcilHayvanId!.Value, model.HizmetId!.Value, model.VeterinerId!.Value, baslangic);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                await ListeleriDoldur(model.EvcilHayvanId, model.HizmetId);
                return View(model);
            }

            TempData["Basarili"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // ---------- YENİ EKLENDİ: UPDATE (Yeniden Planlama - GET) ----------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            // Sahiplik kontrolü: Başkasının randevusunun id'si yazıldıysa NotFound döner
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == KullaniciId);

            if (randevu == null) return NotFound();

            /*if (randevu.Durum != RandevuDurumu.Bekliyor || randevu.BaslangicZamani <= DateTime.Now)
            {
                TempData["Hata"] = "Yalnızca onay bekleyen ve saati gelmemiş randevular yeniden planlanabilir.";
                return RedirectToAction(nameof(Index));
            }*/

            // GÜNCELLENDİ: Bekliyor veya Onaylandi durumundaki saati gelmemiş randevular düzenlenebilir
            if ((randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi) || randevu.BaslangicZamani <= DateTime.Now)
            {
                TempData["Hata"] = "Yalnızca onay bekleyen veya onaylanmış ve saati gelmemiş randevular yeniden planlanabilir.";
                return RedirectToAction(nameof(Index));
            }

            var vm = new RandevuDuzenleVM
            {
                Id = randevu.Id,
                HayvanAd = randevu.EvcilHayvan!.Ad,
                HizmetId = randevu.HizmetId,
                HizmetAd = $"{randevu.Hizmet!.HizmetAdi} ({randevu.Sure} dk)",
                Sure = randevu.Sure,
                Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
                VeterinerId = randevu.VeterinerId,
                Baslangic = randevu.BaslangicZamani.ToString(SaatBicimi, CultureInfo.InvariantCulture)
            };

            return View(vm);
        }

        // ---------- YENİ EKLENDİ: UPDATE (Yeniden Planlama - POST) ----------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, RandevuDuzenleVM model)
        {
            if (id != model.Id) return NotFound();

            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == KullaniciId);

            if (randevu == null) return NotFound();

            if (ModelState.IsValid &&
                !DateTime.TryParseExact(model.Baslangic, SaatBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                ModelState.AddModelError(nameof(model.Baslangic), "Seçilen saat geçersiz.");
            }

            if (!ModelState.IsValid)
            {
                model.HayvanAd = randevu.EvcilHayvan!.Ad;
                model.HizmetId = randevu.HizmetId;
                model.HizmetAd = $"{randevu.Hizmet!.HizmetAdi} ({randevu.Sure} dk)";
                model.Sure = randevu.Sure;
                return View(model);
            }

            DateTime.TryParseExact(model.Baslangic, SaatBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out var yeniBaslangic);

            var sonuc = await _randevuService.RandevuYenidenPlanlaAsync(
                id, KullaniciId, adminMi: false, model.VeterinerId!.Value, yeniBaslangic);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                model.HayvanAd = randevu.EvcilHayvan!.Ad;
                model.HizmetId = randevu.HizmetId;
                model.HizmetAd = $"{randevu.Hizmet!.HizmetAdi} ({randevu.Sure} dk)";
                model.Sure = randevu.Sure;
                return View(model);
            }

            TempData["Basarili"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // İPTAL: kaydı silmez, durumu "İptal Edildi" yapar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var sonuc = await _randevuService.UyeIptalAsync(KullaniciId, id);

            if (sonuc.Basarili) TempData["Basarili"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }
    }
}

