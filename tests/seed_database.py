"""Teslim örnek veritabanını oluşturur. Mevcut veritabanını asla ezmez.
Normal çalıştırmada aynı işlemleri EF Migration + Data/Seed.cs yapar.
"""
from pathlib import Path
import base64, hashlib, os, sqlite3, struct, uuid, sys
ROOT = Path(__file__).resolve().parents[1]

def identity_hash(password):
    salt = os.urandom(16)
    iterations = 100000
    # ASP.NET Identity V3: marker 01, PRF HMACSHA512 (2), iterasyon ve salt uzunluğu, salt, subkey.
    return base64.b64encode(b'\x01' + struct.pack('>III', 2, iterations, len(salt)) + salt + hashlib.pbkdf2_hmac('sha512', password.encode('utf-8'), salt, iterations, 32)).decode()

def create(path):
    if path.exists(): raise FileExistsError(f'{path} zaten var; üzerine yazılmadı.')
    path.parent.mkdir(parents=True, exist_ok=True)
    with sqlite3.connect(path) as db:
        db.execute('PRAGMA foreign_keys=ON')
        db.executescript((ROOT/'Migrations/Initial.sql').read_text(encoding='utf-8'))
        db.execute('CREATE TABLE __EFMigrationsHistory (MigrationId TEXT NOT NULL PRIMARY KEY, ProductVersion TEXT NOT NULL)')
        db.execute('INSERT INTO __EFMigrationsHistory VALUES (?,?)', ('20261217000100_Initial','10.0.0'))
        db.executescript((ROOT/'Migrations/AsiHatirlatma.sql').read_text(encoding='utf-8'))
        db.execute('INSERT INTO __EFMigrationsHistory VALUES (?,?)', ('20261217000200_AsiHatirlatma','10.0.0'))
        role_ids={role:str(uuid.uuid4()) for role in ['Admin','Veteriner','Üye']}
        db.executemany('INSERT INTO AspNetRoles VALUES (?,?,?,?)',[(id,role,role.upper(),str(uuid.uuid4())) for role,id in role_ids.items()])
        user=str(uuid.uuid4());email='ogrencinumarasi@sakarya.edu.tr'
        db.execute('''INSERT INTO AspNetUsers (Id,AdSoyad,UserName,NormalizedUserName,Email,NormalizedEmail,EmailConfirmed,PasswordHash,SecurityStamp,ConcurrencyStamp,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount) VALUES (?,?,?,?,?,?,?,?,?,?,0,0,1,0)''',(user,'PetVet Yönetici',email,email.upper(),email,email.upper(),1,identity_hash('sau'),uuid.uuid4().hex,str(uuid.uuid4())))
        db.execute('INSERT INTO AspNetUserRoles VALUES (?,?)',(user,role_ids['Admin']))
        db.executemany('INSERT INTO CalismaSaatleri (Gun,Acik,Baslangic,Bitis) VALUES (?,?,?,?)',[(i,int(i!=0),540,780 if i==6 else 1080) for i in range(7)])
        db.executemany('INSERT INTO Uzmanliklar(Ad) VALUES (?)',[(x,) for x in ['Küçük hayvan','Cerrahi','Dermatoloji']])
        db.executemany('INSERT INTO Tedaviler(Ad,Aciklama,Ucret,Sure) VALUES (?,?,?,?)',[('Genel muayene','Genel sağlık kontrolü ve değerlendirme.','750.0',30),('Aşı uygulaması','Aşı takibine uygun koruyucu sağlık hizmeti.','500.0',20),('Diş bakımı','Ağız ve diş sağlığı değerlendirmesi.','1500.0',40)])
        assert db.execute('PRAGMA integrity_check').fetchone()[0]=='ok'
        assert not db.execute('PRAGMA foreign_key_check').fetchall()
    print(f'Başlangıç veritabanı oluşturuldu: {path}')

if __name__=='__main__': create(Path(sys.argv[1]) if len(sys.argv)>1 else ROOT/'App_Data/petvet.db')
