using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Uzmanlik { get; set; } = string.Empty;   // örn: "Küçük hayvan, Cerrahi"

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // Veterinerin sisteme giriş yaptığı kullanıcı hesabının Id'si (Identity)
    public string? KullaniciId { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}