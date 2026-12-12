namespace Veteriner_Klinik.Dtos
{
    public class UygunSaatDto
    {
        public string Baslangic { get; set; } = "";
        public string Bitis { get; set; } = "";
    }
    public class UygunHekimDto
    {
        public int VeterinerId { get; set; }
        public string AdSoyad { get; set; } = "";
        public string? Uzmanlik { get; set; }
        public List<UygunSaatDto> Saatler { get; set; } = new();
    }
}
