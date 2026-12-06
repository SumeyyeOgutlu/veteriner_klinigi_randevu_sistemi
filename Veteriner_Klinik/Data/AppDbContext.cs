using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Veteriner_Klinik.Models;
namespace Veteriner_Klinik.Data
{
    public class AppDbContext: IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        //ef core ile veri tabanındaki sutunları oluşturuyorum.
        public DbSet<Klinik> Klinikler => Set<Klinik>();
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
        public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Randevu> Randevular => Set<Randevu>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);//entity context kendi ayarlarını yapar. base ile çağırınca ayarlarını yapar

            //para ve kilo alanlarında virgülden sonra 2 basamak
            b.Entity<Hizmet>().Property(x => x.Ucret).HasPrecision(10, 2);
            b.Entity<Randevu>().Property(x => x.Ucret).HasPrecision(10, 2);
            b.Entity<EvcilHayvan>().Property(x => x.Kilo).HasPrecision(6, 2);

            //postgreSQL'de DateTime için saat dilimsiz sütun 
            b.Entity<Randevu>().Property(x => x.BaslangicZamani).HasColumnType("timestamp without time zone");
            b.Entity<Randevu>().Property(x => x.BitisZamani).HasColumnType("timestamp without time zone");
            b.Entity<Randevu>().Property(x => x.OdemeTarihi).HasColumnType("timestamp without time zone");

            //randevusu olan hayvan, hekim veya hizmet silinemesin (zincirleme silme olmasın)
            b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany().HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany().HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
            b.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany().HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
