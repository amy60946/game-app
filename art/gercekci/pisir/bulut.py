"""Yakındaki bulutlar (26 Aralık 2026, görsel yenileme): Bulut Basamakları'nın bulut denizi, Süzülüş'te içinden geçilen kümeler, zirvenin halkası.

Sekiz kümülüs, üç boyutlu yoğunluktan kodla çizilir: ışık bulutun içinde yol alır (çok saçılmalı yaklaşık), her yönden ayrı ayrı. Gölgelendirici (Pofi/Cumulus)
güneş nerede ise o yönün payını alır: aynı resim her saatte doğru aydınlanır.
Kanallar: R sağdan, G yukarıdan, B soldan gelen ışık; A örtücülük. 4 x 2 göz, 2048 x 1024.

python bulut.py <çıktı klasörü>   (numpy + scipy + PIL)
"""
import sys
import numpy as np
from scipy import ndimage as ni
from PIL import Image

NX, NY, NZ = 512, 512, 224
SIG = 0.085


def gurultu(rnd, boy, adet, kalici=0.5):
    """Birkaç boyda yumuşak rastgele alan (fbm), -1..1."""
    out = np.zeros(boy, np.float32); a = 1.0; top = 0.0
    for k in range(adet):
        n = 4 * 2 ** k + 3; kaba = rnd.random((n, n, n)).astype(np.float32) * 2 - 1
        z = [np.linspace(1, n - 2, s, dtype=np.float32) for s in boy]
        # eksen eksen kübik: bellek küçük kalır
        v = kaba
        for eks in range(3):
            i = np.floor(z[eks]).astype(int); f = z[eks] - i; sh = [1, 1, 1]; sh[eks] = -1; f = f.reshape(sh)
            t = lambda o: np.take(v, np.clip(i + o, 0, n - 1), axis=eks)
            p0, p1, p2, p3 = t(-1), t(0), t(1), t(2)
            v = p1 + 0.5 * f * (p2 - p0 + f * (2 * p0 - 5 * p1 + 4 * p2 - p3 + f * (3 * (p1 - p2) + p3 - p0)))
        out += v * a; top += a; a *= kalici
    return out / top


def taneli(rnd, boy, n):
    """Tek boyda yumuşak gürültü: bir birimde n göz. Gözler eğik durur, yoksa kare kare iz kalırdı."""
    kaba = rnd.random((48, 48, 48)).astype(np.float32) * 2 - 1; kaba = ni.gaussian_filter(kaba, 0.55, mode='wrap'); kaba /= np.abs(kaba).max() * 0.62
    q, _ = np.linalg.qr(rnd.normal(size=(3, 3))); en = max(boy); ax = [np.arange(k, dtype=np.float32) * (n / en) for k in boy]; out = np.empty(boy, np.float32)
    J, K = np.meshgrid(ax[1], ax[2], indexing='ij')
    for i in range(boy[0]):      # dilim dilim: bellek küçük kalır
        p = [q[e, 0] * ax[0][i] + q[e, 1] * J + q[e, 2] * K + 7.3 * e for e in range(3)]; out[i] = ni.map_coordinates(kaba, p, order=1, mode='grid-wrap')
    return out


def bicim(rnd, tur):
    """Loblar: (x, y, z, r) birim gözde (-1..1); taban düz, tepe karnabahar."""
    L = []; b = 1.18
    if tur % 4 == 0:      # geniş, iki tepeli
        for x, h, r in [(-0.42, 0.02, 0.30), (-0.12, 0.16, 0.36), (0.22, 0.05, 0.33), (0.50, -0.08, 0.22), (-0.62, -0.10, 0.18)]: L.append((x, h, 0, r))
    elif tur % 4 == 1:    # yayvan
        for x, h, r in [(-0.58, -0.12, 0.20), (-0.30, -0.02, 0.27), (0.02, 0.02, 0.30), (0.34, -0.02, 0.27), (0.60, -0.12, 0.19)]: L.append((x, h, 0, r))
    elif tur % 4 == 2:    # kule
        for x, h, r in [(-0.26, -0.10, 0.32), (0.10, 0.02, 0.37), (0.02, 0.34, 0.29), (0.36, -0.14, 0.26), (-0.46, -0.18, 0.18)]: L.append((x, h, 0, r))
    else:                 # küçük, dağınık
        for x, h, r in [(-0.20, -0.02, 0.29), (0.14, 0.04, 0.31), (0.42, -0.10, 0.19), (-0.48, -0.10, 0.17)]: L.append((x, h, 0, r))
    L = [(x * b, y * b, z, r * b * 1.04) for x, y, z, r in L]; ana = list(L)
    for x, y, z, r in ana:      # karnabahar: her lobun üstünde küçük loblar
        for _ in range(11):
            a = rnd.uniform(0, 2 * np.pi); e = rnd.uniform(-0.1, 1.35); s = rnd.uniform(0.26, 0.48) * r
            L.append((x + np.cos(a) * np.cos(e) * r * 0.86, y + np.sin(e) * r * 0.86, z + np.sin(a) * np.cos(e) * r * 0.6, s))
    return L


