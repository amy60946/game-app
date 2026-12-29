#!/usr/bin/env python3
"""Önizleme verisini kayıpsız sıkıştırır: sayfanın bir sürümü en çok 256 MB tutar (25 Aralık 2026).
python3 tools/preview/sik.py <pack.sh çıktısı>
Her parça ayrı ayrı: LZMA belirgin kazandırıyorsa LZMA ("x"), yoksa gzip ("g"). Hangisi olduğu ve açık boylar parts.json'a yazılır;
index.html gzip'i tarayıcının açıcısıyla, LZMA'yı içindeki küçük açıcıyla (ayrı iş parçacığında) açar. Bellek: parça parça."""
import concurrent.futures as c, gzip, json, lzma, os, sys
F = [{'id': lzma.FILTER_LZMA1, 'preset': 6, 'lc': 3, 'lp': 0, 'pb': 2, 'dict_size': 1 << 24}]

def parca(yol):
    x = open(yol, 'rb').read(); g = gzip.compress(x, 9, mtime=0); z = lzma.compress(x, lzma.FORMAT_RAW, filters=F); k = len(z) < len(g) * .95
    open(yol, 'wb').write(z if k else g); return 'x' if k else 'g', len(x), len(z if k else g)

if __name__ == '__main__':
    B = os.path.join(sys.argv[1], 'Build'); p = json.load(open(B + '/parts.json')); assert 'k' not in p, 'zaten sıkıştırılmış'
    with c.ProcessPoolExecutor() as h: r = list(h.map(parca, [f'{B}/PofiAdasi.data.part{i}.wasm' for i in range(p['parts'])]))
    json.dump({'parts': p['parts'], 'k': ''.join(q[0] for q in r), 'n': [q[1] for q in r]}, open(B + '/parts.json', 'w'), separators=(',', ':'))
    print('açık %.1f MB, sıkışık %.1f MB, %s' % (sum(q[1] for q in r) / 1e6, sum(q[2] for q in r) / 1e6, ''.join(q[0] for q in r)))
