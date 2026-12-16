using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Dtos;

// Entity → DTO dönüşümleri tek yerde
public static class DtoDonusumleri
{
    public static AsiDto ToDto(this AsiKaydi a) =>
        new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi);

    public static EvcilHayvanDto ToDto(this EvcilHayvan e) =>
        new(e.Id, e.Ad, e.Tur, e.Irk, e.DogumTarihi, e.Kilo);

    // Randevu için EvcilHayvan, Hizmet ve Veteriner Include edilmiş olmalı
    public static RandevuDto ToDto(this Randevu r) =>
        new(r.Id, r.EvcilHayvan?.Ad ?? "", r.Hizmet?.Ad ?? "", r.Veteriner?.AdSoyad ?? "",
            r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret,
            r.Durum.GorunenAd(), r.MuayeneNotu);
}
