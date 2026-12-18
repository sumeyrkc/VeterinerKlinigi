# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b231210013
- **Ad Soyad:** Sümeyra Akça
- **Ders Grubu:** 1-B
- **GitHub:** https://github.com/sumeyrkc/VeterinerKlinigi

---

## 1. Proje Tanıtımı

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama, bir veteriner kliniğinin
**hizmetlerini**, **veteriner hekimlerini** ve hekimlerin **müsaitlik saatlerini**,
evcil hayvanların **aşı geçmişini** ve hayvan sahiplerinin **randevularını** yönetir.

Uygulama tek klinik üzerine kurulmuştur. Öne çıkan özellikleri:

- Hayvan sahipleri üye olup birden fazla evcil hayvan ve aşı kaydı ekleyebilir.
- Randevu alırken sistem, hekimin **müsaitlik saatlerini** ve **önceki randevuları**
  (hizmet süresi dahil) dikkate alarak yalnızca boş saatleri listeler. Uygun olmayan bir
  saat seçilirse kullanıcıyı **nedeniyle birlikte** uyarır.
- Randevular **"Bekliyor"** durumunda oluşur. Admin veya ilgili veteriner onaylar ya da reddeder.
- Veteriner, tamamlanan randevu için **muayene notu** girer.
- **REST API** ile hekimler, uygun saatler, aşı takvimi ve ciro raporu sunulur (DTO + LINQ).
- **MCP sunucusu** sayesinde bir yapay zekâ asistanı "Pamuk'un bir sonraki aşısı ne zaman?"
  gibi sorulara cevabı doğrudan bu uygulamadan alabilir ve randevu oluşturabilir.

### Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veritabanı | SQL Server (LocalDB), Entity Framework Core (Code First, Migration), LINQ |
| Kimlik / Yetki | ASP.NET Core Identity, rol bazlı yetkilendirme |
| API | ASP.NET Core Web API (`[ApiController]`), DTO |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP C# SDK) |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery Validation |

### Roller

| Rol | Yetkiler |
|---|---|
| **Admin** | Klinik bilgileri, hizmet, veteriner ve müsaitlik yönetimi; tüm randevuları görme, onaylama, reddetme, silme; ciro raporu |
| **Veteriner** | Yalnızca kendi randevularını görme, onaylama/reddetme, muayene notu girme |
| **Üye** (hayvan sahibi) | Evcil hayvan ve aşı kaydı yönetimi, randevu alma/iptal, MCP anahtarı üretme |

Admin hesabı uygulama ilk çalıştığında otomatik oluşturulur:
**`b231210013@sakarya.edu.tr` / `sau`**

### Çalıştırma

