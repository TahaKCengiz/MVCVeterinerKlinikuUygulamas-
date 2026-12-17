"""Gerçek Chromium'da statik görünüm ve JS testi; MVC sunucu testi değildir.
İsteğe bağlı: pip install playwright; playwright install chromium
"""
from pathlib import Path
from playwright.sync_api import sync_playwright
import shutil, re, base64
ROOT=Path(__file__).resolve().parents[1]
def inline(path):
    p=ROOT/path; html=p.read_text(encoding='utf-8')
    def css(m):return '<style>'+ (p.parent/m.group(1)).resolve().read_text(encoding='utf-8')+'</style>'
    def js(m):return '<script>'+ (p.parent/m.group(1)).resolve().read_text(encoding='utf-8')+'</script>'
    html=re.sub(r'<link rel="stylesheet" href="([^"]+)">',css,html)
    html=re.sub(r'<script src="([^"]+)"></script>',js,html)
    html=html.replace('../wwwroot/img/clinic.svg','data:image/svg+xml;base64,'+base64.b64encode((ROOT/'wwwroot/img/clinic.svg').read_bytes()).decode())
    return html
with sync_playwright() as p:
    chromium=shutil.which('chromium');browser=p.chromium.launch(executable_path=chromium,headless=True,args=['--no-sandbox'] if chromium else [])
    page=browser.new_page();errs=[];page.on('pageerror',lambda e:errs.append(str(e)))
    for width,height in [(1440,1000),(768,1024),(390,844)]:
        page.set_viewport_size({'width':width,'height':height});page.set_content(inline('docs/onizleme.html'));assert page.evaluate('document.documentElement.scrollWidth <= innerWidth'),f'Yatay taşma {width}';assert page.locator('.hero-art img').evaluate('e=>e.naturalWidth>0');print(f'PASS: {width}px responsive görünüm')
        if width==390:
            page.get_by_role('button',name='Menüyü aç').click();page.locator('#siteNav').wait_for(state='visible');assert page.locator('#siteNav').is_visible();page.get_by_role('button',name='Menüyü aç').click();page.wait_for_timeout(450);print('PASS: mobil menü')
        if width in (1440,390):page.screenshot(path=str(ROOT/'docs'/('masaustu-onizleme.png' if width==1440 else 'mobil-onizleme.png')),full_page=True)
    page.set_content(inline('tests/browser_fixture.html'));page.locator('#validation button').click();assert page.locator('[data-valmsg-for=Ad]').inner_text()=='Ad gerekli.';print('PASS: istemci zorunlu alan doğrulaması')
    page.locator('[data-time="09:20"]').click();assert page.locator('#HekimId').input_value()=='7' and page.locator('#Saat').input_value()=='09:20';assert page.locator('[data-time="09:30"]').is_disabled();page.locator('#TedaviId').select_option('2');assert page.locator('#Saat').input_value()=='' and page.locator('[data-time="09:20"]').is_disabled();print('PASS: randevu saat seçimi ve sıfırlama')
    page.locator('#mcpTedavi').select_option('2');assert page.locator('#mcpHekim option[value="1"]').is_disabled() and not page.locator('#mcpHekim option[value="2"]').is_disabled();print('PASS: MCP tedavi-hekim seçimi')
    page.evaluate('''()=>{window.fetch=async (url)=>{ if(!url.startsWith('/api/hayvanlar?arama='))throw Error('wrong endpoint');return {ok:true,status:200,json:async()=>[{id:7,ad:'<img onerror=alert(1)>',tur:'Kedi',irk:'Tekir',cinsiyet:'Dişi',dogumTarihi:'2022-01-01',kilo:3.5}]};};}''')
    page.locator('#hayvanAra').fill('Pamuk');page.locator('#hayvanListe h2').wait_for();assert page.locator('#hayvanListe h2').inner_text()=='<img onerror=alert(1)>' and page.locator('#hayvanListe img').count()==0;assert page.locator('#aramaDurum').inner_text()=='1 kayıt';print('PASS: arama arayüzü, sahte API yanıtı ve HTML enjeksiyonu engeli')
    assert not errs,errs;print('PASS: test boyunca JavaScript çalışma hatası yok');browser.close()
