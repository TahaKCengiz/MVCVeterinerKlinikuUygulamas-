using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using PetVet.Data;
using PetVet.Models;
using PetVet.Services;
namespace PetVet.Controllers;
[Authorize(Roles="Üye")]
public class AsistanController(PetVetDb db,KlinikServisi service,IConfiguration config,ILogger<AsistanController> logger):Controller {
    async Task Hazirla(){var uid=User.FindFirstValue(ClaimTypes.NameIdentifier);ViewBag.Hayvanlar=await db.Hayvanlar.Where(x=>x.SahipId==uid).OrderBy(x=>x.Ad).ToListAsync();ViewBag.Tedaviler=await service.Tedaviler().OrderBy(x=>x.Ad).ToListAsync();ViewBag.Hekimler=await service.Hekimler().Where(x=>x.Aktif).ToListAsync();}
    [HttpGet] public async Task<IActionResult> Index(){await Hazirla();return View(new RandevuForm{Tarih=KlinikServisi.Simdi.Date.AddDays(1)});}
    [HttpPost] public async Task<IActionResult> Calistir(string arac,RandevuForm f,CancellationToken ct){
        await Hazirla();Dictionary<string,object?> args=new();string name;
        if(arac=="asilar"){name="yaklasan_asilar";ModelState.Clear();}
        else if(arac=="saatler"){name="uygun_saatler";ModelState.Clear();if(f.TedaviId<=0||f.Tarih==null){ModelState.AddModelError("","Tedavi ve tarih seçin.");return View("Index",f);}args["tedaviId"]=f.TedaviId;args["tarih"]=f.Tarih.Value.ToString("yyyy-MM-dd");}
        else if(arac=="randevu"){name="randevu_olustur";if(!ModelState.IsValid)return View("Index",f);args["hayvanId"]=f.HayvanId;args["tedaviId"]=f.TedaviId;args["hekimId"]=f.HekimId;args["tarih"]=f.Tarih!.Value.ToString("yyyy-MM-dd");args["saat"]=f.Saat;}
        else return BadRequest();
        try {
            // Sabit yerel MCP adresine, yalnızca mevcut üyenin kimlik doğrulama cookie'sini aktar.
            using var handler=new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false};using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(20)};
            var cookie=Request.Cookies["PetVet.Oturum"];if(string.IsNullOrEmpty(cookie))return Challenge();client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie","PetVet.Oturum="+cookie);
            await using var transport=new HttpClientTransport(new HttpClientTransportOptions{Endpoint=new Uri(config["McpEndpoint"]!),TransportMode=HttpTransportMode.StreamableHttp},client);
            await using var mcp=await McpClient.CreateAsync(transport,cancellationToken:ct);
            var result=await mcp.CallToolAsync(name,args,cancellationToken:ct);ViewBag.Sonuc=string.Join("\n",result.Content.OfType<TextContentBlock>().Select(x=>x.Text));ViewBag.Arac=name;
        }catch(Exception ex) when(!ct.IsCancellationRequested){logger.LogWarning(ex,"MCP çağrısı başarısız.");ModelState.AddModelError("","MCP bağlantısı kurulamadı. Yerel sunucu adresini kontrol edin.");}
        return View("Index",f);
    }
}
