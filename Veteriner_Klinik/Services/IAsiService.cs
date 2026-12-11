using Veteriner_Klinik.Models;

namespace Veteriner_Klinik.Services
{
    public interface IAsiService
    {
        // Veterinerin randevusu bulunan hayvanları listeler
        Task<List<EvcilHayvan>> HekiminYetkiliHayvanlariniGetirAsync(string veterinerUserId);

        // Belirli bir hayvanın bu veterinere ait geçerli bir randevusu var mı?
        Task<bool> HekimHayvanaYetkiliMiAsync(string veterinerUserId, int evcilHayvanId);

        // Veterinerin yetkili olduğu hayvanların aşı kayıtlarını getirir
        Task<List<AsiKaydi>> HekimAsiKayitlariniGetirAsync(string veterinerUserId, int? hayvanId = null);

        // Tek bir aşı kaydını yetki kontrolüyle getirir
        Task<AsiKaydi?> HekimAsiKaydiGetirAsync(string veterinerUserId, int asiId);

        // CRUD işlemleri (Sonuç + hata mesajı döner)
        Task<(bool Basarili, string Mesaj)> AsiEkleAsync(string veterinerUserId, AsiKaydi model);
        Task<(bool Basarili, string Mesaj)> AsiGuncelleAsync(string veterinerUserId, AsiKaydi model);
        Task<(bool Basarili, string Mesaj)> AsiSilAsync(string veterinerUserId, int asiId);
    }
}
