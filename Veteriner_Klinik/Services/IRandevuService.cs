using Veteriner_Klinik.Models;
using static Veteriner_Klinik.Services.RandevuModelleri;

namespace Veteriner_Klinik.Services
{
    public interface IRandevuService
    {
        // Bir hizmet için, verilen günde randevu alınabilecek tüm saatleri döner(isteğe bağlı tek hekime filtrelenir)
        Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);

        // Tüm kuralları kontrol edip randevuyu "Bekliyor" olarak oluşturur
        Task<RandevuSonuc> RandevuOlusturAsync(string kullaniciId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic);

        // Üyenin kendi randevusunu iptal etmesi
        Task<RandevuSonuc> UyeIptalAsync(string kullaniciId, int randevuId);
    }
}
