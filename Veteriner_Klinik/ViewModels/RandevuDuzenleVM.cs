using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.ViewModels
{
    public class RandevuDuzenleVM
    {
        public int Id { get; set; }
        public string HayvanAd { get; set; } = "";
        public int HizmetId { get; set; }
        public string HizmetAd { get; set; } = "";
        public int Sure { get; set; }

        [Required(ErrorMessage = "Lütfen bir tarih seçiniz.")]
        [Display(Name = "Yeni Tarih")]
        public DateOnly? Tarih { get; set; }

        [Required(ErrorMessage = "Lütfen uygun saatlerden birini seçiniz.")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Lütfen uygun saatlerden birini seçiniz.")]
        public string? Baslangic { get; set; }
    }
}
