"""Yumuşak resim dili (airbrush) çizen küçük takım: uzaklık alanından şekil, hacim, ışık kenarı ve gölge. Tasarım birimi 0..1000, y aşağı."""
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as gf, shift as kay


def rgb(h):
    if not isinstance(h, str): return np.array(h, float)
    h = h.lstrip('#'); c = np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255.; return c


def mix(a, b, t):
    t = np.asarray(t)[..., None] if np.ndim(t) else t
    return a * (1 - t) + b * t


def smin(a, b, k=40.):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def egri(pts, n=70):
    """Catmull-Rom: noktalardan yumuşak eğri."""
    p = np.array(pts, float); q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for t in np.linspace(0, len(p) - 1 - 1e-6, n):
        i = int(t); u = t - i; a, b, c, d = q[i:i + 4]
        out.append(.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3))
    return np.array(out)


class Tuval:
    def __init__(s, n=1024):
        s.n = n; s.b = n / 1000.; v = (np.arange(n) + .5) / s.b
        s.X, s.Y = np.meshgrid(v, v); s.im = np.zeros((n, n, 3))

    # --- şekiller (eksi = içerisi)
    def ell(s, cx, cy, rx, ry, rot=0.):
        a = np.radians(rot); x, y = s.X - cx, s.Y - cy; x, y = x * np.cos(a) + y * np.sin(a), -x * np.sin(a) + y * np.cos(a)
        k0 = np.hypot(x / rx, y / ry); k1 = np.hypot(x / rx ** 2, y / ry ** 2) + 1e-9
        return np.where(k0 < 1e-3, -min(rx, ry), k0 * (k0 - 1) / k1)

    def kol(s, pts, r, n=70):
        """Kalınlığı değişen eğri; r: uçtan uca yarıçap listesi."""
        p = egri(pts, n); rr = np.interp(np.linspace(0, 1, len(p)), np.linspace(0, 1, len(r)), r); d = np.full_like(s.X, 1e9)
        for (a, b, ra, rb) in zip(p[:-1], p[1:], rr[:-1], rr[1:]):
            e = b - a; h = np.clip(((s.X - a[0]) * e[0] + (s.Y - a[1]) * e[1]) / (e @ e + 1e-9), 0, 1)
            d = np.minimum(d, np.hypot(s.X - a[0] - h * e[0], s.Y - a[1] - h * e[1]) - (ra + (rb - ra) * h))
        return d

    def cokgen(s, pts):
        P = np.array(pts, float); d = np.full_like(s.X, 1e18); sg = np.ones_like(s.X)
        for i in range(len(P)):
            a, b = P[i], P[i - 1]; e = b - a; wx, wy = s.X - a[0], s.Y - a[1]; h = np.clip((wx * e[0] + wy * e[1]) / (e @ e + 1e-9), 0, 1)
            d = np.minimum(d, (wx - e[0] * h) ** 2 + (wy - e[1] * h) ** 2)
            c1 = s.Y >= a[1]; c2 = s.Y < b[1]; c3 = e[0] * wy > e[1] * wx
            sg = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -sg, sg)
        return sg * np.sqrt(d)

    def ort(s, d, yumusak=0.): w = max(1. / s.b, yumusak); return np.clip(.5 - d / w, 0, 1) if not yumusak else step(yumusak, -yumusak, d)

    # --- boya
    def bas(s, renk, a): s.im = s.im * (1 - a[..., None]) + (renk if np.ndim(renk) == 3 else rgb(renk)) * a[..., None]

    def golge(s, d, dx=0, dy=14, bulanik=16, guc=.35, renk='#3a1c3c', ic=None):
        """Şeklin altına yumuşak gölge; ic: gölgenin düştüğü şekil (yoksa her yer)."""
        a = gf(s.ort(d), bulanik * s.b); a = kay(a, (dy * s.b, dx * s.b), order=1) * guc
        s.bas(renk, a if ic is None else a * s.ort(ic))

    def sekil(s, d, renk, koyu, acik, R=110., kenar=.75, rim='#ffe9b8', rimg=.55, parla=.0, desen=None, yon=(-.55, -.72), ort=None, hale=0.):
        """Hacimli yumuşak gövde: ışık sol üstten, sağdan güneşin sıcak kenar ışığı."""
        a = s.ort(d); t = np.clip(-d / R, 0, 1); h = gf(np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1)) * R, R * .13 * s.b)
        gy, gx = np.gradient(h, 1 / s.b); z = 1 / np.sqrt(1 + gx ** 2 + gy ** 2); nx, ny = -gx * z, -gy * z
        L = nx * yon[0] + ny * yon[1]; lam = np.clip(.5 + .62 * L + .12 * (z - .6), 0, 1)
        base = np.broadcast_to(rgb(renk), s.im.shape) if np.ndim(renk) != 3 else renk
        if desen is not None: base = desen(base)
        k = rgb(koyu) if np.ndim(koyu) != 3 else koyu
        c = mix(base, np.broadcast_to(k, s.im.shape), step(.50, .02, lam) * kenar); c = mix(c, np.broadcast_to(rgb(acik), s.im.shape), step(.58, 1., lam) * .72)
        c = mix(c, np.broadcast_to(k, s.im.shape), step(-7, 0, d) * .28)                                              # ince koyu kenar: küçük boyda siluet
        yan = np.clip(nx * .86 - ny * .30, 0, 1) * step(-20, -3, d) * step(.30, .78, nx); c = mix(c, np.broadcast_to(rgb(rim), s.im.shape), yan * rimg)
        if hale: c = mix(c, np.broadcast_to(rgb(rim), s.im.shape), np.exp(-((d + 6) / 5.5) ** 2) * (.30 + .70 * np.clip(nx * .95 - ny * .25, 0, 1)) * hale)      # güneşin çepeçevre ince ışığı
        if parla: c = mix(c, np.ones_like(c), np.clip((-(nx * .50 + ny * .62) - .52) / .2, 0, 1) * parla * step(0, -26, d))
        s.bas(c, a if ort is None else a * ort); return a

    def isik(s, cx, cy, r, renk, guc=1., us=2.): s.im = 1 - (1 - np.clip(s.im, 0, 1)) * (1 - rgb(renk) * (np.exp(-(np.hypot(s.X - cx, s.Y - cy) / r) ** us) * guc)[..., None])

    def goz(s, cx, cy, r, iris, koyu, bak=(0, 0), ic=None, cevre=None):
        """Büyük, sade göz: ak, renkli halka, iri bebek, iki parlama."""
        d = s.ell(cx, cy, r, r * 1.06); s.golge(d, 0, r * .07, r * .09, .42, koyu, ic)
        if cevre is not None: s.bas(cevre, s.ort(s.ell(cx, cy, r * 1.09, r * 1.15)))
        s.bas(koyu, s.ort(d - r * .035) * .85); s.bas('#ffffff', s.ort(d)); g = s.ort(d) * step(-r * .30, r * .02, d) * .28; s.bas('#7d8fc4', g)
        ix, iy = cx + bak[0] * r, cy + bak[1] * r; di = s.ell(ix, iy, r * .90, r * .95); ad = s.ort(d)
        u = np.clip((s.Y - iy) / r * .5 + .5, 0, 1); s.bas(mix(np.broadcast_to(rgb(koyu), s.im.shape), np.broadcast_to(rgb(iris), s.im.shape), step(.10, .92, u)), s.ort(di) * ad)
        s.bas('#17142c', s.ort(s.ell(ix, iy, r * .66, r * .71)) * ad); s.bas(koyu, step(-r * .11, 0, di) * s.ort(di) * ad * .8)
        s.bas(koyu, s.ort(np.maximum(d - r * .05, -s.ell(cx, cy + r * .13, r * 1.06, r * 1.08))) * .92)       # üst kapak çizgisi: bakış yumuşar
        s.bas('#ffffff', s.ort(s.ell(ix + r * .24, iy - r * .30, r * .235, r * .25))); s.bas('#ffffff', s.ort(s.ell(ix - r * .27, iy + r * .33, r * .10, r * .11)) * .92)

    def agiz(s, cx, cy, g, y, ic='#5b1530', dil='#ff7f8e', koyu='#3a0f22'):
        """Gülen açık ağız: g yarı genişlik, y derinlik."""
        x = (s.X - cx) / g; ust = cy + (x ** 2) * (-y * .42); alt = cy + y * np.sqrt(np.clip(1 - np.abs(x) ** 2.3, 0, 1)) - (x ** 2) * y * .42
        d = np.maximum(np.maximum(ust - s.Y, s.Y - alt), (np.abs(x) - 1) * g); d = gf(d, 2.2 * s.b); a = s.ort(d)
        s.bas(koyu, s.ort(d - 5)); s.bas(ic, a); s.bas(dil, s.ort(s.ell(cx, cy + y * .98, g * .55, y * .46)) * a)

    def yanak(s, cx, cy, r, renk='#ff8a8f', guc=.5, ic=None): s.bas(renk, np.exp(-(np.hypot((s.X - cx) / 1.25, s.Y - cy) / r) ** 2.6) * guc * (1 if ic is None else s.ort(ic)))

    def inci(s, cx, cy, r, ic=None):
        d = s.ell(cx, cy, r, r); s.golge(d, 0, 9, 9, .30, '#3a1c3c', ic); u = np.clip(((s.X - cx) * .5 + (s.Y - cy) * .8) / r * .5 + .5, 0, 1)
        c = mix(np.broadcast_to(rgb('#fffaf4'), s.im.shape), np.broadcast_to(rgb('#f3c6cf'), s.im.shape), step(.35, .85, u)); c = mix(c, np.broadcast_to(rgb('#c9b4e6'), s.im.shape), step(.80, 1., u) * .55)
        s.bas(c, s.ort(d)); s.bas('#b98fae', step(-5, 0, d) * s.ort(d) * .35); s.bas('#ffffff', gf(s.ort(s.ell(cx - r * .34, cy - r * .38, r * .25, r * .19, -35)), 2.5 * s.b))

    def pil(s, n=None):
        im = Image.fromarray((np.clip(s.im, 0, 1) * 255 + .5).astype('uint8')); return im.resize((n, n), Image.LANCZOS) if n else im
