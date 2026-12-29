"""Ay koşusu takımının boyası (26 Aralık 2026): mor-lacivert masal boyası → gerçek Ay toprağı ve gerçek uzay donanımı. Biçim (fbx) ve kabartma aynı kalır.
python uzay_boya.py [ad…]  Kaynak her zaman eski dosyadır (git etiketi gorsel-geri-donus-2026-12-25), bu yüzden yeniden çalıştırılabilir.
Zemin dosyalarında saydamlık kanalı: 0 Ay toprağı, 255 boyalı ya da madeni parça (Pofi/Moon)."""
import sys, io, subprocess, numpy as np
from PIL import Image
from scipy import ndimage as nd
E = 'Assets/_Pofi/Resources/Env'; ET = 'gorsel-geri-donus-2026-12-25'
ZEMIN = ['rs_ground_a', 'rs_ground_b', 'rs_crater_bridge']; PARCA = 'rs_floor rs_wall rs_block2 rs_low rs_high rs_gate rs_card rs_cargo rs_dish rs_dome rs_rocket rs_rover rs_pennant'.split()
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def oku(a): return np.asarray(Image.open(io.BytesIO(subprocess.run(['git', 'show', f'{ET}:{E}/{a}/{a}_basecolor.png'], capture_output=True, check=True).stdout)).convert('RGB')).astype(np.float32) / 255
def hsv(r): mx, mn = r.max(2), r.min(2); d = mx - mn; h = np.where(mx == r[..., 0], ((r[..., 1] - r[..., 2]) / np.maximum(d, 1e-5)) % 6, np.where(mx == r[..., 1], (r[..., 2] - r[..., 0]) / np.maximum(d, 1e-5) + 2, (r[..., 0] - r[..., 1]) / np.maximum(d, 1e-5) + 4)) * 60; return h, d / np.maximum(mx, 1e-5), mx
lum = lambda r: r @ np.array([.30, .55, .15], np.float32)
def yaz(a, im, n=None):
    k = [Image.fromarray((np.clip(im[..., i], 0, 1) * 255 + .5).astype(np.uint8)) for i in range(im.shape[2])]      # kanallar ayrı küçülür: saydamlık rengi silmesin
    p = Image.merge('RGBA' if len(k) == 4 else 'RGB', [q.resize((n, n), Image.LANCZOS) for q in k] if n else k)
    p.save(f'{E}/{a}/{a}_basecolor.png', optimize=True); print('>>', a, p.size, p.mode)
def zemin(a):
    r = oku(a); N = r.shape[0]; h, s, v = hsv(nd.gaussian_filter(r, (1.6, 1.6, 0))); ust = np.zeros((N, N), bool); ust[:int(N * .137)] = True                      # üst şerit: kaya, kristal, köprü parçaları
    boya = (((h > 165) & (h < 262) & (s > .55) & (v > .42)) | ((h > 262) & (h < 320) & (s > .30) & (v > .72)) | ((h < 60) & (s > .45)) | ((h > 120) & (h < 200) & (s > .5))) & ust
    if a == 'rs_crater_bridge': boya = ust
    b = np.clip(nd.gaussian_filter(boya.astype(np.float32), 1.2) * 1.6, 0, 1); l = lum(nd.gaussian_filter(r, (1.1, 1.1, 0)) ** 2.2); genis = nd.gaussian_filter(l, 90 * N / 2048); l = l * .62 + genis * .38; al = .30 + .30 * (np.clip(l, 0, .75) / .75) ** .62
    c = al[..., None] * np.array([1.035, 1.0, .945], np.float32); c = np.where(ust[..., None], (.26 + .34 * np.clip(lum(r ** 2.2), 0, .6) / .6)[..., None] * np.array([1.03, 1., .95], np.float32), c); o = c * (1 - b[..., None]) + parca_renk(r) * b[..., None]; yaz(a, np.dstack([np.clip(o, 0, 1), b]), 1024)
def parca_renk(r):
    """boyalı donanım: mor gri → nötr gri, oyuncak renkler → gerçek boya; yıpranma ve kir kaynağındaki gibi kalır"""
    h, s, v = hsv(r); g = lum(r)[..., None]; w = lambda a, b, y=14: ss(a - y, a + y, h) * ss(b + y, b - y, h); t = np.array
    mor = w(212, 300) * (s < .42); o = r * (1 - mor[..., None]) + (g * t([.98, 1.0, 1.03])) * mor[..., None]
    lac = w(212, 262) * ss(.42, .55, s); o = o * (1 - lac[..., None]) + (g * 1.05 * t([.80, .97, 1.30]) + .012) * lac[..., None]                              # lacivert → koyu çelik mavisi
    mer = ss(26, 14, np.minimum(h, 360 - h)) * ss(.35, .5, s); o = o * (1 - mer[..., None]) + (r * t([.90, .84, .62]) * .96) * mer[..., None]                      # mercan → uzay turuncusu
    tea = w(150, 196) * ss(.30, .5, s); o = o * (1 - tea[..., None]) + (r * .84 + g * .06) * t([.95, .96, 1.02]) * tea[..., None]
    nan = w(138, 164, 10) * ss(.25, .4, s) * ss(.5, .65, v); o = o * (1 - nan[..., None]) + (r * .62 + g * .20) * t([.90, .97, .90]) * nan[..., None]            # nane → soluk alet yeşili
    sar = w(36, 56, 6) * ss(.45, .6, s); o = o * (1 - sar[..., None]) + (r * t([.92, .88, .80])) * sar[..., None]
    pem = w(285, 325) * ss(.3, .5, s); o = o * (1 - .45 * pem[..., None]) + g * .45 * pem[..., None]; return np.clip(o, 0, 1)
for a in sys.argv[1:] or ZEMIN + PARCA: zemin(a) if a in ZEMIN else yaz(a, parca_renk(oku(a)))
