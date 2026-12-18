using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

// MCP araçları
// kuralları burada tekrar yazmadım, servisleri kullanıyorum
[McpServerToolType]
public static class KlinikAraclari
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // Türkçe karakterler bozulmasın
    };

    private static string Json(object nesne) => JsonSerializer.Serialize(nesne, JsonAyarlari);

    // anahtarla giriş yapan kullanıcının id'si
    private static string KullaniciId(IHttpContextAccessor erisim) =>
        erisim.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Kimliği doğrulanmamış istek.");

    // hizmetler (hizmetId buradan bulunuyor)
    [McpServerTool(Name = "hizmetler")]
    [Description("Klinikte sunulan hizmetleri (Id, ad, süre, ücret) listeler. Diğer araçlarda gereken hizmetId buradan öğrenilir.")]
    public static async Task<string> Hizmetler(ApplicationDbContext context)
    {
        var liste = await context.Hizmetler
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();

        return Json(liste);
    }

    // uygun_saatler
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ve tarih için o gün boş olan veteriner hekimleri ve saatleri listeler.")]
    public static async Task<string> UygunSaatler(
        IRandevuServisi randevuServisi,
        ApplicationDbContext context,
        [Description("Hizmetin Id'si (hizmetler aracından öğrenilir)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-18)")] string tarih)
    {
        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Hata: tarih yyyy-MM-dd biçiminde olmalıdır (ör. 2026-12-18).";

        var hizmet = await context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return "Hata: hizmet bulunamadı. Geçerli Id'ler için 'hizmetler' aracını kullanın.";

        var saatler = await randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun);
        if (!saatler.Any())
            return $"{gun:dd.MM.yyyy} tarihinde '{hizmet.Ad}' hizmeti için boş saat yok.";

        var hekimler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new
            {
                veterinerId = g.Key.VeterinerId,
                veteriner = g.Key.VeterinerAdi,
                bosSaatler = g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()
            })
            .ToList();

        return Json(new { hizmet = hizmet.Ad, sureDakika = hizmet.SureDakika, tarih = gun.ToString("yyyy-MM-dd"), hekimler });
    }

    // asi_takvimi
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının geçmiş aşılarını ve yaklaşan aşı tarihlerini döner. Örn: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public static async Task<string> AsiTakvimi(
        IAsiServisi asiServisi,
        IHttpContextAccessor erisim,
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        var takvimler = await asiServisi.AsiTakvimiAdaGoreAsync(KullaniciId(erisim), hayvanAdi);

        if (!takvimler.Any())
            return $"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.";

        return Json(takvimler);
    }

    // randevularim
    [McpServerTool(Name = "randevularim")]
    [Description("Kullanıcının evcil hayvanlarına ait randevuları (tarih, hizmet, hekim, durum) listeler.")]
    public static async Task<string> Randevularim(ApplicationDbContext context, IHttpContextAccessor erisim)
    {
        var kullaniciId = KullaniciId(erisim);

        var randevular = await context.Randevular
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        if (!randevular.Any())
            return "Henüz randevunuz yok.";

        return Json(randevular.Select(r => r.ToDto()).ToList());
    }

    // randevu_olustur (veri yazan araç)
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse veya çakışma varsa nedenini açıklar.")]
    public static async Task<string> RandevuOlustur(
        IRandevuServisi randevuServisi,
        ApplicationDbContext context,
        IHttpContextAccessor erisim,
        [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi,
        [Description("Hizmetin Id'si")] int hizmetId,
        [Description("Veterinerin Id'si (uygun_saatler aracından öğrenilir)")] int veterinerId,
        [Description("Randevu tarihi ve saati, yyyy-MM-dd HH:mm biçiminde (ör. 2026-12-18 10:30)")] string tarihSaat)
    {
        var kullaniciId = KullaniciId(erisim);

        if (!DateTime.TryParseExact(tarihSaat, new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm" },
                                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return "Hata: tarihSaat yyyy-MM-dd HH:mm biçiminde olmalıdır (ör. 2026-12-18 10:30).";

        // sadece kendi hayvanlarında arıyor
        var hayvanlar = await context.EvcilHayvanlar
            .Where(e => e.SahipId == kullaniciId && e.Ad == hayvanAdi)
            .ToListAsync();

        if (hayvanlar.Count == 0)
            return $"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.";
        if (hayvanlar.Count > 1)
            return $"'{hayvanAdi}' adında birden fazla hayvanınız var; lütfen web sitesinden randevu alın.";

        // kontrollerin hepsi serviste
        var sonuc = await randevuServisi.RandevuOlusturAsync(kullaniciId, hayvanlar[0].Id, hizmetId, veterinerId, baslangic);

        if (!sonuc.Basarili)
            return "Randevu oluşturulamadı: " + sonuc.Hata;

        var randevu = await context.Randevular
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .FirstAsync(r => r.Id == sonuc.Randevu!.Id);

        return "Randevu oluşturuldu, durumu 'Bekliyor' (klinik onayı bekleniyor):\n" + Json(randevu.ToDto());
    }
}
