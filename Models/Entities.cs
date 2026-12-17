using Microsoft.AspNetCore.Identity;
namespace PetVet.Models;
public class Kullanici : IdentityUser { public string AdSoyad { get; set; } = ""; }
public class Uzmanlik { public int Id { get; set; } public string Ad { get; set; } = ""; }
public class Hekim {
    public int Id { get; set; } public string KullaniciId { get; set; } = ""; public Kullanici Kullanici { get; set; } = null!;
    public string AdSoyad { get; set; } = ""; public bool Aktif { get; set; } = true;
    public List<HekimUzmanlik> Uzmanliklar { get; set; } = []; public List<HekimTedavi> Tedaviler { get; set; } = [];
}
public class Tedavi {
    public int Id { get; set; } public string Ad { get; set; } = ""; public string Aciklama { get; set; } = "";
    public decimal Ucret { get; set; } public int Sure { get; set; } public List<HekimTedavi> Hekimler { get; set; } = [];
}
public class HekimTedavi { public int HekimId { get; set; } public Hekim Hekim { get; set; } = null!; public int TedaviId { get; set; } public Tedavi Tedavi { get; set; } = null!; }
public class HekimUzmanlik { public int HekimId { get; set; } public Hekim Hekim { get; set; } = null!; public int UzmanlikId { get; set; } public Uzmanlik Uzmanlik { get; set; } = null!; }
public class CalismaSaati { public int Id { get; set; } public int? HekimId { get; set; } public Hekim? Hekim { get; set; } public int Gun { get; set; } public bool Acik { get; set; } public int Baslangic { get; set; } public int Bitis { get; set; } }
public class Hayvan {
    public int Id { get; set; } public string SahipId { get; set; } = ""; public Kullanici Sahip { get; set; } = null!;
    public string Ad { get; set; } = ""; public string Tur { get; set; } = ""; public string Irk { get; set; } = ""; public string Cinsiyet { get; set; } = "";
    public DateTime DogumTarihi { get; set; } public decimal Kilo { get; set; } public string? Fotograf { get; set; }
    public List<AsiHatirlatma> AsiHatirlatmalari { get; set; } = [];
    public List<AsiKaydi> Asilar { get; set; } = []; public List<Randevu> Randevular { get; set; } = [];
}
public enum Durum { Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi }
public static class DurumMetni { public static string Turkce(this Durum d) => d switch { Durum.Onaylandi => "Onaylandı", Durum.Tamamlandi => "Tamamlandı", Durum.IptalEdildi => "İptal edildi", _ => d.ToString() }; }
public class Randevu {
    public int Id { get; set; } public int HayvanId { get; set; } public Hayvan Hayvan { get; set; } = null!;
    public int HekimId { get; set; } public Hekim Hekim { get; set; } = null!; public int TedaviId { get; set; } public Tedavi Tedavi { get; set; } = null!;
    public DateTime Baslangic { get; set; } public DateTime Bitis { get; set; } public int Sure { get; set; } public decimal Ucret { get; set; }
    public Durum Durum { get; set; } public string? MuayeneNotu { get; set; }
}
public class AsiKaydi { public int Id { get; set; } public int HayvanId { get; set; } public Hayvan Hayvan { get; set; } = null!; public int HekimId { get; set; } public Hekim Hekim { get; set; } = null!; public string Ad { get; set; } = ""; public DateTime Tarih { get; set; } public DateTime SonrakiTarih { get; set; } }
public class Oturum { public string Id { get; set; } = ""; public string KullaniciId { get; set; } = ""; public byte[] Bilet { get; set; } = []; public DateTime BitisUtc { get; set; } }

// Üyenin kişisel planı; hekimin doğrulanmış aşı kaydından ayrıdır.
public class AsiHatirlatma {
    public int Id { get; set; } public int HayvanId { get; set; } public Hayvan Hayvan { get; set; } = null!;
    public string Ad { get; set; } = ""; public DateTime SonrakiTarih { get; set; } public int PeriyotAy { get; set; }
}
