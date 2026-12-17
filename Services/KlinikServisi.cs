using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PetVet.Data;
using PetVet.Models;
namespace PetVet.Services;
public class KlinikServisi(PetVetDb db) {
    // Klinik saati Türkiye yerel saatidir; sunucunun saat dilimine bağlı değildir.
    public static DateTime Simdi => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));
    public static string Saat(int minutes)=>$"{minutes/60:00}:{minutes%60:00}";
    public static string Gun(int gun)=>new CultureInfo("tr-TR").DateTimeFormat.GetDayName((DayOfWeek)gun);
    public IQueryable<Randevu> Randevular()=>db.Randevular.Include(x=>x.Hayvan).ThenInclude(x=>x.Sahip).Include(x=>x.Hekim).Include(x=>x.Tedavi);
    public IQueryable<Tedavi> Tedaviler()=>db.Tedaviler.Include(x=>x.Hekimler).ThenInclude(x=>x.Hekim).ThenInclude(x=>x.Uzmanliklar).ThenInclude(x=>x.Uzmanlik);
    public IQueryable<Hekim> Hekimler()=>db.Hekimler.Include(x=>x.Kullanici).Include(x=>x.Uzmanliklar).ThenInclude(x=>x.Uzmanlik).Include(x=>x.Tedaviler).ThenInclude(x=>x.Tedavi);
    public async Task<List<HayvanDto>> HayvanAra(string user,string? query) {
        var q=db.Hayvanlar.AsNoTracking().Where(x=>x.SahipId==user);
        if(!string.IsNullOrWhiteSpace(query)) { var s=query.Trim(); q=q.Where(x=>EF.Functions.Like(x.Ad,"%"+s+"%")||EF.Functions.Like(x.Tur,"%"+s+"%")||EF.Functions.Like(x.Irk,"%"+s+"%")); }
        return await q.OrderBy(x=>x.Ad).Select(x=>new HayvanDto(x.Id,x.Ad,x.Tur,x.Irk,x.Cinsiyet,x.DogumTarihi,x.Kilo)).ToListAsync();
    }
    public async Task<List<AsiDto>> YaklasanAsilar(string user) {
        var today=Simdi.Date; var until=today.AddDays(30);
        var rows=await db.Asilar.AsNoTracking().Where(x=>x.Hayvan.SahipId==user).Include(x=>x.Hayvan).OrderBy(x=>x.SonrakiTarih).ToListAsync();
        // Aynı aşı tekrar uygulanmışsa yalnızca en yeni kaydın sonraki dozu geçerlidir.
        var hekim=rows.GroupBy(x=>new{x.HayvanId,Ad=x.Ad.ToUpperInvariant()}).Select(g=>g.OrderByDescending(x=>x.Tarih).ThenByDescending(x=>x.Id).First()).Where(x=>x.SonrakiTarih<=until).Select(x=>new AsiDto(x.HayvanId,x.Hayvan.Ad,x.Ad,x.SonrakiTarih,(x.SonrakiTarih-today).Days,"Hekim kaydı"));
        var plan=await db.AsiHatirlatmalari.AsNoTracking().Where(x=>x.Hayvan.SahipId==user&&x.SonrakiTarih<=until).Include(x=>x.Hayvan).ToListAsync();
        return hekim.Concat(plan.Select(x=>new AsiDto(x.HayvanId,x.Hayvan.Ad,x.Ad,x.SonrakiTarih,(x.SonrakiTarih-today).Days,"Kişisel hatırlatma"))).OrderBy(x=>x.Tarih).ToList();
    }
    public async Task<List<UygunHekim>> UygunSaatler(int tedaviId,DateTime tarih,int? hayvanId=null,int? haricId=null) {
        tarih=tarih.Date; if(tarih<Simdi.Date||tarih>Simdi.Date.AddMonths(6))return [];
        var t=await Tedaviler().AsNoTracking().FirstOrDefaultAsync(x=>x.Id==tedaviId); if(t==null)return [];
        int gun=(int)tarih.DayOfWeek; var clinic=await db.CalismaSaatleri.AsNoTracking().SingleOrDefaultAsync(x=>x.HekimId==null&&x.Gun==gun);
        var hours=await db.CalismaSaatleri.AsNoTracking().Where(x=>x.HekimId!=null&&x.Gun==gun).ToListAsync();
        var end=tarih.AddDays(1);
        var bookings=await db.Randevular.AsNoTracking().Where(x=>x.Baslangic<end&&x.Bitis>tarih&&(haricId==null||x.Id!=haricId)&&(x.Durum==Durum.Bekliyor||x.Durum==Durum.Onaylandi||x.Durum==Durum.Tamamlandi)).ToListAsync();
        var result=new List<UygunHekim>(); var now=Simdi;
        foreach(var h in t.Hekimler.Select(x=>x.Hekim).Where(x=>x.Aktif).OrderBy(x=>x.AdSoyad)) {
            var shift=hours.SingleOrDefault(x=>x.HekimId==h.Id); var slots=new List<SaatSecenek>();
            if(clinic?.Acik==true&&shift?.Acik==true) {
                int start=Math.Max(clinic.Baslangic,shift.Baslangic), finish=Math.Min(clinic.Bitis,shift.Bitis);
                for(int m=(start+9)/10*10;m<finish;m+=10) {
                    var a=tarih.AddMinutes(m); var b=a.AddMinutes(t.Sure);
                    bool ok=a>now&&m+t.Sure<=finish&&!bookings.Any(x=>(x.HekimId==h.Id||hayvanId==x.HayvanId)&&x.Baslangic<b&&x.Bitis>a);
                    slots.Add(new(Saat(m),ok));
                }
            }
            result.Add(new(h.Id,h.AdSoyad,string.Join(", ",h.Uzmanliklar.Select(x=>x.Uzmanlik.Ad)),slots));
        }
        return result;
    }
    public async Task<IslemSonucu> RandevuKaydet(string user,RandevuForm f,bool admin=false) {
        if(f.Tarih==null||!TimeOnly.TryParseExact(f.Saat,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var time)||time.Minute%10!=0)return new(false,"Geçerli tarih ve 10 dakikalık saat seçin.");
        var start=f.Tarih.Value.Date.Add(time.ToTimeSpan());
        // SQLite yazma işlemleri seri hale gelir. Transaction hem kontrolü hem kaydı kapsar.
        try {
            await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var pet=await db.Hayvanlar.FirstOrDefaultAsync(x=>x.Id==f.HayvanId&&(admin||x.SahipId==user)); if(pet==null)return new(false,"Hayvan bulunamadı.");
            Randevu? row=null;
            if(f.Id!=0) { row=await db.Randevular.Include(x=>x.Hayvan).FirstOrDefaultAsync(x=>x.Id==f.Id&&(admin||x.Hayvan.SahipId==user)); if(row==null||row.Durum!=Durum.Bekliyor||row.Baslangic<=Simdi)return new(false,"Yalnızca gelecekteki bekleyen randevu düzenlenebilir."); }
            var t=await db.Tedaviler.FindAsync(f.TedaviId); if(t==null)return new(false,"Tedavi bulunamadı.");
            var options=await UygunSaatler(f.TedaviId,start.Date,pet.Id,f.Id==0?null:f.Id);
            if(!options.Any(x=>x.HekimId==f.HekimId&&x.Saatler.Any(s=>s.Saat==f.Saat&&s.Musait)))return new(false,"Seçilen saat uygun değil; çalışma saatleri veya randevu çakışmasını kontrol edin.");
            if(row==null){row=new Randevu();db.Randevular.Add(row);}
            row.HayvanId=pet.Id;row.HekimId=f.HekimId;row.TedaviId=t.Id;row.Baslangic=start;row.Bitis=start.AddMinutes(t.Sure);row.Sure=t.Sure;row.Ucret=t.Ucret;row.Durum=Durum.Bekliyor;
            await db.SaveChangesAsync();await tx.CommitAsync();return new(true,"Randevu kaydedildi. Onay bekliyor.",row.Id);
        }catch(Exception e) when(e is DbUpdateException or Microsoft.Data.Sqlite.SqliteException){return new(false,"Randevu kaydedilemedi. Saat dolmuş olabilir; tekrar deneyin.");}
    }
    public async Task<IslemSonucu> DurumDegistir(int id,Durum hedef,int? hekimId=null,string? user=null) {
        var r=await db.Randevular.Include(x=>x.Hayvan).FirstOrDefaultAsync(x=>x.Id==id&&(hekimId==null||x.HekimId==hekimId)&&(user==null||x.Hayvan.SahipId==user));
        if(r==null)return new(false,"Randevu bulunamadı.");
        bool ok=hedef switch {
            Durum.Onaylandi=>r.Durum==Durum.Bekliyor&&r.Baslangic>Simdi,
            Durum.Reddedildi=>r.Durum==Durum.Bekliyor,
            Durum.Tamamlandi=>r.Durum==Durum.Onaylandi&&r.Baslangic<=Simdi,
            Durum.IptalEdildi=>(r.Durum==Durum.Bekliyor||r.Durum==Durum.Onaylandi)&&r.Baslangic>Simdi,
            _=>false};
        if(!ok)return new(false,"Bu durum değişikliğine izin verilmiyor.");
        var old=r.Durum; var count=await db.Randevular.Where(x=>x.Id==id&&x.Durum==old).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Durum,hedef));
        return new(count==1,count==1?"Randevu güncellendi.":"Randevu başka bir işlemde güncellendi.");
    }
}
