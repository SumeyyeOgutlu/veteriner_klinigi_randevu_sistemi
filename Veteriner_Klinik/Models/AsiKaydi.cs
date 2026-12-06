using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur. Boş bırakilamaz.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = "";

        [Required(ErrorMessage = "Aşı tarihi alanı zorunludur. Boş bırakilamaz.")]
        [Display(Name = "Aşının Yapıldığı Tarih")]
        public DateOnly YapilmaTarihi { get; set; }

        [Display(Name = "Sonraki Doz Tarihi")]
        public DateOnly? SonrakiDozTarihi { get; set; }
    }
}
