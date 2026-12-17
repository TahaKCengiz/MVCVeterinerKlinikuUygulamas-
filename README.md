# PetVet – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci numarası: **DOLDURULACAK**
- Adı soyadı: **DOLDURULACAK**
- Ders grubu: **DOLDURULACAK**
- GitHub bağlantısı: **DOLDURULACAK**

PetVet tek klinik için geliştirilen Türkçe bir ASP.NET Core MVC dönem projesidir. Hayvan sahipleri randevu alır ve sağlık geçmişini izler; hekimler kendi randevularını ve muayene/aşı kayıtlarını yönetir; admin klinik, hekim, uzmanlık, tedavi ve randevu yönetimini yapar. REST API yalnızca üyenin hayvan aramasına ayrılmıştır. Üç MCP aracı ortak servis katmanını kullanır.

> **Doğrulama durumu:** Kaynak kodu ve SQLite başlangıç şeması hazırlanmıştır. Hazırlama ortamında .NET SDK ve NuGet erişimi bulunmadığından C# / Razor derlemesi ve canlı sunucu testleri yapılamamıştır. Aşağıdaki Testler bölümü doğrulanan kontrolleri ve bekleyen gerçek uygulama testlerini ayrı ayrı listeler. Bu sürümün çalıştığı, .NET ortamında derlenip test edilmeden garanti edilmez.

## Başlatma (Windows)

1. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) yükle. Visual Studio kullanacaksan .NET 10 destekleyen güncel sürüm ve ASP.NET / web geliştirme iş yükü kurulu olmalı.
2. ZIP dosyasının tamamını bir klasöre çıkar. `PetVet.sln` ya da `PetVet.csproj` dosyasını aç. Alternatif: `Baslat.bat` dosyasına çift tıkla.
3. NuGet paketleri ilk çalıştırmada internet üzerinden indirilir. Bootstrap 5 ve jQuery dosyaları yerel olarak projeye dahil edilmiştir.
4. `http://localhost:5180` adresini aç. Terminalden başlatmak için proje klasöründe:

```powershell
dotnet restore
dotnet build
dotnet run --launch-profile PetVet
```

Linux/macOS: `./Baslat.sh`.

### Giriş adresleri

| Rol | Adres | Hesap |
|---|---|---|
| Üye | http://localhost:5180/hesap/giris | Kayıt ol ekranından oluşturulur |
| Admin | http://localhost:5180/admin/giris | `ogrencinumarasi@sakarya.edu.tr` / `sau` |
| Veteriner | http://localhost:5180/hekim/giris | Admin tarafından otomatik oluşturulur |

**Ödev hesabı:** GitHub paketinde SQLite veritabanı bulunmaz. İlk çalıştırmada `Data/Seed.cs`, migration işlemlerini uygulayarak `App_Data/petvet.db` dosyasını ve ödevde belirtilen admin hesabını oluşturmak üzere hazırlanmıştır. Şifre veritabanında hashlenir. `AdminEmail` ve `AdminPassword` yapılandırma değerleriyle yeni bir kurulumda değiştirilebilir. Varsayılan şifre ödevde özellikle istendiği için yerel demo ile sınırlıdır; gerçek internete açık bir kurulumda kullanılmamalıdır. Hekim şifresi ilk oluşturulduğunda veya sıfırlandığında admin ekranında yalnızca bir kez gösterilir. Şifreler açık metin veritabanına kaydedilmez.

### İlk kullanım

