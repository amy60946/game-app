"""Kutlama parçaları (Resources/Games/kt_*), gerçekçi görünüm. Sahne UI/Party*.cs'te bu parçalardan kurulur: adlar ve kadrajlar art/ui_ada/kutlama.py ile aynı.
Boyanan parçalar (cam içi, baloncuk, pusula yüzü): python -B art/gercekci/arayuz/kutlama.py --boya <çıktı>   (PIL)
Blender parçaları:  ORN=96 bash art/gercekci/model/bl.sh art/gercekci/arayuz/kutlama.py <çıktı> [ad…]   (pusula, <çıktı>/yuz.png'yi kullanır)
Oyuna: python -B art/gercekci/arayuz/kutlama.py --kur <çıktı>"""
import sys, os, math, numpy as np
YER = os.path.dirname(os.path.abspath(__file__)); KOK = os.path.abspath(YER + '/../../..'); RES = KOK + '/Assets/_Pofi/Resources'; sys.path.insert(0, YER)
BOY = dict(cerceve=(768, 768), yildiz=(256, 256), can=(512, 512), tokmak=(128, 192), pusula=(768, 768), ibre=(128, 512), pusula_kapak=(768, 768), rozet=(768, 768), ip=(64, 256), kon_kabuk=(96, 96), kon_tac=(96, 96), kon_serit=(96, 144),
           cam_deniz=(512, 512), cam_gun=(512, 512), cam_gece=(512, 512), balon=(768, 768), **{f'kapak{i}': (512, 512) for i in range(6)})


