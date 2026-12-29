"""Ağaç kabuğu dokuları (25 Aralık 2026): her yanı kendine bağlanan (döşenen) renk + yüzey resmi, hazır görsel yok.

  $PY -I art/gercekci/model/kabuk.py <çıktı klasörü> [boy=1024]
Çıktı: bark.png, birch.png (renk), bark_n.png, birch_n.png (rg eğim, b yükseklik). Bir karo 1,6 m; v yukarı.
"""
import os, sys
import numpy as np
from PIL import Image
OUT = sys.argv[1]; SEC = dict(a.split('=') for a in sys.argv[2:]); N = int(SEC.get('boy', 1024)); os.makedirs(OUT, exist_ok=True)

def yum(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def lin(h): c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def gur(tohum, fu, fv, us=2.2):
    """Döşenen gürültü 0..1: fu, fv karo başına tane sayısı (en, boy); us büyüdükçe yumuşar."""
    r = np.random.RandomState(tohum); f = np.fft.fft2(r.randn(N, N)); y, x = np.meshgrid(np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N, indexing='ij'); d = np.sqrt((x / fu) ** 2 + (y / fv) ** 2)
    g = np.real(np.fft.ifft2(f * np.exp(-(d - .0) ** 2 / 2) * (1 + 0 * us))); g = g + .5 * np.real(np.fft.ifft2(np.fft.fft2(r.randn(N, N)) * np.exp(-(d / 2.2) ** 2 / 2))) / 2.2; g = (g - g.mean()) / g.std(); return 1 / (1 + np.exp(-1.7 * g))
def bulanik(a, s):
    y, x = np.meshgrid(np.fft.fftfreq(N), np.fft.fftfreq(N), indexing='ij'); k = np.exp(-2 * (np.pi * s) ** 2 * (x * x + y * y)); return np.real(np.fft.ifft2(np.fft.fft2(a) * k))
def plaka(tohum, nu, nv, egri, asp):
    """Hücreler: en yakın iki noktanın farkı (kenara uzaklık) ve hücre numarasından rastgele değer. asp: boyuna uzama."""
    r = np.random.RandomState(tohum); u, v = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N); u = u + egri[0]; v = v + egri[1]
    gi, gj = np.floor(u * nu).astype(int), np.floor(v * nv).astype(int); jx, jy, dg = r.rand(nv, nu), r.rand(nv, nu), r.rand(nv, nu); f1 = np.full((N, N), 9.); f2 = f1.copy(); kim = f1 * 0
    for dj in (-2, -1, 0, 1, 2):
        for di in (-2, -1, 0, 1, 2):
            i, j = gi + di, gj + dj; ii, jj = i % nu, j % nv; ox = (j % 2) * .5; px = (i + ox + .15 + .7 * jx[jj, ii]) / nu; py = (j + .1 + .8 * jy[jj, ii]) / nv
            d = np.hypot((u - px) * nu, (v - py) * nv * asp); y = d < f1; f2 = np.where(y, f1, np.minimum(f2, d)); kim = np.where(y, dg[jj, ii], kim); f1 = np.where(y, d, f1)
    return f2 - f1, kim

def kaydet(ad, renk, h, guc):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * N * guc; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5 * N * guc; b = np.sqrt(1 + gx * gx + gy * gy)
    n = np.stack([.5 - .5 * gx / b, .5 - .5 * gy / b, np.clip(h, 0, 1)], -1)[::-1]; Image.fromarray((srgb(renk)[::-1] * 255 + .5).astype('uint8')).save(f'{OUT}/{ad}.png', optimize=True); Image.fromarray((np.clip(n, 0, 1) * 255 + .5).astype('uint8')).save(f'{OUT}/{ad}_n.png', optimize=True)

def karis(a, b, t): return a + (b - a) * t[..., None]

