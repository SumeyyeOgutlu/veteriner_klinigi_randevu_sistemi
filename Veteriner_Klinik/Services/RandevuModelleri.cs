using Veteriner_Klinik.Models;

namespace Veteriner_Klinik.Services
{
    public class RandevuModelleri
    {
        // Randevu alınabilecek bir saat dilimi
        public class UygunSaat
        {
            public int VeterinerId { get; set; }
            public string VeterinerAdSoyad { get; set; } = "";
            public DateTime Baslangic { get; set; }
            public DateTime Bitis { get; set; }
        }

        // Servis işlemlerinin sonucu: başarılı mı, kullanıcıya gösterilecek mesaj ne?
        public class RandevuSonuc
        {
            public bool Basarili { get; set; }
            public string Mesaj { get; set; } = "";
            public Randevu? Randevu { get; set; }

            public static RandevuSonuc Basari(string mesaj, Randevu randevu) =>
                new RandevuSonuc { Basarili = true, Mesaj = mesaj, Randevu = randevu };

            public static RandevuSonuc Hata(string mesaj) =>
                new RandevuSonuc { Basarili = false, Mesaj = mesaj };
        }
    }
}