- Admin olarak giriş yap, Hekimler → Hekim ekle ekranından bir hekim oluştur; uzmanlık ve tedavilerini işaretle. İlk şifreyi not al. Örnek üç tedavi, üç uzmanlık ve haftalık klinik saatleri ilk kurulumda oluşturulur. Hekim hesabı önceden eklenmemiştir; admin işlemini göstermek için bu tercih edildi.
- Çalışma saatleri bölümünden klinik ve hekim programını düzenle.
- Çıkış yap; üye hesabı oluştur, Hayvanlarım → Hayvan ekle. Randevu al, tedavi ve tarih seç, Müsait saatleri göster ve bir hekime ait boş saati seç.
- Üyeden çıkış yapıp `/hekim/giris` adresinden hekim hesabıyla gir; bekleyen randevuyu onayla veya reddet. Geçmiş onaylı randevuları tamamlayıp muayene notu ve aşı kaydı ekle.
- Üye hesabında Akıllı asistan bölümünden üç MCP aracına ulaş. Yaklaşan aşılar, hekim kayıtlarındaki son doz tarihlerini ve üyenin kendi hatırlatmalarını, önümüzdeki 30 gün içinde veya gecikmiş ise gösterir.

## Teknolojiler ve mimari

.NET 10 LTS, C#, Razor Views, Bootstrap 5.3.6, jQuery, ASP.NET Core Identity, Entity Framework Core 10, SQLite, LINQ, ModelContextProtocol.AspNetCore 1.0.0. Basit MVC ve ortak `KlinikServisi`; ayrı SPA veya mikroservis yoktur.

- `Program.cs`: DI, tr-TR, middleware, cookie, roller, MCP ve yönlendirme.
- `Models/Entities.cs`: veritabanı varlıkları. `Models/Forms.cs`: form modelleri, Data Annotations, DTO.
- `Data/PetVetDb.cs`: EF Core Code First ilişkileri. `Data/Seed.cs`: ilk kurulum verileri.
- `Migrations/20261217000100_Initial.cs`: ilk EF migration'ı, `Initial.sql` SQLite şeması. Bu migration elle yazılmıştır; otomatik üretilen EF model snapshot'ı yoktur. Daha sonraki şema değişikliklerinden önce .NET ortamında gerçek EF snapshot'ı oluşturulup başlangıç şemasıyla karşılaştırılmalıdır. Bu nedenle pending-model kontrolü bu başlangıç migration'ı için devre dışı bırakılmıştır.
- `Services/KlinikServisi.cs`: arama, aşı takvimi, müsaitlik ve randevu iş kuralları.
- `Services/SqliteTicketStore.cs`: şifrelenmiş kimlik biletini SQLite'ta tutar. Yeni giriş yeni oturum kimliği, kayar süre yenilemesi (2 saat; yarı süre geçince) yenilenen bilet/cookie, çıkış kaydın silinmesi. Yenilemede veritabanındaki oturum anahtarı aynı kalır. Yeni giriş için önce çıkış yapılır. Parola sıfırlama ve pasif hekim oturumları iptal edilir.
- `Services/PetVetTools.cs`: resmi MCP SDK ile tanımlanan üç araç.
- `Controllers/`: MVC GET/POST action'ları, ModelState, PRG, rol/sahiplik denetimleri; API yalnızca arama.
- `Views/`: Razor, Tag Helper, ortak site ve panel layout'ları, Türkçe form ve bildirimler.
- `wwwroot/`: yerel Bootstrap/jQuery, sade CSS, form doğrulama ve randevu/arama JavaScript'i.

Randevu başlangıçları 10 dakikalık grid üzerindedir. Tedavinin tamamı klinik ve hekim çalışma aralığına sığmalıdır. Bekleyen/onaylanan randevular saati bloke eder; hekim ve hayvan çakışmaları sunucuda SQLite transaction içinde denetlenir. Randevu tarihi en fazla 6 ay ileri seçilebilir. Bekleyen gelecek randevular düzenlenebilir, bekleyen/onaylanan gelecek randevular iptal edilebilir. Sağlık geçmişine bağlı silmeler korunur. Klinik/hekim çalışma saatlerini değiştirme sırasında mevcut gelecek randevular kontrol edilir. Yorum sistemi yoktur.

Form doğrulama, Tag Helper'ların `data-val-*` kurallarını kullanan küçük yerel jQuery yardımcı koduyla ve sunucuda ModelState/Data Annotations ile yapılır. POST işlemleri anti-forgery ile korunur. MVC randevu saati sorgulama işlemi form POST'u ile yapılır; ikinci bir REST API yoktur.

