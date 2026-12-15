using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Boş bir randevu aralığı (hangi veteriner, hangi saat)
public record UygunSaat(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

// Servis metotlarının ortak sonuç tipi: başarılı mı, değilse neden?
public class RandevuSonucu
{
    public bool Basarili { get; init; }
    public string? Hata { get; init; }
    public Randevu? Randevu { get; init; }

    public static RandevuSonucu Basari(Randevu randevu) => new() { Basarili = true, Randevu = randevu };
    public static RandevuSonucu Hatali(string mesaj) => new() { Basarili = false, Hata = mesaj };
}

// Randevu iş kuralları TEK BURADA yazılır.
// MVC sayfaları, REST API ve MCP araçları hep bu servisi kullanır.
public interface IRandevuServisi
{
    Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null);

    Task<RandevuSonucu> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId,
                                            int veterinerId, DateTime baslangic);

    Task<RandevuSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum,
                                           string kullaniciId, bool adminMi);

    Task<RandevuSonucu> IptalEtAsync(int randevuId, string sahipId);

    Task<RandevuSonucu> MuayeneNotuKaydetAsync(int randevuId, string veterinerKullaniciId, string not);
}