# ---------------------------------------------------------------- oluklu kabuk (meşe, çam)
e1 = ((gur(1, 6, 3) - .5) * .060 + (gur(2, 22, 7) - .5) * .022, (gur(3, 5, 4) - .5) * .05 + (gur(4, 18, 14) - .5) * .02)
k1, d1 = plaka(5, 15, 6, e1, .62); k2, d2 = plaka(6, 38, 18, (e1[0] * 1.2, e1[1] * 1.1), .60)
lif = gur(7, 120, 9); tane = gur(8, 190, 150); iri = gur(9, 4, 3); orta_g = gur(10, 26, 16); kat = gur(11, 34, 60)
oluk = yum(.02, .46 + .0, k1 + (orta_g - .5) * .16); ince = yum(.0, .20, k2 + (tane - .5) * .10)
h = oluk * (.50 + .26 * d1) + ince * .13 * oluk + (lif - .5) * .16 * (.4 + .6 * oluk) + (tane - .5) * .06 + (kat - .5) * .07 * oluk; h = (h - h.min()) / (h.max() - h.min())
yer = np.clip(.5 + (h - bulanik(h, 14)) * 2.6, 0, 1); golge = yum(.0, .55, yer)
c = karis(lin('#2A1B12')[None, None], lin('#6A4E39')[None, None], yum(.12, .55, h)); c = karis(c, lin('#A08A74')[None, None], yum(.50, .92, h) * (.45 + .55 * d1)); c = karis(c, lin('#8A5A38')[None, None], yum(.55, .8, d2) * (1 - oluk * .6) * .55)
c = karis(c, lin('#8F8B80')[None, None], yum(.52, .74, iri) * oluk * .45); lik = yum(.70, .78, gur(12, 13, 13) * .72 + orta_g * .28 + (oluk - 1) * .3); c = karis(c, lin('#A3AE8A')[None, None], lik * (.45 + .4 * tane))
c = c * (.80 + .40 * tane)[..., None] * (.86 + .28 * lif)[..., None] * (.34 + .74 * golge)[..., None]; kaydet('bark', c, h, .030)

# ---------------------------------------------------------------- huş: beyaz kabuk, enine çizgicikler, soyulan şeritler
yat = (gur(21, 3, 5) - .5) * .03; u, v = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N); r = np.random.RandomState(31); cizgi = np.zeros((N, N)); kabar = np.zeros((N, N)); serit = np.zeros((N, N)); alt = np.zeros((N, N))
def fark(a, b): return (a - b + .5) % 1 - .5
for _ in range(620):      # çizgicik: birkaç cm'lik koyu, ortası kabarık yatık yarık
    x, y, L, w = r.rand(), r.rand(), r.uniform(.006, .040) * (1 + 1.6 * (r.rand() < .12)), r.uniform(.0009, .0024); q = np.abs(fark(u, x)) / L; p = np.abs(fark(v + yat + .004 * np.sin(u * 40 + y * 9) * 0, y)) / (w * np.sqrt(np.clip(1 - q * q, .02, 1))); m = (1 - yum(.6, 1.15, p)) * (q < 1); cizgi = np.maximum(cizgi, m * r.uniform(.45, 1)); kabar = np.maximum(kabar, (1 - yum(.4, 2.6, p)) * (q < 1))
for _ in range(17):       # soyulan şerit: üst kenarı kalkık, altından turuncumsu taze kabuk görünür
    x, y, L, w = r.rand(), r.rand(), r.uniform(.08, .24), r.uniform(.006, .020); q = fark(u, x) / L; uc = np.clip(1 - q * q, 0, 1) ** .6; t = fark(v + yat + (gur(40, 20, 6) - .5) * .008, y) / (w * uc + 1e-5); i = (np.abs(q) < 1) & (t > 0) & (t < 1); alt = np.maximum(alt, i * 1.0); k = (np.abs(q) < 1) & (t <= 0) & (t > -.9); serit = np.maximum(serit, np.where(k, 1 + t / .9, 0) * uc)
