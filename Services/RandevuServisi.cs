using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

public class RandevuServisi : IRandevuServisi
{
    // saatler 15 dakikada bir listeleniyor
    private const int SlotAraligiDakika = 15;

    // sadece bunlar çakışma sayılıyor, reddedilen ve iptal edilenler saati boşaltıyor
    private static readonly RandevuDurumu[] AktifDurumlar =
        { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    private readonly ApplicationDbContext _context;

    public RandevuServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    // biri bitmeden diğeri başlıyorsa çakışma var
    private static bool Cakisiyor(DateTime bas1, DateTime bit1, DateTime bas2, DateTime bit2)
        => bas1 < bit2 && bas2 < bit1;

    // seçilen gün ve hizmete göre boş saatler
    public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return new List<UygunSaat>();

        var gun = tarih.Date;
        var gunSonu = gun.AddDays(1);
        var haftaninGunu = gun.DayOfWeek;
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

        // bu hizmeti veren veterinerler ve o günkü müsaitlikleri
        var veterinerler = await _context.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == haftaninGunu))
            .ToListAsync();

        var veterinerIdleri = veterinerler.Select(v => v.Id).ToList();

        // o günün randevuları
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
                // müsaitliği 15 dk aralıklarla dolaş
                for (var saat = musaitlik.BaslangicSaati;
                     saat + sure <= musaitlik.BitisSaati;
                     saat += TimeSpan.FromMinutes(SlotAraligiDakika))
                {
                    var baslangic = gun + saat;
                    var bitis = baslangic + sure;   // bitiş = başlangıç + hizmet süresi

                    if (baslangic <= DateTime.Now)
                        continue;   // geçmiş saatleri gösterme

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

    // yeni randevu, uygun değilse nedenini döndürüyor
    public async Task<RandevuSonucu> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId,
                                                         int veterinerId, DateTime baslangic)
    {
        // 1) hayvan bu kullanıcının mı
        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipId);
        if (hayvan == null)
            return RandevuSonucu.Hatali("Evcil hayvan bulunamadı.");

        // 2) hizmet ve veteriner var mı
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
            return RandevuSonucu.Hatali("Hizmet bulunamadı.");

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
            return RandevuSonucu.Hatali("Veteriner bulunamadı.");

        // 3) veteriner bu hizmeti veriyor mu
        if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
            return RandevuSonucu.Hatali($"{veteriner.AdSoyad}, '{hizmet.Ad}' hizmetini vermiyor.");

        // 4) geçmişe randevu olmaz
        if (baslangic <= DateTime.Now)
            return RandevuSonucu.Hatali("Geçmiş bir zamana randevu alınamaz.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);   // bitiş = başlangıç + hizmet süresi

        // 5) müsaitlik saatleri içinde mi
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

        // 6) veterinerin o saatte başka randevusu olmasın (süre dahil)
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

        // 7) hayvanın aynı saatte başka randevusu olmasın
        var hayvaninRandevulari = await _context.Randevular
            .Where(r => r.EvcilHayvanId == evcilHayvanId
                        && AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gun && r.BaslangicZamani < gunSonu)
            .ToListAsync();

        if (hayvaninRandevulari.Any(r => Cakisiyor(baslangic, bitis, r.BaslangicZamani, r.BitisZamani)))
            return RandevuSonucu.Hatali($"{hayvan.Ad} için bu saatte başka bir randevu zaten var.");

        // sorun yoksa randevu Bekliyor olarak kaydediliyor
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic,
            SureDakika = hizmet.SureDakika,   // o anki süre ve fiyatı kaydediyorum
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return RandevuSonucu.Basari(randevu);
    }

    // durum değiştirme (admin ya da randevunun veterineri)
    public async Task<RandevuSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum,
                                                        string kullaniciId, bool adminMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.");

        // admin hepsini, veteriner sadece kendi randevusunu değiştirebilir
        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return RandevuSonucu.Hatali("Bu randevu üzerinde yetkiniz yok.");

        // hangi durumdan hangisine geçilebilir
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

    // kullanıcının kendi randevusunu iptal etmesi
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

    // muayene notu girilince randevu tamamlanıyor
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
