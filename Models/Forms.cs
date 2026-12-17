using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
namespace PetVet.Models;
public class GirisForm {
    [Required(ErrorMessage="Kullanıcı adı gerekli."), Display(Name="E-posta veya kullanıcı adı")] public string KullaniciAdi { get; set; } = "";
    [Required(ErrorMessage="Şifre gerekli."), DataType(DataType.Password), Display(Name="Şifre")] public string Sifre { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
public class KayitForm {
    [Required(ErrorMessage="Ad soyad gerekli."), StringLength(100), Display(Name="Ad soyad")] public string AdSoyad { get; set; } = "";
    [Required(ErrorMessage="E-posta gerekli."), EmailAddress(ErrorMessage="Geçerli e-posta girin.")] public string Email { get; set; } = "";
    [Required(ErrorMessage="Şifre gerekli."), StringLength(100, MinimumLength=8, ErrorMessage="Şifre en az 8 karakter olmalı."), RegularExpression(@".*[0-9].*", ErrorMessage="Şifre en az bir rakam içermeli."), DataType(DataType.Password), Display(Name="Şifre")] public string Sifre { get; set; } = "";
    [Required(ErrorMessage="Şifre tekrarı gerekli."), Compare(nameof(Sifre),ErrorMessage="Şifreler uyuşmuyor."), DataType(DataType.Password), Display(Name="Şifre tekrar")] public string SifreTekrar { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
public class HayvanForm {
    public int Id { get; set; }
    [Required(ErrorMessage="Hayvan adı gerekli."), StringLength(80)] public string Ad { get; set; } = "";
    [Required(ErrorMessage="Tür gerekli."), StringLength(60)] public string Tur { get; set; } = "";
    [Required(ErrorMessage="Irk gerekli."), StringLength(80)] public string Irk { get; set; } = "";
    [Required(ErrorMessage="Cinsiyet gerekli."), StringLength(20)] public string Cinsiyet { get; set; } = "";
    [Required(ErrorMessage="Doğum tarihi gerekli."), DataType(DataType.Date), Display(Name="Doğum tarihi")] public DateTime? DogumTarihi { get; set; }
    [ModelBinder(BinderType=typeof(TurkceOndalikBinder)), Range(typeof(decimal),"0.01","500",ParseLimitsInInvariantCulture=true,ErrorMessage="Kilo 0,01–500 kg arasında olmalı.")] public decimal Kilo { get; set; }
    public IFormFile? Fotograf { get; set; } public string? ReturnUrl { get; set; }
}
public class HekimForm {
    public int Id { get; set; }
    [Required(ErrorMessage="Ad soyad gerekli."), StringLength(100), Display(Name="Ad soyad")] public string AdSoyad { get; set; } = "";
    [StringLength(100, MinimumLength=8, ErrorMessage="Şifre en az 8 karakter olmalı."), RegularExpression(@".*[0-9].*", ErrorMessage="Şifre en az bir rakam içermeli."), DataType(DataType.Password), Display(Name="Yeni şifre")] public string? YeniSifre { get; set; }
    public bool Aktif { get; set; } = true; public int[] UzmanlikIds { get; set; } = []; public int[] TedaviIds { get; set; } = [];
}
public class TedaviForm {
    public int Id { get; set; }
    [Required(ErrorMessage="Tedavi adı gerekli."), StringLength(100)] public string Ad { get; set; } = "";
    [Required(ErrorMessage="Açıklama gerekli."), StringLength(1000)] public string Aciklama { get; set; } = "";
    [ModelBinder(BinderType=typeof(TurkceOndalikBinder)), Range(typeof(decimal),"0","1000000", ParseLimitsInInvariantCulture=true, ErrorMessage="Geçerli ücret girin.")] public decimal Ucret { get; set; }
    [Range(1,720,ErrorMessage="Süre 1–720 dakika arasında olmalı.")] public int Sure { get; set; } public int[] HekimIds { get; set; } = [];
}
public class RandevuForm {
    public int Id { get; set; }
    [Range(1,int.MaxValue,ErrorMessage="Hayvan seçin.")] public int HayvanId { get; set; }
    [Range(1,int.MaxValue,ErrorMessage="Tedavi seçin.")] public int TedaviId { get; set; }
    [Range(1,int.MaxValue,ErrorMessage="Hekim seçin.")] public int HekimId { get; set; }
    [Required(ErrorMessage="Tarih seçin."), DataType(DataType.Date)] public DateTime? Tarih { get; set; }
    [Required(ErrorMessage="Saat seçin."), RegularExpression(@"^([01]\d|2[0-3]):[0-5]0$",ErrorMessage="10 dakikalık bir saat seçin.")] public string Saat { get; set; } = "";
}
public class AsiForm {
    public int Id { get; set; } public int HayvanId { get; set; }
    [Required(ErrorMessage="Aşı adı gerekli."), StringLength(100)] public string Ad { get; set; } = "";
    [Required(ErrorMessage="Uygulama tarihi gerekli."), DataType(DataType.Date)] public DateTime? Tarih { get; set; }
    [Required(ErrorMessage="Sonraki doz tarihi gerekli."), DataType(DataType.Date)] public DateTime? SonrakiTarih { get; set; }
}
public class SaatForm { public int? HekimId { get; set; } [Range(0,6)] public int Gun { get; set; } public bool Acik { get; set; } [Required] public string Baslangic { get; set; } = "09:00"; [Required] public string Bitis { get; set; } = "17:00"; }
public record SaatSecenek(string Saat, bool Musait);
public record UygunHekim(int HekimId, string Hekim, string Uzmanlik, List<SaatSecenek> Saatler);
public record HayvanDto(int Id,string Ad,string Tur,string Irk,string Cinsiyet,DateTime DogumTarihi,decimal Kilo);
public class AsiHatirlatmaForm {
    public int Id { get; set; }
    [Range(1,int.MaxValue)] public int HayvanId { get; set; }
    [Required(ErrorMessage="Aşı adı gerekli."), StringLength(100), Display(Name="Aşı adı")] public string Ad { get; set; } = "";
    [Required(ErrorMessage="İlk hatırlatma tarihi gerekli."), DataType(DataType.Date), Display(Name="Sonraki aşı tarihi")] public DateTime? SonrakiTarih { get; set; }
    [Range(1,24,ErrorMessage="Tekrar aralığı 1–24 ay olmalı."), Display(Name="Kaç ayda bir?")] public int PeriyotAy { get; set; } = 12;
}
public record AsiDto(int HayvanId,string Hayvan,string Asi,DateTime Tarih,int KalanGun,string Kaynak);
public record IslemSonucu(bool Basarili,string Mesaj,int? Id=null);
