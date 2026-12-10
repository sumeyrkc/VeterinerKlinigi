# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b231210013
- **Ad Soyad:** Sümeyra Akça
- **Ders Grubu:** 1-B
- **GitHub:** https://github.com/sumeyrkc/VeterinerKlinigi

## Proje Hakkında

ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama; veteriner kliniklerinin sunduğu
hizmetleri, veteriner hekimlerin uzmanlık alanlarını, evcil hayvanların muayene ve aşı
geçmişini ve hayvan sahiplerinin randevularını yönetir. Uygulama ayrıca bir yapay zekâ
asistanının çağırabileceği araçlar sunan bir MCP (Model Context Protocol) sunucusu içerir.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQL Server (LocalDB)
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- REST API
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Roller

| Rol | Yetkiler |
|---|---|
| Admin | Klinik, hizmet ve veteriner yönetimi; tüm randevuları onaylama/reddetme |
| Veteriner | Kendi randevularını onaylama/reddetme, muayene notu girme |
| Üye | Evcil hayvan ve aşı kaydı ekleme, randevu alma |


