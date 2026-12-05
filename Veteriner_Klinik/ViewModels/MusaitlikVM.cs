using System.ComponentModel.DataAnnotations;
using Veteriner_Klinik.Models;
namespace Veteriner_Klinik.ViewModels
{
    public class MusaitlikFormVM
    {
        public int VeterinerId { get; set; }

        [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Lütfen geçerli bir gün seçiniz.")]
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;//gun attributünü int türünde yazıp casting yapmak istemediğim için burada 
                                                              //direkt dayofweek ile tanımladım.

        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; } = new TimeOnly(9, 0);

        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; } = new TimeOnly(12, 0);
    }
    public class MusaitlikSayfaVM
    {
        public Veteriner Veteriner { get; set; } = null!;
        public Klinik? Klinik { get; set; }
        public List<Musaitlik> Liste { get; set; } = new List<Musaitlik>();
        public MusaitlikFormVM Form { get; set; } = new MusaitlikFormVM();
    }

    // Gün adlarını Türkçe göstermek ve haftayı Pazartesi'den başlatmak için yardımcı sınıf
    public static class GunYardimci
    {
        public static readonly DayOfWeek[] Sirali =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        public static string Ad(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            _ => "Pazar"
        };
    }
}
