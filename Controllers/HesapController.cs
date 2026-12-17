using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PetVet.Models;
using PetVet.Data;
using Microsoft.EntityFrameworkCore;
namespace PetVet.Controllers;
public class HesapController(UserManager<Kullanici> users,SignInManager<Kullanici> sign,PetVetDb db):Controller {
    [HttpGet("/hesap/giris"),HttpGet("/hekim/giris"),HttpGet("/admin/giris")]
    public IActionResult Giris(string? returnUrl){if(User.Identity?.IsAuthenticated==true)return RedirectToAction(nameof(Profil));ViewBag.Panel=Panel();return View(new GirisForm{ReturnUrl=returnUrl});}
    string Panel()=>Request.Path.StartsWithSegments("/hekim")?"Veteriner":Request.Path.StartsWithSegments("/admin")?"Admin":"Üye";
    [HttpPost("/hesap/giris"),HttpPost("/hekim/giris"),HttpPost("/admin/giris")]
    public async Task<IActionResult> Giris(GirisForm f){
        if(User.Identity?.IsAuthenticated==true)return RedirectToAction(nameof(Profil));
        var role=Panel();ViewBag.Panel=role;
        if(!ModelState.IsValid)return View(f);
        var u=await users.FindByNameAsync(f.KullaniciAdi.Trim());
        if(u!=null&&await users.IsInRoleAsync(u,role)&&(role!="Veteriner"||await db.Hekimler.AnyAsync(x=>x.KullaniciId==u.Id&&x.Aktif))) {
            var result=await sign.PasswordSignInAsync(u,f.Sifre,false,true);
            if(result.Succeeded) return Url.IsLocalUrl(f.ReturnUrl)?LocalRedirect(f.ReturnUrl!):Redirect(role=="Admin"?"/admin":role=="Veteriner"?"/hekim":"/");
            if(result.IsLockedOut)ModelState.AddModelError("","Çok fazla deneme. Beş dakika sonra tekrar deneyin.");
        }
        ModelState.AddModelError("","Kullanıcı adı veya şifre hatalı ya da bu panele erişim yetkiniz yok.");return View(f);
    }
    [HttpGet] public IActionResult Kayit(string? returnUrl)=>User.Identity?.IsAuthenticated==true?RedirectToAction(nameof(Profil)):View(new KayitForm{ReturnUrl=returnUrl});
    [HttpPost] public async Task<IActionResult> Kayit(KayitForm f){
        if(User.Identity?.IsAuthenticated==true)return RedirectToAction(nameof(Profil));
        if(!ModelState.IsValid)return View(f);
        if(!f.Sifre.Any(char.IsDigit)){ModelState.AddModelError(nameof(f.Sifre),"Şifre en az bir rakam içermelidir.");return View(f);}
        var email=f.Email.Trim();var u=new Kullanici{AdSoyad=f.AdSoyad.Trim(),Email=email,UserName=email};
        var result=await users.CreateAsync(u,f.Sifre);
        if(!result.Succeeded){ModelState.AddModelError("","Kayıt oluşturulamadı. E-posta kullanılıyor olabilir veya şifre kurallara uymuyor.");return View(f);}
        var role=await users.AddToRoleAsync(u,"Üye");if(!role.Succeeded){await users.DeleteAsync(u);ModelState.AddModelError("","Kayıt tamamlanamadı.");return View(f);}
        await sign.SignInAsync(u,false);return Url.IsLocalUrl(f.ReturnUrl)?LocalRedirect(f.ReturnUrl!):Redirect("/");
    }
    [Authorize,HttpPost] public async Task<IActionResult> Cikis(){var target=User.IsInRole("Admin")?"/admin/giris":User.IsInRole("Veteriner")?"/hekim/giris":"/";await sign.SignOutAsync();return Redirect(target);}
    [Authorize] public async Task<IActionResult> Profil(){var u=await users.GetUserAsync(User);return u==null?Challenge():View(u);}
    public IActionResult Yetkisiz(){Response.StatusCode=403;return View("Mesaj","Bu sayfaya erişim yetkiniz bulunmuyor.");}
}
