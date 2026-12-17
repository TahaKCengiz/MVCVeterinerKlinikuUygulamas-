using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using PetVet.Data;
using PetVet.Models;
namespace PetVet.Services;
public class SqliteTicketStore(IServiceScopeFactory scopes, IDataProtectionProvider protection) : ITicketStore {
    readonly IDataProtector protector=protection.CreateProtector("PetVet.Oturum.v1");
    byte[] Encode(AuthenticationTicket ticket)=>protector.Protect(TicketSerializer.Default.Serialize(ticket));
    public async Task<string> StoreAsync(AuthenticationTicket ticket) {
        using var scope=scopes.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PetVetDb>();
        var id=Guid.NewGuid().ToString("N"); var user=ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await db.Oturumlar.Where(x=>x.BitisUtc<=DateTime.UtcNow).ExecuteDeleteAsync();
        db.Oturumlar.Add(new Oturum{Id=id,KullaniciId=user,Bilet=Encode(ticket),BitisUtc=ticket.Properties.ExpiresUtc?.UtcDateTime??DateTime.UtcNow.AddHours(2)}); await db.SaveChangesAsync(); return id;
    }
    public async Task RenewAsync(string key, AuthenticationTicket ticket) {
        using var scope=scopes.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PetVetDb>();
        var row=await db.Oturumlar.FindAsync(key); if(row==null||row.BitisUtc<=DateTime.UtcNow)return;
        row.Bilet=Encode(ticket); row.BitisUtc=ticket.Properties.ExpiresUtc?.UtcDateTime??DateTime.UtcNow.AddHours(2); await db.SaveChangesAsync();
    }
    public async Task<AuthenticationTicket?> RetrieveAsync(string key) {
        using var scope=scopes.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PetVetDb>();
        var row=await db.Oturumlar.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==key&&x.BitisUtc>DateTime.UtcNow); if(row==null)return null;
        try{return TicketSerializer.Default.Deserialize(protector.Unprotect(row.Bilet));}catch(System.Security.Cryptography.CryptographicException){return null;}
    }
    public async Task RemoveAsync(string key) { using var scope=scopes.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PetVetDb>(); await db.Oturumlar.Where(x=>x.Id==key).ExecuteDeleteAsync(); }
}
