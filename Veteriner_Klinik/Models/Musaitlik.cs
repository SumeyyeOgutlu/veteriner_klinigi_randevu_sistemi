
using System.ComponentModel.DataAnnotations;
namespace Veteriner_Klinik.Models
{
    public class Musaitlik
    {
        public int Id { get; set; } //primary key için.

        public int VeterinerId {  get; set; }//database deki sutun
        public Veteriner? Veteriner { get; set; }// ilgili id ye sahip veterinerin kendisini gösterir.

        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; }

        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; }

    }
}
