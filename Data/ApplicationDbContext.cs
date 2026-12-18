using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

// IdentityDbContext kullanıyorum, kullanıcı ve rol tabloları da geliyor
public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // tablolar
    public DbSet<Klinik> Klinikler { get; set; }
    public DbSet<Hizmet> Hizmetler { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<Musaitlik> Musaitlikler { get; set; }
    public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
    public DbSet<AsiKaydi> AsiKayitlari { get; set; }
    public DbSet<Randevu> Randevular { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // bu olmazsa Identity tabloları oluşmuyor
        base.OnModelCreating(builder);

        // randevusu olan veteriner veya hizmet silinemesin
        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // başlangıç verileri
        builder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "Pati Veteriner Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeSpan(9, 0, 0),
            KapanisSaati = new TimeSpan(18, 0, 0)
        });

        builder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 500 },
            new Hizmet { Id = 2, Ad = "Aşı", SureDakika = 15, Ucret = 350 },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 3000 },
            new Hizmet { Id = 4, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1500 },
            new Hizmet { Id = 5, Ad = "Tıraş ve Bakım", SureDakika = 60, Ucret = 800 }
        );
    }
}