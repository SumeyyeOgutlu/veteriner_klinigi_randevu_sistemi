using Veteriner_Klinik.Dtos;

namespace Veteriner_Klinik.Services
{
    public interface IRaporService
    {
        Task<CiroRaporuDto> HizmetCiroRaporuGetirAsync(DateTime? baslangic, DateTime? bitis);
    }
}
