"""Arayüz parçaları: pencere, tabela, kâğıt şerit, düğme, çubuk, istiridye. bl.sh arayuz/parca.py <çıktı> [ad…]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from simge import *
def tahta(L, H, D, mat, yer=(0, 0, 0), don=0., h=.016, toh=0, r=.035):
    P, lo = izg(L / 2 + .06, D / 2 + .06, H / 2 + .06, h); q = P.reshape(-1, 3); n = fbm(q * [1.2, 5, 5] + toh * 3.1, 4, toh).reshape(P.shape[:3]); D_ = ykutu(P, (L / 2, D / 2, H / 2), r) + .022 * n + .03 * np.maximum(0, fbm(q * [9, 2.2, 2.2] + toh, 3, toh + 5).reshape(P.shape[:3]) - .15) * (np.abs(P[..., 0]) > L / 2 - .08)
    o = duzel(sdf_ag(D_, h, lo), 1); o.location = yer; o.rotation_euler = (0, don, 0); return ver(mat, o)
def civi(x, z, y=-.13, r=.035): k = kure(3); k.data.shade_smooth(); k.location = (x, y, z); k.scale = (r, r * .5, r); return ver(CV, k)
def kagit(W, H, yer=(0, 0, 0), renk='efe4cb', leke='d2b987', toh=1, kal=.012, dis=.02):
    nx, nz = int(W * 70), int(H * 70); u, v = np.meshgrid(np.linspace(-1, 1, nx), np.linspace(-1, 1, nz), indexing='ij'); p = np.stack([u * W / 2, np.zeros_like(u), v * H / 2], -1).reshape(-1, 3); n = fbm(p * 7 + toh, 5, toh); m = fbm(p * 1.1 + toh, 3, toh + 3); k = np.maximum(np.abs(u), 0).ravel() ** 24, np.abs(v).ravel() ** 12; p[:, 0] += dis * n * k[0] * np.sign(u.ravel()) * 1.6; p[:, 2] += dis * n * k[1] * np.sign(v.ravel()) * 1.6; p[:, 1] = -.018 * m - .02 * (k[0] + k[1]) * (m + .3)
    o = nesne('k', p, np.array([[i * nz + j, (i + 1) * nz + j, (i + 1) * nz + j + 1, i * nz + j + 1] for i in range(nx - 1) for j in range(nz - 1)])); duzenle(o, 'SOLIDIFY', thickness=kal); o.location = yer; return ver(keten(renk, leke, 210.), o)
def kapuk(mat_d, mat_i, ters=1, L0=1.72):
    n, m = 90, 240; s = np.linspace(.0, 1, n)[:, None]; f = np.linspace(-1.12, 1.12, m)[None]; L = L0 * np.cos(f * .82) ** .55 * (1 + .012 * np.cos(f * 27)); w = np.sin(np.pi * np.clip(s, 0, 1) ** .62) ** .8 * np.cos(f * 1.18) ** .7; z = .40 * w + (.024 * s ** .8 * np.cos(f * 27) + .008 * np.sin(s * 46 + np.cos(f * 5)) * s) ; x, y = s * L * np.sin(f), -s * L * np.cos(f) * .92
    o = nesne('v', np.stack([x, y, ters * z], -1).reshape(-1, 3), np.array([[i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1] for i in range(n - 1) for j in range(m - 1)]), np.stack([s * np.ones_like(f), f * np.ones_like(s)], -1).reshape(-1, 2)); o.data.materials.append(mat_d); o.data.materials.append(mat_i); q = o.modifiers.new('k', 'SOLIDIFY'); q.thickness = .045; q.offset = -1 if ters > 0 else 1; q.material_offset = 1; q.use_rim = True
    if ters < 0: o.data.flip_normals(); q.offset = -1
    return o
def kulak(mat_d, mat_i, ters, L0=1.72):                                            # menteşenin iki yanındaki üçgen kulaklar: iki kapağı birbirine bağlar
    L = []
    for sx in (-1, 1):
        n, m = 40, 60; u, v = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m), indexing='ij'); r = L0 * math.cos(1.12 * .82) ** .55; a = np.stack([.74 * u, .0 * u, 0 * u], -1); b = np.stack([.60 * u * r * math.sin(1.12), -.60 * u * r * math.cos(1.12) * .92, 0 * u], -1); p = a + (b - a) * v[..., None]; p[..., 2] = ters * (.018 + .05 * np.sin(np.pi * v) * u + .012 * np.sin(v * 24) * u); p[..., 0] *= sx
        o = nesne('ku', p.reshape(-1, 3), np.array([[i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1] for i in range(n - 1) for j in range(m - 1)]), np.stack([.35 + .5 * u, v], -1).reshape(-1, 2)); o.data.materials.append(mat_d if ters * sx > 0 else mat_i); o.data.materials.append(mat_i if ters * sx > 0 else mat_d); q = o.modifiers.new('k', 'SOLIDIFY'); q.thickness = .04; q.offset = 0; q.material_offset = 1; L.append(o)
    return L
def istiridye(kare=16):
    d = M('kabuk', lambda a: dict(Base_Color=a.kar(a.ramp(a.gur(5, 7, .7), (.35, .55), (.62, 0.)), a.ramp(a.mat('ADD', a('SeparateXYZ', 0, i0=a.yer(tip='UV')), a.mat('MULTIPLY', a.gur(3, 4), .16)), (.12, 'a5785f'), (.3, 'd9b7a0'), (.45, 'b98872'), (.6, 'e6cdb8'), (.78, 'c79a86'), (1., 'f0e0d0')), '6d4e3e', 'MULTIPLY'), Normal=a.kab(a.gur(24, 5), .3, .02)), Roughness=.5, Coat_Weight=.25, Coat_Roughness=.25); i = sedef(1.4)
    alt, ust = kapuk(d, i, -1), kapuk(d, i, 1); ka, ku = kulak(d, i, -1), kulak(d, i, 1); bpy.context.view_layer.update(); [setattr(o, 'parent', ust) for o in ku]; [setattr(o, 'parent', alt) for o in ka]; u, f = np.meshgrid(np.linspace(0, 1, 60), np.linspace(-1, 1, 200), indexing='ij'); L = 1.42 * np.cos(f * .8) ** .6; z = -.16 - .10 * np.sin(np.pi * u) + .05 * np.sin(f * 34 + 2 * u) * u ** 5; e = nesne('manto', np.stack([(.2 + .8 * u) * L * np.sin(f), -(.2 + .8 * u) * L * np.cos(f) * .92, z], -1).reshape(-1, 3), np.array([[a * 200 + b, (a + 1) * 200 + b, (a + 1) * 200 + b + 1, a * 200 + b + 1] for a in range(59) for b in range(199)])); ver(M('manto', Base_Color='e3b7aa', Roughness=.22, Subsurface_Weight=.6, Subsurface_Scale=.15, Subsurface_Radius=(1, .45, .35), Coat_Weight=.8, Coat_Roughness=.08), e)
    p = kure(6); p.data.shade_smooth(); p.location = (0, -.92, .05); p.scale = (.29,) * 3; ver(sedef(), p); h = bpy.data.objects.new('g', None); bpy.context.scene.collection.objects.link(h); [setattr(o, 'parent', h) for o in (alt, ust, e, p)]; h.location = (0, .85, 0); isik(); a = kare; p.hide_render = False
    for k in range(a):
        t = k / (a - 1); t = t * t * (3 - 2 * t); ust.rotation_euler = (math.radians(-3 - 70 * t), 0, 0); p.hide_render = False; foto(os.path.join(ARG[0], f'ist_{k:02d}.png'), 420, 420, 3.35, int(os.environ.get('ORN', 64)), .42, 110, (0, .1, .42)); say(k)
def pencere():
    A, B = [ahsap('9a7a56', '4a3322', e, .12, .8) for e in 'XZ']; W, H = 4.3, 2.02; kagit(W - .06, H - .06, (0, .02, 0), 'f8e3b6', 'e0bf82', 3)
    tahta(W + .10, .15, .15, A, (0, -.05, H / 2), .003, toh=1); tahta(W + .06, .15, .15, A, (0, -.05, -H / 2), -.003, toh=2); tahta(H - .10, .14, .13, A, (-W / 2, -.03, 0), math.pi / 2, toh=3); tahta(H - .10, .14, .13, A, (W / 2, -.03, 0), math.pi / 2, toh=4); hl = halat()
    for sx in (-1, 1):
        for sz in (-1, 1):
            for k in range(4): q = np.linspace(0, 2 * np.pi, 60, endpoint=False); x = sx * (W / 2 - .13 - k * .052); halatb(np.c_[np.full(60, x) + .012 * np.sin(q), -.05 + .115 * np.cos(q), sz * H / 2 + .112 * np.sin(q)], .026, hl, kapali=True)
def deniz_yildizi(yer, R_, don, renk=('b4532a', 'dd8a4e')):
    P, lo = izg(1.1, .3, 1.1, .022); r = np.hypot(P[..., 0], P[..., 2]); a = np.arctan2(P[..., 0], P[..., 2]); k = np.pi / 5; q = np.abs((a + k) % (2 * k) - k); y = r * np.cos(q); x = r * np.sin(q); D = np.hypot(np.maximum(x - (.20 * (1 - y / 1.05)).clip(0), 0), P[..., 1] * 1.) - .11 * (1 - .55 * y); D = np.where(y > 1, np.hypot(np.hypot(y - 1, x), P[..., 1]) - .05, D); o = duzel(sdf_ag(D * .8, .022, lo), 4); o.location = yer; o.scale = (R_,) * 3; o.rotation_euler = (0, don, 0)
    ver(M('dy', lambda a_: dict(Base_Color=a_.kar(a_.ramp(a_('TexVoronoi', Vector=a_.yer(), Scale=15.), (.16, 1.), (.30, 0.)), a_.ramp(a_.gur(4, 6), (.3, renk[0]), (.7, renk[1])), 'f0cfa0'), Normal=a_.kab(a_.ramp(a_('TexVoronoi', Vector=a_.yer(), Scale=15.), (.1, 1.), (.34, 0.)), .7, .05)), Roughness=.62), o)
def tabela():
    A = ahsap('a98457', '50361f', 'X', .2, .9); tahta(2.0, .40, .10, A, (0, 0, 0), toh=8); hl = halat()
    for x in (-.78, .78): halatb(np.array([[x, -.07, .13], [x, -.075, .22], [x * .99, -.03, .33], [x * .985, .02, .52]]), .024, hl); civi(x, .12, -.068, .04)
def serit(): kagit(3.4, .46, (0, 0, 0), 'fff1cf', 'efd6a0', 6, .02, .03)
def dugme(ton, koyu, buz):
    P, lo = izg(.86, .22, .32, .010); D = ykutu(P, (.80, .13, .255), .125) + .008 * fbm((P * 2.2).reshape(-1, 3), 3, 4).reshape(P.shape[:3]); o = duzel(sdf_ag(D, .010, lo), 3); ver(seramik(ton, koyu, buz, .55), o)
def dugme_yesil(): dugme('3f9a4a', '1f6a35', .25)
def dugme_krem(): dugme('eadfc6', 'cbb88e', .55)
def dugme_mavi(): dugme('2f8fa6', '155f78', .25)
def rozet(): k = kure(6); k.data.shade_smooth(); k.scale = (1, .5, 1); ver(seramik('c8231f', '8f0f14', 0., .2), k); boru(cember(.98, 160, -.02), .075, pirinc(), True)
def kapat():
    rozet(); b = pirinc('ecc878', '7a5020')
    for s in (1, -1): o = tahta(1.02, .17, .16, b, (0, -.50, 0), s * math.pi / 4, .012, 2, .06)
def halka(): halatb(cember(.88, 400), .085, halat(), kapali=True); boru(cember(.765, 300, .0), .022, pirinc(), True)
def lomboz():
    boru(cember(.90, 300), .10, pirinc('c4954a', '4a2c10', .3), True, 40); boru(cember(.79, 300, -.03), .03, pirinc('e2b765', '5a3812'), True)
    for i in range(8): a = i * np.pi / 4 + np.pi / 8; civi(.90 * np.cos(a), .90 * np.sin(a), -.098, .038)
def cubuk(dolu):
    c = M('cam', Base_Color='ffffff', Transmission_Weight=1., IOR=1.45, Roughness=.0); x = np.linspace(-1.9, 1.9, 60); boru(np.c_[x, 0 * x, 0 * x], np.full(60, .150), M('sivi', lambda a: dict(Normal=a.kab(a.gur(3, 3), .1, .04)), Base_Color='f2a21c', Emission_Color='ff9a14', Emission_Strength=.35, Roughness=.12, Subsurface_Weight=.4, Subsurface_Scale=.2, Coat_Weight=1.) if dolu else M('bos', Base_Color='1d3f49', Roughness=.35, Coat_Weight=1., Coat_Roughness=.06), n=40); b = pirinc('cf9f4e', '50300f')
    for s in (-1, 1): boru(np.array([[s * 1.86, 0, 0], [s * 1.90, 0, 0], [s * 2.02, 0, 0], [s * 2.05, 0, 0], [s * 2.06, 0, 0]]), [.185, .20, .20, .16, .001], b, n=48)
def cubuk_dolu(): cubuk(True)
def cubuk_bos(): cubuk(False)
OLC = dict(pencere=(1880, 960, 4.75), tabela=(1000, 560, 2.2), serit=(1240, 190, 3.55), dugme_yesil=(560, 210, 1.76), dugme_krem=(560, 210, 1.76), dugme_mavi=(560, 210, 1.76), rozet=(240, 240, 2.25), kapat=(360, 360, 2.25), halka=(640, 640, 2.1), lomboz=(640, 640, 2.12), cubuk_dolu=(1000, 110, 4.3), cubuk_bos=(1000, 110, 4.3))
if __name__ == '__main__':
    for ad in ARG[1:]:
        temiz(); CV = pirinc('b98a45', '3f260c')
        if ad == 'istiridye': istiridye(); continue
        globals()[ad](); W, H, g = OLC[ad]; ol = float(os.environ.get('OLCEK', 1))
        if ad == 'pencere': deniz_yildizi((-1.93, -.17, .84), .24, .4); deniz_yildizi((1.97, -.16, -.86), .17, -.3, ('8f6a86', 'c9a2b4'))
        if g > 2.6:
            isik(.0); l = bpy.data.objects.new('g', bpy.data.lights.new('g', 'SUN')); l.data.energy = 4.6; l.data.angle = .10; l.data.color = (1, .94, .85); l.rotation_euler = Vector((-.55, -.95, .85)).to_track_quat('Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(l)
        else: isik(.8)
        foto(os.path.join(ARG[0], ad + '.png'), int(W * ol), int(H * ol), g, int(os.environ.get('ORN', 96)), .02, 200, (0, 0, .14) if ad == 'tabela' else (0, 0, 0)); say(ad)