## Periyodik aşı takvimi ve hekim hesapları

- Hayvanlarım → Hayvan detayı → Kişisel aşı takvimi → Hatırlatma ekle: aşı adı, sonraki tarih ve 1–24 aylık tekrar aralığı. Üye kendi hatırlatmasını düzenleyebilir, silebilir veya Sonraki döneme geç ile tarihi bir periyot ileri taşıyabilir. Tarihi kendiliğinden geçmiş sayarak ileri taşımaz; gecikmiş hatırlatmalar görünür. Hekim kayıtları ayrı kalır. MCP her iki kaynağı da etiketiyle listeler.
- Yeni hekim kullanıcı adı ad soyaddan üretilir: `Ayşe Yılmaz` → `ayse.yilmaz`, aynı ad varsa `ayse.yilmaz2`. Mevcut hesapların kullanıcı adı değiştirilmez; hekim adı düzenlense de giriş adı sabit kalır.
- Admin → Hekimler → Düzenle: Yeni şifre alanı boşsa mevcut şifre korunur; doldurulursa Identity ile değiştirilir ve eski oturumlar iptal edilir. Otomatik şifre oluşturma da bu ekrandadır.
- Mevcut verilerinizi korumak için `App_Data/petvet.db` dosyanızı yedekleyin ve yeni projenin `App_Data/` klasörüne yerel DB dosyanızı kopyalayın. Bu dosyayı GitHub’a yüklemeyin. Uygulama başlarken ikinci migration yeni tabloyu oluşturacak şekilde hazırlanmıştır. SQLite SQL yükseltmesi test edilmiştir; canlı EF çalıştırması doğrulanamamıştır.

