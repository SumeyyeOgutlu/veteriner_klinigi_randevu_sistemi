using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.Services;
using static Veteriner_Klinik.Services.RandevuModelleri;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminRandevuController : Controller
    {
        private const int EnFazlaKayit = 300;   // liste çok uzamasın diye üst sınır

        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public AdminRandevuController(AppDbContext db, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
        {
            _db = db;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        private string KullaniciId => _userManager.GetUserId(User)!;

        // READ: tüm randevular; duruma, hekime ve tarih aralığına göre filtrelenir
        public async Task<IActionResult> Index(RandevuDurumu? durum, int? veterinerId, DateOnly? baslangic, DateOnly? bitis)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .AsQueryable();

            // "Onay bekleyen" sayısı filtrelerden bağımsız hesaplanır
            ViewBag.BekleyenSayisi = await sorgu.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            if (veterinerId.HasValue)
                sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);

            // Başlangıç günü 00:00'dan, bitiş günü dahil olacak şekilde ertesi gün 00:00'a kadar
            if (baslangic.HasValue)
            {
                var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
            }
            if (bitis.HasValue)
            {
                var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.BaslangicZamani < son);
            }

            // Bekleyen ve onaylı randevularda en yakın tarih üstte, diğerlerinde en yeni üstte
            bool yaklasanlarOnce = durum == RandevuDurumu.Bekliyor || durum == RandevuDurumu.Onaylandi;
            sorgu = yaklasanlarOnce
                ? sorgu.OrderBy(r => r.BaslangicZamani)
                : sorgu.OrderByDescending(r => r.BaslangicZamani);

            var liste = await sorgu.Take(EnFazlaKayit).ToListAsync();

            // Hekim filtresi için liste (sıralamada gerçek sütunlar kullanılır, hesaplanan AdSoyad değil)
            var hekimler = await _db.Veterinerler
                .OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
                .Select(v => new { v.Id, AdSoyad = v.Ad + " " + v.Soyad })
                .ToListAsync();

            ViewBag.Hekimler = new SelectList(hekimler, "Id", "AdSoyad", veterinerId);
            ViewBag.Durum = durum;
            ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
            ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
            ViewBag.UstSinirAsildi = liste.Count == EnFazlaKayit;
            return View(liste);
        }

        // İşlemden sonra kullanıcı aynı filtrelerle listeye döner.
        // Yalnızca "?" ile başlayan sorgu dizesi kabul edilir, adres dışarıya yönlendirilemez.
        private IActionResult SonucaGoreDon(RandevuSonuc sonuc, string? donus)
        {
            if (sonuc.Basarili) TempData["Basarili"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            var sorguDizesi = (donus != null && donus.StartsWith("?")) ? donus : "";
            return LocalRedirect(Url.Action(nameof(Index))! + sorguDizesi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id, string? donus) =>
            SonucaGoreDon(await _randevuService.OnaylaAsync(id, KullaniciId, adminMi: true), donus);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id, string? donus) =>
            SonucaGoreDon(await _randevuService.ReddetAsync(id, KullaniciId, adminMi: true), donus);

        // DELETE: yalnızca reddedilmiş veya iptal edilmiş randevu (kural serviste)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id, string? donus) =>
            SonucaGoreDon(await _randevuService.SilAsync(id), donus);
    }
}

