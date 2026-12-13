namespace Veteriner_Klinik.Dtos
{
    public class AsiDto
    {
        public string AsiAdi { get; set; } = "";
        public string YapilmaTarihi { get; set; } = "";
        public string? SonrakiDozTarihi { get; set; }
    }
    public class AsiGecmisiDto
    {
        public int HayvanId { get; set; }
        public string HayvanAdi { get; set; } = "";
        public List<AsiDto> Gecmis { get; set; } = new();
        public List<AsiDto> Yaklasan { get; set; } = new();
    }
}
