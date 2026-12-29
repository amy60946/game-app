# Giriş filmi ve yükleme resimleri (26 Aralık 2026): resimler oyunun içinden çekilir (tools/preview/canli.cjs, 2752 × 1548; sahneler sahneler.md), burada gök, sis, fırtına ve ışık eklenip
# Resources/Art'a yazılır. Çalıştırma: <numpy + scipy + PIL olan python> -B art/gercekci/film/resim.py <çekim klasörü> <çıktı klasörü> [ad…] (--kur: oyuna yazar)
import sys, os, json, math
import numpy as np
from PIL import Image, ImageFilter, ImageDraw
from scipy import ndimage as nd
KOK = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..')); ART = os.path.join(KOK, 'Assets/_Pofi/Resources/Art'); GOK = os.path.join(KOK, 'Assets/_Pofi/Resources/Nature/sky_day.png')
EN, BOY = 2048, 1152
lin = lambda s: np.where(s <= .04045, s / 12.92, ((s + .055) / 1.055) ** 2.4)
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 1e-7, None) ** (1 / 2.4) - .055)
lum = lambda c: (c @ np.array([.2126, .7152, .0722]))[..., None]
yum = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def ton(c):      # PofiTon ile aynı
    a = c @ np.array([[.59719, .35458, .04823], [.076, .90834, .01566], [.0284, .13383, .83777]]).T; a = (a * (a + .0245786) - .000090537) / (a * (.983729 * a + .432951) + .238081)
    c = np.clip(a @ np.array([[1.60475, -.53108, -.07367], [-.10208, 1.10813, -.00605], [-.00327, -.07276, 1.07602]]).T, 0, 1); c = np.clip(lum(c) + (c - lum(c)) * 1.22, 0, 1); g = np.sqrt(c); g = g + (g * g * (3 - 2 * g) - g) * .2; return g * g

