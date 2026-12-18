using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VeterinerKlinigi.Models;

// enum'un Display adını döndürüyor
// Onaylandi yerine Onaylandı yazsın diye
public static class EnumUzantilari
{
    public static string GorunenAd(this Enum deger)
    {
        var uye = deger.GetType().GetMember(deger.ToString()).FirstOrDefault();
        var display = uye?.GetCustomAttribute<DisplayAttribute>();
        return display?.Name ?? deger.ToString();
    }
}
