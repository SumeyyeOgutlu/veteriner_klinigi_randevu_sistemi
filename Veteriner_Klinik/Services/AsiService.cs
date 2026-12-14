using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Dtos;
using Veteriner_Klinik.Models;
namespace Veteriner_Klinik.Services
{
    public class AsiService:IAsiService
    {
        private readonly AppDbContext _db;

        public AsiService(AppDbContext db)
        {
            _db = db;
        }

        private Task<Veteriner?> HekimBulAsync(string veterinerUserId) =>
            _db.Veterinerler.FirstOrDefaultAsync(v => v.UserId == veterinerUserId && v.Aktif);

        // Reddedilmemiş ve iptal edilmemiş en az bir randevusu olan hayvanlar yetkili sayılır
        private IQueryable<int> YetkiliHayvanIdSorgusu(int veterinerId) =>
            _db.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.Durum != RandevuDurumu.Reddedildi
                         && r.Durum != RandevuDurumu.IptalEdildi)
                .Select(r => r.EvcilHayvanId)
                .Distinct();

        public async Task<List<EvcilHayvan>> HekiminYetkiliHayvanlariniGetirAsync(string veterinerUserId)
        {
            var hekim = await HekimBulAsync(veterinerUserId);
            if (hekim == null) return new List<EvcilHayvan>();

            var hayvanIds = YetkiliHayvanIdSorgusu(hekim.Id);

            return await _db.EvcilHayvanlar
                .Include(h => h.Sahip)
                .Where(h => hayvanIds.Contains(h.Id))
                .OrderBy(h => h.Ad)
                .ToListAsync();
        }

        public async Task<bool> HekimHayvanaYetkiliMiAsync(string veterinerUserId, int evcilHayvanId)
        {
            var hekim = await HekimBulAsync(veterinerUserId);
            if (hekim == null) return false;

            return await _db.Randevular.AnyAsync(r =>
                r.VeterinerId == hekim.Id &&
                r.EvcilHayvanId == evcilHayvanId &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi);
        }

        public async Task<List<AsiKaydi>> HekimAsiKayitlariniGetirAsync(string veterinerUserId, int? hayvanId = null)
        {
            var hekim = await HekimBulAsync(veterinerUserId);
            if (hekim == null) return new List<AsiKaydi>();

            var hayvanIds = YetkiliHayvanIdSorgusu(hekim.Id);

            var sorgu = _db.AsiKayitlari
                .Include(a => a.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .Where(a => hayvanIds.Contains(a.EvcilHayvanId));

            if (hayvanId.HasValue)
                sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId.Value);

            return await sorgu
                .OrderByDescending(a => a.YapilmaTarihi)
                .ToListAsync();
        }

        public async Task<AsiKaydi?> HekimAsiKaydiGetirAsync(string veterinerUserId, int asiId)
        {
            var hekim = await HekimBulAsync(veterinerUserId);
            if (hekim == null) return null;

            var hayvanIds = YetkiliHayvanIdSorgusu(hekim.Id);

            return await _db.AsiKayitlari
                .Include(a => a.EvcilHayvan).ThenInclude(h => h!.Sahip)
                .FirstOrDefaultAsync(a => a.Id == asiId && hayvanIds.Contains(a.EvcilHayvanId));
        }

