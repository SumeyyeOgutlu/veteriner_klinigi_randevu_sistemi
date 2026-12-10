namespace Veteriner_Klinik.Models
{
    public static class RandevuDurumuExtensions
    {
        public static string Ad(this RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "Onay Bekliyor",
            RandevuDurumu.Onaylandi => "Onaylandı",
            RandevuDurumu.Reddedildi => "Reddedildi",
            RandevuDurumu.Tamamlandi => "Tamamlandı",
            _ => "İptal Edildi"
        };

        // Bootstrap rozet sınıfı
        public static string Rozet(this RandevuDurumu durum) => durum switch
        {
            RandevuDurumu.Bekliyor => "bg-warning text-dark",
            RandevuDurumu.Onaylandi => "bg-success",
            RandevuDurumu.Reddedildi => "bg-danger",
            RandevuDurumu.Tamamlandi => "bg-primary",
            _ => "bg-secondary"
        };
    }
}
