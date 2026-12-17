using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PetVet.Data;

namespace PetVet.Migrations;

// 2026-12-17 şemasının sabit model tanımı; çalışma zamanı modeline bağlı değildir.
[DbContext(typeof(PetVetDb))]
public sealed class PetVetDbModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => PetVetMigrationModel.Build(modelBuilder, true);
}

internal static class PetVetMigrationModel
{
    internal static void Build(ModelBuilder modelBuilder, bool includeReminders)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0");
        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRole", b =>
        {
            b.Property<string>("Id").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Name").HasMaxLength(256).HasColumnType("TEXT");
            b.Property<string>("NormalizedName").HasMaxLength(256).HasColumnType("TEXT");
            b.Property<string>("ConcurrencyStamp").IsConcurrencyToken().HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("NormalizedName").IsUnique().HasDatabaseName("RoleNameIndex");
            b.ToTable("AspNetRoles");
        });

        modelBuilder.Entity("PetVet.Models.Kullanici", b =>
        {
            b.Property<string>("Id").IsRequired().HasColumnType("TEXT");
            b.Property<string>("AdSoyad").IsRequired().HasColumnType("TEXT");
            b.Property<string>("UserName").HasMaxLength(256).HasColumnType("TEXT");
            b.Property<string>("NormalizedUserName").HasMaxLength(256).HasColumnType("TEXT");
            b.Property<string>("Email").HasMaxLength(256).HasColumnType("TEXT");
            b.Property<string>("NormalizedEmail").HasMaxLength(256).HasColumnType("TEXT");
            b.Property<bool>("EmailConfirmed").HasColumnType("INTEGER");
            b.Property<string>("PasswordHash").HasColumnType("TEXT");
            b.Property<string>("SecurityStamp").HasColumnType("TEXT");
            b.Property<string>("ConcurrencyStamp").IsConcurrencyToken().HasColumnType("TEXT");
            b.Property<string>("PhoneNumber").HasColumnType("TEXT");
            b.Property<bool>("PhoneNumberConfirmed").HasColumnType("INTEGER");
            b.Property<bool>("TwoFactorEnabled").HasColumnType("INTEGER");
            b.Property<DateTimeOffset?>("LockoutEnd").HasColumnType("TEXT");
            b.Property<bool>("LockoutEnabled").HasColumnType("INTEGER");
            b.Property<int>("AccessFailedCount").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.HasIndex("NormalizedUserName").IsUnique().HasDatabaseName("UserNameIndex");
            b.HasIndex("NormalizedEmail").HasDatabaseName("EmailIndex");
            b.ToTable("AspNetUsers");
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("RoleId").IsRequired().HasColumnType("TEXT");
            b.Property<string>("ClaimType").HasColumnType("TEXT");
            b.Property<string>("ClaimValue").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("RoleId");
            b.ToTable("AspNetRoleClaims");
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("UserId").IsRequired().HasColumnType("TEXT");
            b.Property<string>("ClaimType").HasColumnType("TEXT");
            b.Property<string>("ClaimValue").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("UserId");
            b.ToTable("AspNetUserClaims");
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b =>
        {
            b.Property<string>("LoginProvider").IsRequired().HasColumnType("TEXT");
            b.Property<string>("ProviderKey").IsRequired().HasColumnType("TEXT");
            b.Property<string>("ProviderDisplayName").HasColumnType("TEXT");
            b.Property<string>("UserId").IsRequired().HasColumnType("TEXT");
            b.HasKey("LoginProvider", "ProviderKey");
            b.HasIndex("UserId");
            b.ToTable("AspNetUserLogins");
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b =>
        {
            b.Property<string>("UserId").IsRequired().HasColumnType("TEXT");
            b.Property<string>("RoleId").IsRequired().HasColumnType("TEXT");
            b.HasKey("UserId", "RoleId");
            b.HasIndex("RoleId");
            b.ToTable("AspNetUserRoles");
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b =>
        {
            b.Property<string>("UserId").IsRequired().HasColumnType("TEXT");
            b.Property<string>("LoginProvider").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Name").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Value").HasColumnType("TEXT");
            b.HasKey("UserId", "LoginProvider", "Name");
            b.ToTable("AspNetUserTokens");
        });

        modelBuilder.Entity("PetVet.Models.Uzmanlik", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("Ad").IsRequired().HasColumnType("TEXT");
            b.HasKey("Id");
            b.ToTable("Uzmanliklar");
        });

        modelBuilder.Entity("PetVet.Models.Hekim", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("KullaniciId").IsRequired().HasColumnType("TEXT");
            b.Property<string>("AdSoyad").IsRequired().HasColumnType("TEXT");
            b.Property<bool>("Aktif").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.HasIndex("KullaniciId").IsUnique();
            b.ToTable("Hekimler");
        });

        modelBuilder.Entity("PetVet.Models.Tedavi", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("Ad").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Aciklama").IsRequired().HasColumnType("TEXT");
            b.Property<decimal>("Ucret").HasColumnType("TEXT");
            b.Property<int>("Sure").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.ToTable("Tedaviler");
        });

        modelBuilder.Entity("PetVet.Models.HekimTedavi", b =>
        {
            b.Property<int>("HekimId").HasColumnType("INTEGER");
            b.Property<int>("TedaviId").HasColumnType("INTEGER");
            b.HasKey("HekimId", "TedaviId");
            b.HasIndex("TedaviId");
            b.ToTable("HekimTedaviler");
        });

        modelBuilder.Entity("PetVet.Models.HekimUzmanlik", b =>
        {
            b.Property<int>("HekimId").HasColumnType("INTEGER");
            b.Property<int>("UzmanlikId").HasColumnType("INTEGER");
            b.HasKey("HekimId", "UzmanlikId");
            b.HasIndex("UzmanlikId");
            b.ToTable("HekimUzmanliklar");
        });

        modelBuilder.Entity("PetVet.Models.CalismaSaati", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int?>("HekimId").HasColumnType("INTEGER");
            b.Property<int>("Gun").HasColumnType("INTEGER");
            b.Property<bool>("Acik").HasColumnType("INTEGER");
            b.Property<int>("Baslangic").HasColumnType("INTEGER");
            b.Property<int>("Bitis").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.HasIndex("HekimId", "Gun").IsUnique();
            b.HasIndex("Gun").IsUnique().HasFilter("HekimId IS NULL");
            b.ToTable("CalismaSaatleri");
        });

        modelBuilder.Entity("PetVet.Models.Hayvan", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("SahipId").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Ad").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Tur").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Irk").IsRequired().HasColumnType("TEXT");
            b.Property<string>("Cinsiyet").IsRequired().HasColumnType("TEXT");
            b.Property<DateTime>("DogumTarihi").HasColumnType("TEXT");
            b.Property<decimal>("Kilo").HasColumnType("TEXT");
            b.Property<string>("Fotograf").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("SahipId");
            b.ToTable("Hayvanlar");
        });

        modelBuilder.Entity("PetVet.Models.Randevu", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("HayvanId").HasColumnType("INTEGER");
            b.Property<int>("HekimId").HasColumnType("INTEGER");
            b.Property<int>("TedaviId").HasColumnType("INTEGER");
            b.Property<DateTime>("Baslangic").HasColumnType("TEXT");
            b.Property<DateTime>("Bitis").HasColumnType("TEXT");
            b.Property<int>("Sure").HasColumnType("INTEGER");
            b.Property<decimal>("Ucret").HasColumnType("TEXT");
            b.Property<int>("Durum").HasColumnType("INTEGER");
            b.Property<string>("MuayeneNotu").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("HayvanId");
            b.HasIndex("TedaviId");
            b.HasIndex("HekimId", "Baslangic", "Bitis");
            b.ToTable("Randevular");
        });

        modelBuilder.Entity("PetVet.Models.AsiKaydi", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("HayvanId").HasColumnType("INTEGER");
            b.Property<int>("HekimId").HasColumnType("INTEGER");
            b.Property<string>("Ad").IsRequired().HasColumnType("TEXT");
            b.Property<DateTime>("Tarih").HasColumnType("TEXT");
            b.Property<DateTime>("SonrakiTarih").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("HayvanId");
            b.HasIndex("HekimId");
            b.ToTable("Asilar");
        });

        modelBuilder.Entity("PetVet.Models.Oturum", b =>
        {
            b.Property<string>("Id").IsRequired().HasColumnType("TEXT");
            b.Property<string>("KullaniciId").IsRequired().HasColumnType("TEXT");
            b.Property<byte[]>("Bilet").IsRequired().HasColumnType("BLOB");
            b.Property<DateTime>("BitisUtc").HasColumnType("TEXT");
            b.HasKey("Id");
            b.ToTable("Oturumlar");
        });

        if (includeReminders)
        modelBuilder.Entity("PetVet.Models.AsiHatirlatma", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("HayvanId").HasColumnType("INTEGER");
            b.Property<string>("Ad").IsRequired().HasColumnType("TEXT");
            b.Property<DateTime>("SonrakiTarih").HasColumnType("TEXT");
            b.Property<int>("PeriyotAy").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.HasIndex("HayvanId");
            b.ToTable("AsiHatirlatmalari", t => t.HasCheckConstraint("CK_AsiHatirlatmalari_PeriyotAy", "PeriyotAy BETWEEN 1 AND 24"));
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>", b =>
        {
            b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null).WithMany(null).HasForeignKey("RoleId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserClaim<string>", b =>
        {
            b.HasOne("PetVet.Models.Kullanici", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserLogin<string>", b =>
        {
            b.HasOne("PetVet.Models.Kullanici", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserRole<string>", b =>
        {
            b.HasOne("PetVet.Models.Kullanici", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.HasOne("Microsoft.AspNetCore.Identity.IdentityRole", null).WithMany(null).HasForeignKey("RoleId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });

        modelBuilder.Entity("Microsoft.AspNetCore.Identity.IdentityUserToken<string>", b =>
        {
            b.HasOne("PetVet.Models.Kullanici", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });

        modelBuilder.Entity("PetVet.Models.Hekim", b =>
        {
            b.HasOne("PetVet.Models.Kullanici", "Kullanici").WithMany(null).HasForeignKey("KullaniciId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Kullanici");
        });

        modelBuilder.Entity("PetVet.Models.HekimTedavi", b =>
        {
            b.HasOne("PetVet.Models.Hekim", "Hekim").WithMany("Tedaviler").HasForeignKey("HekimId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Hekim");
            b.HasOne("PetVet.Models.Tedavi", "Tedavi").WithMany("Hekimler").HasForeignKey("TedaviId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Tedavi");
        });

        modelBuilder.Entity("PetVet.Models.HekimUzmanlik", b =>
        {
            b.HasOne("PetVet.Models.Hekim", "Hekim").WithMany("Uzmanliklar").HasForeignKey("HekimId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Hekim");
            b.HasOne("PetVet.Models.Uzmanlik", "Uzmanlik").WithMany(null).HasForeignKey("UzmanlikId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Uzmanlik");
        });

        modelBuilder.Entity("PetVet.Models.CalismaSaati", b =>
        {
            b.HasOne("PetVet.Models.Hekim", "Hekim").WithMany(null).HasForeignKey("HekimId").OnDelete(DeleteBehavior.Cascade);
            b.Navigation("Hekim");
        });

        modelBuilder.Entity("PetVet.Models.Hayvan", b =>
        {
            b.HasOne("PetVet.Models.Kullanici", "Sahip").WithMany(null).HasForeignKey("SahipId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Sahip");
        });

        modelBuilder.Entity("PetVet.Models.Randevu", b =>
        {
            b.HasOne("PetVet.Models.Hayvan", "Hayvan").WithMany("Randevular").HasForeignKey("HayvanId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Hayvan");
            b.HasOne("PetVet.Models.Hekim", "Hekim").WithMany(null).HasForeignKey("HekimId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Hekim");
            b.HasOne("PetVet.Models.Tedavi", "Tedavi").WithMany(null).HasForeignKey("TedaviId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Tedavi");
        });

        modelBuilder.Entity("PetVet.Models.AsiKaydi", b =>
        {
            b.HasOne("PetVet.Models.Hayvan", "Hayvan").WithMany("Asilar").HasForeignKey("HayvanId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Hayvan");
            b.HasOne("PetVet.Models.Hekim", "Hekim").WithMany(null).HasForeignKey("HekimId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Hekim");
        });

        if (includeReminders)
        modelBuilder.Entity("PetVet.Models.AsiHatirlatma", b =>
        {
            b.HasOne("PetVet.Models.Hayvan", "Hayvan").WithMany("AsiHatirlatmalari").HasForeignKey("HayvanId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Hayvan");
        });

        modelBuilder.Entity("PetVet.Models.Hekim", b =>
        {
            b.Navigation("Tedaviler");
            b.Navigation("Uzmanliklar");
        });
        modelBuilder.Entity("PetVet.Models.Tedavi", b =>
        {
            b.Navigation("Hekimler");
        });
        modelBuilder.Entity("PetVet.Models.Hayvan", b =>
        {
            b.Navigation("Asilar");
            b.Navigation("Randevular");
        });
        if (includeReminders)
            modelBuilder.Entity("PetVet.Models.Hayvan", b => b.Navigation("AsiHatirlatmalari"));
    }
}
