using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class RandevuServisi : IRandevuServisi
{
    // Uygun saatler kaç dakikada bir listelensin (09:00, 09:15, 09:30...)
    private const int SlotAraligiDakika = 15;

    // Çakışma hesabına dahil edilen durumlar (reddedilen/iptal edilen yer kaplamaz)
    private static readonly RandevuDurumu[] AktifDurumlar =
        { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    private readonly ApplicationDbContext _context;

    public RandevuServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    // İki zaman aralığı çakışıyor mu? (A başlangıcı < B bitişi VE B başlangıcı < A bitişi)
    private static bool Cakisiyor(DateTime bas1, DateTime bit1, DateTime bas2, DateTime bit2)
        => bas1 < bit2 && bas2 < bit1;

    // ------------------------------------------------------------------
    // Seçilen gün ve hizmet için boş saatleri hesaplar
    // ------------------------------------------------------------------
    public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return new List<UygunSaat>();

        var gun = tarih.Date;
        var gunSonu = gun.AddDays(1);
        var haftaninGunu = gun.DayOfWeek;
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

        // LINQ: bu hizmeti verebilen (ve istenirse belirli) veterinerler + o günkü müsaitlikleri
        var veterinerler = await _context.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == haftaninGunu))
            .ToListAsync();

        var veterinerIdleri = veterinerler.Select(v => v.Id).ToList();

        // O günkü aktif randevular
        var randevular = await _context.Randevular
            .Where(r => veterinerIdleri.Contains(r.VeterinerId)
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gun && r.BaslangicZamani < gunSonu)
            .ToListAsync();

        var sonuc = new List<UygunSaat>();

        foreach (var veteriner in veterinerler)
        {
            foreach (var musaitlik in veteriner.Musaitlikler.OrderBy(m => m.BaslangicSaati))
            {
                // Müsaitlik aralığını 15 dakikalık adımlarla tara
                for (var saat = musaitlik.BaslangicSaati;
                     saat + sure <= musaitlik.BitisSaati;
                     saat += TimeSpan.FromMinutes(SlotAraligiDakika))
                {
                    var baslangic = gun + saat;
                    var bitis = baslangic + sure;   // hizmet süresi dahil

                    if (baslangic <= DateTime.Now)
                        continue;   // geçmiş saatler listelenmez

                    bool dolu = randevular.Any(r =>
                        r.VeterinerId == veteriner.Id &&
                        Cakisiyor(baslangic, bitis, r.BaslangicZamani, r.BitisZamani));

                    if (!dolu)
                        sonuc.Add(new UygunSaat(veteriner.Id, veteriner.AdSoyad, baslangic, bitis));
                }
            }
        }

        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
    }

    // ------------------------------------------------------------------
    // Yeni randevu ("Bekliyor" durumunda). Uygun değilse NEDENİNİ döndürür.
    // ------------------------------------------------------------------
    public async Task<RandevuSonucu> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId,
                                                         int veterinerId, DateTime baslangic)
    {
        // 1) Hayvan bu kullanıcıya mı ait?
        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);
        if (hayvan == null)
            return RandevuSonucu.Hatali("Evcil hayvan bulunamadı.");

        // 2) Hizmet ve veteriner var mı?
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return RandevuSonucu.Hatali("Hizmet bulunamadı.");

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
            return RandevuSonucu.Hatali("Veteriner bulunamadı.");

        // 3) Veteriner bu hizmeti veriyor mu?
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            return RandevuSonucu.Hatali($"{veteriner.AdSoyad}, '{hizmet.Ad}' hizmetini vermiyor.");

        // 4) Geçmiş zamana randevu olmaz
        if (baslangic <= DateTime.Now)
            return RandevuSonucu.Hatali("Geçmiş bir zamana randevu alınamaz.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);   // hizmet süresi dahil

        // 5) Veterinerin müsaitlik saatleri içinde mi?
        bool musait = veteriner.Musaitlikler.Any(m =>
            m.Gun == baslangic.DayOfWeek &&
            m.BaslangicSaati <= baslangic.TimeOfDay &&
            bitis.TimeOfDay <= m.BitisSaati &&
            bitis.Date == baslangic.Date);

        if (!musait)
            return RandevuSonucu.Hatali(
                $"{veteriner.AdSoyad}, {TurkceGunler.Ad(baslangic.DayOfWeek)} günü " +
                $"{baslangic:HH:mm}-{bitis:HH:mm} arasında müsait değil.");

        var gun = baslangic.Date;
        var gunSonu = gun.AddDays(1);

        // 6) Veterinerin o saatte başka randevusu var mı? (süre dahil çakışma)
        var veterinerinRandevulari = await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gun && r.BaslangicZamani < gunSonu)
            .ToListAsync();

        var cakisan = veterinerinRandevulari
            .FirstOrDefault(r => Cakisiyor(baslangic, bitis, r.BaslangicZamani, r.BitisZamani));

        if (cakisan != null)
            return RandevuSonucu.Hatali(
                $"Bu saat dolu: {veteriner.AdSoyad} için {cakisan.BaslangicZamani:HH:mm}-" +
                $"{cakisan.BitisZamani:HH:mm} arasında başka bir randevu var.");

        // 7) Aynı hayvanın aynı saatte başka randevusu var mı?
        var hayvaninRandevulari = await _context.Randevular
            .Where(r => r.EvcilHayvanId == evcilHayvanId
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gun && r.BaslangicZamani < gunSonu)
            .ToListAsync();

        if (hayvaninRandevulari.Any(r => Cakisiyor(baslangic, bitis, r.BaslangicZamani, r.BitisZamani)))
            return RandevuSonucu.Hatali($"{hayvan.Ad} için bu saatte başka bir randevu zaten var.");

        // Hepsi tamam → randevuyu "Bekliyor" olarak oluştur
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic,
            SureDakika = hizmet.SureDakika,   // o anki süre ve ücret saklanır
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return RandevuSonucu.Basari(randevu);
    }

    // ------------------------------------------------------------------
    // Onayla / Reddet / Tamamla (Admin veya randevunun veterineri)
    // ------------------------------------------------------------------
    public async Task<RandevuSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum,
                                                        string kullaniciId, bool adminMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.");

        // Yetki: Admin her randevuyu, veteriner sadece kendi randevusunu yönetir
        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return RandevuSonucu.Hatali("Bu randevu üzerinde yetkiniz yok.");

        // İzin verilen durum geçişleri
        bool gecerli = (randevu.Durum, yeniDurum) switch
        {
            (RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi) => true,
            (RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi) => true,
            (RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi) => true,
            (RandevuDurumu.Onaylandi, RandevuDurumu.IptalEdildi) => true,
            _ => false
        };

        if (!gecerli)
            return RandevuSonucu.Hatali(
                $"'{randevu.Durum.GorunenAd()}' durumundaki randevu '{yeniDurum.GorunenAd()}' yapılamaz.");

        randevu.Durum = yeniDurum;
        await _context.SaveChangesAsync();

        return RandevuSonucu.Basari(randevu);
    }

    // ------------------------------------------------------------------
    // Hayvan sahibi kendi randevusunu iptal eder
    // ------------------------------------------------------------------
    public async Task<RandevuSonucu> IptalEtAsync(int randevuId, string sahipId)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);

        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.");

        if (!AktifDurumlar.Contains(randevu.Durum))
            return RandevuSonucu.Hatali("Sadece bekleyen veya onaylanmış randevular iptal edilebilir.");

        if (randevu.BaslangicZamani <= DateTime.Now)
            return RandevuSonucu.Hatali("Geçmiş bir randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _context.SaveChangesAsync();

        return RandevuSonucu.Basari(randevu);
    }

    // ------------------------------------------------------------------
    // Veteriner muayene notu girer → randevu "Tamamlandı" olur
    // ------------------------------------------------------------------
    public async Task<RandevuSonucu> MuayeneNotuKaydetAsync(int randevuId, string veterinerKullaniciId, string not)
    {
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.");

        if (randevu.Veteriner?.KullaniciId != veterinerKullaniciId)
            return RandevuSonucu.Hatali("Bu randevu üzerinde yetkiniz yok.");

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            return RandevuSonucu.Hatali("Muayene notu sadece onaylanmış veya tamamlanmış randevulara girilebilir.");

        if (string.IsNullOrWhiteSpace(not))
            return RandevuSonucu.Hatali("Muayene notu boş olamaz.");

        randevu.MuayeneNotu = not.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _context.SaveChangesAsync();

        return RandevuSonucu.Basari(randevu);
    }
}
