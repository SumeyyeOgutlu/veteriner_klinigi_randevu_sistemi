using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.Services;
using static Veteriner_Klinik.Services.RandevuModelleri;

namespace Veteriner_Klinik.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRandevuService _randevuService;

        public VeterinerPanelController(AppDbContext db, UserManager<ApplicationUser> userManager, IRandevuService randevuService)
        {
            _db = db;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        // Giriş yapan kullanıcının Id'si
        private string KullaniciId => _userManager.GetUserId(User)!;

        // Giriş yapan kullanıcıya bağlı hekim kaydı Veteriner.UserId üzerinden bakılacak. ayrıca aktif bir hekim mi diye de konrtol var.
        private Task<Veteriner?> BenimHekimKaydim() =>
            _db.Veterinerler.FirstOrDefaultAsync(v => v.UserId == KullaniciId && v.Aktif);

        // READ: hekimin kendi randevuları, isteğe bağlı olarak duruma göre filtrelenir
        public async Task<IActionResult> Index(RandevuDurumu? durum)
        {
            var hekim = await BenimHekimKaydim();
            if (hekim == null) return Forbid();   // bu hesap bir hekim kaydına bağlı değil

            // Sahiplik filtresi: yalnızca bu hekime ait randevular
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == hekim.Id);

            // Sekmedeki "Onay Bekleyen" rozeti için sayı (filtreden bağımsız)
            ViewBag.BekleyenSayisi = await sorgu.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            // Bekleyen ve onaylı randevularda en yakın tarih üstte, diğerlerinde en yeni üstte
            bool yaklasanlarOnce = durum == RandevuDurumu.Bekliyor || durum == RandevuDurumu.Onaylandi;
            var liste = yaklasanlarOnce
                ? await sorgu.OrderBy(r => r.BaslangicZamani).ToListAsync()
                : await sorgu.OrderByDescending(r => r.BaslangicZamani).ToListAsync();

            ViewBag.Durum = durum;
            ViewBag.HekimAdSoyad = hekim.AdSoyad;
            return View(liste);
        }

        // Servisin döndürdüğü sonucu kullanıcıya mesaj olarak gösterir ve aynı filtreyle listeye döner
        private IActionResult SonucaGoreDon(RandevuSonuc sonuc, RandevuDurumu? durum)
        {
            if (sonuc.Basarili) TempData["Basarili"] = sonuc.Mesaj;
            else TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index), new { durum });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id, RandevuDurumu? durum) =>
            SonucaGoreDon(await _randevuService.OnaylaAsync(id, KullaniciId, adminMi: false), durum);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id, RandevuDurumu? durum) =>
            SonucaGoreDon(await _randevuService.ReddetAsync(id, KullaniciId, adminMi: false), durum);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tamamla(int id, string? muayeneNotu, RandevuDurumu? durum) =>
            SonucaGoreDon(await _randevuService.TamamlaAsync(id, KullaniciId, muayeneNotu), durum);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NotKaydet(int id, string? muayeneNotu, RandevuDurumu? durum) =>
            SonucaGoreDon(await _randevuService.NotKaydetAsync(id, KullaniciId, muayeneNotu), durum);
    }
}

