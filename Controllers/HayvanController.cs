using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetVet.Data;
using PetVet.Models;
using PetVet.Services;
namespace PetVet.Controllers;
[Authorize(Roles="Üye")]
public class HayvanController(PetVetDb db):Controller {
    string Uye=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Index()=>View(await db.Hayvanlar.Where(x=>x.SahipId==Uye).OrderBy(x=>x.Ad).ToListAsync());
    public async Task<IActionResult> Detay(int id){var pet=await db.Hayvanlar.Include(x=>x.AsiHatirlatmalari).Include(x=>x.Asilar).ThenInclude(x=>x.Hekim).Include(x=>x.Randevular).ThenInclude(x=>x.Tedavi).Include(x=>x.Randevular).ThenInclude(x=>x.Hekim).AsSplitQuery().FirstOrDefaultAsync(x=>x.Id==id&&x.SahipId==Uye);return pet==null?NotFound():View(pet);}
    [HttpGet] public async Task<IActionResult> Duzenle(int id=0,string? returnUrl=null){if(id==0)return View(new HayvanForm{ReturnUrl=returnUrl});var p=await db.Hayvanlar.FirstOrDefaultAsync(x=>x.Id==id&&x.SahipId==Uye);return p==null?NotFound():View(new HayvanForm{Id=p.Id,Ad=p.Ad,Tur=p.Tur,Irk=p.Irk,Cinsiyet=p.Cinsiyet,DogumTarihi=p.DogumTarihi,Kilo=p.Kilo,ReturnUrl=returnUrl});}
    [HttpPost,RequestSizeLimit(3_000_000)] public async Task<IActionResult> Duzenle(HayvanForm f){
        var p=f.Id==0?new Hayvan{SahipId=Uye}:await db.Hayvanlar.FirstOrDefaultAsync(x=>x.Id==f.Id&&x.SahipId==Uye);if(p==null)return NotFound();
        if(f.Cinsiyet is not ("Dişi" or "Erkek" or "Bilinmiyor"))ModelState.AddModelError(nameof(f.Cinsiyet),"Geçerli cinsiyet seçin.");
        if(f.DogumTarihi>KlinikServisi.Simdi.Date)ModelState.AddModelError(nameof(f.DogumTarihi),"Doğum tarihi gelecekte olamaz.");
        if(f.Fotograf!=null&&f.Fotograf.Length>0){
            if(f.Fotograf.Length>2_000_000)ModelState.AddModelError(nameof(f.Fotograf),"Fotoğraf en fazla 2 MB olabilir.");
            else {using var ms=new MemoryStream();await f.Fotograf.CopyToAsync(ms);var data=ms.ToArray();string? mime=data.Length>=8&&data.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})?"image/png":data.Length>=3&&data[0]==255&&data[1]==216&&data[2]==255?"image/jpeg":null;if(mime==null)ModelState.AddModelError(nameof(f.Fotograf),"Yalnızca PNG veya JPEG fotoğraf yükleyin.");else p.Fotograf=$"data:{mime};base64,{Convert.ToBase64String(data)}";}
        }
        if(!ModelState.IsValid)return View(f);
        p.Ad=f.Ad.Trim();p.Tur=f.Tur.Trim();p.Irk=f.Irk.Trim();p.Cinsiyet=f.Cinsiyet;p.DogumTarihi=f.DogumTarihi!.Value.Date;p.Kilo=f.Kilo;
        if(f.Id==0)db.Hayvanlar.Add(p);await db.SaveChangesAsync();TempData["Mesaj"]="Hayvan kaydedildi.";return Url.IsLocalUrl(f.ReturnUrl)?LocalRedirect(f.ReturnUrl!):RedirectToAction(nameof(Detay),new{id=p.Id});
    }
    [HttpGet] public async Task<IActionResult> AsiTakvimi(int id=0,int hayvanId=0) {
        if(id==0) {
            var pet=await db.Hayvanlar.FirstOrDefaultAsync(x=>x.Id==hayvanId&&x.SahipId==Uye);
            if(pet==null)return NotFound();
            ViewBag.Hayvan=pet.Ad;
            return View(new AsiHatirlatmaForm{HayvanId=pet.Id,SonrakiTarih=KlinikServisi.Simdi.Date});
        }
        var a=await db.AsiHatirlatmalari.Include(x=>x.Hayvan).FirstOrDefaultAsync(x=>x.Id==id&&x.Hayvan.SahipId==Uye);
        if(a==null)return NotFound(); ViewBag.Hayvan=a.Hayvan.Ad;
        return View(new AsiHatirlatmaForm{Id=a.Id,HayvanId=a.HayvanId,Ad=a.Ad,SonrakiTarih=a.SonrakiTarih,PeriyotAy=a.PeriyotAy});
    }
    [HttpPost] public async Task<IActionResult> AsiTakvimi(AsiHatirlatmaForm f) {
        var pet=await db.Hayvanlar.FirstOrDefaultAsync(x=>x.Id==f.HayvanId&&x.SahipId==Uye);
        if(pet==null)return NotFound(); ViewBag.Hayvan=pet.Ad;
        var a=f.Id==0?new AsiHatirlatma{HayvanId=pet.Id}:await db.AsiHatirlatmalari.FirstOrDefaultAsync(x=>x.Id==f.Id&&x.HayvanId==pet.Id&&x.Hayvan.SahipId==Uye);
        if(a==null)return NotFound();
        if(f.SonrakiTarih.HasValue&&(f.SonrakiTarih.Value.Date<pet.DogumTarihi.Date||f.SonrakiTarih.Value.Year>2100))ModelState.AddModelError(nameof(f.SonrakiTarih),"Hayvanın doğum tarihi ile 2100 yılı arasında bir tarih girin.");
        if(!ModelState.IsValid)return View(f);
        a.Ad=f.Ad.Trim(); a.SonrakiTarih=f.SonrakiTarih!.Value.Date; a.PeriyotAy=f.PeriyotAy;
        if(f.Id==0)db.AsiHatirlatmalari.Add(a);
        await db.SaveChangesAsync();TempData["Mesaj"]="Aşı hatırlatması kaydedildi.";return RedirectToAction(nameof(Detay),new{id=pet.Id});
    }
    [HttpPost] public async Task<IActionResult> AsiSonraki(int id,DateTime beklenenTarih) {
        var a=await db.AsiHatirlatmalari.FirstOrDefaultAsync(x=>x.Id==id&&x.Hayvan.SahipId==Uye);if(a==null)return NotFound();
        var next=a.SonrakiTarih.AddMonths(a.PeriyotAy);
        if(next.Year>2100){TempData["Hata"]="Sonraki tarih 2100 yılını geçemez.";return RedirectToAction(nameof(Detay),new{id=a.HayvanId});}
        var changed=await db.AsiHatirlatmalari.Where(x=>x.Id==id&&x.Hayvan.SahipId==Uye&&x.SonrakiTarih==beklenenTarih).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.SonrakiTarih,next));
        if(changed==0)TempData["Hata"]="Takvim değişmiş. Lütfen yeniden kontrol edin.";else TempData["Mesaj"]="Hatırlatma sonraki döneme taşındı.";
        return RedirectToAction(nameof(Detay),new{id=a.HayvanId});
    }
    [HttpPost] public async Task<IActionResult> AsiHatirlatmaSil(int id) {
        var a=await db.AsiHatirlatmalari.FirstOrDefaultAsync(x=>x.Id==id&&x.Hayvan.SahipId==Uye);if(a==null)return NotFound();
        db.AsiHatirlatmalari.Remove(a);await db.SaveChangesAsync();return RedirectToAction(nameof(Detay),new{id=a.HayvanId});
    }
    [HttpPost] public async Task<IActionResult> Sil(int id){var p=await db.Hayvanlar.FirstOrDefaultAsync(x=>x.Id==id&&x.SahipId==Uye);if(p==null)return NotFound();if(await db.Randevular.AnyAsync(x=>x.HayvanId==id)||await db.Asilar.AnyAsync(x=>x.HayvanId==id)){TempData["Hata"]="Sağlık geçmişi bulunan hayvan silinemez.";return RedirectToAction(nameof(Index));}db.Hayvanlar.Remove(p);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
}
[ApiController,Authorize(Roles="Üye"),Route("api/hayvanlar")]
public class HayvanApiController(KlinikServisi service):ControllerBase {
    [HttpGet] public async Task<IActionResult> Ara([FromQuery]string? arama){if(arama?.Length>100)return BadRequest(new{mesaj="Arama en fazla 100 karakter olabilir."});return Ok(await service.HayvanAra(User.FindFirstValue(ClaimTypes.NameIdentifier)!,arama));}
}
