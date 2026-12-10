using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.ViewModels
{
    public class RandevuAlVM
    {
        [Required(ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Lütfen bir hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Lütfen bir tarih seçiniz.")]
        [Display(Name = "Tarih")]
        public DateOnly? Tarih { get; set; }

        // Aşağıdaki ikisi, kullanıcı bir saat butonuna tıklayınca script tarafından doldurulur
        [Required(ErrorMessage = "Lütfen uygun saatlerden birini seçiniz.")]
        public int? VeterinerId { get; set; }

        [Required(ErrorMessage = "Lütfen uygun saatlerden birini seçiniz.")]
        public string? Baslangic { get; set; }
    }
}
