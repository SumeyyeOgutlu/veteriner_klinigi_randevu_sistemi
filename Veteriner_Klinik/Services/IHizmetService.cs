using Veteriner_Klinik.Models;

namespace Veteriner_Klinik.Services
{
    public interface IHizmetService
    {
        // Verilen ID'ye sahip aktif bir hizmet var mı kontrol eder
        Task<bool> HizmetVarVeAktifMiAsync(int hizmetId);
        Task<List<Hizmet>> AktifHizmetleriGetirAsync();//mpc için bu ekledim.yeni
    }
}
