using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinerKlinigi.Models;

// Enum değerlerinin [Display(Name = "...")] ile verilen Türkçe adını döndürür
// Örn: RandevuDurumu.Onaylandi.GorunenAd() → "Onaylandı"
public static class EnumUzantilari
{
    public static string GorunenAd(this Enum deger)
    {
        var uye = deger.GetType().GetMember(deger.ToString()).FirstOrDefault();
        var display = uye?.GetCustomAttribute<DisplayAttribute>();
        return display?.Name ?? deger.ToString();
    }
}
