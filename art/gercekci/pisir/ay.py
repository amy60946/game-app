"""Ay koşusunun dokuları (26 Aralık 2026) → Resources/Nature. python ay.py <çıktı> [regolit|dunya|simge]
regolit.png: döşenen Ay toprağı (RG eğim, B açıklık, A oyuk): binlerce küçük krater, taş, toz. dunya.png: Ay'dan görünen Dünya (Afrika, Avrupa, Türkiye, Asya yarısı);
kıyılar elle yazılmış enlem-boylam çokgenleri + kesirli gürültü, dışarıdan harita alınmadı."""
import sys, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
C = sys.argv[1]; NE = sys.argv[2:] or ['regolit', 'dunya']
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
mix = lambda a, b, t: a + (b - a) * t

def tel(N, us, toh, lo=1, hi=1e9):
    """dönemli gürültü (tayf): genlik ~ f^-us"""
    r = np.random.default_rng(toh); f = np.fft.fftfreq(N) * N; k = np.hypot(f[:, None], f[None]); a = np.where((k >= lo) & (k <= hi), np.maximum(k, 1.) ** -us, 0); z = np.fft.ifft2(a * np.exp(2j * np.pi * r.random((N, N)))).real; return z / z.std()

def regolit(N=1024, L=9.):
    """L metre; yükseklik metre cinsinden"""
    r = np.random.default_rng(5); h = .015 * tel(N, 2.0, 1, 2, 60) + .0011 * tel(N, 1.0, 2, 50, 420); px = L / N; taze = np.zeros((N, N)); yy, xx = np.mgrid[0:N, 0:N]
    # kraterler: N(>r) ~ r^-2; eskisi sığ ve yayvan, yenisi keskin kenarlı
    n = 1300; R = .034 * (1 - r.random(n)) ** (-1 / 2.25); R = np.minimum(R, .72); R = np.sort(R)[::-1]
    for q in R:
        yas = r.random() ** .42; w = int(np.ceil(q * 2.6 / px)); cx, cy = r.integers(0, N, 2); d = np.arange(-w, w + 1); D = np.hypot(d[:, None] + r.uniform(-.5, .5), d[None] + r.uniform(-.5, .5)) * px / q
        a = np.arctan2(d[:, None], d[None]); D = D * (1 + .06 * np.sin(a * 3 + r.uniform(0, 6)) + .04 * np.sin(a * 5 + r.uniform(0, 6))); der = q * .20 * (1 - .78 * yas); pr = np.where(D < 1, der * (D ** 2.4 - 1) + der * .22, der * .22 * np.maximum(D, 1e-3) ** -3.4) * ss(2.6, 1.5, D)
        iy = (cy + d) % N; ix = (cx + d) % N; ic = ss(1.05, .8, D); G = np.ix_(iy, ix); h[G] = h[G] * (1 - .55 * ic * (1 - yas)) + pr; taze[G] = np.maximum(taze[G] * (1 - ic * .5), ss(2.3, .9, D) * (1 - yas) ** 2)
    # taşlar
    tas = np.zeros((N, N))
    for _ in range(900):
        q = min(.0085 * (1 - r.random()) ** (-1 / 2.3), .085); w = int(np.ceil(q * 1.5 / px)) + 1; cx, cy = r.integers(0, N, 2); d = np.arange(-w, w + 1); a = r.uniform(0, np.pi); u, v = d[:, None] * px, d[None] * px; e = r.uniform(.65, 1.); X, Y = (u * np.cos(a) + v * np.sin(a)) / q, (v * np.cos(a) - u * np.sin(a)) / (q * e); D = np.maximum(np.hypot(X, Y), np.maximum(np.abs(X * .8 + Y * .5), np.abs(Y * .9 - X * .3)) * 1.05)
        b = np.sqrt(np.clip(1 - D ** 2, 0, 1)) * q * .85; G = np.ix_((cy + d) % N, (cx + d) % N); h[G] = h[G] * (1 - .8 * (b > q * .12)) + (.8 * h[cy, cx] + b * .9) * (b > q * .12); tas[G] = np.maximum(tas[G], (b > q * .15) * r.uniform(.5, 1.))
    pad = np.pad(h, 48, mode='wrap'); B = lambda s: nd.gaussian_filter(pad, s)[48:-48, 48:-48]; oy = np.clip((h - B(6)) / .010, -1.5, 1.5) * .5 + np.clip((h - B(20)) / .03, -1.5, 1.5) * .5
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / (2 * px); gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / (2 * px); alb = .50 + .055 * tel(N, 1.6, 9, 2, 90) + .05 * tel(N, .7, 10, 40, 500) + .20 * taze + .16 * tas * (1 + .3 * tel(N, .5, 11, 60, 500))
    im = np.stack([.5 + .5 * np.clip(gx / 1.1, -1, 1), .5 + .5 * np.clip(gy / 1.1, -1, 1), np.clip(alb, 0, 1), np.clip(.62 + .38 * oy, 0, 1)], -1); Image.fromarray((im * 255 + .5).astype(np.uint8), 'RGBA').save(f'{C}/regolit.png')
    # sınama: alçak güneşte 2x2 döşeme
    t = np.tile(im, (2, 2, 1)); g = (t[..., :2] - .5) * 2.2; n = np.dstack([-g[..., 0], -g[..., 1], np.ones(t.shape[:2])]); n /= np.linalg.norm(n, axis=2, keepdims=True); L_ = np.array([-.85, .1, .45]); L_ /= np.linalg.norm(L_); s = np.clip(n @ L_, 0, 1) * t[..., 2] * (.4 + .6 * t[..., 3]) * 2.3; Image.fromarray((np.clip(s, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(f'{C}/regolit_sina.png'); print('>> regolit', im.min((0, 1)).round(2), im.max((0, 1)).round(2))

# ------------------------------------------------------------ Dünya
KARA = {
 'afrika': [(-5.9,35.8),(-2,35.1),(1,36.5),(5,36.8),(9.8,37.3),(11,36.8),(10.2,34.3),(11.2,33.2),(15.2,32.3),(18,30.7),(20,31),(20.1,32.7),(23,32.6),(25,31.6),(29,30.9),(31,31.5),(32.6,31.2),(32.5,29.9),(33.5,28),(35.5,24),(37.2,21),(37.5,18.6),(39.5,15.5),(42.5,12.8),(43.2,11.5),(45,10.6),(48,11.2),(51.2,11.9),(51,10.4),(49,6.5),(46,2.5),(42.5,-.5),(40.2,-2.8),(39,-5),(39.5,-7.5),(40.5,-10.8),(40.6,-15),(37,-17.8),(34.9,-20),(35.5,-23.8),(32.9,-25.8),(32.4,-28.5),(30,-31.2),(27,-33.6),(23,-34),(20,-34.8),(18.4,-34.2),(18.2,-32),(16.5,-28.6),(15,-26.5),(14.4,-22.5),(12,-17.5),(13.5,-12.5),(13.2,-9),(12.2,-6),(9,-1),(9.6,2.5),(8.9,4.5),(6,4.3),(4.4,6.3),(1.5,6.1),(-2,4.8),(-5,5.2),(-7.6,4.4),(-11.5,6.9),(-13.3,9),(-15,11),(-16.8,12.4),(-17.4,14.7),(-16.3,16.5),(-16.3,19.5),(-17,21),(-16,23.8),(-14.5,26.2),(-12.9,27.9),(-10,29.6),(-9.7,31.5),(-7.5,33.6)],
 'avrasya': [(32.6,31.1),(32.7,29.9),(34.3,27.8),(35,29.5),(36.5,26),(38.5,22.8),(39.2,21),(41,18),(42.7,15.5),(43.5,12.8),(45,12.9),(48.5,14),(52,15.6),(55,17),(57.8,19),(58.7,20.4),(59.8,22.5),(58.5,23.7),(56.6,24.4),(56.4,26.2),(54.5,24.3),(51.6,24.2),(51.5,25.9),(50.8,25.4),(50,26.7),(48.5,28.5),(48,30),(49.5,30.2),(51,28.8),(53,26.8),(56.5,27.1),(57.3,25.7),(61.5,25.1),(66.5,25.4),(67.5,23.9),(70.2,22.4),(69,22.2),(70.5,20.9),(72.7,21.5),(72.8,19),(73.5,15.8),(74.8,12.8),(76.3,9.8),(77.5,8.1),(78.3,9),(79.9,10.4),(80.2,13.2),(80.1,15.5),(82.3,16.7),(85,19.3),(87,21.2),(90,22.2),(91.8,22.4),(94,18.5),(94.3,16),(97.3,16.8),(98.5,12),(98.3,8.4),(100.4,6),(101.3,2.9),(103.6,1.3),(104.2,1.4),(103.4,4.3),(101.8,6.8),(100.2,8.5),(99.3,10.6),(100,13.3),(101,12.7),(102.9,11.8),(104.9,8.7),(106.8,10.4),(109.2,11.6),(109,15),(107,17.2),(105.8,19),(108,21.5),(110.4,20.5),(113.6,22.2),(117,23.6),(119.6,26),(121.8,29),(121.8,31.5),(120.3,34),(119.3,35),(122.4,37),(121,37.7),(118.9,37.4),(117.7,39),(121.2,40.8),(122,39),(125,39.8),(126,37.5),(126.5,34.5),(129.2,35.3),(129.4,37),(127.5,39.7),(130.7,42.3),(135,43.5),(140,48),(141,53),(135.5,54.8),(142,59),(155,59.5),(156.5,51),(162,56),(163,59),(170,60),(180,65),(180,69),(160,69.8),(140,72.5),(128,73),(113,74),(104,77.7),(88,75.3),(80,73),(68.5,68.3),(60,69.5),(54,68.3),(44,68),(44,66),(40,64.6),(35,64.4),(41,66.5),(40,67.8),(33,69.4),(25.7,71),(18,69.6),(12.5,66),(10,63.5),(5,61.5),(5.5,58.9),(8,58),(10.6,59.3),(11.8,57.7),(12.8,55.5),(14.3,55.5),(16.5,56.8),(18.8,60),(17.3,61.7),(21.5,64.5),(24.5,65.8),(25.3,64.9),(21.4,61.5),(23,59.9),(28.5,60.5),(29.9,59.9),(24.5,59.4),(23.6,58.8),(24.3,57.2),(21.6,57.4),(21,55.3),(18.6,54.6),(14.2,54),(11,54),(10,55.5),(10.6,57.6),(8.2,56.8),(8.7,54),(5,53.3),(3.5,51.4),(1.6,50.8),(.2,49.6),(-1.6,49.6),(-1.5,48.7),(-4.6,48.4),(-2,47),(-1.2,45),(-1.7,43.4),(-8,43.7),(-9.2,42.9),(-8.8,40.5),(-9.4,38.7),(-8.9,37),(-6.3,36.7),(-5.6,36),(-2.1,36.8),(-.7,37.7),(.1,38.7),(-.3,39.5),(3.2,41.9),(3.1,43.1),(6,43.1),(8.8,44.4),(10.3,43.5),(12.3,41.7),(15.7,40),(15.7,38),(17,39),(16.9,40.4),(18.4,40),(16,41.8),(13.6,43.6),(12.4,45.2),(13.7,45.6),(15.3,44.2),(19.3,42),(19.4,40.5),(21,38.7),(21.7,36.9),(23,36.5),(23.8,38),(23,39.4),(22.7,40.4),(24,40.6),(26,40.8),(26.2,40.1),(26.2,39.3),(26.5,38.4),(27.3,37),(28.3,36.7),(30.6,36.8),(32,36.1),(34,36.3),(36,36.8),(35.8,35),(34.9,32.8),(34.2,31.3)],
 'britanya': [(-5.6,50.1),(1.4,51.2),(1.6,52.7),(-.2,53.8),(-2,55.8),(-1.9,57.6),(-4,57.7),(-3.2,58.6),(-5,58.6),(-6,56.5),(-4.8,54.7),(-3,54),(-4.5,53),(-5.2,51.8),(-3,51.4)], 'irlanda': [(-6.2,52.2),(-6,54),(-7.5,55.3),(-10,54.2),(-9.8,51.7)], 'izlanda': [(-22,64),(-14,64.6),(-15,66.3),(-22.5,66.4),(-24,65.5)], 'madagaskar': [(49.3,-12),(50.4,-15.5),(47.2,-25),(45,-25.5),(43.3,-22),(44.4,-16.2)],
 'srilanka': [(80,9.7),(81.8,7.5),(80.5,6),(79.8,7.8)], 'gronland': [(-45,60),(-22,70),(-18,77),(-30,83),(-58,82),(-68,76),(-54,70),(-52,65)], 'sumatra': [(95.3,5.6),(104,-2),(105.8,-5.8),(102,-4),(98.5,1.5)], 'borneo': [(109,1.5),(117,7),(119,1),(116,-4),(110,-3)], 'cava': [(105,-6.4),(114.5,-7.4),(114.5,-8.8),(106,-7.8)], 'avustralya': [(114,-22),(122,-18),(130,-12),(136,-12),(142,-11),(153,-26),(150,-37),(140,-38),(131,-31.5),(115.5,-34.3)],
 'gamerika': [(-35,-6),(-39,-15),(-48,-26),(-57,-36),(-65,-42),(-70,-52),(-75,-50),(-71,-30),(-70,-18),(-81,-5),(-77,7),(-62,10),(-50,0)], 'kibris': [(32.3,35),(34.5,35.7),(33.6,34.8),(32.6,34.6)], 'girit': [(23.6,35.5),(26.3,35.3),(26.2,34.9),(23.6,35.1)], 'sicilya': [(12.4,37.9),(15.5,38.2),(15.1,36.7)], 'sardinya': [(8.3,41),(9.7,41.1),(9.6,39.2),(8.4,39)], 'korsika': [(8.7,42.6),(9.5,42.9),(9.4,41.5),(8.7,41.6)]}
SU = {'karadeniz': [(28.1,41.5),(28,43.5),(29.8,45.3),(31.5,46.6),(33,46),(33.5,44.5),(36.5,45.2),(38.5,47),(37.5,44.8),(41.5,42),(38,41),(35,42),(31.3,41.2)], 'hazar': [(47,43),(49,45.8),(52.8,46.8),(51,44.6),(53,42),(53.9,38.9),(53.8,36.9),(50,37.3),(49,39),(49.5,40.4)], 'marmara': [(27.2,40.5),(28.2,41),(29.3,40.8),(28.5,40.4)], 'viktorya': [(31.8,-.2),(34,0),(33.8,-2.4),(32,-2.6)], 'aral': [(58.5,45),(60.5,46),(60.8,44.5)], 'baykal': [(104,51.6),(109.5,55.6),(110,55),(105.5,51.5)]}

def kure_gurultu(toh, n=96):
    r = np.random.default_rng(toh); return r.standard_normal((n, n, n)).astype(np.float32)
_V = {}
def g3(p, toh):
    """değer gürültüsü 3B (döner ızgara), kübik"""
    if toh not in _V: _V[toh] = kure_gurultu(toh)
    return nd.map_coordinates(_V[toh], [np.mod(p[..., i], 95.).ravel() for i in range(3)], order=1, mode='grid-wrap').reshape(p.shape[:-1])
def fbm(p, f, okt, toh, k=.5):
    s = 0; a = 1; t = 0; M = np.array([[.36, .48, -.80], [-.80, .60, 0], [.48, .64, .60]])
    for i in range(okt): s = s + a * g3((p @ np.linalg.matrix_power(M, i)) * f + 17.3 * i + 40, toh + i); t += a * a; a *= k; f *= 2.03
    return s / np.sqrt(t)

def simge(): dunya(512, 3, (-.42, .40, .82), 'ui_earth', .955)
def dunya(N=1024, SS_=2, yon=(-.76, .40, .60), ad='dunya', R=.905):
    W = 4096; H = 2048; im = Image.new('L', (W, H), 0); d = ImageDraw.Draw(im); T = lambda P: [((x + 180) / 360 * W, (90 - y) / 180 * H) for x, y in P]
    for P in KARA.values(): d.polygon(T(P), fill=255)
    d.rectangle([0, (90 + 71) / 180 * H, W, H], fill=255)
    for P in SU.values(): d.polygon(T(P), fill=0)
    k = np.asarray(im) > 127; uz = np.clip((nd.distance_transform_edt(k) - nd.distance_transform_edt(~k)) * 360 / W, -8, 8).astype(np.float32)      # kıyıya uzaklık (derece)
    M = N * SS_; c = (np.arange(M) + .5) / M * 2 - 1; X, Y = np.meshgrid(c / R, -c / R); r2 = X * X + Y * Y; ic = r2 < 1; Z = np.sqrt(np.clip(1 - r2, 0, 1)); b0, l0 = np.radians(21), np.radians(33); eg = np.radians(-14)
    Xr, Yr = X * np.cos(eg) - Y * np.sin(eg), X * np.sin(eg) + Y * np.cos(eg); sx = Xr; sy = Yr * np.cos(b0) + Z * np.sin(b0); sz = Z * np.cos(b0) - Yr * np.sin(b0); la = np.degrees(np.arcsin(np.clip(sy, -1, 1))); lo = np.degrees(np.arctan2(sx, sz) + l0); lo = (lo + 180) % 360 - 180; p = np.stack([np.cos(np.radians(la)) * np.cos(np.radians(lo)), np.cos(np.radians(la)) * np.sin(np.radians(lo)), sy], -1)
    e = nd.map_coordinates(uz, [((90 - la) / 180 * H).ravel(), ((lo + 180) / 360 * W).ravel()], order=1, mode='nearest').reshape(M, M); e = e + .42 * fbm(p, 26, 5, 3, .62); kara = ss(-.05, .07, e)
    n1, n2, n3 = fbm(p, 7, 5, 21), fbm(p, 22, 5, 31, .6), fbm(p, 4, 4, 41); rgb = lambda s: np.array([int(s[i:i + 2], 16) / 255 for i in (0, 2, 4)]) ** 2.2; bl = lambda x0, x1, y0, y1, t=6: ss(x0 - t, x0 + t, lo + 5 * n1) * ss(x1 + t, x1 - t, lo + 5 * n1) * ss(y0 - t, y0 + t, la + 3 * n1) * ss(y1 + t, y1 - t, la + 3 * n1)
    col = lambda s: rgb(s)[None, None]; q = lambda m: np.clip(m, 0, 1)[..., None]
    K = mix(col('4a5a2c'), col('6d6a3c'), q(.5 + .4 * n1)); K = mix(K, col('2f4a22'), q(ss(12, 2, np.abs(la - 1)) * (.85 + .3 * n1))); K = mix(K, col('8a7a48'), q(ss(5, 1.5, np.abs(la + 24 + 2 * n1)) * .7 + bl(14, 26, -30, -18, 4) * .8)); K = mix(K, col('8d7c4a'), q(ss(4, 1, np.abs(la - 13 - n1)) * .7 * (lo < 50)))
    col_ = mix(col('c9a26a'), col('e0c495'), q(.5 + .45 * n2 + .3 * n3)); col_ = mix(col_, col('9a6f45'), q(ss(.6, 1.6, n1 + .5 * n2) * .7)); col = lambda s: rgb(s)[None, None]; col2 = np.maximum(bl(-20, 36, 15.5, 31, 1.6), np.maximum(bl(33, 60, 13, 32, 2.), bl(50, 72, 24, 35, 3) * .85)); K = mix(K, col_, q(col2)); K = mix(K, mix(col('a08a5c'), col('b8a274'), q(.5 + .4 * n2)), q(bl(50, 110, 36, 47, 4) * .85)); K = mix(K, col('7d6f45'), q(bl(26, 48, 36, 41, 2) * .55)); K = mix(K, col('4a5f2e'), q(bl(-10, 45, 43, 56, 3) * .7)); K = mix(K, col('2e4226'), q(ss(54, 60, la + 2 * n1) * .85)); K = mix(K, col('7a7048'), q(bl(70, 84, 12, 28, 3) * .55)); K = mix(K, col('2d4a24'), q(bl(92, 125, -10, 26, 4) * .8)); K = K * (1 + .16 * n2)[..., None]
    kar = np.maximum(ss(61, 70, la + 3 * n1), np.maximum(ss(-66, -69, la), bl(74, 102, 28, 37, 2.5) * ss(-.3, .6, n2))); kar = np.maximum(kar, bl(5, 14, 45.5, 47.5, .8) * ss(0, .8, n2)); kar = np.maximum(kar, (lo > -75) * (lo < -15) * (la > 59) * 1.); K = mix(K, np.array([.80, .84, .88])[None, None], q(kar))
    sig = ss(-1.6, 0, e); D = mix(np.array([.004, .018, .062])[None, None], np.array([.008, .070, .120])[None, None], q(sig ** 2 * .9 + .10 * n3)); buz = q(ss(72, 78, la + 3 * n1) + ss(-60, -66, la - 2 * n1)); D = mix(D, np.array([.72, .78, .84])[None, None], buz)
    A = D * (1 - kara[..., None]) + K * kara[..., None]
    # bulut: akışla bükülmüş gürültü + fırtına girdapları
    pw = p.copy(); r = np.random.default_rng(12); gird = [(-28, 47, .30, 1), (-14, 57, .24, 1), (8, -47, .30, -1), (46, -49, .32, -1), (84, -45, .28, -1), (-20, -40, .26, -1), (68, 13, .12, 1), (62, 59, .24, 1), (112, 43, .22, 1), (75, -17, .13, -1)]; yog = np.zeros((M, M))
    for lo_, la_, yr, yn in gird:
        cc = np.array([np.cos(np.radians(la_)) * np.cos(np.radians(lo_)), np.cos(np.radians(la_)) * np.sin(np.radians(lo_)), np.sin(np.radians(la_))]); dd = np.linalg.norm(p - cc, axis=-1); a = yn * 2.9 * np.exp(-(dd / yr) ** 1.3 * 1.7); ca, sa = np.cos(a)[..., None], np.sin(a)[..., None]; v = pw - cc; pw = cc + v * ca + np.cross(np.broadcast_to(cc, v.shape), v) * sa + cc * (v @ cc)[..., None] * (1 - ca); yog = np.maximum(yog, np.exp(-(dd / yr) ** 2 * 1.4))
    w = np.stack([fbm(pw, 5, 4, 61), fbm(pw, 5, 4, 71), fbm(pw, 5, 4, 81)], -1); s = pw * [1, 1, 2.1] + .055 * w; b1, b2, b3 = fbm(s, 6, 6, 91, .58), fbm(s, 20, 5, 101, .62), fbm(pw + .02 * w, 60, 4, 111, .6)
    kus = .85 * np.exp(-((la - 4 - 3 * n3) / 7) ** 2) + .75 * np.exp(-((np.abs(la) - 52) / 13) ** 2) - .55 * np.exp(-((np.abs(la) - 23) / 8) ** 2) - 1.5 * col2 * (la < 36) + 1.3 * yog - .25 * bl(24, 46, 33, 43, 4); B = ss(.25, 1.75, b1 * .80 + .55 * b2 + .28 * b3 + kus); ince = ss(-.2, 1.4, b1 + .5 * b2 + .5 * kus) * .22; ipucu = .5 + .5 * np.tanh(1.2 * (b2 + .6 * b3)); B = np.clip(B + ince, 0, 1)
    # ışık: koşudaki güneşle aynı yön (soldan, yukarıdan, biraz arkadan)
    L = np.array(yon); L = L / np.linalg.norm(L); Nn = np.stack([X, Y, Z], -1); nl = Nn @ L; g = np.gradient(B); kab = np.clip((g[1] * -L[0] - g[0] * -L[1]) * M / 1024 * 22, -.35, .35); isik = ss(-.10, .22, nl) * np.clip(nl * .92 + .10, 0, 1); gol = np.roll(np.roll(B, -int(M * .003), 1), -int(M * .0015), 0) * 0 + nd.shift(B, (M * .0020, M * .0035), order=1)
    H_ = (Nn * 0 + L + [0, 0, 1]); H_ = H_ / np.linalg.norm(H_, axis=-1, keepdims=True); parla = np.clip((Nn * H_).sum(-1), 0, 1) ** 60 * .42 * (1 - kara) * (1 - buz[..., 0]); y = A * (1 - .45 * np.clip(gol - B, 0, 1))[..., None] + (parla * np.clip(nl, 0, 1) * 1.)[..., None] * np.array([1., .93, .80]); y = mix(y, np.array([.90, .93, .97])[None, None] * (.80 + .20 * ipucu + kab)[..., None], (B * .97)[..., None]); y = y * (isik * 1.45)[..., None]
    alaca = np.exp(-((nl - .07) / .10) ** 2); y = y * (1 + alaca[..., None] * (np.array([1.25, .92, .70]) - 1)); fr = (1 - Z); hava = np.array([.20, .44, 1.0]); y = y + hava * (.045 * isik + .62 * fr ** 2.6 * ss(-.18, .35, nl))[..., None]; y = y + np.array([.0003, .0005, .0012]) * ic[..., None]
    # kenardaki ince hava
    rr = np.sqrt(r2); n2_ = np.stack([X, Y], -1) / np.maximum(rr, 1e-6)[..., None]; ka = ss(-.35, .45, n2_ @ L[:2] + .15); hale = np.exp(-np.maximum(rr - 1, 0) / .016) * .85 + np.exp(-np.maximum(rr - 1, 0) / .05) * .10; dis = hava * (hale * ka * .9)[..., None]; ken = ss(1.0015, .9985, rr); y = y * ken[..., None] + dis * (1 - ken)[..., None]; a = np.maximum(ken, np.clip(hale * ka, 0, 1) * ss(1.0 / R, .93 / R, rr))
    y = y * ss(1.0 / R, .95 / R, rr)[..., None]; g_ = np.clip(y * 1.15, 0, None); g_ = g_ * (2.51 * g_ * .6 + .03) / (g_ * (2.43 * g_ * .36 + .59 * .6) + .14) if False else 1 - np.exp(-g_ * 1.35); o = np.dstack([np.clip(g_, 0, 1) ** (1 / 2.2), a]); o = (o * 255 + .5).astype(np.uint8); Image.fromarray(o, 'RGBA').resize((N, N), Image.LANCZOS).save(f'{C}/{ad}.png'); s_ = Image.new('RGB', (N, N), (3, 3, 5)); q_ = Image.open(f'{C}/{ad}.png'); s_.paste(q_, (0, 0), q_); s_.save(f'{C}/{ad}_sina.png'); print('>> dunya', o.shape)
for n in NE: globals()[n]()
