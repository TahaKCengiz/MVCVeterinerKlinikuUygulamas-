# MVCVeterinerKlinikuUygulamas-
MVC Veteriner klinik uygulaması.

## Arayüz ön izlemesi

Bu sürüm sadece Bootstrap 5 ve Razor View (.cshtml) ile hazırlanmış görsel taslakları içerir. Controller action'ları yalnızca `View()` döndürür; veri kaydı, kimlik doğrulama, yetkilendirme, API ve MCP yoktur. Rol panelleri giriş yapmadan ön izlenebilir; tüm veriler örnektir.

### Çalıştırma

.NET 10 SDK ile `veterinerklinik.csproj` dosyasının bulunduğu klasörde:

```powershell
dotnet run
```

Tarayıcıda terminaldeki `Now listening on` adresini açın (varsayılan HTTP: http://localhost:5104). Ana sayfa `/`, giriş `/Account/Login`, admin `/Admin`, veteriner `/Hekim`, üye `/Uye`.

Ortak HTML iskeleti `Views/Shared/_BaseLayout.cshtml` içindedir. Diğer Layout dosyaları genel ve rol bazlı menüleri içerir. `wwwroot/css/arayuz.css` özel tasarımı, `wwwroot/lib/bootstrap` yerel Bootstrap dosyalarını içerir.
