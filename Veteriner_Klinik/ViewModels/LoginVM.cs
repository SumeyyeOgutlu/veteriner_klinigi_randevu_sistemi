using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.ViewModels
{
    public class LoginVM
    {
        [Required(ErrorMessage = "E-posta zorunludur. Boş bırakılamaz.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Şifre zorunludur. Boş bırakılamaz.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = "";

        [Display(Name = "Beni Hatırla")]
        public bool RememberMe { get; set; }
    }
}
