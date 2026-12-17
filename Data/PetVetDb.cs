using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PetVet.Models;
namespace PetVet.Data;
public class PetVetDb(DbContextOptions<PetVetDb> options) : IdentityDbContext<Kullanici>(options) {
    public DbSet<Hekim> Hekimler => Set<Hekim>(); public DbSet<Tedavi> Tedaviler => Set<Tedavi>(); public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<HekimTedavi> HekimTedaviler => Set<HekimTedavi>(); public DbSet<HekimUzmanlik> HekimUzmanliklar => Set<HekimUzmanlik>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>(); public DbSet<Hayvan> Hayvanlar => Set<Hayvan>(); public DbSet<Randevu> Randevular => Set<Randevu>(); public DbSet<AsiKaydi> Asilar => Set<AsiKaydi>(); public DbSet<Oturum> Oturumlar => Set<Oturum>();
    public DbSet<AsiHatirlatma> AsiHatirlatmalari => Set<AsiHatirlatma>();
    protected override void OnModelCreating(ModelBuilder b) {
        base.OnModelCreating(b);
        b.Entity<AsiHatirlatma>().ToTable(t=>t.HasCheckConstraint("CK_AsiHatirlatmalari_PeriyotAy", "PeriyotAy BETWEEN 1 AND 24"));
        b.Entity<AsiHatirlatma>().HasOne(x=>x.Hayvan).WithMany(x=>x.AsiHatirlatmalari).OnDelete(DeleteBehavior.Cascade);
        b.Entity<HekimTedavi>().HasKey(x=>new{x.HekimId,x.TedaviId}); b.Entity<HekimUzmanlik>().HasKey(x=>new{x.HekimId,x.UzmanlikId});
        b.Entity<Hekim>().HasIndex(x=>x.KullaniciId).IsUnique();
        b.Entity<Hekim>().HasOne(x=>x.Kullanici).WithMany().HasForeignKey(x=>x.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Hayvan>().HasOne(x=>x.Sahip).WithMany().HasForeignKey(x=>x.SahipId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(x=>x.Hayvan).WithMany(x=>x.Randevular).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(x=>x.Hekim).WithMany().OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(x=>x.Tedavi).WithMany().OnDelete(DeleteBehavior.Restrict);
        b.Entity<AsiKaydi>().HasOne(x=>x.Hayvan).WithMany(x=>x.Asilar).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AsiKaydi>().HasOne(x=>x.Hekim).WithMany().OnDelete(DeleteBehavior.Restrict);
        b.Entity<CalismaSaati>().HasOne(x=>x.Hekim).WithMany().OnDelete(DeleteBehavior.Cascade);
        b.Entity<CalismaSaati>().HasIndex(x=>new{x.HekimId,x.Gun}).IsUnique();
        b.Entity<CalismaSaati>().HasIndex(x=>x.Gun).HasFilter("HekimId IS NULL").IsUnique();
        b.Entity<Randevu>().HasIndex(x=>new{x.HekimId,x.Baslangic,x.Bitis});
    }
}