class Cekim:
    """Oyundan bir kare: renk (doğrusal), derinlik, her pikselin dünyadaki yeri."""
    def __init__(s, yol, derin=True):
        s.c = lin(np.asarray(Image.open(yol + '.png').convert('RGB'), np.float32) / 255); s.h, s.w = s.c.shape[:2]
        if not derin: return
        j = json.load(open(yol + '.json')); A = np.fromfile(yol + '.f32', np.float32).reshape(j['h'], j['w'])[::-1].astype(np.float64); vp = np.array(j['vp'], np.float64).reshape(4, 4).T; inv = np.linalg.inv(vp)
        s.goz = -np.linalg.inv(vp[[0, 1, 3], :3]) @ vp[[0, 1, 3], 3]; y, x = np.mgrid[0:s.h, 0:s.w]; nx, ny = (x + .5) / s.w * 2 - 1, 1 - (y + .5) / s.h * 2
        q = np.stack([nx, ny, np.full_like(nx, .5), np.ones_like(nx)], -1) @ inv.T; d = q[..., :3] / q[..., 3:] - s.goz; s.d = (d / np.linalg.norm(d, axis=-1, keepdims=True)).astype(np.float32)
        s.gok = A >= .9999999; q = np.stack([nx, ny, np.where(s.gok, .5, A * 2 - 1), np.ones_like(nx)], -1) @ inv.T; s.p = (q[..., :3] / q[..., 3:]).astype(np.float32); s.u = np.where(s.gok, 1e5, np.linalg.norm(s.p - s.goz, axis=-1)).astype(np.float32); s.vp = vp
        # deniz derinlik yazmaz: dibi olmayan yerde (ufka doğru) ışın su düzlemiyle kesişir
        t = np.where(s.d[..., 1] < -1e-5, s.goz[1] / np.maximum(-s.d[..., 1], 1e-5), 1e9); s.su = t < s.u; s.gok &= ~s.su; s.u = np.where(s.su, np.minimum(t, 9e4), s.u).astype(np.float32); s.p = np.where(s.su[..., None], s.goz + s.d * s.u[..., None], s.p).astype(np.float32)
    def ekran(s, p): q = s.vp @ np.append(np.asarray(p, float), 1); return (q[0] / q[3] * .5 + .5) * s.w, (.5 - q[1] / q[3] * .5) * s.h
    def normal(s, r=1.2):
        p = nd.gaussian_filter(s.p, (r, r, 0)); n = np.cross(np.gradient(p, axis=1), np.gradient(p, axis=0)); n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-9; n *= np.sign((n * -s.d).sum(-1, keepdims=True))
        # derinliğin koptuğu kenarda yön uydurma çıkar: komşu sağlam yüzden doldurulur
        u = np.where(s.gok, 1e4, s.u); k = (nd.maximum_filter(u, 5) - nd.minimum_filter(u, 5)) > .03 * u; k = nd.binary_dilation(k, iterations=2) | s.gok; m = (~k).astype(np.float32); a = nd.gaussian_filter(m, 5) + 1e-4; d = np.stack([nd.gaussian_filter(n[..., i] * m, 5) / a for i in range(3)], -1); d /= np.linalg.norm(d, axis=-1, keepdims=True) + 1e-6; return np.where(k[..., None], d, n).astype(np.float32)
    def yeni_gok(s, renk):
        """Düz arka planın yerine gök: kenar piksellerinde eski rengin payı bulunup yenisiyle değiştirilir (ağaçların çevresinde mavi çizgi kalmaz)."""
        B = np.median(s.c[s.gok][::97], axis=0); s.gok |= s.su & (np.abs(s.d[..., 1]) < .02) & (np.abs(s.c - B).sum(-1) < .16); k = nd.binary_dilation(s.gok, iterations=3) & ~nd.binary_erosion(s.gok, iterations=2); ic = ~nd.binary_dilation(s.gok, iterations=3)
        ag = nd.uniform_filter(ic.astype(np.float32), 25) + 1e-6; F = np.stack([nd.uniform_filter(s.c[..., i] * ic, 25) / ag for i in range(3)], -1); v = B - F; b = np.clip(((s.c - F) * v).sum(-1) / ((v * v).sum(-1) + 1e-5), 0, 1); b = np.clip((b - .14) / .80, 0, 1); b = np.where(k, b, s.gok.astype(np.float32)); b = np.where(nd.binary_erosion(s.gok, iterations=2), 1, b)[..., None]
        s.c = np.where(b >= 1, 0, np.clip(s.c - b * B, 0, 1)) + b * renk; s.pay = b

_g = None
def gok(d, tur=0., lod=0):
    """Oyunun gökyüzü resmi (PofiGokResmi)."""
    global _g
    if _g is None: _g = lin(np.asarray(Image.open(GOK).convert('RGB'), np.float32) / 255)[::-1] * 2
    H, W = _g.shape[:2]; y = np.clip(d[..., 1], 0, 1); k = np.arcsin(y) / (math.pi / 2); u = (np.arctan2(d[..., 0], d[..., 2] + 1e-5) / (2 * math.pi) + tur) % 1 * W - .5; v = np.clip((-.45 + np.sqrt(.2025 + 2.2 * k)) / 1.1, .01, .998) * H - .5
    kay = nd.gaussian_filter(_g, (lod, lod, 0), mode=('nearest', 'wrap', 'nearest')) if lod else _g; c = np.stack([nd.map_coordinates(kay[..., i], [v, u % W], order=1, mode='grid-wrap') for i in range(3)], -1); return np.clip(lum(c) + (c - lum(c)) * 1.22, 0, None)
def gurultu(sekil, tohum, us=1.7):
    """Döşenebilir bulut gürültüsü (0…1)."""
    r = np.random.default_rng(tohum); f = np.fft.fft2(r.standard_normal(sekil)); a = np.fft.fftfreq(sekil[0])[:, None] * sekil[0]; b = np.fft.fftfreq(sekil[1])[None] * sekil[1]; q = np.hypot(a, b); q[0, 0] = 1e9; n = np.real(np.fft.ifft2(f / q ** us)); return np.clip((n - n.mean()) / (n.std() * 5) + .5, 0, 1).astype(np.float32)
