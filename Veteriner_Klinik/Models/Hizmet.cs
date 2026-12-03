using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur. Boş bırakılamaz.")]
        [StringLength(100)]
        [Display(Name = "Hizmet Adı")]
        public string HizmetAdi { get; set; } = "";

        [Range(15,120, ErrorMessage ="Hizmetlerimiz 15 ile 120 dk arasında olmak zorundadır.")]
        [Display(Name ="Süre")]
        public int Sure {  get; set; }

        [Range(0, 200000, ErrorMessage = "Ücret geçerli bir değer aralığında olmalıdır.")]
        [Display(Name = "Ücret")]
        public decimal Ucret {  get; set; }

        //hizmetler kalıcı olarak silinmeyecek. aktiflik sutununda true ve false olarak ilme görecek bu sayede ciro hesaplaması doğru olacak.
        [Display(Name = "Aktif")]
        public bool Aktif { get; set; } = true;

        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();//veteriner ve hizmet kısmındaki çoka çok ilişki için 
        //ef core de oluşturması açısından bu list i oluşturdum
    }
}
