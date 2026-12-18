using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Dtos;

// API'de entity yerine bunları döndürüyorum, SahipId gibi alanlar dışarı çıkmasın diye

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, string Uzmanlik, List<string> Hizmetler);

public record UygunSaatDto(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateTime DogumTarihi, decimal Kilo);

public record AsiDto(int Id, string AsiAdi, DateTime YapildigiTarih, DateTime? SonrakiDozTarihi);

public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record RandevuDto(int Id, string HayvanAdi, string Hizmet, string Veteriner,
                         DateTime Baslangic, DateTime Bitis, int SureDakika, decimal Ucret,
                         string Durum, string? MuayeneNotu);

public record HizmetRaporDto(string Hizmet, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public record HataDto(string Hata);

// POST api/randevular için gelen veri
public class RandevuOlusturDto
{
    [Required(ErrorMessage = "EvcilHayvanId zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "HizmetId zorunludur.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "VeterinerId zorunludur.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Baslangic zorunludur.")]
    public DateTime? Baslangic { get; set; }
}