def yaz(c, yol, kirp=None, doy=1.06, kon=1.05, kenar=.16):
    """Küçült, hafif renk ayarı, kenar karartma; c doğrusal."""
    s = np.clip(srgb(np.clip(c, 0, 1)), 0, 1); im = Image.fromarray((s * 255 + .5).astype(np.uint8))
    if kirp: im = im.crop([int(round(a * b)) for a, b in zip(kirp, (im.width, im.height) * 2)])
    im = im.resize((EN, BOY), Image.LANCZOS); a = np.asarray(im, np.float32) / 255; g = (a @ np.array([.299, .587, .114]))[..., None]; a = g + (a - g) * doy; a = .5 + (a - .5) * kon; y, x = np.mgrid[0:BOY, 0:EN]; r = np.hypot((x / EN - .5) * 1.15, y / BOY - .5); a = a * (1 - kenar * yum(.36, .80, r))[..., None]
    a += (np.random.default_rng(3).random(a.shape) - .5) / 255; im = Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).filter(ImageFilter.UnsharpMask(1.1, 45, 2)); im.save(yol, quality=93, subsampling=0, optimize=True, progressive=False); print(os.path.basename(yol), os.path.getsize(yol) // 1024, 'KB', flush=True)

def ada(K, C, ad):
    """Film 1: açık denizde küçücük ada; gerçek kümülüs göğü ve uzaklıkla artan hava."""
    s = Cekim(f'{K}/sc9/a'); tur = float(os.environ.get('TUR', '.55')); mavi = np.array([.80, .93, 1.12]); e = s.d.copy(); e[..., 1] = np.clip(e[..., 1], 0, 1) * 1.9 + .02; g = ton(gok(e, tur) * mavi); uf = ton(gok(np.stack([s.d[..., 0], np.full_like(s.u, .05), s.d[..., 2]], -1), tur, 30) * np.array([.62, .80, 1.0]))
    y, x = np.mgrid[0:1:s.h * 1j, 0:1:s.w * 1j]; k = yum(.46, .02, np.hypot((x - .0) * 1.3, (y - 1.04) * 1.0)) * (s.p[..., 1] < .4); s.c = s.c * (1 - k[..., None] * np.array([.50, .06, .03]))      # sol alt köşedeki kumluk da deniz renginde
    s.yeni_gok(g); h = 1 - np.exp(-np.maximum(s.u - 90, 0) / np.where(s.su, 1500, 1700)); h = np.where(s.gok, 0, np.minimum(h, np.where(s.su, .9, .16)))[..., None]; c = s.c * (1 - h) + uf * h
    b = yum(-.002, .030, s.d[..., 1])[..., None]; c = np.where(s.gok[..., None], c * b + uf * (1 - b), c); yaz(np.clip(c, 0, 1), f'{C}/film_1_ada.jpg', kirp=(.02, .03, .98, .99), doy=1.12, kon=1.08)

def simsek(im, a, b, r, kal=7., dal=3, w=EN):
    """Dallanan şimşek: orta nokta kaydırma; im: L kipinde ışık katmanı."""
    p = [np.array(a, float), np.array(b, float)]; boy = np.linalg.norm(p[1] - p[0]); s = boy * .17
    while len(p) < 130:
        q = [p[0]]
        for u, v in zip(p, p[1:]): d = v - u; n = np.array([-d[1], d[0]]) / (np.linalg.norm(d) + 1e-6); q += [(u + v) / 2 + n * r.normal() * s, v]
        p = q; s *= .54
    c = ImageDraw.Draw(im)
    for i, (u, v) in enumerate(zip(p, p[1:])): t = i / len(p); c.line([*u, *v], fill=int(255 * (1 - .35 * t) * min(1, kal / 3.2)), width=max(1, int(round(kal * (1 - .55 * t)))))
    for _ in range(dal):
        i = r.integers(12, len(p) * 3 // 4); d = p[min(i + 14, len(p) - 1)] - p[i]; ac = math.atan2(d[1], d[0]) + r.choice([-1, 1]) * r.uniform(.45, .95); L = boy * r.uniform(.16, .34)
        if kal > 1.6: simsek(im, p[i], p[i] + np.array([math.cos(ac), math.sin(ac)]) * L, r, kal * .42, 2 if dal > 2 else 0)
def isik(im, h, w): return np.asarray(im.resize((w, h), Image.BICUBIC), np.float32) / 255

def firtina(K, C, ad):
    """Film 2: gök gürlüyor, fener sönük. Gece rengi, fırtına bulutu, şimşek (yüzleri aydınlatır), yağmur."""
    s = Cekim(f'{K}/se3/a'); h, w = s.h, s.w; r = np.random.default_rng(int(os.environ.get('TOHUM', '4'))); n = s.normal(1.6)
    e = s.d.copy(); e[..., 1] = np.clip(e[..., 1], 0, 1) * 1.05 + .06; b1 = lum(ton(gok(e, .02)))[..., 0]; N = gurultu((1024, 2048), 9, 1.75); az = np.arctan2(s.d[..., 0], s.d[..., 2]) / (2 * math.pi) * 2.2; yk = 1 / (np.clip(s.d[..., 1], 0, 1) + .16)
    bul = nd.map_coordinates(N, [(yk * 190) % 1024, (az * 2048 + yk * 60) % 2048], order=1, mode='grid-wrap'); bul = np.clip(.35 * b1 + .95 * yum(.18, .86, bul), 0, 1.2); yer = [.20 * w, .60 * h]; y, x = np.mgrid[0:h, 0:w]; u = np.hypot((x - .175 * w) / w * 1.0, (y - .16 * h) / w * 1.2); par = np.exp(-(u / .15) ** 1.4)
    g = np.array([.030, .044, .082]) * (.35 + 1.5 * bul[..., None]) + np.array([.52, .60, .95]) * (par * (.10 + .95 * bul))[..., None]; uf = np.array([.050, .072, .120]) + np.array([.10, .12, .20]) * np.exp(-((x / w - .175) / .16) ** 2)[..., None]; k = yum(.13, -.01, s.d[..., 1])[..., None]; g = g * (1 - k) + uf * k
    s.c = lum(s.c) * .45 + s.c * .55; s.yeni_gok(np.zeros(3)); L = np.array([-.60, .34, .30]); sag = np.cross(s.d[h // 2, w // 2], [0, 1, 0]); sag /= np.linalg.norm(sag); ISK = sag * .80 + np.array([0, .42, 0]) - s.d[h // 2, w // 2] * .10; ISK /= np.linalg.norm(ISK); nl = np.clip((n * ISK).sum(-1), 0, 1)
    sis = 1 - np.exp(-np.maximum(s.u - 20, 0) / 420); kat = np.array([.070, .100, .175]) * (.55 + .45 * np.clip(n[..., 1:2], 0, 1)) + np.array([.52, .62, .95]) * (nl * .95)[..., None]; dz = s.su | (s.p[..., 1] < .15)
    c = s.c * np.where(dz[..., None], np.array([.050, .085, .150]) + np.array([.20, .25, .36]) * np.exp(-((x / w - .175) / .20) ** 2)[..., None], kat); c = c * (1 - .55 * sis[..., None] * (1 - s.pay)) + uf * .55 * sis[..., None] * (1 - s.pay); c += g * s.pay
    im = Image.new('L', (EN, BOY)); r2 = np.random.default_rng(int(os.environ.get('SIMSEK', '11'))); simsek(im, (.215 * EN, -10), (.115 * EN, .600 * BOY), r2, 6.5, 6); cek = isik(im, h, w) * s.pay[..., 0]; hal = sum(isik(im.filter(ImageFilter.GaussianBlur(q)), h, w) * a * (s.pay[..., 0] if q < 50 else .35 + .65 * s.pay[..., 0]) for q, a in ((3, .9), (14, 1.5), (60, 3.0)))
    c += cek[..., None] * np.array([1.5, 1.6, 1.9]) + hal[..., None] * np.array([.26, .33, .70])
    su = np.zeros((h, w), np.float32)      # yağmur: üç derinlik, rüzgârla eğik
    for i, (say, boy, kal, a) in enumerate(((5200, 46, 1, .20), (2300, 95, 2, .24), (420, 190, 3, .20))):
        t = Image.new('L', (w, h)); q = ImageDraw.Draw(t); px, py, m = r.uniform(-200, w + 100, say), r.uniform(-200, h, say), r.uniform(.35, 1, say)
        for X, Y, Z in zip(px, py, m): q.line([X, Y, X - boy * Z * .30, Y + boy * Z], fill=int(255 * Z), width=kal)
        su += np.asarray(t.filter(ImageFilter.GaussianBlur(.6 + i * .7)), np.float32) / 255 * a
    c += su[..., None] * np.array([.12, .145, .20]) * (.55 + 2.2 * par[..., None]); yaz(np.clip(c, 0, 1), f'{C}/film_2_firtina.jpg', kirp=(.02, .0, .82, .80), doy=1.05, kon=1.04, kenar=.22)

def sis(K, C, ad):
    """Film 3: ada sabaha sis denizinde uyanır; ağaçların ve tepelerin ucu sisin üstünde, önde üzgün Pus."""
    s = Cekim(f'{K}/{os.environ.get("SIS", "sc9/a")}'); h, w = s.h, s.w; n = s.normal(1.4); gun = s.d[int(h * .2), int(w * .80)] * np.array([1, 0, 1]); gun = gun / np.linalg.norm(gun) * .93 + np.array([0, .36, 0]); gun /= np.linalg.norm(gun); sg = np.clip((s.d * gun).sum(-1), 0, 1)
    ust, alt = np.array([.40, .55, .74]), np.array([.93, .83, .73]); e = np.clip(s.d[..., 1], 0, 1); g = alt + (ust - alt) * yum(-.02, .34, e)[..., None]; ek = s.d.copy(); ek[..., 1] = np.clip(e * 1.5 + .05, 0, 1); b = ton(gok(ek, .55, 3)); g = g * (.80 + .35 * lum(b)) + np.array([1.0, .74, .42]) * (np.exp((sg - 1) * 26) * .42 + np.exp((sg - 1) * 420) * .5)[..., None]
    s.yeni_gok(g); nl = np.clip((n * gun).sum(-1), 0, 1)[..., None]; arka = np.array([1.0, .80, .60]); c = s.c * (1 - s.pay) * (np.array([.62, .72, .88]) * (.75 + .25 * n[..., 1:2]) + arka * nl * .75) + g * s.pay
    # sis: y'ye göre yoğunluk + bulut kabarıkları; ışın boyunca adım adım toplanır
    N1, N2 = gurultu((512, 512), 21, 1.9), gurultu((512, 512), 22, 1.6); on = np.ones((h, w), np.float32); renk = np.zeros((h, w, 3), np.float32); us = float(os.environ.get('UST', '10.5')); say = 56
    A = np.minimum(np.where(s.d[..., 1] < 0, (s.goz[1] - us - 9) / np.maximum(-s.d[..., 1], 1e-4), 1e9), 2400); A = np.maximum(A, 4); B = np.minimum(np.where(s.gok, 2600, s.u), 2600); B = np.maximum(B, A); bak = lambda M, a, b: nd.map_coordinates(M, [a % 512, b % 512], order=1, mode='grid-wrap')
    for i in range(say):
        t0, t1 = i / say, (i + 1) / say; q = A * (B / A) ** ((t0 + t1) / 2); dt = A * (B / A) ** t1 - A * (B / A) ** t0; P = s.goz + s.d * q[..., None]; uz = yum(700, 200, q); ka = lambda X, Z: (bak(N1, X * 3.6, Z * 3.6) - .5) * 21; k0 = ka(P[..., 0], P[..., 2]); kab = k0 + (bak(N2, P[..., 0] * 9 + P[..., 1] * 5, P[..., 2] * 9) - .5) * 8 * uz; y = us + kab - P[..., 1]; gl = np.clip(.52 + (k0 - ka(P[..., 0] + gun[0] * 7, P[..., 2] + gun[2] * 7)) * .20 - y * .035, 0, 1); uz2 = yum(900, 260, q); gl = gl * uz2 + .62 * (1 - uz2)
        ro = yum(-1.5, 5, y) * .085; tr = np.exp(-ro * dt); yk = np.clip(1 - y / 17, 0, 1); a = (on * (1 - tr))[..., None]; renk += a * (np.array([.36, .46, .62]) + (np.array([.98, .87, .74]) - np.array([.36, .46, .62])) * gl[..., None] + np.array([.50, .30, .12]) * (np.exp((sg - 1) * 14) * gl)[..., None]); on *= tr
    hv = 1 - np.exp(-np.where(s.gok, 0, s.u) / 900); c = c * (1 - hv[..., None]) + g * hv[..., None]; c = c * on[..., None] + np.minimum(renk, 1.15)
    # önde Pus
    p = Cekim(f'{K}/se1/p'); m = (p.u < 5.5) & (p.p[..., 1] > 1); et, k = nd.label(m); m = et == 1 + np.argmax(nd.sum(m, et, range(1, k + 1))); yy, xx = np.where(m); kut = (max(yy.min() - 8, 0), yy.max() + 8, max(xx.min() - 8, 0), xx.max() + 8); al = nd.gaussian_filter(nd.binary_erosion(m, iterations=6).astype(np.float32), 1.6)[kut[0]:kut[1], kut[2]:kut[3]]
    pc = p.c[kut[0]:kut[1], kut[2]:kut[3]]; pn = p.normal(1.6)[kut[0]:kut[1], kut[2]:kut[3]]; ol = float(os.environ.get('BOYUT', '.80')); H, W = int(al.shape[0] * ol), int(al.shape[1] * ol); kc = lambda a: np.stack([np.asarray(Image.fromarray(a[..., i].astype(np.float32)).resize((W, H), Image.LANCZOS)) for i in range(a.shape[-1])], -1); pc, pn, al = kc(pc), kc(pn), np.clip(kc(al[..., None]), 0, 1)
    X, Y = int(w * .580), int(h * .500); pc = pc * (np.array([.80, .86, .98]) + np.array([.30, .20, .06]) * np.clip(pn[..., 1:2] * .5 + .5, 0, 1)); yq = np.linspace(0, 1, H)[:, None, None]; f = al; c[Y:Y + H, X:X + W] = c[Y:Y + H, X:X + W] * (1 - f) + np.clip(pc, 0, 1.1) * f
    # Pus'un altını saran öndeki tutamlar
    y, x = np.mgrid[0:h, 0:w]; tt = np.clip(nd.map_coordinates(gurultu((512, 1024), 31, 1.9), [y * .30 % 512, x * .22 % 1024], order=1, mode='grid-wrap') * 1.5 - .30, 0, 1); al = tt * yum(.66, .90, y / h) * .95; c = c * (1 - al[..., None]) + (np.array([.62, .69, .80]) + np.array([.32, .22, .10]) * tt[..., None]) * al[..., None]
    yaz(np.clip(c, 0, 1), f'{C}/film_3_sis.jpg', kirp=(.02, .02, .98, .98), doy=1.08, kon=1.05, kenar=.12)

def magara(K, C, ad):
    """Yükleme: Seki kristal mağarasında, yüzü fenerin ışığında."""
    s = Cekim(f'{K}/sf1/a'); h, w = s.h, s.w; y, x = np.mgrid[0:h, 0:w]; n = s.normal(1.3); m = nd.binary_dilation(s.gok, iterations=4); kay = int(w * .215)      # kaya olmayan köşe: yandaki duvarın devamı
    dol = nd.gaussian_filter(s.c[:, np.clip(np.arange(w) + kay, 0, w - 1)], (1.2, 1.2, 0)) * np.array([.55, .80, .90]); k = np.clip(nd.gaussian_filter(m.astype(np.float32), 3), 0, 1)[..., None]; c = s.c * (1 - k) + dol * k; u = np.where(m, 9, np.minimum(s.u, 14))
    j = lambda X, Y: s.p[int(Y * h), int(X * w)]; fen, kri, mor = j(.815, .55) + np.array([0, .05, -.25]), j(.465, .30) + np.array([0, 0, -.5]), j(.93, .36) + np.array([0, 0, -.5]); B = np.zeros((h, w, 3), np.float32)
    for yer, renk, guc, sar in ((fen, (1.0, .62, .28), 9.5, .45), (kri, (.12, .78, .92), 3.6, .30), (mor, (.55, .28, 1.0), 2.6, .30)):
        v = yer - s.p; q = np.linalg.norm(v, axis=-1) + .05; nl = np.clip(((n * v).sum(-1) / q + sar) / (1 + sar), 0, 1); B += (nl * guc / (q * q + .55))[..., None] * np.array(renk, np.float32)
    B[m] = 0; seki = (s.u < 3.05) & (x < w * .42) & (s.p[..., 1] > -.30); et, a = nd.label(seki); seki = et == 1 + np.argmax(nd.sum(seki, et, range(1, a + 1))); f = nd.gaussian_filter(nd.binary_closing(seki, iterations=3).astype(np.float32), 1.2)[..., None]
    on = np.array([.30, .35, .42]) * (.65 + .35 * n[..., 1:2]) * f; par = lum(c); isl = yum(.16, .42, par[..., 0])[..., None]; c = c * (1.30 + (on * 3.2 + B * (.75 + .55 * f)) * (1 - isl)); sis = 1 - np.exp(-np.maximum(u - 3, 0) * .085)
    c = c * (1 - .5 * sis[..., None]) + np.array([.012, .040, .052]) * sis[..., None]
    hal = np.stack([nd.zoom(nd.gaussian_filter(np.clip(c[::4, ::4, i] - .45, 0, 1), 16), 4, order=1)[:h, :w] for i in range(3)], -1); c = c + hal * .55; yaz(np.clip(c, 0, 1), f'{C}/load_okti.jpg', kirp=(.0, .02, .865, .885), doy=1.08, kon=1.04, kenar=.2)

# oyunun içinden olduğu gibi alınanlar: çekim, dosya, kadraj
DUZ = {'gelis': ('sg1/a', 'film_4_misafir', (.04, .04, .96, .96)), 'kumsal': ('fk3/b1', 'load_beach', (0, 0, 1, 1)), 'fener': ('sd2/c', 'load_lighthouse', (.02, .0, 1, .98)), 'dere': ('sd3/a', 'load_palms', (.08, .04, .98, .94)), 'adalilar': ('ck1/e5', 'load_residents', (.02, .02, .98, .98))}
def duz(K, C, ad): cek, dosya, kirp = DUZ[ad]; yaz(Cekim(f'{K}/{cek}', False).c, f'{C}/{dosya}.jpg', kirp=kirp, doy=1.05, kon=1.04, kenar=.12)

IS = {'ada': ada, 'firtina': firtina, 'sis': sis, 'magara': magara, **{k: duz for k in DUZ}}
if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if not x.startswith('--')]; os.makedirs(a[1], exist_ok=True)
    for ad in a[2:] or IS: IS[ad](a[0], ART if '--kur' in sys.argv else a[1], ad)
