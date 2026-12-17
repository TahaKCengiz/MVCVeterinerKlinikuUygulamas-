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

## Ekran görüntüleri

Ana sayfa – statik tasarım önizlemesi:

![PetVet ana sayfa](docs/masaustu-onizleme.png)

Gerçek uygulama ve MCP Inspector çağrı ekran görüntüleri canlı testten sonra eklenecektir.

## Test ve güvenlik

SQLite ve kaynak kodu kontrollerinde 8/8 test başarılıdır. .NET SDK bulunmadığından derleme ve canlı MVC, REST API, MCP testleri henüz doğrulanmamıştır. Başlangıç migration'ı elle hazırlanmıştır; EF model snapshot'ı henüz yoktur.

```bash
python tests/check_source.py
python tests/e2e.py
```

Yerel veritabanı, oturum anahtarları ve gizli yapılandırmalar `.gitignore` ile depo dışında tutulur. Gerçek şifreler ve API anahtarları depoya eklenmemelidir. Varsayılan admin hesabı yalnızca yerel ödev değerlendirmesi içindir.

