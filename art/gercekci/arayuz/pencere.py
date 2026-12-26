"""Pencere ve düğme parçaları (26 Aralık 2026): düğmeler, kart, numune kutusu, yuvarlak düğme, kurdele, çubuk, levha, çarpı, kâğıt; malzeme.py'nin gerçek malzemeleriyle.
bl.sh arayuz/pencere.py <çıktı> [ad…]   → <çıktı>/<ad>.png; oyuna kur.py yerleştirir. Süs 9 dilim payının içinde kalır (art/ui_ada/BENIOKU.md)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from oyun import *
import malzeme

# ---------- biçim: yuvarlak köşeli dikdörtgen; ahşap damarı çerçeve boyunca döner
def yd(x, z, a, b, r): qx, qz = np.abs(x) - (a - r), np.abs(z) - (b - r); return np.hypot(np.maximum(qx, 0), np.maximum(qz, 0)) + np.minimum(np.maximum(qx, qz), 0) - r
def cevre(o, a, b, r):
    """'ak' özniteliği: (çevre boyunca yol, y, kenara uzaklık)"""
    n = len(o.data.vertices); v = np.empty(n * 3); o.data.vertices.foreach_get('co', v); v = v.reshape(-1, 3); x, z = v[:, 0], v[:, 2]; cx, cz = a - r, b - r; qx, qz = np.abs(x) - cx, np.abs(z) - cz; ac = np.arctan2(np.maximum(qz, 1e-6), np.maximum(qx, 1e-6)); kose = (qx > 0) & (qz > 0)
    s = np.where(kose, cx + r * (np.pi / 2 - ac), np.where(qz >= qx, np.minimum(np.abs(x), cx), cx + r * np.pi / 2 + (cz - np.minimum(np.abs(z), cz)))); S0 = cx + r * np.pi / 2 + cz; s = np.where(z >= 0, s, 2 * S0 - s) + .22 * x; d = yd(x, z, a, b, r)
    k = o.data.attributes.new('ak', 'FLOAT_VECTOR', 'POINT'); k.data.foreach_set('vector', np.c_[s, v[:, 1], d * 1.6].ravel().astype(np.float32)); return o
def yerak(s, olc=(1, 1, 1), tip='Object', don=(0, 0, 0)):
    if tip != 'Object': return Ag_yer(s, olc, tip, don)
    t = s.n.nodes.new('ShaderNodeAttribute'); t.attribute_name = 'ak'; return s('Mapping', Vector=t.outputs['Vector'], Scale=olc, Rotation=don)
Ag_yer = malzeme.Ag.yer
def ince(acik='a06f42', koyu='6b4327', eks='X', cila=.45, olc=1.):
    """cilalı ince damarlı ahşap: uzun yumuşak ton, ince gözenek, kenarda aşınma (kalın çizgili damar küçük parçada zebra gibi duruyordu)"""
    def f(a):
        s = dict(X=(.35, 5, 5), Z=(5, 5, .35))[eks]; k = lambda q, w: a.yer(tuple(v * olc * (q if v > 1 else w) for v in s)); g = a.gur(1., 5, .55, k(1.3, 1.), .5); i = a.gur(1., 7, .70, k(9., 1.6)); p = a.gur(1., 3, .6, k(26., 5.))
        c = a.kar(a.ramp(g, (.30, 0.), (.72, 1.)), koyu, acik); c = a.kar(a.ramp(i, (.38, .42), (.56, 0.)), c, koyu, 'MULTIPLY'); c = a.kar(a.ramp(p, (.33, .55), (.42, 0.)), c, '3a2212', 'MULTIPLY'); c = a.kar(a.ramp(a.sivri(), (.52, 0.), (.62, .45)), c, 'e2bd86'); c = a.kar(a.ramp(a.oyuk(.22), (.35, .80), (.9, 0.)), c, '1f1209')
        return dict(Base_Color=c, Roughness=a.ramp(i, (.3, .58), (.7, .42)), Coat_Weight=cila, Coat_Roughness=.22, Normal=a.kab(p, .22, .010, a.kab(i, .20, .02)))
    return M('ince', f)
def ahsap_ak(*k, **q):
    malzeme.Ag.yer = yerak
    try: return ince(*k, **q)
    finally: malzeme.Ag.yer = Ag_yer
def cerceve(a, b, r, en, mat, kal=.12, bev=.05, y=0., kubbe=.02, h=.012):
    X, l, x, z, h = duz(a + .06, b + .06, .24, h); o = kabart(np.abs(yd(x, z, a - en / 2, b - en / 2, r - en / 2)) - en / 2, X, l, h, mat, kal, bev, y, kubbe); return cevre(o, a - en / 2, b - en / 2, max(r - en / 2, .02))
def levha(a, b, r, mat, kal=.05, bev=.04, y=.03, kubbe=.0, h=.012): X, l, x, z, h = duz(a + .06, b + .06, .24, h); return kabart(yd(x, z, a, b, r), X, l, h, mat, kal, bev, y, kubbe)
def bombe(a, b, r, mat, kal=.05, bev=.05, y=.03, kubbe=.16, gen=.72, h=.012):
    """ortası şişkin kalın cam: ışık üst kıvrımda uzun bir parlama bırakır"""
    X, l, x, z, hh = duz(a + .06, b + .06, .10 + kal + kubbe, h); d = yd(x, z, a, b, r); H = kubbe * np.sqrt(np.clip(1 - np.abs(x / a) ** (2 + 2.2 * a / b), 0, 1) * np.clip(1 - np.abs(z / b) ** 2.4, 0, 1)); D = d[:, None, :] * np.ones((1, X.shape[1], 1)); u = np.abs(X[..., 1]) - kal + bev - H[:, None, :]; D = D + bev
    o = duzel(sdf_ag(np.minimum(np.maximum(D, u), 0) + np.hypot(np.maximum(D, 0), np.maximum(u, 0)) - bev, hh, l), 3); o.location = (0, y, 0); return ver(mat, o)
def sargi(x, z0=0., n=4, rx=.17, ry=.17, r=.036, dik=True):
    """çerçeveye sarılı ip: dik (yan) kenarda halkalar yatay düzlemde"""
    for i in range(n):
        q = (i - (n - 1) / 2) * r * 2.02; t = np.linspace(0, 2 * np.pi, 48, endpoint=False); e = .012 * np.sin(t * 2 + i); halatb(np.c_[x + rx * np.cos(t), ry * np.sin(t), z0 + q + e] if dik else np.c_[x + q + e, ry * np.sin(t), z0 + rx * np.cos(t)], r, halat(), kapali=True)

MESE = dict(acik='b26f2f', koyu='6d3d18')
CEVIZ = dict(acik='7b451c', koyu='3d1f0c')
def cam(ton, koyu, acik, boy=.8):                                                                # düğme yüzü: denizde yuvarlanmış kalın cam; ışık içine girer, kenarı koyulaşır
    def f(a):
        g = a.gur(1.1, 4); k = a.ramp(a.oyuk(.45), (.45, 1.), (1., 0.)); c = a.kar(a.ramp(g, (.30, .16), (.72, 0.)), ton, koyu); c = a.kar(a.ramp(a('SeparateXYZ', 2, i0=a.yer()), (.05, 0.), (.95, .45)) if 0 else a.ramp(a.mat('MULTIPLY_ADD', a('SeparateXYZ', 2, i0=a.yer()), -.5 / boy, .5), (.30, 0.), (1., .62)), c, acik); c = a.kar(a.ramp(a.mat('MULTIPLY_ADD', a('SeparateXYZ', 2, i0=a.yer()), .5 / boy, .5), (.45, 0.), (1., .55)), c, koyu); return dict(Base_Color=a.kar(a.mat('MULTIPLY', k, .8), c, koyu), Roughness=.30, Coat_Weight=1., Coat_Roughness=.05, Subsurface_Weight=.35, Subsurface_Scale=.25, Subsurface_Radius=tuple(hx(ton) + .08), Normal=a.kab(a.gur(1.6, 2), .10, .06))
    return M('cam', f)
def dugme(ton, koyu, acik):
    cerceve(1.90, .98, .46, .25, ahsap_ak(**MESE), .15, .07, 0., .03); bombe(1.72, .80, .32, cam(ton, koyu, acik))
    for s in (-1, 1): sargi(s * 1.775, 0., 4, .165, .20, .040)
def btn_blue(): dugme('0c7bd2', '063e80', '45b8f2')
def btn_green(): dugme('2f9a12', '0d5208', '86d832')
def btn_orange(): dugme('f07a02', '9a3f00', 'ffbe38')
def btn_pink(): dugme('dd1f58', '800a34', 'ff7aa0')

def kosebent(sx, sz, a, b, L=.36, en=.13):
    """pirinç köşebent: iki kol + perçin"""
    X, l, x, z, h = duz(a + .06, b + .06, .24, .012); u, w = a + .012 - x * sx, b + .012 - z * sz; d = np.maximum(np.maximum(-np.minimum(u, w), np.minimum(u, w) - en), np.maximum(u, w) - L); return kabart(d, X, l, h, pirinc('b98a45', '3f260c', .3), .135, .02, 0.)
def kutucerceve(a, b, en, kal=.10):
    A, B = ince(**MESE), ince(**MESE, eks='Z')
    tahta(2 * a, en, 2 * kal, A, (0, 0, b - en / 2), 0, .014, 1, .03); tahta(2 * a, en, 2 * kal, A, (0, 0, -b + en / 2), 0, .014, 2, .03)
    for s in (-1, 1):                                                              # yan tahta dik: damar da dik
        X, l, x, z, h = duz(en / 2 + .05, b + .05, .24, .014); o = kabart(yd(x, z, en / 2, b - en * .98, .02), X, l, h, B, kal * .94, .03); o.location.x = s * (a - en / 2)
def card():
    a, b = 1.62, 1.95; kutucerceve(a, b, .15); levha(a - .10, b - .10, .03, keten('faeccf', 'f0d9ae', 190.), .02, .015, .05)
    for sx in (-1, 1):
        for sz in (-1, 1): kosebent(sx, sz, a, b, .34, .12); civi(sx * (a - .06), sz * (b - .06), -.15, .034); civi(sx * (a - .27), sz * (b - .055), -.145, .024); civi(sx * (a - .055), sz * (b - .27), -.145, .024)
def field():                                                                      # yazı kutusu: ince ahşap çerçeve, içe gömük pürüzsüz kâğıt
    a, b, r = 1.94, .90, .42; levha(a - .08, b - .08, r - .06, keten('fffaf0', 'f3e6c8', 230.), .02, .015, .05); cerceve(a, b, r, .13, ahsap_ak(**MESE), .13, .055)
def sekme(mat, dikis):                                                              # defter ayracı: solu yuvarlak, sağı sayfaya giren kalın parça, kenarında dikiş
    a, b, r = 1.96, .555, .20; X, l, x, z, h = duz(a + .06, b + .06, .24, .010); d = np.where(x < 0, yd(x, z, a, b, r), np.maximum(np.abs(z) - b, x - a - .3)); kabart(d, X, l, h, mat, .10, .07, 0., .05)
    s, i = [], .115; N = [(x_, -(b - i)) for x_ in np.linspace(a, -a + r, 60)] + [(-a + r + (r - i) * math.cos(q), -b + r + (r - i) * math.sin(q)) for q in np.linspace(-math.pi / 2, -math.pi, 14)] + [(-a + r + (r - i) * math.cos(q), b - r + (r - i) * math.sin(q)) for q in np.linspace(math.pi, math.pi / 2, 14)] + [(x_, b - i) for x_ in np.linspace(-a + r, a, 60)]
    from takim2 import cr; c = cr([(x_, -.115, z_) for x_, z_ in N], 1200); u = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; k = .125
    for j in range(int(u[-1] / k)):
        w = np.linspace(j * k + .022, j * k + .100, 6); q = np.stack([np.interp(w, u, c[:, e]) for e in range(3)], 1); q[:, 1] += .022 * (2 * np.linspace(0, 1, 6) - 1) ** 2 - .014; boru(q, .0135, dikis, n=8)
def tab_on(): sekme(keten('fdf0d2', 'f1dcb0', 210.), M('ip', Base_Color=(.50, .24, .055, 1), Roughness=.6))
def tab_off(): sekme(deri('8a4f28', '54290f'), M('ip', Base_Color=(.86, .68, .38, 1), Roughness=.6))
def slot_case():
    a = b = 1.88; kutucerceve(a, b, .20, .17); levha(a - .12, b - .12, .02, keten('f3e0bb', 'dfc08c', 150.), .02, .015, .12)
    for sx in (-1, 1):
        for sz in (-1, 1): civi(sx * (a - .10), sz * (b - .10), -.19, .045)
def round():
    X, l, x, z, h = duz(1.02, 1.02, .22, .010); o = kabart(np.abs(np.hypot(x, z) - .865) - .115, X, l, h, ahsap_ak(**MESE), .12, .06, 0., .02); cevre(o, .865, .865, .864); halatb(cember(.735, 200, -.05), .045, halat(), kapali=True); X, l, x, z, h = duz(.80, .80, .08, .012); kabart(np.hypot(x, z) - .74, X, l, h, keten('f9e7c4', 'ebcd98', 170.), .02, .015, .05)
def track_dark():
    a, b = 1.92, 1.25; cerceve(a, b, b - .01, .24, ahsap_ak(**CEVIZ), .15, .07, 0., .02); levha(a - .16, b - .16, b - .17, ince('4a2a16', '2a170c'), .02, .015, .13)
def dolu(b, ton, koyu, acik): bombe(1.94, b, b - .005, cam(ton, koyu, acik, b), .08, .08, 0., .20, b)
def fill_blue(): dolu(.655, '0aaad2', '045a7c', '70e4f0')
def fill_orange(): dolu(1.03, 'f88302', 'ac4a00', 'ffca3c')
def gk_nameplate():
    a, b = 1.93, .55; levha(a, b, .12, ince(**CEVIZ), .07, .05, 0.); cerceve(a - .10, b - .10, .07, .035, pirinc('b98a45', '3f260c', .2), .085, .012, 0., 0., .010)
    for s in (-1, 1): civi(s * (a - .27), 0, -.09, .085)
def plank():
    A = ince('c08a4c', '7d4f28', cila=.12); tahta(3.86, 1.52, .18, A, (0, 0, 0), 0, .016, 6, .06); [civi(sx * 1.74, sz * .56, -.12, .05) for sx in (-1, 1) for sz in (-1, 1)]
def close():
    """çarpı: iki parça cilalı kabuk seramiği; kırmızı mühürün üstünde açık renk okunur"""
    X, l, x, z, h = duz(1.0, 1.0, .20, .010); k = .29; u, w = (x + z) / 2 ** .5, (x - z) / 2 ** .5; d = np.minimum(yd(u, w, 1.10, .235, .15), yd(u, w, .235, 1.10, .15)); d2 = np.minimum(yd(u, w, .93, .055, .05), yd(u, w, .055, .93, .05)); kabart(d, X, l, h, seramik('fff0cf', 'ecc98a', .35, .3), .13, .09, 0., .02); kabart(d2, X, l, h, pirinc('c9973f', '5a3510', .2), .185, .03, 0., 0.)

# ---------- kumaş kurdele: gerçek dokuma, katlanan uç, dikişli kenar
def bez(P, mat, kal=.012):
    n, m = P.shape[:2]; o = nesne('bez', P.reshape(-1, 3), np.array([[i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1] for i in range(n - 1) for j in range(m - 1)]), np.stack(np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m), indexing='ij'), -1).reshape(-1, 2)); duzenle(o, 'SOLIDIFY', thickness=kal); o.data.shade_smooth(); return ver(mat, o)
def kumas(ton, koyu, serit=None, tel=120.):
    def f(a):
        x = a('TexWave', 1, Vector=a.yer(), Scale=tel, Distortion=.5, Detail=2., bands_direction='X'); z = a('TexWave', 1, Vector=a.yer(), Scale=tel, Distortion=.5, Detail=2., bands_direction='Z'); w = a.mat('MULTIPLY', x, z); c = a.kar(a.ramp(a.gur(1.4, 7, .6), (.35, 0.), (.70, 1.)), koyu, ton); c = a.kar(a.ramp(w, (.0, .30), (.35, 0.)), c, koyu)
        if serit:
            v = a('SeparateXYZ', 1, i0=a.yer(tip='UV')); k = a.mat('ABSOLUTE', a.mat('SUBTRACT', v, .5)); c = a.kar(a.ramp(k, (.375, 0.), (.385, 1.), (.425, 1.), (.435, 0.)), c, serit)
        return dict(Base_Color=c, Roughness=.62, Sheen_Weight=.35, Coat_Weight=.0, Normal=a.kab(w, .30, .006, a.kab(a.gur(2.4, 5), .16, .05)))
    return M('kumas', f)
def ribbon():
    m = kumas('1b8cc2', '0f6da3', 'bdeade'); t = np.linspace(-1, 1, 260)[:, None]; v = np.linspace(-1, 1, 60)[None]
    bez(np.stack(np.broadcast_arrays(1.44 * t, -.16 - .05 * (1 - t ** 8) + .02 * np.sin(t * 5) + .10 * v ** 2, .14 + .47 * np.sin(v * 1.35) / math.sin(1.35) + .012 * np.sin(t * 4)), -1), m)
    for s in (-1, 1):                                                              # yan uçlar arkada ve aşağıda, ucu çentikli; araları koyu kıvrım
        u = np.linspace(0, 1, 120)[:, None]; x0, x1 = 1.10, 1.95; ucu = .20 * (1 - np.abs(v)) ; xx = x0 + (x1 - ucu - x0) * u; bez(np.stack(np.broadcast_arrays(s * xx, .12 + .05 * np.sin(u * 5.), -.13 + .47 * v + .03 * np.sin(u * 4.4)), -1), kumas('1373a6', '0a4f7c', '9ad6cc'))
        w = np.linspace(0, 1, 30)[:, None]; bez(np.stack(np.broadcast_arrays(s * (1.44 - .34 * w), -.10 + .22 * w, np.where(v < 0, -.33 - .27 * w * 1. + (v + 1) * .27 * w * .0 + (v + 1) * .10, -.33 + v * .10)), -1), kumas('134e78', '0a2b45'))
def gk_ribbon():
    m = kumas('f7f7f7', 'e6e6e6', None, 110.); t = np.linspace(-1, 1, 260)[:, None]; v = np.linspace(-1, 1, 60)[None]; ucu = 1.93 - .22 * (1 - np.abs(v)); bez(np.stack(np.broadcast_arrays(t * ucu, .02 * np.cos(t * 3) , .455 * v + 0 * t), -1), m)
    for s in (-1, 1): boru(np.c_[np.linspace(-1.84, 1.84, 60), np.full(60, -.02), np.full(60, s * .40)], .012, kumas('ededed', 'd4d4d4'), n=8)
def gk_parchment():                                                               # sıcak krem kâğıt: kenarı güneşte sararmış
    kagit_yirtik(3.86, 1.88); o = next(q for q in bpy.context.scene.objects if q.type == 'MESH'); ver(keten('f9e8c8', 'efd3a0', 210.), o)
def serit_isik():                                                                 # yalnız parlamada görünen uzun yumuşak ışık: camın üst kıvrımında net çizgi
    l = bpy.data.objects.new('ser', bpy.data.lights.new('ser', 'AREA')); l.data.shape = 'RECTANGLE'; l.data.size, l.data.size_y = 6.5, .42; l.data.energy = 420; l.location = (0, -7.2, 5.0); l.rotation_euler = Vector(l.location).to_track_quat('Z', 'Y').to_euler(); l.visible_diffuse = False; bpy.context.scene.collection.objects.link(l)
def foto_bak(): malzeme.BAKIS = ('Standard', 'None')                                      # küçük parçada renk canlı kalsın
EN2 = {"tab_on": (600, 176, 3.98), "tab_off": (600, 176, 3.98), "field": (512, 242, 4.0), **{a: (512, 281, 3.98) for a in ('btn_blue', 'btn_green', 'btn_orange', 'btn_pink')}, **dict(card=(532, 640, 4.0), slot_case=(512, 512, 3.86), round=(496, 512, 2.06), track_dark=(512, 338, 3.98), fill_blue=(512, 176, 3.96), fill_orange=(512, 274, 3.96), gk_nameplate=(320, 96, 3.98), plank=(512, 217, 4.02), close=(475, 512, 1.98), ribbon=(512, 186, 4.0), gk_ribbon=(512, 128, 3.94), gk_parchment=(512, 256, 4.0))}
POZ = dict(gk_ribbon=.12)
if __name__ == '__main__':
    import parca, simge
    for ad in ARG[1:] or EN2:
        temiz(); parca.CV = pirinc('b98a45', '3f260c'); globals()[ad](); W, H, g = EN2[ad]; isik(.95); foto_bak(); serit_isik(); ol = float(os.environ.get('OLCEK', 1)); foto(os.path.join(ARG[0], ad + '.png'), int(W * ol), int(H * ol), g, int(os.environ.get('ORN', 96)), .02, 200, (0, 0, 0), POZ.get(ad, -.1)); say(ad)
