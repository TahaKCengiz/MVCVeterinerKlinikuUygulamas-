using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using ModelContextProtocol.Server;
using PetVet.Models;
namespace PetVet.Services;
[McpServerToolType]
public static class PetVetTools {
    static string Uye(IHttpContextAccessor http) {
        var u=http.HttpContext?.User;
        return u?.IsInRole("Üye")==true?u.FindFirstValue(ClaimTypes.NameIdentifier)??throw new UnauthorizedAccessException():throw new UnauthorizedAccessException();
    }
    [McpServerTool(Name="yaklasan_asilar"), Description("Üyenin hayvanlarının gelecek 30 gün içindeki ve gecikmiş aşılarını getirir.")]
    public static async Task<string> Asilar(KlinikServisi servis,IHttpContextAccessor http) {
        var list=await servis.YaklasanAsilar(Uye(http));return list.Count==0?"Yaklaşan veya gecikmiş aşı bulunamadı.":string.Join("\n",list.Select(x=>$"{x.Hayvan}: {x.Asi} [{x.Kaynak}] — {x.Tarih:dd.MM.yyyy} ({(x.KalanGun<0?$"{-x.KalanGun} gün gecikmiş":$"{x.KalanGun} gün kaldı")})"));
    }
    [McpServerTool(Name="uygun_saatler"), Description("Tedavi kimliği ve yyyy-MM-dd biçiminde tarih ile uygun hekimleri ve saatleri getirir.")]
    public static async Task<string> Saatler(KlinikServisi servis,IHttpContextAccessor http,int tedaviId,string tarih) {
        _=Uye(http);if(!DateTime.TryParseExact(tarih,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d))return "Geçerli tarih girin (yyyy-MM-dd).";
        var rows=await servis.UygunSaatler(tedaviId,d);return rows.Count==0?"Uygun hekim bulunamadı.":string.Join("\n",rows.Select(x=>$"{x.Hekim} (ID {x.HekimId}, {x.Uzmanlik}): {string.Join(", ",x.Saatler.Where(s=>s.Musait).Select(s=>s.Saat).DefaultIfEmpty("Uygun saat yok"))}"));
    }
    [McpServerTool(Name="randevu_olustur"), Description("Üyenin kendi hayvanına bekleyen randevu oluşturur. Tarih yyyy-MM-dd, saat HH:mm biçiminde.")]
    public static async Task<string> RandevuOlustur(KlinikServisi servis,IHttpContextAccessor http,int hayvanId,int tedaviId,int hekimId,string tarih,string saat) {
        var u=Uye(http);if(!DateTime.TryParseExact(tarih,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d))return "Geçerli tarih girin.";
        var result=await servis.RandevuKaydet(u,new(){HayvanId=hayvanId,TedaviId=tedaviId,HekimId=hekimId,Tarih=d,Saat=saat});return result.Basarili?$"{result.Mesaj} Randevu no: {result.Id}":result.Mesaj;
    }
}
