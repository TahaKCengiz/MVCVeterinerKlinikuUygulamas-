using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetVet.Data;
using PetVet.Models;
using PetVet.Services;
namespace PetVet.Controllers;
[Authorize(Roles="Üye,Admin")]
public class RandevuController(PetVetDb db,KlinikServisi service):Controller {
    string Uye=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;bool Admin=>User.IsInRole("Admin");
    public async Task<IActionResult> Index()=>View(await service.Randevular().Where(x=>Admin||x.Hayvan.SahipId==Uye).OrderByDescending(x=>x.Baslangic).ToListAsync());
    async Task Hazirla(RandevuForm f){ViewBag.Hayvanlar=await db.Hayvanlar.Where(x=>Admin||x.SahipId==Uye).OrderBy(x=>x.Ad).ToListAsync();ViewBag.Tedaviler=await service.Tedaviler().OrderBy(x=>x.Ad).ToListAsync();ViewBag.Hekimler=f.Tarih.HasValue&&f.TedaviId>0?await service.UygunSaatler(f.TedaviId,f.Tarih.Value,f.HayvanId>0?f.HayvanId:null,f.Id>0?f.Id:null):new List<UygunHekim>();}
    [HttpGet] public async Task<IActionResult> Al(int id=0,int tedaviId=0,int hayvanId=0){
        if(!Admin&&!await db.Hayvanlar.AnyAsync(x=>x.SahipId==Uye)){TempData["Mesaj"]="Randevu almadan önce hayvanınızı kaydedin.";return RedirectToAction("Duzenle","Hayvan",new{returnUrl="/Randevu/Al"});}
        var f=new RandevuForm{TedaviId=tedaviId,HayvanId=hayvanId,Tarih=KlinikServisi.Simdi.Date.AddDays(1)};
        if(id>0){var r=await db.Randevular.Include(x=>x.Hayvan).FirstOrDefaultAsync(x=>x.Id==id&&(Admin||x.Hayvan.SahipId==Uye));if(r==null)return NotFound();if(r.Durum!=Durum.Bekliyor||r.Baslangic<=KlinikServisi.Simdi)return BadRequest();f=new(){Id=id,TedaviId=r.TedaviId,HayvanId=r.HayvanId,HekimId=r.HekimId,Tarih=r.Baslangic.Date,Saat=r.Baslangic.ToString("HH:mm")};}
        await Hazirla(f);return View(f);
    }
    [HttpPost] public async Task<IActionResult> Al(RandevuForm f,string? islem){
        if(f.Id>0&&!await db.Randevular.AnyAsync(x=>x.Id==f.Id&&(Admin||x.Hayvan.SahipId==Uye)))return NotFound();
        if(f.HayvanId>0&&!await db.Hayvanlar.AnyAsync(x=>x.Id==f.HayvanId&&(Admin||x.SahipId==Uye)))return NotFound();
        if(islem=="saatler"){ModelState.Clear();await Hazirla(f);return View(f);}
        if(ModelState.IsValid){var result=await service.RandevuKaydet(Uye,f,Admin);if(result.Basarili){TempData["Mesaj"]=result.Mesaj;return RedirectToAction(nameof(Index));}ModelState.AddModelError("",result.Mesaj);}await Hazirla(f);return View(f);
    }
    [HttpPost] public async Task<IActionResult> Iptal(int id){if(!await db.Randevular.AnyAsync(x=>x.Id==id&&(Admin||x.Hayvan.SahipId==Uye)))return NotFound();var result=await service.DurumDegistir(id,Durum.IptalEdildi,user:Admin?null:Uye);TempData[result.Basarili?"Mesaj":"Hata"]=result.Mesaj;return RedirectToAction(nameof(Index));}
    [Authorize(Roles="Admin"),HttpPost] public async Task<IActionResult> DurumGuncelle(int id,Durum hedef){if(hedef!=Durum.Onaylandi&&hedef!=Durum.Reddedildi&&hedef!=Durum.Tamamlandi)return BadRequest();var r=await service.DurumDegistir(id,hedef);TempData[r.Basarili?"Mesaj":"Hata"]=r.Mesaj;return RedirectToAction(nameof(Index));}
    [Authorize(Roles="Admin"),HttpPost] public async Task<IActionResult> Sil(int id){var r=await db.Randevular.FindAsync(id);if(r==null)return NotFound();if(r.Durum==Durum.Tamamlandi||r.MuayeneNotu!=null){TempData["Hata"]="Muayene geçmişi silinemez.";return RedirectToAction(nameof(Index));}db.Randevular.Remove(r);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
}
