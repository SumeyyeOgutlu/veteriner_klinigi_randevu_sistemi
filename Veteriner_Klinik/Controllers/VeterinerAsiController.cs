using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.Services;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerAsiController : Controller
    {
        private readonly IAsiService _asiService;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerAsiController(IAsiService asiService, UserManager<ApplicationUser> userManager)
        {
            _asiService = asiService;
            _userManager = userManager;
        }

        private string KullaniciId => _userManager.GetUserId(User)!;

        private async Task HayvanListesiDoldur(int? seciliHayvanId = null)
        {
            var hayvanlar = await _asiService.HekiminYetkiliHayvanlariniGetirAsync(KullaniciId);
            var liste = hayvanlar.Select(h => new
            {
                h.Id,
                Gorunum = $"{h.Ad} ({h.Tur} - Sahip: {h.Sahip?.AdSoyad})"
            }).ToList();

            ViewBag.Hayvanlar = new SelectList(liste, "Id", "Gorunum", seciliHayvanId);
        }

        // READ: Veterinerin randevusu olan hayvanların aşı kayıtları
        public async Task<IActionResult> Index(int? hayvanId)
        {
            var kayitlar = await _asiService.HekimAsiKayitlariniGetirAsync(KullaniciId, hayvanId);
            await HayvanListesiDoldur(hayvanId);
            ViewBag.SeciliHayvanId = hayvanId;
            return View(kayitlar);
        }

        // CREATE
        [HttpGet]
        public async Task<IActionResult> Create(int? hayvanId)
        {
            var hayvanlar = await _asiService.HekiminYetkiliHayvanlariniGetirAsync(KullaniciId);
            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Aşı kaydı ekleyebilmek için önce adınıza oluşturulmuş aktif bir randevu bulunmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            // URL'den gelen hayvanId hekimin yetkisinde değilse yok sayılır
            int? secili = hayvanlar.Any(h => h.Id == hayvanId) ? hayvanId : null;
            await HayvanListesiDoldur(secili);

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
            if (!ModelState.IsValid)
            {
                await HayvanListesiDoldur(model.EvcilHayvanId);
                return View(model);
            }

            var sonuc = await _asiService.AsiEkleAsync(KullaniciId, model);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                await HayvanListesiDoldur(model.EvcilHayvanId);
                return View(model);
            }

            TempData["Basarili"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
        }

        // UPDATE
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var asi = await _asiService.HekimAsiKaydiGetirAsync(KullaniciId, id);
            if (asi == null) return NotFound();

            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi model)
        {
            if (id != model.Id) return NotFound();

            var mevcut = await _asiService.HekimAsiKaydiGetirAsync(KullaniciId, id);
            if (mevcut == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.EvcilHayvanId = mevcut.EvcilHayvanId;
                model.EvcilHayvan = mevcut.EvcilHayvan;
                return View(model);
            }

            var sonuc = await _asiService.AsiGuncelleAsync(KullaniciId, model);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                model.EvcilHayvanId = mevcut.EvcilHayvanId;
                model.EvcilHayvan = mevcut.EvcilHayvan;
                return View(model);
            }

            TempData["Basarili"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index), new { hayvanId = mevcut.EvcilHayvanId });
        }

        // DELETE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var sonuc = await _asiService.AsiSilAsync(KullaniciId, id);
            if (sonuc.Basarili) TempData["Basarili"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }
    }
}
