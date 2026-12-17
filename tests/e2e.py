"""PetVet uçtan uca HTTP testi. .NET 10 SDK gerekir; standart Python dışında paket gerekmez.
Kendi geçici SQLite dosyasında çalışır, teslim veritabanına dokunmaz.
Çalıştırma: python tests/e2e.py
"""
from pathlib import Path
from datetime import datetime, timedelta, timezone
from urllib.request import build_opener, HTTPCookieProcessor, HTTPRedirectHandler, Request
from urllib.parse import urlencode
from urllib.error import HTTPError, URLError
from http.cookiejar import CookieJar
from html.parser import HTMLParser
import os, json, sqlite3, subprocess, tempfile, time, shutil, sys, re, html
ROOT=Path(__file__).resolve().parents[1]
BASE='http://localhost:5181'
class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs): return None
class Tokens(HTMLParser):
    def __init__(self): super().__init__();self.token=None
    def handle_starttag(self,tag,attrs):
        a=dict(attrs)
        if tag=='input' and a.get('name')=='__RequestVerificationToken':self.token=a.get('value')
class Browser:
    def __init__(self):self.jar=CookieJar();self.client=build_opener(HTTPCookieProcessor(self.jar));self.raw=build_opener(HTTPCookieProcessor(self.jar),NoRedirect())
    def request(self,path,data=None,headers=None,follow=True):
        r=Request(BASE+path,data=data,headers=headers or {})
        try: resp=(self.client if follow else self.raw).open(r,timeout=35)
        except HTTPError as e:resp=e
        with resp:return resp.status,resp.read().decode('utf-8',errors='replace'),resp.headers
    def get(self,path):return self.request(path)
    def form(self,path,data,page=None,follow=True):
        code,body,_=self.get(page or path);assert code==200,(path,code,body[:300]);p=Tokens();p.feed(body);assert p.token,('CSRF token yok',page or path);return self.request(path,urlencode({**data,'__RequestVerificationToken':p.token},doseq=True).encode(),{'Content-Type':'application/x-www-form-urlencoded'},follow)
    def login(self,path,user,password):return self.form(path,{'KullaniciAdi':user,'Sifre':password})
    def mcp(self,method,params=None,id=1):
        payload={'jsonrpc':'2.0','id':id,'method':method,'params':params or {}}
        status,body,_=self.request('/mcp',json.dumps(payload).encode(),{'Content-Type':'application/json','Accept':'application/json, text/event-stream','MCP-Protocol-Version':'2025-11-25'})
        assert status==200,(method,status,body[:500]);
        if body.lstrip().startswith('{'):result=json.loads(body)
        else:result=next(json.loads(line[5:].strip()) for line in body.splitlines() if line.startswith('data:'))
        assert 'error' not in result,(method,result);return result['result']

def check(cond, name):
    if not cond: raise AssertionError(name)
    print('PASS:',name,flush=True)

