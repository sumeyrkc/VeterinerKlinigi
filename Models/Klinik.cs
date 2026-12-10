using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    [Display(Name = "Adres")]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeSpan AcilisSaati { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan KapanisSaati { get; set; }
}