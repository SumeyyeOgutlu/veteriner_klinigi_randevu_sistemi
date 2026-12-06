using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Başlangıç")]
        public DateTime BaslangicZamani { get; set; }

        [Display(Name = "Bitiş")]
        public DateTime BitisZamani { get; set; }

        //randevu anındaki değerler saklanır.yani admin bir hizmetin süresini değiştirirse değişimden önceki randdevularda değişiklik olmaz.
        [Display(Name = "Süre")]
        public int Sure { get; set; }

        [Display(Name = "Ücret")]
        public decimal Ucret { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        //ödeme bilgileri. randevu tamamlandıktan sonra üye ödeme yapar.
        [Display(Name = "Ödendi mi?")]
        public bool Odendi { get; set; } = false;

        [Display(Name = "Ödeme Tarihi")]
        public DateTime? OdemeTarihi { get; set; }

        [Display(Name = "Ödeme Yöntemi")]
        public OdemeTuru? OdemeYontemi { get; set; }
    }
}
