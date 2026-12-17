""".NET gerektirmeyen gerçek SQLite ve kaynak kontrolleri. MVC testi değildir."""
import base64, hashlib, hmac, json, re, sqlite3, struct, subprocess, tempfile, unittest, xml.etree.ElementTree as ET
from pathlib import Path
from seed_database import create
ROOT=Path(__file__).resolve().parents[1]
class Check(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory();self.path=Path(self.tmp.name)/'test.db';create(self.path);self.db=sqlite3.connect(self.path);self.db.execute('PRAGMA foreign_keys=ON')
    def tearDown(self): self.db.close();self.tmp.cleanup()
    def test_schema(self):
        self.assertEqual(self.db.execute('PRAGMA integrity_check').fetchone()[0],'ok');self.assertEqual(self.db.execute('PRAGMA foreign_key_check').fetchall(),[])
        self.assertEqual(self.db.execute("SELECT count(*) FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'").fetchone()[0],19)
    def test_admin_password_and_roles(self):
        row=self.db.execute('SELECT u.PasswordHash,r.Name FROM AspNetUsers u JOIN AspNetUserRoles ur ON u.Id=ur.UserId JOIN AspNetRoles r ON ur.RoleId=r.Id WHERE u.UserName=?',('ogrencinumarasi@sakarya.edu.tr',)).fetchone()
        self.assertEqual(row[1],'Admin');data=base64.b64decode(row[0]);self.assertEqual(data[0],1);prf,it,n=struct.unpack('>III',data[1:13]);self.assertEqual(prf,2);salt=data[13:13+n];expected=data[13+n:];self.assertTrue(hmac.compare_digest(expected,hashlib.pbkdf2_hmac('sha512',b'sau',salt,it,len(expected))));self.assertFalse(hmac.compare_digest(expected,hashlib.pbkdf2_hmac('sha512',b'wrong',salt,it,len(expected))))
        self.assertEqual(set(x[0] for x in self.db.execute('SELECT Name FROM AspNetRoles')),{'Admin','Veteriner','Üye'})
    def test_unique_clinic_days(self):
        self.assertEqual(self.db.execute('SELECT count(*) FROM CalismaSaatleri WHERE HekimId IS NULL').fetchone()[0],7)
        with self.assertRaises(sqlite3.IntegrityError):self.db.execute('INSERT INTO CalismaSaatleri(Gun,Acik,Baslangic,Bitis) VALUES(1,1,540,1000)')
    def test_fk_constraints(self):
        with self.assertRaises(sqlite3.IntegrityError):self.db.execute('INSERT INTO Hayvanlar(SahipId,Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo) VALUES(?,?,?,?,?,?,?)',('missing','Test','Kedi','Tekir','Dişi','2020-01-01','3.0'))
        with self.assertRaises(sqlite3.IntegrityError):self.db.execute('INSERT INTO HekimTedaviler VALUES(999,999)')
    def test_migration_and_config(self):
        self.assertEqual(self.db.execute('SELECT MigrationId FROM __EFMigrationsHistory').fetchone()[0],'20261217000100_Initial')
        self.assertEqual(ET.parse(ROOT/'PetVet.csproj').findtext('.//TargetFramework'),'net10.0');self.assertTrue(json.loads((ROOT/'appsettings.json').read_text())['ConnectionStrings']['Default'].startswith('Data Source='))
    def test_snapshot_schema_source(self):
        snapshot=(ROOT/'Migrations/PetVetDbModelSnapshot.cs').read_text()
        tables=re.findall(r'b\.ToTable\("([^"]+)"',snapshot)
        actual={x[0] for x in self.db.execute("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'")}-{ '__EFMigrationsHistory' }
        self.assertEqual(set(tables),actual)
        for block in re.findall(r'modelBuilder\.Entity\("[^"]+", b =>\s*\{(.*?)\}\);',snapshot,re.S):
            table=re.search(r'b\.ToTable\("([^"]+)"',block)
            if not table:continue
            columns=set(re.findall(r'b\.Property<[^>]+>\("([^"]+)"\)',block))
            self.assertEqual(columns,{x[1] for x in self.db.execute(f'PRAGMA table_info({table[1]})')},table[1])
        self.assertNotIn('PendingModelChangesWarning',(ROOT/'Program.cs').read_text())
    def test_validation_and_component_source(self):
        self.assertIn('TurkceOndalikBinder',(ROOT/'Models/Forms.cs').read_text())
        for name in ['_Layout','_GirisLayout','_PanelLayout']:
            self.assertIn('_ValidationScriptsPartial',(ROOT/f'Views/Shared/{name}.cshtml').read_text())
        self.assertIn('Component.InvokeAsync("KlinikSaatleri")',(ROOT/'Views/Home/Index.cshtml').read_text())
        self.assertTrue((ROOT/'Views/Shared/Components/KlinikSaatleri/Default.cshtml').is_file())
    def test_reminder_database_constraints(self):
        user=self.db.execute('SELECT Id FROM AspNetUsers').fetchone()[0]
        pet=self.db.execute('INSERT INTO Hayvanlar(SahipId,Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo) VALUES(?,?,?,?,?,?,?)',(user,'Pamuk','Kedi','Tekir','Dişi','2020-01-01','3.0')).lastrowid
        stmt='INSERT INTO AsiHatirlatmalari(HayvanId,Ad,SonrakiTarih,PeriyotAy) VALUES(?,?,?,?)'
        self.db.execute(stmt,(pet,'Karma','2027-01-01',6))
        self.assertEqual(self.db.execute('SELECT PeriyotAy FROM AsiHatirlatmalari').fetchone()[0],6)
        for period in (0,25):
            with self.assertRaises(sqlite3.IntegrityError):self.db.execute(stmt,(pet,'Karma','2027-01-01',period))
        with self.assertRaises(sqlite3.IntegrityError):self.db.execute(stmt,(999,'Karma','2027-01-01',6))
        self.db.execute('DELETE FROM Hayvanlar WHERE Id=?',(pet,));self.assertEqual(self.db.execute('SELECT count(*) FROM AsiHatirlatmalari').fetchone()[0],0)
    def test_upgrade_preserves_existing_rows(self):
        with sqlite3.connect(':memory:') as old:
            old.executescript((ROOT/'Migrations/Initial.sql').read_text())
            old.execute('INSERT INTO Tedaviler(Ad,Aciklama,Ucret,Sure) VALUES(?,?,?,?)',('Mevcut tedavi','Test','10',30))
            old.executescript((ROOT/'Migrations/AsiHatirlatma.sql').read_text())
            self.assertEqual(old.execute('SELECT Ad FROM Tedaviler').fetchone()[0],'Mevcut tedavi')
            self.assertEqual(old.execute('SELECT count(*) FROM AsiHatirlatmalari').fetchone()[0],0)
            self.assertEqual(old.execute('PRAGMA integrity_check').fetchone()[0],'ok')
    def test_assets_and_views(self):
        for file in (ROOT/'wwwroot/js').glob('*.js'):subprocess.run(['node','--check',str(file)],check=True)
        self.assertIn('Bootstrap  v5.3.6',(ROOT/'wwwroot/lib/bootstrap.min.css').read_text()[:250]);ET.parse(ROOT/'wwwroot/img/clinic.svg')
        for controller,views in {'Home':['Index'],'Hesap':['Giris','Kayit','Profil'],'Hayvan':['Index','Duzenle','Detay','AsiTakvimi'],'Randevu':['Index','Al'],'Admin':['Index','Hekimler','Hekim','Tedaviler','Tedavi','Uzmanliklar','Saatler','Kullanicilar'],'Hekim':['Index','Muayene','Asilar','Asi'],'Asistan':['Index']}.items():
            for v in views:self.assertTrue((ROOT/f'Views/{controller}/{v}.cshtml').is_file(),f'{controller}/{v}')
if __name__=='__main__':unittest.main(verbosity=2)
