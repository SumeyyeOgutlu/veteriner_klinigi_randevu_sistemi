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
    }
}
