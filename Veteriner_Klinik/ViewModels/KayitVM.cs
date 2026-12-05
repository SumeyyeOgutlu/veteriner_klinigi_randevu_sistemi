using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.ViewModels
{
    public class KayitVM
    {
        [Required(ErrorMessage = "Ad zorunludur. Boş bırakılamaz.")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-zÇĞİÖŞÜçğıöşüÂâÎîÛû\s'-]+$", ErrorMessage = "Ad yalnızca harf içermelidir.")]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Soyad zorunludur. Boş bırakılamaz.")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-zÇĞİÖŞÜçğıöşüÂâÎîÛû\s'-]+$", ErrorMessage = "Soyad yalnızca harf içermelidir.")]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = "";

        [Required(ErrorMessage = "E-posta zorunludur. Boş bırakılamaz.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Şifre zorunludur. Boş bırakılamaz.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = "";

        //şifre tekrarını sildim.
    }
}
