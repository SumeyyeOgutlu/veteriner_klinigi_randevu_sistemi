namespace Veteriner_Klinik.Dtos
{
    public class HizmetCiroDto
    {
        public string HizmetAdi { get; set; } = "";
        public int RandevuSayisi { get; set; }
        public int TamamlananSayisi { get; set; }
        public decimal Ciro { get; set; }
    }
    public class CiroRaporuDto
    {
        public string? Baslangic { get; set; }
        public string? Bitis { get; set; }
        public List<HizmetCiroDto> Satirlar { get; set; } = new();
        public int ToplamRandevu { get; set; }
        public int ToplamTamamlanan { get; set; }
        public decimal ToplamCiro { get; set; }
    }
}
