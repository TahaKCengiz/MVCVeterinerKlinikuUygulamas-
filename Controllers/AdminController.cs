using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetVet.Data;
using PetVet.Models;
using PetVet.Services;
namespace PetVet.Controllers;
[Authorize(Roles="Admin")]
public class AdminController(PetVetDb db,UserManager<Kullanici> users,KlinikServisi service):Controller {
    public async Task<IActionResult> Index(){ViewBag.Hekim=await db.Hekimler.CountAsync(x=>x.Aktif);ViewBag.Uye=await db.Hayvanlar.Select(x=>x.SahipId).Distinct().CountAsync();ViewBag.Tedavi=await db.Tedaviler.CountAsync();ViewBag.Bekleyen=await db.Randevular.CountAsync(x=>x.Durum==Durum.Bekliyor);return View(await service.Randevular().OrderByDescending(x=>x.Baslangic).Take(6).ToListAsync());}
    [ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Hekimler()=>View(await service.Hekimler().OrderBy(x=>x.AdSoyad).ToListAsync());
    async Task HekimListeleri(){ViewBag.Uzmanliklar=await db.Uzmanliklar.OrderBy(x=>x.Ad).ToListAsync();ViewBag.Tedaviler=await db.Tedaviler.OrderBy(x=>x.Ad).ToListAsync();}
    [HttpGet] public async Task<IActionResult> Hekim(int id=0){await HekimListeleri();if(id==0)return View(new HekimForm());var h=await service.Hekimler().FirstOrDefaultAsync(x=>x.Id==id);if(h==null)return NotFound();ViewBag.KullaniciAdi=h.Kullanici.UserName;return View(new HekimForm{Id=h.Id,AdSoyad=h.AdSoyad,Aktif=h.Aktif,UzmanlikIds=h.Uzmanliklar.Select(x=>x.UzmanlikId).ToArray(),TedaviIds=h.Tedaviler.Select(x=>x.TedaviId).ToArray()});}
    async Task<string> HekimKullaniciAdi(string ad) {
        var lower=ad.ToLower(new System.Globalization.CultureInfo("tr-TR")).Replace('ı','i').Replace('ç','c').Replace('ğ','g').Replace('ö','o').Replace('ş','s').Replace('ü','u');
        var kok=System.Text.RegularExpressions.Regex.Replace(lower,"[^a-z0-9]+",".").Trim('.');
        if(kok.Length==0)kok="hekim"; if(kok.Length>80)kok=kok[..80].TrimEnd('.');
        var aday=kok;int sayi=2;
        while(await users.FindByNameAsync(aday)!=null||await users.FindByEmailAsync(aday+"@petvet.invalid")!=null)aday=kok+sayi++;
        return aday;
    }
    string YeniSifre()=>"Pv!"+Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8))+"9";
    [HttpPost] public async Task<IActionResult> Hekim(HekimForm f){
        var uz=f.UzmanlikIds.Distinct().ToArray();var ted=f.TedaviIds.Distinct().ToArray();
        if(await db.Uzmanliklar.CountAsync(x=>uz.Contains(x.Id))!=uz.Length||await db.Tedaviler.CountAsync(x=>ted.Contains(x.Id))!=ted.Length)ModelState.AddModelError("","Geçersiz uzmanlık veya tedavi.");
        if(f.Id!=0)ViewBag.KullaniciAdi=await db.Hekimler.Where(x=>x.Id==f.Id).Select(x=>x.Kullanici.UserName).FirstOrDefaultAsync();
        if(!ModelState.IsValid){await HekimListeleri();return View(f);}
        await using var tx=await db.Database.BeginTransactionAsync();var h=f.Id==0?new Hekim():await service.Hekimler().FirstOrDefaultAsync(x=>x.Id==f.Id);if(h==null)return NotFound();
        if(f.Id==0){var username=await HekimKullaniciAdi(f.AdSoyad);var pw=YeniSifre();var u=new Kullanici{UserName=username,Email=username+"@petvet.invalid",AdSoyad=f.AdSoyad.Trim(),EmailConfirmed=true};Seed.Kontrol(await users.CreateAsync(u,pw));Seed.Kontrol(await users.AddToRoleAsync(u,"Veteriner"));h.KullaniciId=u.Id;h.Kullanici=u;db.Hekimler.Add(h);TempData["HesapBilgisi"]=$"Kullanıcı adı: {username} | İlk şifre: {pw}";}
        else {
            if(!string.IsNullOrEmpty(f.YeniSifre)) {
                var token=await users.GeneratePasswordResetTokenAsync(h.Kullanici);
                var result=await users.ResetPasswordAsync(h.Kullanici,token,f.YeniSifre);
                if(!result.Succeeded){ModelState.AddModelError(nameof(f.YeniSifre),"Şifre değiştirilemedi. En az 8 karakter ve bir rakam kullanın.");await HekimListeleri();return View(f);}
                await db.Oturumlar.Where(x=>x.KullaniciId==h.KullaniciId).ExecuteDeleteAsync();
                Seed.Kontrol(await users.ResetAccessFailedCountAsync(h.Kullanici));
                if(f.Aktif)Seed.Kontrol(await users.SetLockoutEndDateAsync(h.Kullanici,null));
            }
            h.Kullanici.AdSoyad=f.AdSoyad.Trim();if(!f.Aktif){await db.Oturumlar.Where(x=>x.KullaniciId==h.KullaniciId).ExecuteDeleteAsync();await users.SetLockoutEndDateAsync(h.Kullanici,DateTimeOffset.UtcNow.AddYears(50));}else if(!h.Aktif){await users.SetLockoutEndDateAsync(h.Kullanici,null);} }
        h.AdSoyad=f.AdSoyad.Trim();h.Aktif=f.Aktif;
        if(f.Id!=0){db.HekimUzmanliklar.RemoveRange(h.Uzmanliklar.Where(x=>!uz.Contains(x.UzmanlikId)));db.HekimTedaviler.RemoveRange(h.Tedaviler.Where(x=>!ted.Contains(x.TedaviId)));}
        foreach(var id in uz.Where(id=>!h.Uzmanliklar.Any(x=>x.UzmanlikId==id)))h.Uzmanliklar.Add(new(){UzmanlikId=id});
        foreach(var id in ted.Where(id=>!h.Tedaviler.Any(x=>x.TedaviId==id)))h.Tedaviler.Add(new(){TedaviId=id});
        await db.SaveChangesAsync();if(f.Id==0){var hours=await db.CalismaSaatleri.Where(x=>x.HekimId==null).ToListAsync();db.CalismaSaatleri.AddRange(hours.Select(x=>new CalismaSaati{HekimId=h.Id,Gun=x.Gun,Acik=x.Acik,Baslangic=x.Baslangic,Bitis=x.Bitis}));if(!h.Aktif)Seed.Kontrol(await users.SetLockoutEndDateAsync(h.Kullanici,DateTimeOffset.UtcNow.AddYears(50)));await db.SaveChangesAsync();}await tx.CommitAsync();if(f.Id!=0&&!string.IsNullOrEmpty(f.YeniSifre))TempData["Mesaj"]="Hekim şifresi güncellendi; önceki oturumları kapatıldı.";return RedirectToAction(nameof(Hekimler));
    }
    [HttpPost] public async Task<IActionResult> HekimSifre(int id){var h=await db.Hekimler.Include(x=>x.Kullanici).FirstOrDefaultAsync(x=>x.Id==id);if(h==null)return NotFound();var pw=YeniSifre();var token=await users.GeneratePasswordResetTokenAsync(h.Kullanici);Seed.Kontrol(await users.ResetPasswordAsync(h.Kullanici,token,pw));await db.Oturumlar.Where(x=>x.KullaniciId==h.KullaniciId).ExecuteDeleteAsync();TempData["HesapBilgisi"]=$"Kullanıcı adı: {h.Kullanici.UserName} | Yeni şifre: {pw}";return RedirectToAction(nameof(Hekimler));}
    [HttpPost] public async Task<IActionResult> HekimSil(int id){var h=await db.Hekimler.Include(x=>x.Kullanici).FirstOrDefaultAsync(x=>x.Id==id);if(h==null)return NotFound();if(await db.Randevular.AnyAsync(x=>x.HekimId==id)||await db.Asilar.AnyAsync(x=>x.HekimId==id)){TempData["Hata"]="Geçmişi olan hekim silinemez; düzenle ekranından pasif yapabilirsiniz.";return RedirectToAction(nameof(Hekimler));}await using var tx=await db.Database.BeginTransactionAsync();await db.Oturumlar.Where(x=>x.KullaniciId==h.KullaniciId).ExecuteDeleteAsync();db.Hekimler.Remove(h);await db.SaveChangesAsync();Seed.Kontrol(await users.DeleteAsync(h.Kullanici));await tx.CommitAsync();return RedirectToAction(nameof(Hekimler));}
    public async Task<IActionResult> Tedaviler()=>View(await service.Tedaviler().OrderBy(x=>x.Ad).ToListAsync());
    [HttpGet] public async Task<IActionResult> Tedavi(int id=0){ViewBag.Hekimler=await service.Hekimler().ToListAsync();if(id==0)return View(new TedaviForm{Sure=30});var t=await service.Tedaviler().FirstOrDefaultAsync(x=>x.Id==id);return t==null?NotFound():View(new TedaviForm{Id=t.Id,Ad=t.Ad,Aciklama=t.Aciklama,Ucret=t.Ucret,Sure=t.Sure,HekimIds=t.Hekimler.Select(x=>x.HekimId).ToArray()});}
    [HttpPost] public async Task<IActionResult> Tedavi(TedaviForm f){var ids=f.HekimIds.Distinct().ToArray();if(await db.Hekimler.CountAsync(x=>ids.Contains(x.Id))!=ids.Length)ModelState.AddModelError("","Geçersiz hekim.");if(!ModelState.IsValid){ViewBag.Hekimler=await service.Hekimler().ToListAsync();return View(f);}var t=f.Id==0?new Tedavi():await service.Tedaviler().FirstOrDefaultAsync(x=>x.Id==f.Id);if(t==null)return NotFound();t.Ad=f.Ad.Trim();t.Aciklama=f.Aciklama.Trim();t.Ucret=f.Ucret;t.Sure=f.Sure;if(f.Id==0)db.Tedaviler.Add(t);else db.HekimTedaviler.RemoveRange(t.Hekimler.Where(x=>!ids.Contains(x.HekimId)));foreach(var id in ids.Where(id=>!t.Hekimler.Any(x=>x.HekimId==id)))t.Hekimler.Add(new(){HekimId=id});await db.SaveChangesAsync();return RedirectToAction(nameof(Tedaviler));}
    [HttpPost] public async Task<IActionResult> TedaviSil(int id){var t=await db.Tedaviler.FindAsync(id);if(t==null)return NotFound();if(await db.Randevular.AnyAsync(x=>x.TedaviId==id)){TempData["Hata"]="Randevu geçmişi olan tedavi silinemez.";return RedirectToAction(nameof(Tedaviler));}db.Tedaviler.Remove(t);await db.SaveChangesAsync();return RedirectToAction(nameof(Tedaviler));}
    public async Task<IActionResult> Uzmanliklar()=>View(await db.Uzmanliklar.OrderBy(x=>x.Ad).ToListAsync());
    [HttpPost] public async Task<IActionResult> UzmanlikKaydet(int id,string ad){if(string.IsNullOrWhiteSpace(ad)||ad.Length>100){TempData["Hata"]="Geçerli uzmanlık adı girin.";return RedirectToAction(nameof(Uzmanliklar));}var u=id==0?new Uzmanlik():await db.Uzmanliklar.FindAsync(id);if(u==null)return NotFound();u.Ad=ad.Trim();if(id==0)db.Uzmanliklar.Add(u);await db.SaveChangesAsync();return RedirectToAction(nameof(Uzmanliklar));}
    [HttpPost] public async Task<IActionResult> UzmanlikSil(int id){var u=await db.Uzmanliklar.FindAsync(id);if(u==null)return NotFound();db.Uzmanliklar.Remove(u);await db.SaveChangesAsync();return RedirectToAction(nameof(Uzmanliklar));}
    public async Task<IActionResult> Saatler(int? hekimId){ViewBag.Hekimler=await db.Hekimler.OrderBy(x=>x.AdSoyad).ToListAsync();ViewBag.HekimId=hekimId;return View(await db.CalismaSaatleri.Where(x=>x.HekimId==hekimId).OrderBy(x=>x.Gun==0?7:x.Gun).ToListAsync());}
    [HttpPost] public async Task<IActionResult> SaatKaydet(SaatForm f){if(f.HekimId.HasValue&&!await db.Hekimler.AnyAsync(x=>x.Id==f.HekimId))return NotFound();if(!ModelState.IsValid||!TimeOnly.TryParseExact(f.Baslangic,"HH:mm",out var a)||!TimeOnly.TryParseExact(f.Bitis,"HH:mm",out var b)||a>=b){TempData["Hata"]="Geçerli başlangıç ve bitiş saatleri girin.";return RedirectToAction(nameof(Saatler),new{hekimId=f.HekimId});}var start=a.Hour*60+a.Minute;var end=b.Hour*60+b.Minute;var future=await db.Randevular.Where(x=>x.Baslangic>KlinikServisi.Simdi&&(x.Durum==Durum.Bekliyor||x.Durum==Durum.Onaylandi)&&(f.HekimId==null||x.HekimId==f.HekimId)).ToListAsync();if(future.Any(x=>(int)x.Baslangic.DayOfWeek==f.Gun&&(!f.Acik||x.Baslangic.TimeOfDay.TotalMinutes<start||x.Bitis.TimeOfDay.TotalMinutes>end))){TempData["Hata"]="Mevcut randevular yeni çalışma saatleri dışında kalıyor.";return RedirectToAction(nameof(Saatler),new{hekimId=f.HekimId});}var row=await db.CalismaSaatleri.SingleOrDefaultAsync(x=>x.HekimId==f.HekimId&&x.Gun==f.Gun);if(row==null){row=new(){HekimId=f.HekimId,Gun=f.Gun};db.CalismaSaatleri.Add(row);}row.Acik=f.Acik;row.Baslangic=start;row.Bitis=end;await db.SaveChangesAsync();return RedirectToAction(nameof(Saatler),new{hekimId=f.HekimId});}
    public async Task<IActionResult> Kullanicilar()=>View(await users.GetUsersInRoleAsync("Üye"));
}
