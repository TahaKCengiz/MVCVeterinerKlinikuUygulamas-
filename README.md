# PetVet – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Proje hakkında

PetVet, hayvan sahiplerinin randevu alabileceği, evcil hayvanlarının muayene geçmişini ve aşı takvimini takip edebileceği bir web uygulamasıdır.

## Özellikler

- **Üye:** Hayvan kaydı, hayvan arama, periyodik aşı hatırlatmaları ve randevu işlemleri.
- **Veteriner:** Randevu onaylama, reddetme, muayene notu ve aşı kaydı ekleme.
- **Admin:** Hekim, uzmanlık, tedavi, çalışma saatleri ve randevu yönetimi.
- Randevular 10 dakikalık aralıklarla, tedavi süreleri ve hekim müsaitliği dikkate alınarak oluşturulur.
- Rol bazlı yetkilendirme, cookie ile oturum yönetimi ve form doğrulama kullanılır.

## Kullanılan teknolojiler

ASP.NET Core MVC (.NET 10), C#, Razor, Entity Framework Core (Code First), SQLite, Identity, LINQ, Bootstrap 5, JavaScript, jQuery, REST API ve MCP.

## Kurulum

.NET 10 SDK kurulu olmalıdır. Proje klasöründe aşağıdaki komutları çalıştırın:

```bash
dotnet restore
dotnet run --launch-profile PetVet
```

Uygulama: http://localhost:5180

SQLite veritabanı ilk çalıştırmada migration ve seed işlemleriyle oluşturulur.

| Panel | Adres |
|---|---|
| Üye | `/hesap/giris` |
| Hekim | `/hekim/giris` |
| Admin | `/admin/giris` |

Ödev için varsayılan yerel admin hesabı: `ogrencinumarasi@sakarya.edu.tr` / `sau`. Hekim hesapları admin tarafından, üye hesapları kayıt ekranından oluşturulur.

## Veritabanı (ER diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ Hayvanlar : sahip
    AspNetUsers ||--o| Hekimler : hesap
    AspNetUsers ||--o{ Oturumlar : oturum
    AspNetUsers ||--o{ AspNetUserRoles : rol
    AspNetRoles ||--o{ AspNetUserRoles : rol
    Hekimler ||--o{ HekimUzmanliklar : uzmanlik
    Uzmanliklar ||--o{ HekimUzmanliklar : uzmanlik
    Hekimler ||--o{ HekimTedaviler : hizmet
    Tedaviler ||--o{ HekimTedaviler : hizmet
    Hekimler o|--o{ CalismaSaatleri : program
    Hayvanlar ||--o{ Randevular : randevu
    Hekimler ||--o{ Randevular : muayene
    Tedaviler ||--o{ Randevular : hizmet
    Hayvanlar ||--o{ AsiHatirlatmalari : hatirlatma
    Hayvanlar ||--o{ Asilar : asi
    Hekimler ||--o{ Asilar : uygulama
```

## REST API

`GET /api/hayvanlar?arama=Pamuk`

Giriş yapan üyenin kendi hayvanları LINQ ile filtrelenir ve DTO olarak döndürülür.

Örnek yanıt (temsili, HTTP 200):

```json
[{"id":1,"ad":"Pamuk","tur":"Kedi","irk":"Tekir","cinsiyet":"Dişi","dogumTarihi":"2022-01-01T00:00:00","kilo":4.2}]
```

Durum kodları: 200 (başarılı), 400 (geçersiz arama), 401 (oturum yok), 403 (yetki yok). Eşleşme bulunmazsa boş liste döner.

## MCP entegrasyonu

MCP adresi: `http://localhost:5180/mcp`

| Araç | Girdi | Görev |
|---|---|---|
| `yaklasan_asilar` | Yok | Yaklaşan ve gecikmiş aşıları listeler. |
| `uygun_saatler` | tedaviId, tarih | Müsait hekim ve saatleri getirir. |
| `randevu_olustur` | hayvanId, tedaviId, hekimId, tarih, saat | Bekleyen randevu oluşturur. |

Araçlar Akıllı Asistan sayfasından kullanılmak üzere hazırlanmıştır. MVC, API ve MCP ortak servis katmanını kullanır. MCP Inspector ile Streamable HTTP üzerinden, üye oturumuyla test edilebilir (`npx @modelcontextprotocol/inspector`). Ücretli API anahtarı gerekmez.

## MCP Inspector ekran görüntüleri

### MCP sunucusuna bağlantı

PetVet MCP sunucusuna `http://localhost:5180/mcp` adresinden Streamable HTTP protokolü ile bağlantı kurulmuştur. Inspector ekranındaki Connected durumu bağlantının başarılı olduğunu göstermektedir.

![MCP Inspector – PetVet sunucu bağlantısı](docs/mcp/mcp-baglanti.png)

### MCP araçlarının listelenmesi ve randevu oluşturma aracı

Tools sekmesinde `randevu_olustur`, `uygun_saatler` ve `yaklasan_asilar` olmak üzere üç MCP aracı listelenmektedir. `randevu_olustur` aracı, üyenin kendi hayvanı için Bekliyor durumunda randevu oluşturmak üzere hayvanId, tedaviId, hekimId, tarih (yyyy-MM-dd) ve saat (HH:mm) parametrelerini alır. Aşağıdaki ekran görüntüsünde aracın çağrı öncesindeki parametre formu gösterilmektedir.

![MCP Inspector – Araç listesi ve randevu oluşturma formu](docs/mcp/mcp-araclar.png)

