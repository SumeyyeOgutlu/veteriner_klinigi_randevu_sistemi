using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Dtos;
using Veteriner_Klinik.Models;
using Veteriner_Klinik.Data;

namespace Veteriner_Klinik.Services
{
    public class RaporService:IRaporService
    {
        private readonly AppDbContext _db;

        public RaporService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<CiroRaporuDto> HizmetCiroRaporuGetirAsync(DateTime? baslangic, DateTime? bitis)
        {
            // Reddedilen ve iptal edilenler hariç tüm randevular
            var sorgu = _db.Randevular
                .AsNoTracking()
                .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);

            if (baslangic.HasValue)
            {
                var baslangicSiniri = baslangic.Value.Date;
                sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangicSiniri);
            }

            if (bitis.HasValue)
            {
                var bitisSiniri = bitis.Value.Date.AddDays(1);
                sorgu = sorgu.Where(r => r.BaslangicZamani < bitisSiniri);
            }

            var satirlar = await sorgu
                .GroupBy(r => new { r.HizmetId, r.Hizmet!.HizmetAdi })
                .Select(g => new HizmetCiroDto
                {
                    HizmetAdi = g.Key.HizmetAdi,
                    RandevuSayisi = g.Count(),
                    TamamlananSayisi = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                    Ciro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.Ciro)
                .ThenBy(x => x.HizmetAdi)
                .ToListAsync();

            return new CiroRaporuDto
            {
                Baslangic = baslangic?.ToString("yyyy-MM-dd"),
                Bitis = bitis?.ToString("yyyy-MM-dd"),
                Satirlar = satirlar,
                ToplamRandevu = satirlar.Sum(s => s.RandevuSayisi),
                ToplamTamamlanan = satirlar.Sum(s => s.TamamlananSayisi),
                ToplamCiro = satirlar.Sum(s => s.Ciro)
            };
        }
    }
}
