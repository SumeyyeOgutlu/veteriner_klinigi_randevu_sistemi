using Veteriner_Klinik.Models;
using static Veteriner_Klinik.Services.RandevuModelleri;

namespace Veteriner_Klinik.Services
{
    public interface IRandevuService
    {
        /* // Bir hizmet için, verilen günde randevu alınabilecek tüm saatleri döner(isteğe bağlı tek hekime filtrelenir)
         Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);

         // Tüm kuralları kontrol edip randevuyu "Bekliyor" olarak oluşturur
         Task<RandevuSonuc> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic);

         // Üyenin kendi randevusunu iptal etmesi
         Task<RandevuSonuc> UyeIptalAsync(string kullaniciId, int randevuId);*/

        // Bir hizmet için, verilen günde randevu alınabilecek tüm saatleri döner (isteğe bağlı tek hekime filtrelenir)
        Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null, int? haricRandevuId = null);

        // Tüm kuralları kontrol edip randevuyu "Bekliyor" olarak oluşturur
        Task<RandevuSonuc> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic);

        // Üyenin kendi randevusunu iptal etmesi
        Task<RandevuSonuc> UyeIptalAsync(string kullaniciId, int randevuId);

        // Üye (yalnızca Bekliyor durumundaki kendi randevusunu) veya Admin randevunun hekim, tarih ve saatini günceller
        Task<RandevuSonuc> RandevuYenidenPlanlaAsync(int randevuId, string kullaniciId, bool adminMi, int yeniVeterinerId, DateTime yeniBaslangic);
        // --- Onay, red ve tamamlama ---

        // Veteriner (kendi randevusu) veya admin (herhangi bir randevu) onaylar
        Task<RandevuSonuc> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi);

        // Veteriner (kendi randevusu) veya admin (herhangi bir randevu) reddeder
        Task<RandevuSonuc> ReddetAsync(int randevuId, string kullaniciId, bool adminMi);

        // Yalnızca ilgili veteriner: onaylı randevuyu tamamlar ve muayene notunu kaydeder
        Task<RandevuSonuc> TamamlaAsync(int randevuId, string kullaniciId, string? muayeneNotu);

        // Yalnızca ilgili veteriner: tamamlanmış randevunun muayene notunu ekler veya günceller
        Task<RandevuSonuc> NotKaydetAsync(int randevuId, string kullaniciId, string? muayeneNotu);

        // Admin: yalnızca reddedilmiş veya iptal edilmiş randevuyu siler.
        // Yetki kontrolü serviste değil, çağıran admin controller'ındadır; başka yerden çağrılırsa yetki ayrıca kontrol edilmelidir.
        Task<RandevuSonuc> SilAsync(int randevuId);
    }
}