# ====================================================== boyanan parçalar
def boyalar(cik):
    from PIL import Image, ImageFilter
    ag = lambda n: np.meshgrid((np.arange(n) + .5) / n * 2 - 1, -((np.arange(n) + .5) / n * 2 - 1)); yaz = lambda ad, A: Image.fromarray((np.clip(A, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{cik}/{ad}.png')
    ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
    def gur(n, us, boy, toh):
        f = np.fft.rfft2(np.random.default_rng(toh).standard_normal((n, n))); fy, fx = np.fft.fftfreq(n)[:, None] * boy, np.fft.rfftfreq(n)[None] * boy; q = np.fft.irfft2(f / (1 + (fx ** 2 + fy ** 2) * 6) ** us, s=(n, n)); return np.clip(.5 + (q - q.mean()) / (q.std() * 5), 0, 1)
    gok = np.asarray(Image.open(RES + '/Nature/sky_day.png').convert('RGB')).astype(np.float32) / 255
    def bak(d, bul=0):      # gök resminden (ufuk üstü yarım küre) yön örneği
        h, w = gok.shape[:2]; u = np.mod(np.arctan2(d[..., 0], d[..., 2]) / (2 * math.pi), 1); v = np.clip(1 - np.arcsin(np.clip(np.abs(d[..., 1]), 0, 1)) / (math.pi / 2), 0, .995); g = gok if not bul else np.asarray(Image.fromarray((gok * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(bul))) / 255.
        return g[(v * (h - 1)).astype(int), (u * (w - 1)).astype(int)]
    # --- pusula yüzü: eskimiş kâğıda basılı rüzgâr gülü
    n = 1024; X, Y = ag(n); r = np.hypot(X, Y); a = np.arctan2(X, Y); g1, g2, g3 = gur(n, 1.6, 300, 1), gur(n, .8, 6, 2), gur(n, 1.3, 40, 3); C = np.array([.90, .82, .66]) * (1 + (g2 - .5)[..., None] * .10); C = C * (1 - (ss(.45, .95, r + (g1 - .5) * .5) * .34)[..., None] * np.array([.55, .85, 1.2])) * (1 - (ss(.62, .80, g3) * .14)[..., None] * np.array([.6, .9, 1.2]))
    def bas(M_, renk, k=.92): nonlocal C; M_ = np.clip(M_ * k * (1 - .35 * ss(.52, .80, g2) - .25 * ss(.6, .9, g3)), 0, 1)[..., None]; C = C * (1 - M_) + np.array(renk) * M_
    dol = lambda d, y=.004: ss(y, -y, d); kah, laci, kir = (.20, .12, .06), (.07, .20, .30), (.55, .16, .08)
    for R_, k in ((.885, .006), (.845, .003), (.735, .003), (.40, .004), (.375, .0025)): bas(dol(np.abs(r - R_) - k), kah)
    for i in range(72): q = np.angle(np.exp(1j * (a - math.radians(i * 5)))); u = .765 if i % 2 else .735; bas(dol(np.maximum(np.abs(q) * r - (.0065 if i % 2 == 0 else .0035), np.maximum(u - r, r - .845))), kah)
    for kat, (R_, w, say, of, r1, r2) in enumerate(((.46, .055, 8, 22.5, kah, (.62, .48, .30)), (.60, .085, 4, 45, kir, (.78, .56, .42)), (.72, .105, 4, 0, laci, (.50, .62, .66)))):
        for i in range(say):
            t = math.radians(i * 360 / say + of); x, y = X * math.cos(t) - Y * math.sin(t), X * math.sin(t) + Y * math.cos(t); b = w * 1.0; yan = np.where(y < b, y, (R_ - y) * b / (R_ - b)) ; ic = np.maximum(np.abs(x) - yan * w / b, -y); bas(dol(np.maximum(ic, -x)), r1); bas(dol(np.maximum(ic, x)), r2); bas(dol(np.abs(ic) - .0025), kah)
    yaz('yuz', C)
    # --- lomboz camının arkası: denizin altı, gün batımı, yıldızlı gece (portre önünde duracağı için yumuşak, ortası aydınlık)
    n = 512; X, Y = ag(n); r = np.hypot(X, Y); yuv = np.clip((.995 - r) * n / 2, 0, 1)
    def cam(C):      # içbükey kenar gölgesi, camda ince gök yansıması, iki parıltı
        C = C * (1 - .55 * ss(.62, 1.0, r) ** 1.4)[..., None]; y = np.array([.80, .90, .98]) * (.35 + .65 * ss(-.6, .9, Y))[..., None]; f = (.02 + .42 * np.clip(r, 0, 1) ** 9)[..., None]; C = C * (1 - f) + y * f
        p = np.exp(-((np.hypot(X + .02, Y + .02) - .86) / .022) ** 2) * ss(.62, .25, np.abs(np.angle(np.exp(1j * (np.arctan2(Y, X) - 2.35))))) * .75; C = C + p[..., None] * (1 - C); return np.dstack([C, yuv])
    d1, d2 = gur(n, 1.7, 120, 7), gur(n, 1.2, 30, 8); u = np.clip((Y + 1) / 2, 0, 1)[..., None]; C = np.array([.01, .16, .22]) * (1 - u) + np.array([.10, .62, .68]) * u; isik = np.exp(-(X ** 2 + (Y - 1.0) ** 2) / .7)
    ang = np.arctan2(X + .05, 1.5 - Y); hz = np.interp(ang, np.linspace(-1.2, 1.2, 400), np.convolve(np.random.default_rng(5).random(400), np.hanning(16) / 8, 'same')); hz = ss(.45, .72, hz) * ss(-1.0, .9, Y); C = C + (isik[..., None] * np.array([.55, .85, .72]) * .75) + (hz * .30)[..., None] * np.array([.55, .95, .88]); C = C + np.exp(-(r / .62) ** 2)[..., None] * np.array([.18, .26, .22])
    k_ = ss(-.52, -.98, Y - .16 * np.sin(X * 3.1 + 1) - .10 * (d1 - .5) * 2)[..., None]; C = C * (1 - k_) + np.array([.02, .20, .24]) * (.7 + .8 * d2[..., None]) * k_
    rr = np.random.default_rng(12)
    for x, y, b in np.c_[rr.uniform(-.8, .8, 26), rr.uniform(-.8, .85, 26), rr.uniform(.010, .040, 26)]:
        if math.hypot(x, y) < .34: continue
        d = np.hypot(X - x, Y - y) / b; C = C + (np.exp(-((d - .90) / .13) ** 2) * (.35 + .4 * (Y > y)) + np.exp(-(np.hypot(X - x + b * .38, Y - y - b * .42) / (b * .20)) ** 2) * .9)[..., None] * (1 - np.clip(C, 0, 1)) * .8
    yaz('cam_deniz', cam(np.clip(C, 0, 1)))
    def sahne(ust, orta, uf, gunes, renk, su, buld, uh=-.22):
        t = np.clip((Y - uh) / 1.2, 0, 1)[..., None]; C = np.where(t < .35, np.array(uf) + (np.array(orta) - uf) * ss(0, .35, t), np.array(orta) + (np.array(ust) - orta) * ss(.35, 1, t)); gd = np.hypot(X - gunes[0], Y - gunes[1]); C = C + (np.exp(-(gd / .55) ** 1.4)[..., None] * np.array(renk) * .55)
        bw = np.fft.irfft2(np.fft.rfft2(np.random.default_rng(31).standard_normal((n, n))) / (1 + ((np.fft.fftfreq(n)[:, None] * 34) ** 2 + (np.fft.rfftfreq(n)[None] * 190) ** 2) * 6) ** 1.35, s=(n, n)); bw = bw / bw.std(); bl = (ss(.25, 1.7, bw) * ss(uh + .02, uh + .30, Y) * ss(1.1, .5, Y))[..., None] * buld
        alt = np.clip(bw - np.roll(bw, 5, 0), -1, 1)[..., None]; bc = np.array(uf) * .55 + np.array(renk) * .50 + alt * np.array(renk) * .55; bc = bc * (1 - .45 * t) + np.array(ust) * .45 * t; C = C * (1 - bl) + bc * bl
        dz = Y < uh; z = 1 / np.clip(uh - Y, .012, 2); al = lambda q, k, m_: q[np.mod((z * k * 1.0).astype(int), n), np.mod((X * z * k * m_).astype(int), n)]; bul = lambda q, w: (q + np.roll(q, w, 0) + np.roll(q, -w, 0) + np.roll(q, w, 1) + np.roll(q, -w, 1)) / 5; dal = ((al(gur(n, 1.5, 26, 41), 150, .42) - .5) * 2.6 + (al(gur(n, 1.4, 12, 42), 210, .5) - .5) * 1.5) * ss(.006, .10, uh - Y); dal = bul(bul(dal, 1), 1); S_ = np.array(su) * (.75 + .35 * dal[..., None]) + np.array(uf) * (np.exp(-(uh - Y) * 3.2)[..., None]) * .55; yol = np.exp(-((X - gunes[0]) / (.07 + .34 * np.clip(uh - Y, 0, 1))) ** 2) * ss(-.15, .65, dal); S_ = S_ + yol[..., None] * np.array(renk) * .85; m = ss(uh + .004, uh - .004, Y)[..., None]; return C * (1 - m) + S_ * m
    yaz('cam_gun', cam(np.clip(sahne((.24, .30, .52), (.88, .52, .42), (1.0, .72, .42), (.30, -.10), (1.0, .74, .42), (.30, .17, .22), .75) + np.exp(-(np.hypot(X - .30, Y + .10) / .10) ** 4)[..., None] * np.array([.6, .5, .3]), 0, 1)))
    G = sahne((.015, .025, .085), (.05, .09, .22), (.16, .24, .40), (-.42, .52), (.62, .72, .95), (.02, .045, .10), .35); rr = np.random.default_rng(3)
    for x, y, b, p in np.c_[rr.uniform(-1, 1, 170), rr.uniform(-.15, 1, 170), rr.uniform(.0035, .0085, 170) * (1 + (rr.random(170) > .93) * .9), rr.uniform(.35, 1, 170)]: G = G + (np.exp(-(np.hypot(X - x, Y - y) / b) ** 2) * p)[..., None] * np.array([.95, .97, 1.])
    ay = np.hypot(X + .42, Y - .52); G = G * (1 - ss(.115, .108, ay))[..., None] + (ss(.115, .108, ay) * (.80 + .28 * (d2 - .5) * 2 + .06))[..., None] * np.array([1, .97, .88]); yaz('cam_gece', cam(np.clip(G + np.exp(-(r / .75) ** 2)[..., None] * np.array([.05, .07, .13]), 0, 1)))
    # --- baloncuk: ön ve arka zarda gök yansıması, ince zarın girişim renkleri kenara doğru
    n = 768; X, Y = ag(n); r = np.hypot(X, Y) / .97; z = np.sqrt(np.clip(1 - r * r, 0, 1)); cam_ = np.clip((1 - r) * n * .97 / 2, 0, 1); V = np.array([0, 0, 1.])
    def yans(N): R_ = V - 2 * (N @ V)[..., None] * N; q = bak(R_, 2); u_ = ss(-.10, .10, R_[..., 1] + .02 * np.sin(R_[..., 0] * 9))[..., None]; q = np.array([.20, .50, .50]) * (.55 + .7 * np.abs(R_[..., 1:2])) * (1 - u_) + q * u_; w = np.exp(-(np.linalg.norm(R_ - np.array([-.50, .62, -.60]) / 1.0, axis=-1) / .17) ** 4); return q, w
    on, w1 = yans(np.stack([X / .97, Y / .97, -z], -1)); ar, w2 = yans(np.stack([-X / .97, -Y / .97, -z], -1)); F = .035 + .965 * (1 - z) ** 4.2; zar = 260 + 330 * np.clip(.5 - Y * .42, 0, 1) + 150 * (gur(n, 1.5, 330, 5) - .5) * 2 + 40 * np.sin(X * 5 + Y * 3); faz = 4 * math.pi * 1.33 * zar * np.sqrt(1 - (1 - z ** 2) / 1.77)
    renk = np.stack([.5 - .5 * np.cos(faz / l) for l in (640, 540, 450)], -1); Rn = (on * .62 + ar * .38) * (.35 + 1.25 * renk); al = np.clip(F * 1.25 + .05 + renk.mean(-1) * .16 * r ** 3, 0, .94); par = np.clip(w1 * .95 + w2 * .40, 0, 1); C = Rn * (1 - par[..., None]) + par[..., None]; al = np.maximum(al, par * .95); yaz('balon', np.dstack([np.clip(C * 1.12, 0, 1), al * cam_]))


def kur(cik):
    from PIL import Image
    for ad, (w, h) in BOY.items():
        y = f'{cik}/{ad}.png'
        if not os.path.exists(y): print('yok', ad); continue
        A = np.asarray(Image.open(y).convert('RGBA')).astype(np.float32) / 255; k = A[..., 3:]; P = np.dstack([A[..., :3] * k, k]); ka = [np.asarray(Image.fromarray(P[..., i]).resize((w, h), Image.LANCZOS)) for i in range(4)]; al = np.clip(ka[3], 0, 1); R_ = np.stack([np.clip(q / np.maximum(al, 1e-3), 0, 1) for q in ka[:3]] + [al], -1); R_[al < .004] = 0
        Image.fromarray((R_ * 255 + .5).astype(np.uint8)).save(f'{RES}/Games/kt_{ad}.png', optimize=True)


if '--boya' in sys.argv: boyalar(sys.argv[-1]); sys.exit()
if '--kur' in sys.argv: kur(sys.argv[-1]); sys.exit()
# ====================================================== Blender parçaları (x sağ, z yukarı, −y bakan)
from takim2 import *
import malzeme, parca
TAM = dict(gen=2.0, merkez=(0, 0, 0), yuks=0.)
PR = lambda c=.0: pirinc('cf9f4c', '4a2c10', c)


def cerceve():
    for i in range(12):
        def f(x, y, z, P): r = np.hypot(x, z); a = np.arctan2(x, z); q = np.stack([(np.abs(a) - math.pi / 12) * r + .004, np.abs(r - .765) - .130, np.abs(y) - .085 + .30 * (r - .765) ** 2], -1) + .022; return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - .022 + .006 * gurp(P, (3, 6, 14), 4, i)
        P, lo = izg(.26, .13, .16, .008); P = P + np.array([0, 0, .765]); o = duzel(sdf_ag(f(P[..., 0], P[..., 1], P[..., 2], P).astype(np.float32), .008, (lo[0], lo[1], lo[2] + .765)), 2); ver(ahsap(*(('9a6a3c', '432613'), ('7c4426', '331509'), ('ad8152', '53341b'))[i % 3], 'X', .35, 1.15), o); o.rotation_euler = (0, math.radians(30 * i), 0)
    ark = np.linspace(0, 2 * np.pi, 120, endpoint=False); orgu(np.stack([np.c_[q * np.cos(ark), np.full(120, .02), q * np.sin(ark)] for q in (.60, .92)]), M('koyu', None, Base_Color='1a0f08', Roughness=.9), True); boru(cember(.628, 300, -.085), .050, PR(.25), True, 40); boru(cember(.580, 260, -.05), .020, pirinc('e2b765', '5a3812'), True); boru(cember(.690, 260, -.088), .010, pirinc('e2b765', '5a3812'), True); halatb(cember(.918, 500, -.03), .066, halat(), kapali=True); parca.CV = PR()
    for i in range(12): a = math.radians(i * 30 + 15); parca.civi(.775 * math.sin(a), .775 * math.cos(a), -.082, .030)
    return dict(TAM)


def boyali(renk, koyu, asik='b58a5c'):
    """boyalı tahta: boyanın altından damar belli olur, kenarlarda boya aşınmıştır"""
    def f(a):
        l = a.gur(1., 9, .72, a.yer((26, 26, 2.2))); g = a.gur(2.2, 6); c = a.kar(a.ramp(g, (.30, 0.), (.72, 1.)), koyu, renk); c = a.kar(a.ramp(l, (.34, .45), (.52, 0.)), c, koyu); c = a.kar(a.ramp(a.mat('ADD', a.sivri(), a.mat('MULTIPLY', a.mat('SUBTRACT', a.gur(9, 6), .5), .14)), (.555, 0.), (.60, 1.)), c, asik); c = a.kar(a.ramp(a.oyuk(.12), (.35, .8), (.9, 0.)), c, '0a1c1e')
        return dict(Base_Color=c, Roughness=a.ramp(l, (.3, .55), (.7, .38)), Coat_Weight=.35, Coat_Roughness=.25, Normal=a.kab(l, .28, .012))
    return M('boyali', f)


def _kapak(i):
    c30, s30 = math.cos(math.radians(30.6)), math.sin(math.radians(30.6))
    def f(x, y, z, P):
        k = np.maximum(np.abs(x) * c30 - z * s30, z - .70 * math.cos(math.radians(29.2))) + .010; on = -(.040 + .10 * np.clip(1 - z / .62, 0, 1)); q = np.stack([k, on - y, y - .05], -1) + .016; D = np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - .016
        return np.maximum(D, -(np.hypot((k + .055) , y - on) - .011)) + .005 * gurp(P, (14, 6, 3), 4, i)
    P, lo = izg(.42, .20, .36, .0085); P = P + np.array([0, 0, .32]); o = duzel(sdf_ag(f(P[..., 0], P[..., 1], P[..., 2], P).astype(np.float32), .0085, (lo[0], lo[1], lo[2] + .32)), 2); ver(boyali('1f8f92', '0c4c55') if i % 2 == 0 else boyali('b07a42', '6a3f1c', 'd9b483'), o); parca.CV = PR(); parca.civi(0, .50, -.055, .034); c = bpy.context.selected_objects; h = grup(*[q for q in bpy.data.objects if q.type == 'MESH']); h.rotation_euler = (0, math.radians(60 * i), 0); return dict(TAM)


def yildiz(): parca.deniz_yildizi((0, 0, 0), .93, .10, ('b8431a', 'ef8a45')); return dict(yuks=0., pay=1.03, gun=1.15)


def can():
    p = PR(.10); g = doner([(0, .56), (.16, .555), (.27, .52), (.35, .43), (.395, .28), (.42, .05), (.46, -.18), (.54, -.38), (.68, -.545), (.735, -.62), (.735, -.68), (.70, -.70), (.655, -.66), (.55, -.52), (.42, -.30), (.36, 0), (.30, .38), (0, .46)], p, 180, 260, lambda f, t, r: 1 + .004 * np.sin(f * 3)); t = pirinc('e2b765', '5a3812')
    for z, r, k in ((.325, .392, .015), (.285, .404, .010), (-.235, .490, .013), (-.275, .507, .013), (-.60, .728, .016)): boru(np.c_[cember(r, 220)[:, 0], cember(r, 220)[:, 2], np.full(220, z)], k, t, True)
    halka = tup([(-.11, 0, .54), (-.10, -.0, .68), (0, 0, .74), (.10, 0, .68), (.11, 0, .54)], .045, PR(), 20, None, 60); kur_ = parca.tahta(1.30, .24, .26, ahsap('7c4a2a', '34180a', 'X', .4), (0, 0, .80), 0., .012, 4, .05); parca.CV = PR(); [parca.civi(x, .80, -.14, .032) for x in (-.55, .55)]; [boru(np.c_[np.full(60, x), .165 * np.cos(np.linspace(0, 6.283, 60, endpoint=False)), .80 + .150 * np.sin(np.linspace(0, 6.283, 60, endpoint=False))], .022, PR(), True) for x in (-.36, .36)]
    y = [((.150 if k % 2 == 0 else .066) * math.sin(k * math.pi / 5), (.150 if k % 2 == 0 else .066) * math.cos(k * math.pi / 5)) for k in range(10)]; yl = nesne('y', np.array([(x, -.045, z) for x, z in y] + [(0, -.075, 0)] + [(x, .06, z) for x, z in y]), [(k, (k + 1) % 10, 10) for k in range(10)] + [q for k in range(10) for q in ((k, k + 11, (k + 1) % 10 + 11), (k, (k + 1) % 10 + 11, (k + 1) % 10))]); ver(t, yl); yl.location = (0, -.425, .02); yl.rotation_euler = (math.radians(-9), 0, 0); halatb([(0, 0, .90), (.02, 0, 1.05), (0, 0, 1.24)], .052, halat()); return dict(yuks=.10, pay=1.04)


def tokmak():
    k = kure(6); k.data.shade_smooth(); k.scale = (.30, .30, .30); k.location = (0, 0, -.62); ver(PR(.2), k); tup([(0, 0, .97), (0, 0, .2), (0, 0, -.40)], lambda t: .058 + .022 * t ** 3, PR(), 24); boru(np.c_[cember(.115, 60)[:, 0], cember(.115, 60)[:, 2], np.full(60, -.35)], .028, PR(), True); return dict(gen=2.0, merkez=(0, 0, 0), yuks=0.)


def daire(R_, mat, y, n=160): a = np.linspace(0, 2 * np.pi, n, endpoint=False); o = nesne('d', np.r_[np.c_[R_ * np.cos(a), np.full(n, y), R_ * np.sin(a)], [[0, y, 0]]], [(i, (i + 1) % n, n) for i in range(n)]); return ver(mat, o)
def yatik(o): o.rotation_euler = (math.radians(90), 0, 0); return o


def pusula():
    yatik(doner([(0, -.12), (.80, -.12), (.93, -.08), (.965, .02), (.955, .11), (.915, .155), (.865, .145), (.845, .10), (.835, .01)], PR(.12), 130, 260)); yatik(doner([(.835, .06), (.82, .075), (.805, .06), (.803, .01)], pirinc('e2b765', '5a3812'), 40, 220, None))
    im = bpy.data.images.load(os.path.join(ARG[0], 'yuz.png')); im.colorspace_settings.name = 'sRGB'
    def f(a): v = a.yer((.5 / .83, .5 / .83, .5 / .83)); x, z = a('SeparateXYZ', 0, i0=v), a('SeparateXYZ', 2, i0=v); u = a('CombineXYZ', 0, i0=a.mat('ADD', x, .5), i1=a.mat('ADD', z, .5)); t = a.n.nodes.new('ShaderNodeTexImage'); t.image = im; a.n.links.new(u, t.inputs[0]); return dict(Base_Color=t.outputs[0], Normal=a.kab(a.gur(30, 4), .06, .01))
    daire(.83, M('yuz', f, Roughness=.75), .0); p = PR(); boru(np.array([(0, 0, .95), (0, 0, 1.0)]), .10, p, False, 32); boru(np.c_[.085 * np.cos(np.linspace(0, 6.283, 60, endpoint=False)), np.full(60, 0), 1.035 + .05 * np.sin(np.linspace(0, 6.283, 60, endpoint=False))], .022, p, True); return dict(gen=2.12, merkez=(0, 0, .035), yuks=0.)


def ibre():
    def kol(s, r1, r2):
        for k, r in ((1, r1), (-1, r2)): P = np.array([(0, -.10, 0), (k * .165, 0, s * .10), (0, 0, s * .95), (0, -.035, s * .90)]); o = nesne('i', np.r_[P, P * [1, 0, 1] + [0, .03, 0]], [(0, 1, 2, 3), (4, 5, 6, 7), (1, 2, 6, 5), (0, 1, 5, 4)]); ver(M('igne', lambda a, r=r: dict(Base_Color=a.kar(a.ramp(a.sivri(), (.55, 0.), (.68, .8)), a.kar(a.ramp(a.gur(7, 6), (.35, 0.), (.75, .5)), r, '1c120c'), 'cfc4ae')), Roughness=.32, Metallic=.15, Coat_Weight=.8, Coat_Roughness=.12), o); duzenle(o, 'BEVEL', width=.007, segments=3)
    kol(1, 'c8321e', '8c1d10'); kol(-1, 'e9dfc8', 'b9ab8c'); k = kure(5); k.data.shade_smooth(); k.scale = (.10, .07, .10); k.location = (0, -.11, 0); ver(PR(), k); boru(cember(.115, 80, -.085), .020, pirinc('e2b765', '5a3812'), True); return dict(TAM)


def pusula_kapak():
    yatik(doner([(0, .27), (.35, .255), (.62, .205), (.76, .155), (.815, .125), (.845, .135), (.865, .175), (.90, .185), (.945, .16), (.970, .08), (.965, -.02), (.90, -.06), (0, -.06)], PR(.10), 160, 280)); t = pirinc('eac07a', '5a3812'); h = lambda x, z: -(.262 - .235 * (x * x + z * z) ** 1.15)
    y = [((.30 if k % 2 == 0 else .125) * math.sin(k * math.pi / 5), .17 + (.30 if k % 2 == 0 else .125) * math.cos(k * math.pi / 5)) for k in range(10)]; o = nesne('y', np.array([(x, h(x, z) - .012, z) for x, z in y] + [(0, h(0, .17) - .062, .17)] + [(x, h(x, z) + .04, z) for x, z in y]), [(k, (k + 1) % 10, 10) for k in range(10)] + [q for k in range(10) for q in ((k, k + 11, (k + 1) % 10 + 11), (k, (k + 1) % 10 + 11, (k + 1) % 10))]); ver(t, o)
    for j in range(3): x = np.linspace(-.46 + .08 * j, .46 - .08 * j, 120); z = -.24 - .125 * j + .036 * np.sin(x * 14 + j); tup(np.c_[x, h(x, z) - .004, z][::6], lambda t: .020 * np.sin(np.pi * np.clip(t * .96 + .02, 0, 1)) ** .35, t, 14, None, 160)
    halatb(np.c_[cember(.735, 400)[:, 0], np.full(400, -.170), cember(.735, 400)[:, 2]], .022, t, kapali=True); parca.CV = t; [parca.civi(.79 * math.sin(q), .79 * math.cos(q), -.135, .017) for q in np.linspace(0, 2 * np.pi, 24, endpoint=False)]; return dict(TAM)


def rozet():
    kb = lambda a: .82 + .020 * np.sin(a * 5 + 1) + .014 * np.sin(a * 11) + .008 * np.sin(a * 23 + 2); m0 = np.array([.05, 0, -.13])
    def halk(a):
        y = a.yer(); w = a('VectorMath', 0, i0=y, i1=a('VectorMath', 0, operation='SCALE', i0=a('TexNoise', 1, Vector=y, Scale=1.6, Detail=3.), Scale=.16)); x, z = a('SeparateXYZ', 0, i0=w), a('SeparateXYZ', 2, i0=w); r = a.mat('SQRT', a.mat('ADD', a.mat('POWER', a.mat('SUBTRACT', x, .13), 2.), a.mat('POWER', a.mat('ADD', z, .05), 2.))); h = a.mat('FRACT', a.mat('ADD', a.mat('MULTIPLY', r, 17.), a.mat('MULTIPLY', a.gur(4, 3), .8))); lf = a.gur(70, 4, .7)
        c = a.kar(a.ramp(h, (.0, 0.), (.72, .30), (.96, 1.), (1., 0.)), 'dcb984', '9a6a3a'); c = a.kar(a.ramp(r, (.12, .55), (.55, 0.), (.72, .0), (.80, .45)), c, 'a5713e'); c = a.kar(a.ramp(lf, (.35, .4), (.6, 0.)), c, '6b4522'); c = a.kar(a.ramp(a.gur(2.4, 6), (.55, 0.), (.8, .35)), c, '8a5a30'); return dict(Base_Color=c, Normal=a.kab(h, .10, .01, a.kab(lf, .18, .006)))
    say_ = 260; a = np.linspace(0, 2 * np.pi, say_, endpoint=False); R_ = kb(a)
    def cevre(q, y): return np.c_[q * R_ * np.sin(a), np.full(say_, y), q * R_ * np.cos(a)] + m0 * [0, 1, 1]
    H = [cevre(1e-3, -.115), cevre(.45, -.115), cevre(.80, -.113), cevre(.892, -.108), cevre(.905, -.095)]; yz = orgu(np.stack(H), M('kesit', halk, Roughness=.55, Coat_Weight=.25, Coat_Roughness=.3), True); r_ = np.random.default_rng(4); cat = fbm(np.c_[np.cos(a) * 9, np.sin(a) * 9, np.zeros(say_)], 4, 3)
    K = [cevre(q, y) for q, y in ((.895, -.09), (.905, -.112), (.94, -.125), (.985, -.10), (1.01, -.03), (1.0, .06))]; kab = orgu(np.stack(K), M('kabuk', lambda n: dict(Base_Color=n.kar(n.ramp(n.gur(9, 8, .7), (.35, 0.), (.68, 1.)), '2c1a0f', '7d5a3a'), Normal=n.kab(n.gur(11, 8, .7), .9, .05)), Roughness=.9), True); duzenle(kab, 'SUBSURF', levels=2, render_levels=2)
    p = PR(); t = pirinc('dcae5c', '4f3010')
    for s in (-1, 1):
        dal = [(s * .545 * math.cos(q), -.135, .545 * math.sin(q) + m0[2]) for q in np.radians(np.linspace(-82, 72, 12))]; tup(dal, lambda t_: .016 * (1 - .6 * t_), t, 12, None, 80)
        for i in range(9):
            q = math.radians(-74 + i * 17.5)
            for yon in (-1, 1): e = np.array([s * -math.sin(q), 0, math.cos(q)]) * .82 + np.array([s * math.cos(q), 0, math.sin(q)]) * yon * .56; o = np.array([s * .545 * math.cos(q), -.140, .545 * math.sin(q) + m0[2]]); b = .175 * (1 - .035 * i); yaprakla([o, o + e * b * .5 + [0, -.028, 0], o + e * b + [0, -.004, 0]], lambda t_: .040 * np.sin(np.pi * np.clip(t_ * .93 + .05, 0, 1)) ** .8, p, .008, .30)
    boru(np.c_[.075 * np.cos(np.linspace(0, 6.283, 80, endpoint=False)), np.full(80, -.02), .845 + .085 * np.sin(np.linspace(0, 6.283, 80, endpoint=False))], .024, p, True); tup([(0, -.02, .775), (0, -.03, .70), (0, -.04, .62)], .034, p, 20, None, 20); parca.CV = p; parca.civi(0, .635, -.13, .045); return dict(TAM)


def ip(): z = np.linspace(-1.461, 1.461, 300); halatb(np.c_[z * 0, z * 0, z], .1052, halat(), 2.922 / 4 / (2 * .1052)); return dict(TAM)
def kon_kabuk():
    q = np.linspace(-1, 1, 200)[None]; t = np.linspace(.04, 1, 90)[:, None]; a = q * 1.02; dis = 1 - .10 * np.abs(q) ** 2 + .025 * np.cos(a * 18); R_ = 1.62 * t * dis; rib = np.cos(a * 18); P = np.stack([R_ * np.sin(a * .72), -(.34 * np.sin(np.clip(t * 1.5, 0, 1.9)) * (1 - .55 * q ** 2) + .035 * rib * t + .012 * np.sin(t * 46)), R_ * np.cos(a * .72) - .82], -1); o = orgu(P, M('kbk', lambda a_: dict(Base_Color=a_.kar(a_.ramp(a_.gur(3, 6), (.35, 0.), (.7, 1.)), 'fffaf4', 'e6d3c4'), Normal=a_.kab(a_.gur(20, 5), .12, .01)), Roughness=.4, Coat_Weight=.4), False); duzenle(o, 'SOLIDIFY', thickness=.03); k = kure(4); k.data.shade_smooth(); k.scale = (.24, .10, .10); k.location = (0, .0, -.80); ver(et('f3e4d6', 'c9ae98', .45, .05, .3), k); return dict(yuks=.05, pay=1.04, gun=.78)
def kon_tac():
    t = np.linspace(0, 1, 60)[:, None]; q = np.linspace(-1, 1, 41)[None]; w = .62 * np.sin(np.pi * np.clip(t * .90 + .055, 0, 1)) ** .62; P = np.stack([w * q, -(.24 * np.sin(np.pi * t) - .22 * q ** 2 - .035 * np.exp(-(q / .08) ** 2)) - .02 * np.sin(q * 16) * t, (t - .5) * 1.9 - .10 * np.exp(-(q / .22) ** 2) * t ** 8], -1); o = orgu(P, M('tac', lambda a_: dict(Base_Color=a_.kar(a_.ramp(a_.gur(2.4, 6), (.35, 0.), (.7, 1.)), 'ffffff', 'eeddd8'), Normal=a_.kab(a_.gur(26, 4), .10, .01)), Roughness=.55, Subsurface_Weight=.3, Sheen_Weight=.3), False); duzenle(o, 'SOLIDIFY', thickness=.012); return dict(yuks=.05, pay=1.04, gun=.78)
def kon_serit():
    t = np.linspace(-1, 1, 160)[:, None]; q = np.linspace(-1, 1, 9)[None]; P = np.stack([.33 * np.sin(t * 5.2) + 0 * q, .33 * np.cos(t * 5.2) + .10 * q, t * .92 + .15 * q], -1); o = orgu(P, M('srt', None, Base_Color='ffffff', Roughness=.28, Sheen_Weight=.5, Coat_Weight=.5, Coat_Roughness=.2), False); duzenle(o, 'SOLIDIFY', thickness=.006); o.rotation_euler = (0, math.radians(-14), 0); return dict(yuks=.05, pay=1.03, gun=.50)


EN = dict(cerceve=cerceve, yildiz=yildiz, can=can, tokmak=tokmak, pusula=pusula, ibre=ibre, pusula_kapak=pusula_kapak, rozet=rozet, ip=ip, kon_kabuk=kon_kabuk, kon_tac=kon_tac, kon_serit=kon_serit, **{f'kapak{i}': (lambda i=i: _kapak(i)) for i in range(6)})
for ad in ARG[1:] or EN:
    temiz(); parca.CV = pirinc('b98a45', '3f260c'); k = EN[ad]() or {}
    if 'gen' not in k: k = {**k, **cercevele(k.get('yuks', .1), k.get('pay', 1.05))}
    isik(k.get('gun', 1.0)); malzeme.BAKIS = ('Standard', 'None'); W, H = BOY[ad]; ol = 2 if W < 200 else 1.5 if W < 520 else 1.25; foto(os.path.join(ARG[0], ad + '.png'), int(W * ol), int(H * ol), k['gen'], int(os.environ.get('ORN', 96)), k.get('yuks', 0.), 110, k['merkez'], k.get('poz', -.05)); say(ad)
