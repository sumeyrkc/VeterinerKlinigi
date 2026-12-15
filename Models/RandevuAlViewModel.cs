using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Models;

// "Randevu Al" sayfasının modeli (tablo değil, sayfa modeli)
public class RandevuAlViewModel
{
    // 1. adımda seçilenler
    public int? EvcilHayvanId { get; set; }
    public int? HizmetId { get; set; }
    public DateTime? Tarih { get; set; }

    // Açılır listeler
    public List<SelectListItem> Hayvanlar { get; set; } = new();
    public List<SelectListItem> Hizmetler { get; set; } = new();

    // 2. adım: arama sonucu
    public Hizmet? SeciliHizmet { get; set; }
    public List<UygunSaat> UygunSaatler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();   // hizmeti veren veterinerler

    public bool Arandi => EvcilHayvanId != null && HizmetId != null && Tarih != null;
}