        private static string? TarihDogrula(AsiKaydi model, EvcilHayvan hayvan)
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);

            if (model.YapilmaTarihi > bugun)
                return "Aşının yapıldığı tarih gelecekte olamaz.";

            if (model.YapilmaTarihi < hayvan.DogumTarihi)
                return $"Aşı tarihi hayvanın doğum tarihinden ({hayvan.DogumTarihi:dd.MM.yyyy}) önce olamaz.";

            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value <= model.YapilmaTarihi)
                return "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.";

            return null;
        }

        public async Task<(bool Basarili, string Mesaj)> AsiEkleAsync(string veterinerUserId, AsiKaydi model)
        {
            if (!await HekimHayvanaYetkiliMiAsync(veterinerUserId, model.EvcilHayvanId))
                return (false, "Yalnızca randevunuz bulunan evcil hayvanlar için aşı kaydı ekleyebilirsiniz.");

            var hayvan = await _db.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
            if (hayvan == null)
                return (false, "Evcil hayvan bulunamadı.");

            var tarihHata = TarihDogrula(model, hayvan);
            if (tarihHata != null)
                return (false, tarihHata);

            model.AsiAdi = model.AsiAdi.Trim();
            _db.AsiKayitlari.Add(model);
            await _db.SaveChangesAsync();

            return (true, $"{hayvan.Ad} için \"{model.AsiAdi}\" aşı kaydı eklendi.");
        }

        public async Task<(bool Basarili, string Mesaj)> AsiGuncelleAsync(string veterinerUserId, AsiKaydi model)
        {
            var mevcut = await HekimAsiKaydiGetirAsync(veterinerUserId, model.Id);
            if (mevcut == null)
                return (false, "Aşı kaydı bulunamadı veya bu işlem için yetkiniz yok.");

            var tarihHata = TarihDogrula(model, mevcut.EvcilHayvan!);
            if (tarihHata != null)
                return (false, tarihHata);

            mevcut.AsiAdi = model.AsiAdi.Trim();
            mevcut.YapilmaTarihi = model.YapilmaTarihi;
            mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi;
            await _db.SaveChangesAsync();

            return (true, "Aşı kaydı güncellendi.");
        }

        public async Task<(bool Basarili, string Mesaj)> AsiSilAsync(string veterinerUserId, int asiId)
        {
            var mevcut = await HekimAsiKaydiGetirAsync(veterinerUserId, asiId);
            if (mevcut == null)
                return (false, "Aşı kaydı bulunamadı veya bu işlem için yetkiniz yok.");

            _db.AsiKayitlari.Remove(mevcut);
            await _db.SaveChangesAsync();

            return (true, "Aşı kaydı silindi.");
        }

        public async Task<AsiGecmisiDto?> HayvanAsiGecmisiGetirAsync(int hayvanId, string kullaniciId, bool adminMi, bool veterinerMi)
        {
            var hayvan = await _db.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hayvanId);

            if (hayvan == null)
                return null;

            // Yetki kontrolü: Admin her hayvanı, Veteriner randevusu olan hastayı, Üye ise yalnızca kendi hayvanını görebilir
            bool yetkili = false;

            if (adminMi)
            {
                yetkili = true;
            }
            else if (veterinerMi)
            {
                yetkili = await HekimHayvanaYetkiliMiAsync(kullaniciId, hayvanId);
            }
            else
            {
                yetkili = hayvan.SahipId == kullaniciId;
            }

            // Yetkisiz erişimde de null dönerek Controller'ın 404 döndürmesini sağlarız
            if (!yetkili)
                return null;

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            // Geçmiş aşılar: Yapılma tarihine göre yeniden eskiye sıralı
            var gecmisAsilar = await _db.AsiKayitlari
                .AsNoTracking()
                .Where(a => a.EvcilHayvanId == hayvanId)
                .OrderByDescending(a => a.YapilmaTarihi)
                .Select(a => new AsiDto
                {
                    AsiAdi = a.AsiAdi,
                    YapilmaTarihi = a.YapilmaTarihi.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi.HasValue
                        ? a.SonrakiDozTarihi.Value.ToString("yyyy-MM-dd")
                        : null
                })
                .ToListAsync();

            // Yaklaşan aşılar: Sonraki doz tarihi bugün veya sonrası olanlar, en yakın tarihe göre sıralı
            var yaklasanAsilar = await _db.AsiKayitlari
                .AsNoTracking()
                .Where(a => a.EvcilHayvanId == hayvanId && a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiDto
                {
                    AsiAdi = a.AsiAdi,
                    YapilmaTarihi = a.YapilmaTarihi.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd")
                })
                .ToListAsync();

            return new AsiGecmisiDto
            {
                HayvanId = hayvan.Id,
                HayvanAdi = hayvan.Ad,
                Gecmis = gecmisAsilar,
                Yaklasan = yaklasanAsilar
            };

        }

        public async Task<EvcilHayvan?> UyeHayvaniniAdIleBulAsync(string kullaniciId, string hayvanAdi)//mpc için bunu ekledim.
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi))
                return null;

            var aranan = hayvanAdi.Trim().ToLower();

            return await _db.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.SahipId == kullaniciId && h.Ad.ToLower() == aranan);
        }
    }
}
