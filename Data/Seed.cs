using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetVet.Models;
namespace PetVet.Data;
public static class Seed {
    public static async Task Baslat(IServiceProvider services, IConfiguration config) {
        var db=services.GetRequiredService<PetVetDb>(); await db.Database.MigrateAsync();
        var roles=services.GetRequiredService<RoleManager<IdentityRole>>(); var users=services.GetRequiredService<UserManager<Kullanici>>();
        foreach(var role in new[]{"Admin","Veteriner","Üye"}) if(!await roles.RoleExistsAsync(role)) Kontrol(await roles.CreateAsync(new IdentityRole(role)));
        var email=config["AdminEmail"] ?? "ogrencinumarasi@sakarya.edu.tr";
        var admin=await users.FindByNameAsync(email);
        if(admin==null) {
            admin=new Kullanici{UserName=email,Email=email,AdSoyad="PetVet Yönetici",EmailConfirmed=true};
            // Yalnızca ödev hesabı: normal kullanıcı şifre kurallarını gevşetmeden hash oluştur.
            admin.PasswordHash=users.PasswordHasher.HashPassword(admin,config["AdminPassword"] ?? "sau");
            Kontrol(await users.CreateAsync(admin));
        }
        if(!await users.IsInRoleAsync(admin,"Admin")) Kontrol(await users.AddToRoleAsync(admin,"Admin"));
        bool yeniKlinik=!await db.CalismaSaatleri.AnyAsync(x=>x.HekimId==null);
        if(yeniKlinik) {
            for(int i=0;i<7;i++) db.CalismaSaatleri.Add(new(){Gun=i,Acik=i!=0,Baslangic=540,Bitis=i==6?780:1080});
            await db.SaveChangesAsync();
        }
        if(yeniKlinik&&!await db.Uzmanliklar.AnyAsync()) { db.Uzmanliklar.AddRange(new Uzmanlik{Ad="Küçük hayvan"},new Uzmanlik{Ad="Cerrahi"},new Uzmanlik{Ad="Dermatoloji"}); await db.SaveChangesAsync(); }
        if(yeniKlinik&&!await db.Tedaviler.AnyAsync()) { db.Tedaviler.AddRange(new Tedavi{Ad="Genel muayene",Aciklama="Genel sağlık kontrolü ve değerlendirme.",Sure=30,Ucret=750},new Tedavi{Ad="Aşı uygulaması",Aciklama="Aşı takibine uygun koruyucu sağlık hizmeti.",Sure=20,Ucret=500},new Tedavi{Ad="Diş bakımı",Aciklama="Ağız ve diş sağlığı değerlendirmesi.",Sure=40,Ucret=1500}); await db.SaveChangesAsync(); }
    }
    public static void Kontrol(IdentityResult r) { if(!r.Succeeded) throw new InvalidOperationException(string.Join("; ",r.Errors.Select(x=>x.Description))); }
}