def run(dbfile):
    def query(sql,*p):
        with sqlite3.connect(dbfile) as c:return c.execute(sql,p).fetchall()
    def execute(sql,*p):
        with sqlite3.connect(dbfile) as c:c.execute(sql,p)
    def row(sql,*p):return query(sql,*p)[0]
    def id_of(table,name):return row(f'SELECT Id FROM {table} WHERE Ad=?',name)[0]
    def post(b,path,data,page=None):
        status,body,_=b.form(path,data,page);check(status==200,'POST '+path+' HTTP 200');return html.unescape(body)
    anon=Browser();check(anon.get('/')[0]==200,'Ana sayfa');check(anon.request('/randevu/al',follow=False)[0]==302,'Anonim randevu yönlendirmesi');check(anon.get('/api/hayvanlar')[0]==401,'API anonim 401');check(anon.request('/mcp',b'{}',{'Content-Type':'application/json'})[0]==401,'MCP anonim 401');check('/hekim/giris' in anon.request('/hekim',follow=False)[2]['Location'],'Hekime ayrı giriş');check('/admin/giris' in anon.request('/admin',follow=False)[2]['Location'],'Admine ayrı giriş')
    admin=Browser();check(admin.login('/admin/giris','ogrencinumarasi@sakarya.edu.tr','sau')[0]==200,'Admin giriş');check(admin.get('/admin')[0]==200,'Admin paneli');check(admin.get('/api/hayvanlar')[0]==403,'Admin API 403');check(admin.request('/admin/Hekim',b'AdSoyad=CSRF',{'Content-Type':'application/x-www-form-urlencoded'})[0]==400,'CSRF koruması');check(row('SELECT count(*) FROM Oturumlar')[0]==1,'Veritabanı oturumu oluşturuldu')
    post(admin,'/admin/UzmanlikKaydet',{'id':0,'ad':'Test uzmanlık'},'/admin/Uzmanliklar');uz=id_of('Uzmanliklar','Test uzmanlık');post(admin,'/admin/UzmanlikKaydet',{'id':uz,'ad':'Test cerrahi'},'/admin/Uzmanliklar');check(id_of('Uzmanliklar','Test cerrahi')==uz,'Uzmanlık ekleme/düzenleme')
    t=id_of('Tedaviler','Genel muayene');body=post(admin,'/admin/Hekim',{'Id':0,'AdSoyad':'Test Hekim','Aktif':'true','UzmanlikIds':[uz],'TedaviIds':[t]},'/admin/Hekim');match=re.search(r'Kullanıcı adı:\s*([a-z0-9.]+)\s*\|\s*İlk şifre:\s*([^<\s]+)',body);check(match is not None,'Otomatik hekim hesabı/şifre gösterimi');user,pw=match.groups();check(user=='test.hekim','Ad soyaddan küçük harfli kullanıcı adı');h=row('SELECT Id FROM Hekimler WHERE AdSoyad=?','Test Hekim')[0]
    post(admin,'/admin/Hekim',{'Id':h,'AdSoyad':'Dr. Test','Aktif':'true','UzmanlikIds':[uz],'TedaviIds':[t]},f'/admin/Hekim/{h}');check(row('SELECT AdSoyad FROM Hekimler WHERE Id=?',h)[0]=='Dr. Test','Hekim düzenleme');check('Dr. Test' in html.unescape(anon.get('/')[1]),'Hekim ana sayfada')
    post(admin,'/admin/Hekim',{'Id':0,'AdSoyad':'Ayşe Yılmaz','Aktif':'true'},'/admin/Hekim');post(admin,'/admin/Hekim',{'Id':0,'AdSoyad':'Ayşe Yılmaz','Aktif':'true'},'/admin/Hekim');names=query('SELECT u.UserName FROM AspNetUsers u JOIN Hekimler h ON h.KullaniciId=u.Id WHERE h.AdSoyad=? ORDER BY u.UserName','Ayşe Yılmaz');check(names==[('ayse.yilmaz',),('ayse.yilmaz2',)],'Türkçe karakterler ve aynı isim çakışması')
    post(admin,'/admin/Tedavi',{'Id':0,'Ad':'Test tedavi','Aciklama':'Test açıklama','Ucret':'350,50','Sure':40,'HekimIds':[h]},'/admin/Tedavi');testt=id_of('Tedaviler','Test tedavi');check(float(row('SELECT Ucret FROM Tedaviler WHERE Id=?',testt)[0])==350.50,'Türkçe ondalık sunucu kaydı');post(admin,'/admin/Tedavi',{'Id':testt,'Ad':'Test tedavi','Aciklama':'Yeni açıklama','Ucret':'400','Sure':50,'HekimIds':[h]},f'/admin/Tedavi/{testt}');check(row('SELECT Sure FROM Tedaviler WHERE Id=?',testt)[0]==50,'Tedavi CRUD ve eşleştirme')
    post(admin,'/admin/TedaviSil',{'id':testt},'/admin/Tedaviler');check(not query('SELECT Id FROM Tedaviler WHERE Id=?',testt),'Tedavi silme')
    for value,valid in [('1.250,50',True),('12.50',False),('1.25,50',False)]:
        label='Ondalık '+value;post(admin,'/admin/Tedavi',{'Id':0,'Ad':label,'Aciklama':'Ondalık testi','Ucret':value,'Sure':30},'/admin/Tedavi');records=query('SELECT Ucret FROM Tedaviler WHERE Ad=?',label);check((bool(records)==valid) and (not valid or float(records[0][0])==1250.50),'Sunucu Türkçe sayı: '+value)
    now=datetime.now(timezone.utc)+timedelta(hours=3);day=now.date()+timedelta(days=2)
    while day.weekday()==6:day+=timedelta(days=1)
    dotnetday=(day.weekday()+1)%7;date=day.isoformat()
    post(admin,'/admin/SaatKaydet',{'HekimId':h,'Gun':dotnetday,'Acik':'true','Baslangic':'09:00','Bitis':'12:00'},f'/admin/Saatler?hekimId={h}');check(row('SELECT Bitis FROM CalismaSaatleri WHERE HekimId=? AND Gun=?',h,dotnetday)[0]==720,'Hekim müsaitliği')
    post(admin,'/admin/SaatKaydet',{'HekimId':'','Gun':dotnetday,'Acik':'true','Baslangic':'09:00','Bitis':'17:00'},'/admin/Saatler');check(row('SELECT Bitis FROM CalismaSaatleri WHERE HekimId IS NULL AND Gun=?',dotnetday)[0]==1020,'Klinik saatleri')
    member=Browser();post(member,'/Hesap/Kayit',{'AdSoyad':'Test Üye','Email':'uye@example.test','Sifre':'Test12345','SifreTekrar':'Test12345'});check('/Hayvan/Duzenle' in member.request('/Randevu/Al',follow=False)[2]['Location'],'Hayvansız üye kayıt yönlendirmesi')
    check(member.request('/admin',follow=False)[0]==302,'Üye admin yetkisi yok');check(member.get('/hesap/yetkisiz')[0]==403,'Yetkisiz sayfa 403')
    invalid={'Id':0,'Ad':'','Tur':'Kedi','Irk':'Tekir','Cinsiyet':'Dişi','DogumTarihi':'2022-01-01','Kilo':'3,4'};post(member,'/Hayvan/Duzenle',invalid);check(not query('SELECT Id FROM Hayvanlar'),'Sunucu form doğrulaması')
    def add_pet(b,name):post(b,'/Hayvan/Duzenle',{**invalid,'Ad':name});return row('SELECT Id FROM Hayvanlar WHERE Ad=?',name)[0]
    pet=add_pet(member,'Pamuk');pet2=add_pet(member,'Boncuk');disposable=add_pet(member,'Silinecek');post(member,'/Hayvan/Sil',{'id':disposable},f'/Hayvan/Detay/{disposable}');check(not query('SELECT Id FROM Hayvanlar WHERE Id=?',disposable),'Hayvan silme');post(member,'/Hayvan/Duzenle',{**invalid,'Id':pet2,'Ad':'Boncuk','Kilo':'4,2'},f'/Hayvan/Duzenle/{pet2}');check(float(row('SELECT Kilo FROM Hayvanlar WHERE Id=?',pet2)[0])==4.2,'Hayvan düzenleme')
    status,body,_=member.get('/api/hayvanlar?arama=Pamuk');data=json.loads(body);check(status==200 and len(data)==1 and data[0]['ad']=='Pamuk' and 'sahipId' not in data[0],'LINQ REST arama/DTO');check(json.loads(member.get('/api/hayvanlar?arama=yok')[1])==[],'Boş arama');check(member.get('/api/hayvanlar?arama='+'a'*101)[0]==400,'API geçersiz istek 400');check(member.get('/api/yok')[0]==404,'Olmayan uç 404')
    other=Browser();post(other,'/Hesap/Kayit',{'AdSoyad':'Diğer Üye','Email':'other@example.test','Sifre':'Test12345','SifreTekrar':'Test12345'});otherpet=add_pet(other,'Gizli');check(other.get(f'/Hayvan/Detay/{pet}')[0]==404,'ID değiştirerek başka hayvana erişim engellendi');check(json.loads(other.get('/api/hayvanlar?arama=Pamuk')[1])==[],'API kullanıcı izolasyonu')
    reminder={'Id':0,'HayvanId':pet,'Ad':'Kişisel Kuduz','SonrakiTarih':(now.date()+timedelta(days=3)).isoformat(),'PeriyotAy':6}
    path=f'/Hayvan/AsiTakvimi?hayvanId={pet}'
    post(member,'/Hayvan/AsiTakvimi',{**reminder,'PeriyotAy':0},path);check(not query('SELECT Id FROM AsiHatirlatmalari'),'Geçersiz aşı periyodu reddedildi')
    post(member,'/Hayvan/AsiTakvimi',reminder,path);aid=row('SELECT Id FROM AsiHatirlatmalari WHERE HayvanId=?',pet)[0]
    check(row('SELECT PeriyotAy FROM AsiHatirlatmalari WHERE Id=?',aid)[0]==6,'Üye periyodik hatırlatma oluşturdu')
    check(other.get(f'/Hayvan/AsiTakvimi/{aid}')[0]==404,'Başka üyenin hatırlatması gizli')
    check(other.form('/Hayvan/AsiTakvimi',{**reminder,'Id':aid,'HayvanId':otherpet},f'/Hayvan/Detay/{otherpet}')[0]==404,'Başka üyenin hatırlatması değiştirilemez')
    check(other.form('/Hayvan/AsiHatirlatmaSil',{'id':aid},f'/Hayvan/Detay/{otherpet}')[0]==404,'Başka üyenin hatırlatması silinemez')
    post(member,'/Hayvan/AsiTakvimi',{**reminder,'Id':aid,'PeriyotAy':3},f'/Hayvan/AsiTakvimi/{aid}');check(row('SELECT PeriyotAy FROM AsiHatirlatmalari WHERE Id=?',aid)[0]==3,'Periyot düzenleme')
    # Sabit ay sonu örneği: 31 Ocak + 3 ay = 30 Nisan.
    post(member,'/Hayvan/AsiTakvimi',{**reminder,'Id':aid,'SonrakiTarih':'2027-01-31','PeriyotAy':3},f'/Hayvan/AsiTakvimi/{aid}')
    post(member,'/Hayvan/AsiSonraki',{'id':aid,'beklenenTarih':'2027-01-31'},f'/Hayvan/Detay/{pet}');check(row('SELECT SonrakiTarih FROM AsiHatirlatmalari WHERE Id=?',aid)[0].startswith('2027-04-30'),'Sonraki dönem ay sonu')
    post(member,'/Hayvan/AsiSonraki',{'id':aid,'beklenenTarih':'2027-01-31'},f'/Hayvan/Detay/{pet}');check(row('SELECT SonrakiTarih FROM AsiHatirlatmalari WHERE Id=?',aid)[0].startswith('2027-04-30'),'Tekrarlanan eski form ilerletmez')
    post(member,'/Hayvan/AsiTakvimi',{**reminder,'Id':aid},f'/Hayvan/AsiTakvimi/{aid}')
    form={'Id':0,'HayvanId':pet,'TedaviId':t,'HekimId':h,'Tarih':date,'Saat':'09:00','islem':'kaydet'}
    body=post(member,'/Randevu/Al',{**form,'islem':'saatler'},'/Randevu/Al');check('data-time="09:00"' in body,'Müsait saatlerin arayüzü');post(member,'/Randevu/Al',form);rid=row('SELECT Id FROM Randevular WHERE HayvanId=?',pet)[0];check(row('SELECT Durum,Sure FROM Randevular WHERE Id=?',rid)==(0,30),'Randevu oluşturma ve süre')
    post(other,'/Randevu/Al',{**form,'HayvanId':otherpet,'Saat':'09:10'});check(not query('SELECT Id FROM Randevular WHERE HayvanId=?',otherpet),'Çakışan randevu engellendi')
    post(member,'/Randevu/Al',{**form,'HayvanId':pet2,'Saat':'11:50'});check(not query('SELECT Id FROM Randevular WHERE HayvanId=?',pet2),'Tedavi bitişi çalışma saati dışına çıkamaz');post(member,'/Randevu/Al',{**form,'HayvanId':pet2,'Saat':'09:35'});check(not query('SELECT Id FROM Randevular WHERE HayvanId=?',pet2),'10 dakika kuralı')
    post(member,'/Randevu/Al',{**form,'Id':rid,'Saat':'09:10'},f'/Randevu/Al/{rid}');check('09:10' in row('SELECT Baslangic FROM Randevular WHERE Id=?',rid)[0],'Randevu düzenleme')
    check(other.get(f'/Randevu/Al/{rid}')[0]==404,'Randevu sahiplik kontrolü')
    doctor=Browser();check(doctor.login('/hekim/giris',user,pw)[0]==200,'Hekim girişi');check('Pamuk' in doctor.get('/hekim')[1],'Hekim kendi randevusunu görüyor');post(doctor,'/Hekim/DurumGuncelle',{'id':rid,'hedef':'Onaylandi'},'/hekim');check(row('SELECT Durum FROM Randevular WHERE Id=?',rid)[0]==1,'Hekim onayı')
    # Geçmiş muayene senaryosu için test veritabanında zamanı öne al; üretim DB değişmez.
    past=(now-timedelta(days=1)).strftime('%Y-%m-%d %H:%M:%S');execute('UPDATE Randevular SET Baslangic=?,Bitis=? WHERE Id=?',past,past,rid);post(doctor,'/Hekim/DurumGuncelle',{'id':rid,'hedef':'Tamamlandi'},'/hekim');check(row('SELECT Durum FROM Randevular WHERE Id=?',rid)[0]==3,'Muayene tamamlama')
    post(doctor,'/Hekim/Muayene',{'id':rid,'not':'Test muayene notu'},f'/Hekim/Muayene/{rid}');check('Test muayene notu' in member.get(f'/Hayvan/Detay/{pet}')[1],'Muayene notu üye ekranı')
    today=now.date().isoformat();dose=(now.date()+timedelta(days=5)).isoformat();post(doctor,'/Hekim/Asi',{'Id':0,'HayvanId':pet,'Ad':'Karma','Tarih':today,'SonrakiTarih':dose},f'/Hekim/Asi?hayvanId={pet}');a=row('SELECT Id FROM Asilar WHERE HayvanId=?',pet)[0];post(doctor,'/Hekim/Asi',{'Id':a,'HayvanId':pet,'Ad':'Karma aşı','Tarih':today,'SonrakiTarih':dose},f'/Hekim/Asi/{a}');check('Karma aşı' in html.unescape(member.get(f'/Hayvan/Detay/{pet}')[1]),'Aşı kaydı ve düzenleme')
    # Gerçek MCP protokolü (stateless HTTP).
    member.mcp('initialize',{'protocolVersion':'2025-11-25','capabilities':{},'clientInfo':{'name':'PetVet tests','version':'1.0'}})
    tools=member.mcp('tools/list')['tools'];check({x['name'] for x in tools}=={'yaklasan_asilar','uygun_saatler','randevu_olustur'},'Üç MCP aracı')
    result=member.mcp('tools/call',{'name':'yaklasan_asilar','arguments':{}});check('Pamuk' in str(result) and 'Kişisel Kuduz' in str(result) and 'Kişisel hatırlatma' in str(result) and 'Hekim kaydı' in str(result),'MCP yaklaşan aşılar ve üye hatırlatmaları')
    result=other.mcp('tools/call',{'name':'yaklasan_asilar','arguments':{}});check('Pamuk' not in str(result),'MCP veri izolasyonu')
    result=member.mcp('tools/call',{'name':'uygun_saatler','arguments':{'tedaviId':t,'tarih':date}});check('09:00' in str(result),'MCP uygun saatler')
    result=member.mcp('tools/call',{'name':'randevu_olustur','arguments':{'hayvanId':pet2,'tedaviId':t,'hekimId':h,'tarih':date,'saat':'09:00'}});rid2=row('SELECT Id FROM Randevular WHERE HayvanId=?',pet2)[0];check(row('SELECT Durum FROM Randevular WHERE Id=?',rid2)[0]==0,'MCP veri yazma')
    result=other.mcp('tools/call',{'name':'randevu_olustur','arguments':{'hayvanId':pet,'tedaviId':t,'hekimId':h,'tarih':date,'saat':'10:00'}});check('Hayvan bulunamadı' in str(result),'MCP başka kullanıcı adına yazamaz')
    body=post(member,'/Asistan/Calistir',{'arac':'asilar'},'/Asistan');check('Pamuk' in body and 'ARAÇ SONUCU' in body,'Web arayüzü gerçek MCP çağrısı')
    post(doctor,'/Hekim/DurumGuncelle',{'id':rid2,'hedef':'Reddedildi'},'/hekim');check(row('SELECT Durum FROM Randevular WHERE Id=?',rid2)[0]==2,'Hekim randevu reddi');post(admin,'/Randevu/Sil',{'id':rid2},'/Randevu');check(not query('SELECT Id FROM Randevular WHERE Id=?',rid2),'Admin randevu silme')
    post(member,'/Randevu/Al',{**form,'HayvanId':pet2,'Saat':'09:00'});rid3=row('SELECT Id FROM Randevular WHERE HayvanId=?',pet2)[0];post(member,'/Randevu/Iptal',{'id':rid3},'/Randevu');check(row('SELECT Durum FROM Randevular WHERE Id=?',rid3)[0]==4,'Üye randevu iptali')
    post(doctor,'/Hekim/AsiSil',{'id':a},'/Hekim/Asilar');check(not query('SELECT Id FROM Asilar WHERE Id=?',a),'Aşı silme');post(admin,'/admin/UzmanlikSil',{'id':uz},'/admin/Uzmanliklar');check(not query('SELECT Id FROM Uzmanliklar WHERE Id=?',uz),'Uzmanlık silme')
    body=post(admin,'/admin/Hekim',{'Id':0,'AdSoyad':'Silinecek Hekim','Aktif':'true'},'/admin/Hekim');hd=row('SELECT Id FROM Hekimler WHERE AdSoyad=?','Silinecek Hekim')[0];post(admin,'/admin/HekimSil',{'id':hd},'/admin/Hekimler');check(not query('SELECT Id FROM Hekimler WHERE Id=?',hd),'Hekim ve hesabı silme')
    post(member,'/Hayvan/AsiHatirlatmaSil',{'id':aid},f'/Hayvan/Detay/{pet}');check(not query('SELECT Id FROM AsiHatirlatmalari WHERE Id=?',aid),'Üye hatırlatma silme')
    update={'Id':h,'AdSoyad':'Dr. Test','Aktif':'true','TedaviIds':[t]}
    post(admin,'/admin/Hekim',{**update,'YeniSifre':'abc'},f'/admin/Hekim/{h}');check(doctor.get('/hekim')[0]==200,'Geçersiz şifre mevcut oturumu değiştirmez')
    post(admin,'/admin/Hekim',{**update,'YeniSifre':'Yeni12345'},f'/admin/Hekim/{h}');check(doctor.request('/hekim',follow=False)[0]==302,'Düzenleme panelinden şifre değişti ve eski oturum iptal')
    check('Kullanıcı adı veya şifre' in html.unescape(Browser().login('/hekim/giris',user,pw)[1]),'Eski şifreyle giriş reddi')
    check(doctor.login('/hekim/giris',user,'Yeni12345')[0]==200 and doctor.request('/hekim',follow=False)[0]==200,'Yeni özel şifreyle hekim girişi')
    body=post(admin,'/admin/HekimSifre',{'id':h},f'/admin/Hekim/{h}');newpw=re.search(r'Yeni şifre:\s*([^<\s]+)',body);check(newpw is not None,'Şifre sıfırlama');check(doctor.request('/hekim',follow=False)[0]==302,'Hekim eski oturumu iptal');check(doctor.login('/hekim/giris',user,newpw.group(1))[0]==200,'Hekim yeni şifreyle giriş')
    cookie=next(c.value for c in member.jar if c.name=='PetVet.Oturum');post(member,'/Hesap/Cikis',{},'/');check(member.get('/api/hayvanlar')[0]==401,'Çıkış oturumu kapatır');check(Browser().request('/api/hayvanlar',headers={'Cookie':'PetVet.Oturum='+cookie})[0]==401,'Eski cookie tekrar kullanılamaz')
    check(row('PRAGMA integrity_check')[0]=='ok','Son SQLite bütünlüğü');print('\nTÜM E2E SENARYOLARI BAŞARILI.')

