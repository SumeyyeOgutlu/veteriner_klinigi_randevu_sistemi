using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol.Server;
using Veteriner_Klinik.Services;
namespace Veteriner_Klinik.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpTools
    {
        private readonly IHizmetService _hizmetService;
        private readonly IRandevuService _randevuService;
        private readonly IAsiService _asiService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VeterinerMcpTools(
            IHizmetService hizmetService,
            IRandevuService randevuService,
            IAsiService asiService,
            IHttpContextAccessor httpContextAccessor)
        {
            _hizmetService = hizmetService;
            _randevuService = randevuService;
            _asiService = asiService;
            _httpContextAccessor = httpContextAccessor;
        }

        private (string? UserId, string? HataMesaji) UyeDogrula()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return (null, "Yetkisiz erişim. Lütfen geçerli bir Bearer token ile bağlanın.");

            if (user!.IsInRole("Admin") || user.IsInRole("Veteriner"))
                return (null, "Bu MCP araçları yalnızca hayvan sahipleri (Üye) içindir.");

            return (userId, null);
        }

        [McpServerTool(Name = "hizmetleri_listele")]
        [Description("Klinikte sunulan aktif hizmetleri, hizmet ID'lerini, sürelerini ve ücretlerini listeler.")]
        public async Task<object> HizmetleriListele()
        {
            var (_, hata) = UyeDogrula();
            if (hata != null) return new { hata };

            var hizmetler = await _hizmetService.AktifHizmetleriGetirAsync();
            return hizmetler.Select(h => new
            {
                hizmetId = h.Id,
                hizmetAdi = h.HizmetAdi,
                sureDakika = h.Sure,
                ucret = h.Ucret
            });
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirtilen hizmet ID ve tarih (yyyy-MM-dd) için uygun veteriner hekimleri ve boş saat dilimlerini getirir.")]
        public async Task<object> UygunSaatler(
            [Description("Hizmetin ID numarası (hizmetleri_listele aracından alınabilir)")] int hizmetId,
            [Description("Randevu tarihi (yyyy-MM-dd formatında, örn: 2026-12-15)")] string tarih)
        {
            var (_, hata) = UyeDogrula();
            if (hata != null) return new { hata };

            if (!DateOnly.TryParse(tarih, out var secilenTarih))
                return new { hata = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında tarih girin." };

            if (secilenTarih < DateOnly.FromDateTime(DateTime.Today))
                return new { hata = "Geçmiş bir tarih için uygun saat sorgulanamaz." };

            if (!await _hizmetService.HizmetVarVeAktifMiAsync(hizmetId))
                return new { hata = "Seçilen hizmet bulunamadı veya aktif değil." };

            var slotlar = await _randevuService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);

            return slotlar
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
                .Select(g => new
                {
                    veterinerId = g.Key.VeterinerId,
                    hekimAdi = g.Key.VeterinerAdSoyad,
                    uygunSaatler = g.Select(x => new
                    {
                        baslangic = x.Baslangic.ToString("yyyy-MM-ddTHH:mm"),
                        saat = x.Baslangic.ToString("HH:mm")
                    })
                });
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Giriş yapmış hayvan sahibinin belirtilen isimdeki evcil hayvanının geçmiş ve yaklaşan aşı takvimini döner.")]
        public async Task<object> AsiTakvimi(
            [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi)
        {
            var (userId, hata) = UyeDogrula();
            if (hata != null) return new { hata };

            var hayvan = await _asiService.UyeHayvaniniAdIleBulAsync(userId!, hayvanAdi);
            if (hayvan == null)
                return new { hata = $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı." };

            var asiGecmisi = await _asiService.HayvanAsiGecmisiGetirAsync(hayvan.Id, userId!, adminMi: false, veterinerMi: false);
            return asiGecmisi ?? (object)new { hata = "Aşı bilgisi getirilemedi." };
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Hayvan sahibi adına 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma veya kural ihlali varsa nedenini açıklar.")]
        public async Task<object> RandevuOlustur(
            [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi,
            [Description("Hizmetin ID numarası")] int hizmetId,
            [Description("Veteriner hekimin ID numarası")] int veterinerId,
            [Description("Randevu başlangıç tarih ve saati (yyyy-MM-ddTHH:mm formatında, örn: 2026-12-15T11:00)")] string baslangic)
        {
            var (userId, hata) = UyeDogrula();
            if (hata != null) return new { hata };

            var hayvan = await _asiService.UyeHayvaniniAdIleBulAsync(userId!, hayvanAdi);
            if (hayvan == null)
                return new { basarili = false, mesaj = $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı." };

            if (!DateTime.TryParse(baslangic, out var baslangicZamani))
                return new { basarili = false, mesaj = "Geçersiz tarih/saat formatı. Örnek: 2026-12-15T11:00" };

            var sonuc = await _randevuService.RandevuOlusturAsync(
                userId!,
                hayvan.Id,
                hizmetId,
                veterinerId,
                baslangicZamani);

            return new
            {
                basarili = sonuc.Basarili,
                mesaj = sonuc.Mesaj,
                randevuId = sonuc.Randevu?.Id
            };
        }
    }
}
