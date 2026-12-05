using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles ="Admin")]//veterinerlerin çalışma saatlerini admin belirler.


    public class MusaitlikController : Controller
    {
        private readonly AppDbContext _db;
        public MusaitlikController(AppDbContext db)
        {
            _db = db;
        }

        // Sayfa modelini hazırlar (liste Pazartesi'den başlayarak, saat sırasına göre dizilir)
        private async Task<MusaitlikSayfaVM?> SayfaHazirla(int veterinerId, MusaitlikFormVM? form = null)
        {
            var vet = await _db.Veterinerler.FindAsync(veterinerId);
            if (vet == null) return null;

            var klinik = await _db.Klinikler.FirstOrDefaultAsync();

            var liste = await _db.Musaitlikler.Where(m => m.VeterinerId == veterinerId).ToListAsync();
            liste = liste
                .OrderBy(m => Array.IndexOf(GunYardimci.Sirali, m.Gun))
                .ThenBy(m => m.BaslangicSaati)
                .ToList();

            return new MusaitlikSayfaVM
            {
                Veteriner = vet,
                Klinik = klinik,
                Liste = liste,
                Form = form ?? new MusaitlikFormVM { VeterinerId = veterinerId }//bu kısımda eksik kod yazdım. hata verirse buraya bak.
            };
        }
        // READ: bir hekimin müsaitlik listesi + ekleme formu
        public async Task<IActionResult> Index(int veterinerId)
        {
            var vm = await SayfaHazirla(veterinerId);
            if (vm == null) return NotFound();
            return View(vm);
        }

        // CREATE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] MusaitlikFormVM form)
        {
            var vet = await _db.Veterinerler.FindAsync(form.VeterinerId);
            if (vet == null) return NotFound();

            var gun = form.Gun;//gun atributesinin tpini dayofweek yaptığım için arada dönüşüme gerek kalmadı.

            // 1) Bitiş, başlangıçtan sonra olmalı
            if (form.BitisSaati <= form.BaslangicSaati)
                ModelState.AddModelError("Form.BitisSaati", "Bitiş saati başlangıç saatinden sonra olmalıdır.");

            // 2) Saatler klinik çalışma saatleri içinde olmalı
            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (klinik != null && (form.BaslangicSaati < klinik.AcilisSaati || form.BitisSaati > klinik.KapanisSaati))
                ModelState.AddModelError("", $"Müsaitlik saatleri klinik çalışma saatleri ({klinik.AcilisSaati.ToString("HH:mm")} - {klinik.KapanisSaati.ToString("HH:mm")}) içinde olmalıdır.");

            // 3) Aynı hekimin aynı gündeki başka bir aralığıyla çakışmamalı
            if (ModelState.IsValid)
            {
                bool cakisma = await _db.Musaitlikler.AnyAsync(m =>
                    m.VeterinerId == form.VeterinerId &&
                    m.Gun == gun &&
                    form.BaslangicSaati < m.BitisSaati &&
                    form.BitisSaati > m.BaslangicSaati);

                if (cakisma)//bu kısmın hata mesajını düzelt.!!!!
                    ModelState.AddModelError("", "Bu saat aralığı, aynı gündeki mevcut bir müsaitlik ile çakışıyor.");
            }

            if (!ModelState.IsValid)
            {
                var vm = await SayfaHazirla(form.VeterinerId, form);
                return View("Index", vm);
            }

            _db.Musaitlikler.Add(new Musaitlik
            {
                VeterinerId = form.VeterinerId,
                Gun = gun,
                BaslangicSaati = form.BaslangicSaati,
                BitisSaati = form.BitisSaati
            });
            await _db.SaveChangesAsync();

            TempData["Basarili"] = "Çalışma saati eklendi.";
            return RedirectToAction(nameof(Index), new { veterinerId = form.VeterinerId });
        }
        // DELETE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var musaitlik = await _db.Musaitlikler.FindAsync(id);
            if (musaitlik == null) return NotFound();

            int veterinerId = musaitlik.VeterinerId;
            _db.Musaitlikler.Remove(musaitlik);
            await _db.SaveChangesAsync();

            TempData["Basarili"] = "Çalışma saati silindi.";
            return RedirectToAction(nameof(Index), new { veterinerId });
        }
    }
}
