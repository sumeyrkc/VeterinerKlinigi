namespace VeterinerKlinigi.Models;

// DayOfWeek değerlerini Türkçe gün adına çevirir
public static class TurkceGunler
{
    public static string Ad(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };

    // Pazartesiden başlayan gün sırası (açılır listede kullanmak için)
    public static readonly DayOfWeek[] Sirali =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
        DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };
}