## ER diyagramı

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
    Hayvanlar ||--o{ AsiHatirlatmalari : kisisel_takvim
    Hayvanlar ||--o{ Asilar : asi
    Hekimler ||--o{ Asilar : uygulama
```

`CalismaSaatleri.HekimId` NULL ise klinik programı, dolu ise hekim programıdır. Randevu ücreti ve süresi kayda kopyalanır; daha sonra tedavinin fiyatı değişse de geçmiş randevu aynı kalır. `Oturumlar.KullaniciId` uygulama üzerinden ilişkilendirilir. Fotoğraf isteğe bağlıdır, JPEG/PNG verisi veritabanında saklanır.

## REST API

Üye oturumuyla çağrılan tek REST API ucu hayvan aramasıdır. LINQ arama adı, tür ve ırkı kapsar; sahiplik filtresi zorunludur. Entity yerine `HayvanDto` döndürülür.

Örnek HTTP isteği (oturum değeri temsili, gerçek cookie depoya konmamalıdır):

```http
GET /api/hayvanlar?arama=Pamuk HTTP/1.1
Host: localhost:5180
Accept: application/json
Cookie: PetVet.Oturum=<yerel-oturum>
```

Örnek 200 OK yanıt gövdesi (temsili, canlı sunucudan alınmamıştır):

```json
[
  {"id":1,"ad":"Pamuk","tur":"Kedi","irk":"Tekir","cinsiyet":"Dişi","dogumTarihi":"2022-01-01T00:00:00","kilo":4.2}
]
```

- 200 OK: sonuç listesi; eşleşme yoksa `[]`.
- 400 Bad Request: 100 karakteri aşan arama.
- 401 Unauthorized: oturum yok.
- 403 Forbidden: oturum var ancak üye rolü yok.
- 404 Not Found: mevcut olmayan uç/başka kullanıcının MVC hayvan kaydı.

## MCP

Streamable HTTP endpoint: `http://localhost:5180/mcp` (stateless).

| Araç | Girdi | İşlem |
|---|---|---|
| `yaklasan_asilar` | Yok | Üyenin gecikmiş ve 30 günlük aşı takvimi |
| `uygun_saatler` | `tedaviId`, `tarih` (yyyy-MM-dd) | Uygun hekim ve boş saatler |
| `randevu_olustur` | `hayvanId`, `tedaviId`, `hekimId`, `tarih`, `saat` (HH:mm) | Bekleyen randevu oluşturma |

Web arayüzü, mevcut üyenin cookie'si ile sabit yerel MCP endpoint'ine SDK istemcisi üzerinden bağlanır. MCP endpoint rol kontrolüyle korunur, araçlar sahip kimliğini istekten alır ve başka üyenin hayvanına işlem yapmaz. Harici test için üye oturumuyla MCP Inspector kullanılabilir: `npx @modelcontextprotocol/inspector`; Streamable HTTP, URL `http://localhost:5180/mcp`, özel HTTP header `Cookie: PetVet.Oturum=<yerel test oturumunuzun değeri>`. Oturum değerini paylaşmayın, ekran görüntüsünde gizleyin; test bitince çıkış yapın. Inspector sürümünüz özel header desteklemiyorsa `tests/e2e.py` aynı protokolü gerçek HTTP istemcisiyle test eder. OAuth sunucusu veya ücretli LLM API aboneliği eklenmemiştir. MCP bağlantısı için farklı port kullanılırsa `appsettings.json` içindeki `McpEndpoint` de değiştirilmelidir.

## Testler

```powershell
python tests/check_source.py
python tests/e2e.py
```

İlk komut SQLite ve JavaScript sözdizimi için Python 3 ve Node.js kullanır. İkinci komut .NET 10 ile uygulamayı boş/geçici bir SQLite dosyası üzerinde başlatır ve HTTP senaryolarını sınar. Normal veritabanına dokunmaz. Statik tarayıcı kontrolleri için `pip install playwright`, `playwright install chromium` ve `python tests/browser_test.py`.

### Doğrulama sonuçları

GitHub teslim paketi hazırlanırken `python tests/check_source.py` yeniden çalıştırılmış ve 8/8 test başarılı olmuştur.

| Kontrol | Durum |
|---|---|
| SQLite şeması, bütünlük ve yabancı anahtarlar | Başarılı |
| Ödev admin şifre hash'i ve üç rol | Başarılı (gerçek Identity girişi değil) |
| Periyodik aşı tablosu, 1–24 ay sınırı ve migration SQL yükseltmesi | Başarılı |
| JavaScript sözdizimi, gerekli View ve kaynak dosyaları | Başarılı |
| Statik Chromium görünümü ve arayüz kontrolleri | Önceki sürümde 9 kontrol başarılı; gerçek MVC değil |
| C# / Razor derlemesi, EF başlangıcı ve canlı MVC | Doğrulanamadı: .NET SDK yok |
| Gerçek REST API, kullanıcı girişleri, CRUD ve randevu senaryoları | E2E betiği hazır; canlı test yapılamadı |
| MCP initialize, tools/list, üç tools/call ve kullanıcı izolasyonu | E2E betiği hazır; canlı test yapılamadı |

Statik arayüz testlerinde masaüstü, tablet, mobil görünüm, mobil menü, form doğrulama, randevu saati seçimi, tedavi-hekim seçimi ve simüle edilmiş hayvan arama yanıtı kontrol edilmiştir. Bunlar canlı sunucu testi değildir. Canlı testler başarılı olmadan çalışırlık garantisi verilmez.

### MCP istemcisi ekran görüntüsü

MCP Inspector ekran görüntüsü henüz alınamamıştır. Yerel uygulama çalıştırıldıktan sonra `tools/list` ve üç aracın başarılı `tools/call` sonuçlarının ekran görüntüleri `docs/` klasörüne eklenmeli ve burada bağlantıları verilmelidir. Gerçek oturum cookie değerleri görüntülerde gizlenmelidir.

## Ekran görüntüleri

Aşağıdaki görseller gerçek Razor çıktısı değil, aynı CSS/Bootstrap ve ana sayfa yerleşiminin Chromium'da oluşturulmuş **statik tasarım önizlemesidir**. Örnek hekim adları yalnızca görsel taslakta yer alır.

![Statik masaüstü tasarımı](docs/masaustu-onizleme.png)

![Statik mobil tasarımı](docs/mobil-onizleme.png)

Sunumdan önce gerçek MVC, admin/hekim/üye, REST API ve MCP Inspector ekran görüntülerini buraya ekleyin. MCP ekran görüntüsü henüz alınamamıştır.

## GitHub ve güvenlik

Bu proje için herkese açık GitHub deposu kullanılacaktır. `.gitignore` dosyası derleme çıktıları, yerel veritabanı ve SQLite yan dosyaları, oturum anahtarları, kişisel ayarlar, sertifikalar, gizli ortam değişkeni dosyaları ve geçici dosyaları kapsam dışı bırakır. `appsettings.json` yalnızca parolasız yerel SQLite bağlantı dizesi, yerel MCP adresi ve günlük ayarlarını içerir. Ücretli AI API anahtarı gerekmez.

Gerçek parola veya anahtarları kaynak koda yazmayın. Özel yapılandırmalar için ortam değişkenleri (ör. `AdminEmail`, `AdminPassword`, `ConnectionStrings__Default`) kullanın (User Secrets kullanmak isterseniz önce `dotnet user-secrets init` ile yerel proje yapılandırmasını hazırlayın). Ödevin açıkça istediği `ogrencinumarasi@sakarya.edu.tr` / `sau` demo hesabı başlangıç kodunda korunur; bu gerçek bir hizmet parolası değildir ve internet üzerinden yayınlanan bir uygulamada kullanılmamalıdır.

Mevcut yerel veritabanını ve `App_Data/keys/` klasörünü GitHub'a yüklemeyin. Yeni kurulum için migration ve seed dosyaları depoda kalır. `.gitignore` daha önce Git tarafından izlemeye alınmış dosyaları otomatik olarak kaldırmaz. Commit öncesi `git status --short` ve `git diff --cached --name-only` komutlarıyla içerikleri kontrol edin. Daha önce bir sır yayınlandıysa yalnızca `.gitignore` eklemek yeterli değildir; ilgili sır değiştirilip geçmişten de kaldırılmalıdır.

## Teslim

Son teslim: **18.12.2026 saat 23:59:00 (Türkiye saati)**. Bu süre uzatılmayacaktır.

- README başındaki öğrenci numarası, ad soyad, ders grubu ve GitHub bağlantısını doldurun.
- GitHub deposu public olmalıdır. Rapor bu README dosyasıdır; ayrıca rapor belgesi yoktur.
- İlk commit README içermelidir. Yönerge en az 10 farklı günde 10 ayrı commit, iki kişilik çalışmada orantılı toplam 20 commit ister. Commit geçmişi burada oluşturulmamış veya geriye dönük değiştirilmemiştir.
- Gerçek uygulama ve MCP Inspector ekran görüntülerini ekleyin; teslim öncesi derleme ve testleri tamamlayın.
- SABİS'e yalnızca üç satırlı `.txt` yükleyin: öğrenci numarası, ad soyad, GitHub depo URL'si. Paketteki `SABIS-ornek.txt` yerel şablondur, Git tarafından izlenmez. İki kişilik grupta her öğrenci kendi dosyasını yükler.
- Yüklenen TXT'yi açarak kontrol edin. GitHub adresini gizli tarayıcı penceresinde açıp erişilebilirliğini doğrulayın.
- Son teslim tarihinden sonra depoda değişiklik yapmayın. Sunuma katılmak zorunludur.

## Kaynaklar

- Ders notları H01–H06: MVC, Razor, DI, form model binding, Tag Helpers, ModelState ve anti-forgery.
- [ASP.NET Core MVC](https://learn.microsoft.com/aspnet/core/mvc/overview)
- [MCP C# SDK v1](https://csharp.sdk.modelcontextprotocol.io/v1/)
- [Bootstrap 5](https://getbootstrap.com/)