buyuk = np.zeros((N, N))
for _ in range(5):        # budak yeri: koyu, pürüzlü, ters V
    x, y, L = r.rand(), r.rand(), r.uniform(.045, .085); dx, dy = fark(u, x), fark(v + (gur(41, 30, 20) - .5) * .02, y); buyuk = np.maximum(buyuk, 1 - yum(.6, 1.05, np.hypot(dx / L, (dy + np.abs(dx) * .55) / (L * .42)) + (gur(42, 40, 40) - .5) * .5))
ig = gur(23, 9, 60); ton = gur(24, 3, 8); ince_t = gur(25, 170, 190)
c = karis(lin('#E6DDD0')[None, None], lin('#CDBBA6')[None, None], yum(.45, .85, ton)); c = karis(c, lin('#F3EEE6')[None, None], yum(.5, .8, ig) * .7); c = karis(c, lin('#D9A98A')[None, None], yum(.60, .85, gur(26, 5, 22)) * .32)
c = karis(c, lin('#C98F63')[None, None], alt * .8); c = karis(c, lin('#FFFFFF')[None, None], serit * .35); c = karis(c, lin('#3B302B')[None, None], cizgi * .92); c = karis(c, lin('#1F1A18')[None, None], np.clip(buyuk * (.7 + .5 * orta_g), 0, 1) * .94); c = c * (.90 + .18 * ince_t)[..., None]
h = np.clip(.55 + (ig - .5) * .10 + (ince_t - .5) * .03 + kabar * .10 - cizgi * .22 + serit * .22 - alt * .14 + buyuk * (orta_g - .45) * .7, 0, 1); kaydet('birch', c, h, .022)

# ---------------------------------------------------------------- eskimiş tahta: damar v boyunca, budaklar, kılcal çatlaklar
u2 = u + (gur(51, 3, 1) - .5) * .05 + (gur(52, 9, 3) - .5) * .012; budak = np.zeros((N, N)); halka = np.zeros((N, N))
for _ in range(7):        # damar budağın çevresinden dolanır
    x, y, R = r.rand(), r.rand(), r.uniform(.010, .024); dx, dy = fark(u, x), fark(v, y); e = np.hypot(dx, dy * .42) + (gur(53, 30, 30) - .5) * .004; u2 = u2 - dx / (e + .01) * R * 1.3 * np.exp(-(e / R) ** 2 * .22); b = 1 - yum(.75, 1.1, e / R); halka = np.where(b > budak, np.sin(e / R * 17), halka); budak = np.maximum(budak, b)
yil = np.random.RandomState(61).rand(64); q = (u2 % 1) * 44; k = np.floor(q).astype(int); t = q - k; yas = yum(0, .82, t) * (1 - yum(.90, 1.0, t)) * (.55 + .45 * yil[k % 44]); lif2 = gur(54, 260, 7); lif3 = gur(55, 110, 3)
cat = np.zeros((N, N))
for _ in range(46): x, y, L, w = r.rand(), r.rand(), r.uniform(.05, .26), r.uniform(.0008, .0026); p = np.abs(fark(v, y)) / L; cat = np.maximum(cat, (1 - yum(.35, 1.0, np.abs(fark(u2, x)) / (w * np.sqrt(np.clip(1 - p * p, .01, 1))))) * (p < 1))
bozuk = gur(56, 5, 2); h = np.clip(.62 - yas * .30 + (lif2 - .5) * .22 + (lif3 - .5) * .14 - cat * .55 + budak * .10, 0, 1)
c = karis(lin('#B58A5E')[None, None], lin('#7A5232')[None, None], yas); c = karis(c, lin('#A79C8E')[None, None], yum(.40, .82, bozuk) * .62 * (1 - yas * .4)); c = karis(c, lin('#5A3820')[None, None], budak * (.62 + .22 * halka)); c = karis(c, lin('#20150E')[None, None], cat * .9)
c = c * (.78 + .44 * lif2)[..., None] * (.88 + .24 * lif3)[..., None]; kaydet('wood', c, h, .016)
print('KABUK tamam', flush=True)
