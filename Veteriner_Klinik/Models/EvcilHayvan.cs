using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur. Boş bırakilamaz.")]
        [StringLength(50)]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = "";

        [Required(ErrorMessage = "Tür zorunludur. Boş bırakilamaz.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = "";

        [StringLength(50)]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; }

        [Range(0.1, 500, ErrorMessage = "Kilo 0,1 ile 500 arasında olmalıdır.")]
        [Display(Name = "Kilo")]
        public decimal Kilo { get; set; }

        [Display(Name = "Fotoğraf")]
        public string? FotoYolu { get; set; }

        public string SahipId { get; set; } = "";
        public ApplicationUser? Sahip { get; set; }

        public ICollection<AsiKaydi> Asilar { get; set; } = new List<AsiKaydi>();
    }
}
