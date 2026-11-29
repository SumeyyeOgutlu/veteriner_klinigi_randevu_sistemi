using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.Models
{
    public class Klinik
    {
        public int Id { get; set; }
        [Required(ErrorMessage ="Klinik adı zorunlu alandır. Boş bırakılamaz.")]
        [StringLength(100)]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = "";

        [StringLength(250, MinimumLength =15)]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = "";

        [Display(Name = "Açılış saati")]
        public TimeOnly AcilisSaati {  get; set; }

        [Display(Name = "Kapanış saati")]
        public TimeOnly KapanisSaati {  get; set; }
    }
}
