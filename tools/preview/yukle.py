"""Unity yükleyicisini önizleme sayfasına uydurur: python3 -I tools/preview/yukle.py <paket>/Build/PofiAdasi.loader.js
config.hazirVeri (Uint8Array) varsa veri indirilmez, kopyalanmaz; config.hazirKod varsa kod instantiateWasm ile akarken derlenir."""
import sys

yol = sys.argv[1]; s = open(yol, encoding='utf-8').read()
for eski, yeni in (('A("codeUrl")', '(b.hazirKod?Promise.resolve(new Uint8Array(0)):A("codeUrl"))'),
                   ('e=A("dataUrl")', 'e=b.hazirVeri?Promise.resolve(b.hazirVeri):A("dataUrl")')):
    if yeni in s: continue
    if s.count(eski) != 1: sys.exit('loader.js beklenen biçimde değil: ' + eski)
    s = s.replace(eski, yeni)
open(yol, 'w', encoding='utf-8').write(s)
