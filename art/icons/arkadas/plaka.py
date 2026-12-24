"""Bugünkü simgenin arka planı, karaktersiz: gün batımı, palmiye, deniz ve kum aynen kalır; ahtapot, fener ve kumdaki küçük eşya silinir.
   python plaka.py      → plaka.png (1024)"""
import os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as gf, binary_dilation
D = os.path.dirname(os.path.abspath(__file__)); a = np.asarray(Image.open(D + '/../moyo_oyun/src_okti_m1.png').convert('RGB').resize((1024, 1024), Image.LANCZOS)) / 255.
v = (np.arange(1024) + .5) / 1.024; X, Y = np.meshgrid(v, v); R, G, B = a[..., 0], a[..., 1], a[..., 2]
ell = lambda x, y, r, q: ((X - x) / r) ** 2 + ((Y - y) / q) ** 2 < 1
m = ell(488, 400, 245, 250) | ell(490, 640, 215, 190) | ell(170, 610, 115, 130) | ell(230, 740, 170, 90) | ell(560, 800, 260, 105) | ell(800, 690, 150, 75) | ell(850, 540, 100, 165) | ell(850, 750, 150, 62) | ((X > 640) & (X < 800) & (Y > 372) & (Y < 612)) | ell(75, 795, 60, 40) | ell(400, 760, 120, 100) \
    | ell(180, 890, 105, 78) | ell(420, 925, 105, 62) | ell(590, 945, 60, 42) | ell(40, 641, 34, 24) | ell(960, 648, 34, 30) | ell(745, 850, 34, 24) | ell(825, 818, 26, 16)
ufuk = 371; kiyi = np.interp(X[0], [0, 110, 250, 430, 640, 760, 880, 1000], [452, 466, 494, 540, 578, 592, 612, 628])[None, :]
fener = (X > 885) & (Y > 235) & (Y < 392); out = a.copy()
gok = Y < ufuk; den = (Y >= ufuk) & (Y < kiyi); kum = Y >= kiyi
def doldur(bolge, sil, sx, sy):
    k = (bolge & ~sil).astype(float); w = np.zeros_like(k); c = np.zeros_like(a)
    for s in (1, 3, 9):                                                    # yakın veri varsa yakından, yoksa uzaktan
        n = gf(k, (sy * s, sx * s)); q = np.stack([gf(a[..., i] * k, (sy * s, sx * s)) for i in range(3)], -1) / (n[..., None] + 1e-9); g = np.clip(n / .02, 0, 1) * (1 - w); c += q * g[..., None]; w += g
    c /= w[..., None] + 1e-9; p = gf((sil & bolge).astype(float), 5); p = np.where(sil, 1, np.clip(p * 1.6, 0, 1)) * bolge; return c, p
def uydur(bolge, sil, der, esik):
    """Gök ve deniz için pürüzsüz yüzey: palmiye, ışıltı gibi aykırı noktalar elenerek çok terimli uydurma (yaprağın yeşili dolguya sızmaz)."""
    k = bolge & ~sil; x, y = X / 500 - 1, Y / 250 - 1; T = np.stack([x ** i * y ** j for i in range(der + 1) for j in range(der + 1 - i)], -1); g = k.copy()
    for _ in range(12):
        i = np.flatnonzero(g)[::7]; c = np.linalg.lstsq(T.reshape(-1, T.shape[-1])[i], a.reshape(-1, 3)[i], rcond=None)[0]; f = T @ c; g = k & (np.abs(a - f).max(-1) < esik)
    p = gf((sil & bolge).astype(float), 14); return np.clip(f, 0, 1), np.where(sil, 1, np.clip(p * 1.8, 0, 1)) * bolge
rng = np.random.default_rng(3); tane = gf(rng.normal(size=(1024, 1024)), .8); tane /= tane.std()
for bol, sil, sx, sy, g in ((gok, m | fener, 60, 8, .0), (den, m | fener, 60, 5, .004), (kum, m, 40, 14, .011)):
    c, p = uydur(bol, binary_dilation(sil, iterations=6), 3, .10) if bol is not kum else doldur(bol, binary_dilation(sil, iterations=6), sx, sy); c = c + (tane * g)[..., None]; out = out * (1 - p[..., None]) + c * p[..., None]
kop = np.exp(-((Y - kiyi + 3) / 5.) ** 2) * gf((m & (X > 200)).astype(float), 8); out = out * (1 - .75 * kop[..., None]) + .75 * kop[..., None]
# güneşin çevresi yumuşak, denizde ışık yolu
iz = lambda cx, cy, r: np.exp(-(np.hypot(X - cx, (Y - cy) * 1.25) / r) ** 2)[..., None]
out = np.where(gok[..., None], out * (1 - .75 * iz(640, 350, 260)) + np.array([1., .86, .42]) * .75 * iz(640, 350, 260), out); out = np.where(gok[..., None], out * (1 - iz(760, 362, 110)) + np.array([1., .97, .72]) * iz(760, 362, 110), out)
yol = np.exp(-((X - 760) / (34 + .30 * (Y - ufuk))) ** 2) * den; cizgi = np.clip(gf(rng.normal(size=(1024, 1024)), (1.6, 22)) * 26 - .35, 0, 1); out = out * (1 - (yol * (.22 + .6 * cizgi))[..., None]) + np.array([1., .97, .80]) * (yol * (.22 + .6 * cizgi))[..., None]
Image.fromarray((np.clip(out, 0, 1) * 255).astype('uint8')).save(D + '/plaka.png')