def bulut(tur):
    rnd = np.random.default_rng(100 + tur)
    x = np.linspace(-1, 1, NX, dtype=np.float32)[None, :, None]; y = np.linspace(-1, 1, NY, dtype=np.float32)[:, None, None]; z = np.linspace(-0.4375, 0.4375, NZ, dtype=np.float32)[None, None, :]
    d = np.full((NY, NX, NZ), -9.0, np.float32)
    for cx, cy, cz, r in bicim(rnd, tur):
        i0, i1 = [int(np.clip((v + 1) * 0.5 * NX, 0, NX)) for v in (cx - r * 1.7, cx + r * 1.7)]; j0, j1 = [int(np.clip((v + 1) * 0.5 * NY, 0, NY)) for v in (cy - r * 1.7, cy + r * 1.7)]
        q = np.sqrt((x[:, i0:i1] - cx) ** 2 + (y[j0:j1] - cy) ** 2 + (z - cz) ** 2); np.maximum(d[j0:j1, i0:i1], r - q, out=d[j0:j1, i0:i1])
    # iri çalkantı biçimi bozar (top gibi durmasın); kıvrımlı ince gürültü yüzeyi karnabahar gibi oyar; yer yer lif lif çözülür
    n1 = gurultu(rnd, (NY // 2, NX // 2, NZ // 2), 3, 0.6); lif = np.clip(n1 * 2.2 + 0.1, 0, 1); d += ni.zoom(n1, 2, order=1) * 0.17
    n2 = np.zeros((NY // 2, NX // 2, NZ // 2), np.float32); a = 1.0
    for k in range(4): n2 += a * np.abs(taneli(rnd, n2.shape, 5.5 * 2 ** k)); a *= 0.66
    d -= ni.zoom(n2, 2, order=1) * 0.150; n3 = taneli(rnd, (NY, NX, NZ), 60); d += n3 * ni.zoom(lif, 2, order=1) * 0.055 - 0.012; del n1, n2, n3
    # düz taban: yoğunlaşma yüksekliğinin altında bulut yok; tabanı az dalgalı
    taban = -0.30 + 0.05 * np.sin(x * 5 + tur) * np.cos(z * 7) + ni.zoom(taneli(rnd, (1, NX // 2, NZ // 2), 14), (1, 2, 2), order=1) * 0.05; d = np.minimum(d, (y - taban) * 0.45)
    ro = np.clip(d * 10.0 + 0.06, 0, 1); ro = ro * ro * (3 - 2 * ro)
    kenar = np.clip((1 - np.abs(x)) * 12, 0, 1) * np.clip((1 - np.abs(y)) * 12, 0, 1); ro *= kenar
    return ro.astype(np.float32)


def isik(tau):
    """Çok saçılmalı yaklaşık: derine giren ışık azalır ama sönmez (bulutun içi gri değil, süt beyazıdır)."""
    s = np.zeros_like(tau); a = b = 1.0; top = 0.0
    for _ in range(5):
        s += a * np.exp(-b * tau); top += a; a *= 0.72; b *= 0.34
    return s / top


def ciz(ro):
    """Önden bakış (z- yönünden): üç ışık yönü ve örtücülük."""
    yol = [np.cumsum(ro[:, ::-1], axis=1)[:, ::-1] - ro * 0.5, np.cumsum(ro[::-1], axis=0)[::-1] - ro * 0.5, np.cumsum(ro, axis=1) - ro * 0.5]
    # ışık tam yandan değil, biraz önden ve yukarıdan gelir: yan ve üst yol karışır, ön yol az katılır
    on = np.cumsum(ro, axis=2) - ro * 0.5
    T = np.exp(-SIG * on); w = T * (1 - np.exp(-SIG * ro)); A = w.sum(axis=2); out = []
    ust = yol[1]
    for k, p in enumerate(yol):
        tau = SIG * (0.62 * p + 0.22 * on + (0.16 * ust if k != 1 else 0.16 * p)); L = isik(tau) * (0.72 + 0.28 * (1 - np.exp(-SIG * 14 * ro)))
        out.append((L * w).sum(axis=2) / np.maximum(A, 1e-3))
    return out, np.clip(A, 0, 1)


def main(cikti):
    atlas = np.zeros((1024, 2048, 4), np.float32)
    for tur in range(8):
        ro = bulut(tur); (r, g, b), a = ciz(ro); g3 = [ni.gaussian_filter(c, 0.6) for c in (r, g, b)]
        # saydam yerin rengi komşudan: kenarda koyu saçak olmasın
        im = np.stack(g3 + [a], 2)[::-1]; dolu = im[..., 3] > 0.05; idx = ni.distance_transform_edt(~dolu, return_distances=False, return_indices=True)
        for k in range(3): im[..., k] = im[idx[0], idx[1], k]
        sat, sut = divmod(tur, 4); atlas[sat * 512:(sat + 1) * 512, sut * 512:(sut + 1) * 512] = im; print(tur, 'örtü', round(float(a.mean()), 3), 'ışık', [round(float(np.average(c, weights=a + 1e-6)), 3) for c in g3], flush=True)
    atlas[..., :3] = np.clip((atlas[..., :3] - 0.10) / 0.85, 0, 1)
    Image.fromarray((np.clip(atlas, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(cikti + '/cumulus.png')


if __name__ == '__main__': main(sys.argv[1])
