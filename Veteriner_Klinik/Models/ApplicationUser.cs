using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;
namespace Veteriner_Klinik.Models
{
    public class ApplicationUser : IdentityUser
    {
        //identity hazır sınıfı genişlettim. kayıt, girşi, şifre, rol kısımları identity yönetir. ben ad soyad ekledim fazladan.
        //public string AdSoyad { get; set; } = "";
        // sisteme giriş yapan kişi isimleri database oluşturur. rolleri sonra ekleyeceğim
        public string Ad { get; set; } = "";
        public string Soyad { get; set; } = "";

        [NotMapped]
        public string AdSoyad => $"{Ad} {Soyad}".Trim();


    }
}
