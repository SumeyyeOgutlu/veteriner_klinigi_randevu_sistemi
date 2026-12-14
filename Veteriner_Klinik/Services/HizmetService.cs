
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Data;
using Veteriner_Klinik.Models;

namespace Veteriner_Klinik.Services
{
    public class HizmetService : IHizmetService
    {
        private readonly AppDbContext _db;

        public HizmetService(AppDbContext db)
        {
            _db = db;
        }
        public Task<bool> HizmetVarVeAktifMiAsync(int hizmetId) =>
        _db.Hizmetler.AnyAsync(h => h.Id == hizmetId && h.Aktif);

        public Task<List<Hizmet>> AktifHizmetleriGetirAsync() =>//mcp için yeni yazdım.
        _db.Hizmetler
        .AsNoTracking()
        .Where(h => h.Aktif)
        .OrderBy(h => h.HizmetAdi)//bunu hizmetadi olarak değiştirdim.
        .ToListAsync();
    }
}