1. Projeyi Visual Studio 2026 ile açın.
2. **Paket Yöneticisi Konsolu**'nda `Update-Database` komutunu çalıştırın (LocalDB veritabanı oluşur, roller ve admin hesabı ilk açılışta eklenir).
3. **F5** ile çalıştırın.

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string Uzmanlik
        string Telefon
        string KullaniciId FK
    }
    MUSAITLIK {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
        datetime OlusturmaTarihi
    }
    KULLANICI {
        string Id PK
        string Email
        string PasswordHash
    }

    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI ||--o| VETERINER : "giriş hesabı"
    VETERINER }o--o{ HIZMET : "verebildiği hizmetler"
    VETERINER ||--o{ MUSAITLIK : "çalışma saatleri"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : ""
    VETERINER ||--o{ RANDEVU : ""
    HIZMET ||--o{ RANDEVU : ""
```

**Açıklamalar**

- `KULLANICI`, ASP.NET Core Identity'nin `AspNetUsers` tablosudur. Roller `AspNetRoles` / `AspNetUserRoles` tablolarında tutulur.
- **Veteriner ↔ Hizmet** ilişkisi çoka-çoktur. EF Core ara tabloyu (`HizmetVeteriner`) otomatik oluşturur.
- **Randevu**, hizmetin süresini ve ücretini randevu anındaki değeriyle saklar. Hizmet fiyatı sonradan değişse de geçmiş randevular ve ciro raporu bozulmaz.
- `Durum`: `Bekliyor`, `Onaylandı`, `Reddedildi`, `Tamamlandı`, `İptal Edildi`.
- Randevusu olan veteriner veya hizmet silinemez (`DeleteBehavior.Restrict`).

---

## 3. Mimari: İş Kuralları Tek Yerde

```
 MVC Sayfaları ─┐
 REST API ──────┼──►  Services/RandevuServisi, AsiServisi  ──►  EF Core  ──►  SQL Server
 MCP Araçları ──┘          (iş kuralları burada)
```

Randevu oluşturma, uygun saat hesaplama, durum değiştirme ve muayene notu kuralları yalnızca
`Services/RandevuServisi.cs` içinde yazılıdır. MVC controller'ları, REST API ve MCP araçları bu
servisi kullanır.

**Randevu oluştururken yapılan kontroller:**
1. Evcil hayvan giriş yapan kullanıcıya ait mi?
2. Seçilen veteriner bu hizmeti veriyor mu?
3. Geçmiş bir zaman mı?
4. Saat, hekimin o günkü müsaitlik aralığının içinde mi?
5. Hekimin o saatte başka randevusu var mı? (**hizmet süresi dahil** çakışma: `yeniBaşlangıç < eskiBitiş && eskiBaşlangıç < yeniBitiş`)
6. Aynı hayvanın o saatte başka randevusu var mı?

**Yetkilendirme:** Üyeye ait her sorguda `SahipId == giriş yapan kullanıcı` şartı aranır.
Başka bir üyenin hayvanının, aşı kaydının veya randevusunun id'si adres çubuğuna yazılırsa
**404** döner. Veteriner yalnızca kendi randevularını görür ve yönetir.

---

## 4. Ekran Görüntüleri

### Üye Ol (istemci tarafı doğrulama)

Form gönderilmeden önce jQuery Validation ile Türkçe uyarılar gösterilir; aynı kurallar sunucuda da (`ModelState`) kontrol edilir. Kayıt olan kullanıcıya otomatik olarak **Üye** rolü verilir.

![Üye ol](docs/ekranlar/web-uye-ol.png)

### Admin

| Admin Paneli | Veteriner Yönetimi |
|---|---|
| ![Admin paneli](docs/ekranlar/web-admin-paneli.png) | ![Veterinerler](docs/ekranlar/web-veterinerler.png) |

| Hekim Müsaitlik Saatleri | Randevu Onay Ekranı (durum filtresi) |
|---|---|
| ![Müsaitlik](docs/ekranlar/web-musaitlik.png) | ![Admin randevular](docs/ekranlar/web-admin-randevular.png) |

### Üye (Hayvan Sahibi)

| Evcil Hayvanlarım | Randevularım |
|---|---|
| ![Evcil hayvanlarım](docs/ekranlar/web-evcil-hayvanlarim.png) | ![Randevularım](docs/ekranlar/web-randevularim.png) |

**Randevu Al:** Boş saatler, hekimin müsaitliği ve mevcut randevular (hizmet süresi dahil) dikkate alınarak
listelenir. Örnekte 21.12 10:00-10:30 arası dolu olduğu için 15 dakikalık Aşı hizmetinde 10:00 ve 10:15 listelenmiyor.

![Randevu al](docs/ekranlar/web-randevu-al.png)

### Veteriner

Veteriner yalnızca kendi randevularını görür, onaylar/reddeder ve muayene notu girer:

![Veteriner paneli](docs/ekranlar/web-veteriner-paneli.png)


---

## 5. REST API

Tüm cevaplar entity yerine **DTO** olarak döner. Hata cevapları `{"hata": "..."}` biçimindedir.
Kimlik doğrulama gerektiren uçlar, tarayıcı oturumu (çerez) **veya** `Authorization: Bearer <MCP anahtarı>` başlığını kabul eder.

| Metot | Uç | Açıklama | Yetki | Kodlar |
|---|---|---|---|---|
| GET | `/api/hizmetler?maxUcret=1000` | Hizmetler (LINQ: ücrete göre filtre) | Herkes | 200 |
| GET | `/api/hizmetler/{id}` | Tek hizmet | Herkes | 200, 404 |
| GET | `/api/veterinerler?hizmetId=&uzmanlik=` | Tüm veteriner hekimler (LINQ: hizmete/uzmanlığa göre filtre) | Herkes | 200 |
| GET | `/api/veterinerler/{id}` | Tek hekim | Herkes | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-18` | Belirli bir tarihte, seçilen hizmet için uygun hekimler ve boş saatler | Herkes | 200, 400, 404 |
| GET | `/api/evcil-hayvanlar` | Kendi evcil hayvanlarım | Üye | 200, 401 |
| GET | `/api/evcil-hayvanlar/{id}/asilar` | Aşı geçmişi ve yaklaşan aşılar | Üye (sahibi) | 200, 401, 404 |
| GET | `/api/randevular?durum=Bekliyor` | Kendi randevularım (LINQ: duruma göre filtre) | Üye | 200, 401 |
| GET | `/api/randevular/{id}` | Tek randevu | Üye (sahibi) | 200, 401, 404 |
| POST | `/api/randevular` | Randevu oluştur ("Bekliyor") | Üye | 201, 400, 401 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro (LINQ `GroupBy`) | Admin | 200, 400, 401, 403 |

### Örnek İstek / Cevap: Randevu Oluşturma

**İstek**
```http
POST /api/randevular
Authorization: Bearer vk_xxxxxxxxxxxxxxxx
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-18T14:00:00"
}
```

**Cevap: `201 Created`**
```json
{
  "id": 6,
  "hayvanAdi": "pamuk",
  "hizmet": "Genel Muayene",
  "veteriner": "Dr. Ayşe Yılmaz",
  "baslangic": "2026-12-18T14:00:00",
  "bitis": "2026-12-18T14:30:00",
  "sureDakika": 30,
  "ucret": 500.00,
  "durum": "Bekliyor",
  "muayeneNotu": null
}
```

Aynı istek ikinci kez gönderildiğinde **`400 Bad Request`** döner:
```json
{ "hata": "Bu saat dolu: Dr. Ayşe Yılmaz için 14:00-14:30 arasında başka bir randevu var." }
```

![Randevu oluşturma - 201 Created](docs/ekranlar/api-201-randevu-olustur.png)

| Aşı takvimi (200) | Olmayan kayıt (404) | Anahtarsız istek (401) |
|---|---|---|
| ![](docs/ekranlar/api-asi-takvimi.png) | ![](docs/ekranlar/api-404.png) | ![](docs/ekranlar/api-401.png) |

---

## 6. MCP Sunucusu (Yapay Zekâ Entegrasyonu)

Uygulama, `ModelContextProtocol.AspNetCore` paketiyle **`/mcp`** adresinde bir MCP sunucusu
(Streamable HTTP) sunar. Araçlar MVC ve REST API ile **aynı servis katmanını** kullanır.

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetler()` | Okuma | Klinik hizmetlerini (Id, ad, süre, ücret) listeler |
| `uygun_saatler(hizmetId, tarih)` | Okuma | O gün boş olan hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Okuma | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevularim()` | Okuma | Kullanıcının randevularını listeler |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | **Yazma** | "Bekliyor" durumunda randevu oluşturur. Çakışma varsa nedenini açıklar |

### Yetkilendirme

- Her üye, **Asistan Bağlantısı** sayfasından kişisel bir **MCP anahtarı** üretir.
- İstemci, her istekte `Authorization: Bearer <anahtar>` başlığını gönderir.
- `Mcp/McpAnahtarDogrulayici.cs` anahtarı doğrular ve isteği o kullanıcının kimliğiyle çalıştırır.
  Araçlar yalnızca **o kullanıcının** hayvanları ve randevularıyla çalışır.
- Anahtarın kendisi değil, **SHA-256 özeti** veritabanında saklanır. Anahtarsız istekler **401** alır.

### Bağlantı (MCP Inspector)

```powershell
npx @modelcontextprotocol/inspector
```
- **Transport:** Streamable HTTP
- **URL:** `https://localhost:7068/mcp`
- **Header:** `Authorization: Bearer <anahtarınız>`

### MCP Inspector ile Test

**Bağlantı:** Streamable HTTP, `Authorization: Bearer` başlığı ile bağlandı, 5 araç listelendi.

![MCP bağlantısı](docs/ekranlar/mcp-baglanti.png)

**`asi_takvimi`**: "Pamuk'un aşıları ne zaman?" sorusunun cevabı doğrudan uygulamadan geliyor:

![asi_takvimi](docs/ekranlar/mcp-asi-takvimi.png)

**`uygun_saatler`**: 21.12.2026 için Genel Muayene (30 dk) boş saatleri (hizmet süresi müsaitlik bitişini aşmayacak şekilde hesaplanıyor):

![uygun_saatler](docs/ekranlar/mcp-uygun-saatler.png)

**`randevu_olustur`** (veri yazan araç): randevu "Bekliyor" durumunda oluşturuldu ve web sitesindeki admin/veteriner panellerine düştü:

![randevu_olustur](docs/ekranlar/mcp-randevu-olustur.png)

