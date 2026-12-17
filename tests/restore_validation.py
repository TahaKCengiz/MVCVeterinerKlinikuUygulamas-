"""Standart istemci doğrulama paketlerini yerel olarak indirir (bir defalık)."""
from pathlib import Path
from urllib.request import urlopen

lib = Path(__file__).resolve().parents[1] / 'wwwroot/lib'
packages = {
    'jquery.validate.min.js': 'https://cdn.jsdelivr.net/npm/jquery-validation@1.21.0/dist/jquery.validate.min.js',
    'jquery.validate.unobtrusive.min.js': 'https://cdnjs.cloudflare.com/ajax/libs/jquery-validation-unobtrusive/4.0.0/jquery.validate.unobtrusive.min.js',
}
for name, url in packages.items():
    with urlopen(url, timeout=30) as response:
        data = response.read()
    if len(data) < 1000 or data.lstrip().startswith(b'<'):
        raise RuntimeError(f'Geçersiz JavaScript yanıtı: {name}')
    (lib / name).write_bytes(data)
    print('İndirildi:', name)
