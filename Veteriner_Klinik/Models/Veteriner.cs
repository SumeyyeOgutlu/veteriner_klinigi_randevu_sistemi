using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Veteriner_Klinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad kısmı zorunludur. Boş bırakilamaz.")]
        [StringLength(50)]
        [RegularExpression(@"^[\p{L}\s'-]+$", ErrorMessage = "Ad yalnızca harf içermelidir.")]
        [Display(Name = "Ad")]
        public string Ad {  get; set; }

        [Required(ErrorMessage = "Soyad kısmı zorunludur. Boş bırakilamaz.")]
        [StringLength(50)]
        [RegularExpression(@"^[\p{L}\s'-]+$", ErrorMessage = "Soyad yalnızca harf içermelidir.")]
        [Display(Name = "Soyad")]
        public string Soyad {  get; set; }

        [NotMapped]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad => $"{Ad} {Soyad}";

        [Display(Name = "Aktif")]
        public bool Aktif { get; set; } = true;

        [StringLength(250)]
        [Display(Name = "Uzmanlık Alanları")]
        public string? Uzmanlik { get; set; }   

        public string? UserId { get; set; }        // giriş yapan veteriner hesabı
        public ApplicationUser? User { get; set; }

        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    }
}
