using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.ViewModels
{
    public class VeterinerFormVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad zorunlu alandır. Boş bırakılamaz.")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-zÇĞİÖŞÜçğıöşüÂâÎîÛû\s'-]+$", ErrorMessage = "Ad yalnızca harf içermelidir.")]
        [Display(Name = "Ad")]
        public string Ad { get; set; } 

        [Required(ErrorMessage = "Soyad zorunlu alandır. Boş bırakılamaz.")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-zÇĞİÖŞÜçğıöşüÂâÎîÛû\s'-]+$", ErrorMessage = "Soyad yalnızca harf içermelidir.")]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; }

        [StringLength(250)]
        [Display(Name = "Uzmanlık Alanları")]
        public string? Uzmanlik { get; set; }

        //sadece create'te doldurulur; Edit'te e-posta değiştirilmez. doğrulama e-posta üzerinden yapılıyor çünkü
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = "";

        //sadece create'te kullanılır
        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = "";

        [Display(Name = "Aktif")]
        public bool Aktif { get; set; } = true;

        public List<HizmetSecenekVM> Hizmetler { get; set; } = new List<HizmetSecenekVM>();
    }
   
    public class HizmetSecenekVM
    {
        public int Id { get; set; }
        public string Ad { get; set; } = "";
        public bool Secili { get; set; }
    }
}

