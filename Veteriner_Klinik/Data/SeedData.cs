using Microsoft.AspNetCore.Identity;
using Veteriner_Klinik.Models;
namespace Veteriner_Klinik.Data
{
    public class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider sp)
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

            //roller. 3 tane rol olacak.
            foreach (var rol in new[] { "Admin", "Veteriner", "Uye" })
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            //admin için gerekli bilgiler 
            const string adminEmail = "b241210021@sakarya.edu.tr";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    Ad = "Admin",
                    Soyad = "Kullanıcı"
                };

                var sonuc = await userManager.CreateAsync(admin, "sau");
                if (sonuc.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            //klinik bilgileri
            if (!db.Klinikler.Any())
            {
                db.Klinikler.Add(new Klinik
                {
                    Ad = "Pati Veteriner Kliniği",
                    Adres = "Serdivan, Sakarya",
                    Telefon = "0264 000 00 00",
                    AcilisSaati = new TimeOnly(9, 0),
                    KapanisSaati = new TimeOnly(20, 0)
                });
                await db.SaveChangesAsync();//ekleme işlemini gerçekten veri tabanına yazan kod
            }
        }
    }
}