def main():
    if not shutil.which('dotnet'):print('BLOKE: .NET 10 SDK bulunamadı. E2E testi çalıştırılmadı.');return 2
    with tempfile.TemporaryDirectory(prefix='petvet-test-') as tmp:
        db=Path(tmp)/'test.db';log=Path(tmp)/'server.log';env=os.environ.copy();env['ConnectionStrings__Default']=f'Data Source={db};Foreign Keys=True;Default Timeout=10';env['McpEndpoint']=BASE+'/mcp';env['ASPNETCORE_ENVIRONMENT']='Development';env['AdminEmail']='ogrencinumarasi@sakarya.edu.tr';env['AdminPassword']='sau'
        with log.open('w',encoding='utf-8') as out:
            proc=subprocess.Popen(['dotnet','run','--project',str(ROOT/'PetVet.csproj'),'--no-launch-profile','--','--urls',BASE],cwd=ROOT,env=env,stdout=out,stderr=subprocess.STDOUT)
            try:
                for i in range(120):
                    if proc.poll() is not None:raise RuntimeError('Sunucu başlatılamadı.')
                    try:
                        if Browser().get('/')[0]==200:break
                    except (URLError,TimeoutError):pass
                    time.sleep(1)
                else:raise RuntimeError('Sunucu hazır olmadı.')
                run(db);return 0
            except Exception:
                print('\nSUNUCU LOGU:\n'+log.read_text(encoding='utf-8',errors='replace')[-10000:]);raise
            finally:
                proc.terminate()
                try:proc.wait(timeout=10)
                except subprocess.TimeoutExpired:proc.kill();proc.wait()
if __name__=='__main__':sys.exit(main())
