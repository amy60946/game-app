"""Arayüz nesneleri: bl.sh arayuz/simge.py <çıktı> [ad…] (ORN örnek sayısı, BOY piksel)"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from malzeme import *
R = np.random.default_rng(7)
def duzel(o, n=2): duzenle(o, 'SMOOTH', factor=.5, iterations=n); return o
def yildiz2(a, ic=.52, n=5): k = np.pi / n; q = np.abs((a + k) % (2 * k) - k) / k; return 1 / ((1 - q) * 1 + q / ic)

def gunestasi():                                                                   # cilalı kehribar çakıl: ışık içinden geçer, karşı yanı bal rengi parlar
    P, lo = izg(1.15, .85, .95, .024); q = P / [1., .62, .80]; D = (np.linalg.norm(q, axis=-1) - 1) * .72 + .075 * (fbm((P * .9 + 3).reshape(-1, 3), 2, 5).reshape(P.shape[:3])); o = duzel(sdf_ag(D, .024, lo), 4); o.rotation_euler = (0, math.radians(-14), 0)
    def f(a):
        k = a('LayerWeight', 1, Blend=.42); x, z = a('SeparateXYZ', 0, i0=a.yer()), a('SeparateXYZ', 2, i0=a.yer()); y = a.mat('ADD', a.mat('MULTIPLY', x, -.20), a.mat('MULTIPLY', z, .26)); e = a.mat('ADD', a.mat('ADD', k, y), a.mat('MULTIPLY', a.mat('SUBTRACT', a.gur(1.6, 4, .55, bur=1.4), .5), .42))
        r = a.ramp(e, (.0, 'ffb000'), (.18, 'f58200'), (.40, 'd95200'), (.66, '9c2600'), (.92, '4a0c00')); b = a.ramp(a('TexVoronoi', Vector=a.yer(), Scale=5.2), (.035, 1.), (.075, 0.)); r = a.kar(b, r, 'fff3c0')
        return dict(Base_Color=a.kar(1., r, '4d2a18', 'MULTIPLY'), Emission_Color=r, Roughness=.10, Normal=a.kab(a.gur(2.4, 3), .05, .05))
    ver(M('kehribar', f, Emission_Strength=.72, Coat_Weight=1., Coat_Roughness=.02, Subsurface_Weight=0., Subsurface_Scale=.3, Subsurface_Radius=(1., .45, .12), Specular_IOR_Level=.7), o)
    return dict(gen=2.35)
def inci(): k = kure(7); k.data.shade_smooth(); ver(sedef(), k); return dict(gen=2.2)
def yildiz():
    P, lo = izg(1.12, .4, 1.12, .02); r = np.hypot(P[..., 0], P[..., 2]); a = np.arctan2(P[..., 0], P[..., 2]); u = yildiz2(a, .50); e = r / u; ust = .30 * np.clip(1 - e / 1.02, 0, 1) ** .8 + .075; D = np.maximum((e - 1) * .62, np.abs(P[..., 1]) - ust); o = duzel(sdf_ag(D + .0, .02, lo), 9)
    ver(pirinc('d9a441', '5a3510', .55), o); boru([[u_ * np.sin(t) * .80, -.155, u_ * np.cos(t) * .80] for t in np.linspace(0, 2 * np.pi, 400, endpoint=False) for u_ in [yildiz2(np.array(t), .50)]], .018, pirinc('f0c56a', '6b4216'), True); return dict(gen=2.2, merkez=(0, 0, .08))
def kalp():
    P, lo = izg(1.15, .7, 1.1, .022); x, y, z = P[..., 0], P[..., 1], P[..., 2]; X, Z, Y = x * 1.12, z * 1.12 + .12, y * 1.75; D = ((X ** 2 + 1.6 * Y ** 2 + Z ** 2 - 1) ** 3 - X ** 2 * Z ** 3 - .06 * Y ** 2 * Z ** 3); g = np.linalg.norm(np.stack(np.gradient(D, .022), -1), axis=-1) + .05; o = duzel(sdf_ag(D / g, .022, lo), 8)
    ver(M('kirmizi', lambda a: dict(Normal=a.kab(a.gur(2.4, 3), .10, .06)), Base_Color='c40d1a', Roughness=.16, Subsurface_Weight=.5, Subsurface_Scale=.5, Subsurface_Radius=(1, .12, .08), Coat_Weight=1., Coat_Roughness=.02), o); return dict(gen=2.3, merkez=(0, 0, -.02))
def elma():
    n, m = 160, 220; t = np.linspace(0, np.pi, n)[:, None]; f = np.linspace(0, 2 * np.pi, m, endpoint=False)[None]; r = .93 * (1 + .05 * np.cos(5 * f) * np.sin(t) ** 2 * ss(1.2, 2.6, t)); r = r * (1 - .55 * np.exp(-(t / .34) ** 2) - .34 * np.exp(-((np.pi - t) / .30) ** 2)) * (1 - .10 * (t / np.pi) ** 2); s = np.stack([r * np.sin(t) * np.cos(f) * 1.03, r * np.sin(t) * np.sin(f) * 1.03, r * np.cos(t) * .95 * np.ones_like(f)], -1).reshape(-1, 3)
    i, j = np.meshgrid(np.arange(n - 1), np.arange(m), indexing='ij'); o = nesne('elma', s, np.stack([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j], -1).reshape(-1, 4)); o.data.flip_normals()
    def f_(a):
        y = a.gur(1., 7, .7, a.yer((9, 9, 1.1))); c = a.ramp(y, (.30, '7d0d12'), (.5, 'b3161a'), (.68, 'd8402a'), (.82, 'e6a545')); z = a('SeparateXYZ', 2, i0=a.yer()); c = a.kar(a.ramp(z, (.52, 0.), (.74, .85)), c, 'b9b043'); v = a('TexVoronoi', Vector=a.yer(), Scale=17.); c = a.kar(a.ramp(v, (.045, .8), (.075, 0.)), c, 'eccf9a'); return dict(Base_Color=c, Normal=a.kab(a.gur(30, 3), .04, .01))
    ver(M('elma', f_, Roughness=.27, Coat_Weight=.6, Coat_Roughness=.12, Subsurface_Weight=.12, Subsurface_Scale=.2, Subsurface_Radius=(1, .3, .1)), o); boru([[.0, 0, .34], [.01, 0, .6], [.05, -.02, .86], [.13, -.04, 1.06]], [.035, .03, .032, .05], ahsap('6a4a2a', '2c1a0c', 'Z', 0)); yaprak((.10, -.03, .84), .78, .30, (-.2, -.45, -.35)); return dict(gen=2.5, merkez=(.08, 0, .12))
def yaprak(yer, L, W, don, ton=('2f5d1f', '6d9b3a')):
    u, v = np.meshgrid(np.linspace(0, 1, 60), np.linspace(-1, 1, 21), indexing='ij'); w = W * np.sin(np.pi * u ** .8) ** .9 * (1 - .12 * u); z = -.22 * L * u ** 2 + .10 * np.abs(v) * w * 2 + .012 * np.sin(u * 40 - np.abs(v) * 7); o = nesne('yaprak', np.stack([u * L, v * w, z], -1).reshape(-1, 3), np.array([[i * 21 + j, (i + 1) * 21 + j, (i + 1) * 21 + j + 1, i * 21 + j + 1] for i in range(59) for j in range(20)]), np.stack([u, v * .5 + .5], -1).reshape(-1, 2)); duzenle(o, 'SOLIDIFY', thickness=.008); o.location = yer; o.rotation_euler = (math.radians(60) + don[0], don[1], don[2])
    ver(M('yaprak', lambda a: dict(Base_Color=a.ramp(a.gur(6, 6), (.3, ton[0]), (.75, ton[1])), Normal=a.kab(a('TexWave', 1, Vector=a.yer(tip='UV'), Scale=5., Distortion=1.2), .3, .01)), Roughness=.4, Subsurface_Weight=.25, Subsurface_Scale=.05, Subsurface_Radius=(.4, 1, .2)), o); return o
def sabun():
    P, lo = izg(1.05, .75, .6, .022); D = ykutu(P, (.96, .62, .40), .26); D = np.maximum(D, -(np.abs(np.hypot(P[..., 0] / 1.35, P[..., 1]) - .33) - .02 + np.maximum(0, .345 - P[..., 2]) * 3)); o = duzel(sdf_ag(D, .022, lo), 4); o.rotation_euler = (.52, .06, -.26); o.location = (-.06, 0, -.28)
    ver(M('sabun', lambda a: dict(Base_Color=a.ramp(a.gur(1.6, 5, bur=1.4), (.32, '8fc4b4'), (.6, 'cfe8dc'), (.78, 'eef6ec')), Normal=a.kab(a.gur(4, 5), .12, .05)), Roughness=.34, Subsurface_Weight=.7, Subsurface_Scale=.35, Subsurface_Radius=(.6, 1, .85), Coat_Weight=.5, Coat_Roughness=.12), o)
    b = M('kopuk', Base_Color='ffffff', Transmission_Weight=1., IOR=1.12, Roughness=0., Thin_Film_Thickness=380., Thin_Film_IOR=1.4, Coat_Weight=1., Coat_Roughness=0.)
    for i in range(46):
        q = R.random(3); r = .05 + .17 * R.random() ** 2.4; k = kure(4); k.data.shade_smooth(); k.location = (.52 + .42 * (q[0] - .5) * 2, -.18 - .3 * q[1], .12 + .62 * q[2] ** 1.4 * (1 - abs(q[0] - .5))); k.scale = (r,) * 3; ver(b, k)
    for x, z, r in ((-.55, .62, .17), (-.18, .90, .11), (.02, .55, .08)): k = kure(5); k.data.shade_smooth(); k.location = (x, -.2, z); k.scale = (r,) * 3; ver(b, k)
    return dict(gen=2.4, merkez=(.02, 0, .02))
def supurge_iri(): return supurge(True)                                              # küçük göstergede okunsun: kısa kalın sap, açık saz, geniş kırmızı sargı
def supurge(iri=False):
    t = M('saz', lambda a: dict(Base_Color=a.ramp(a('ObjectInfo', 4), *(((0., 'c79a45'), (.5, 'e6c06a'), (1., 'f6dfa0')) if iri else ((0., '9a7434'), (.5, 'c9a255'), (1., 'e3c884')))), Normal=a.kab(a.gur(40, 4), .2, .01)), Roughness=.62, Sheen_Weight=.15); V = []; 
    for i in range(420):
        a = R.random() * 2 * np.pi; r = R.random() ** .5; x, y = r * np.cos(a), r * np.sin(a) * .5; L = 1.02 + .10 * R.random(); s = np.linspace(0, 1, 9)[:, None]; e = np.array([[x * .15, y * .15, .06]]) + s * np.array([[x * .60, y * .55, -L]]) + (s ** 2) * np.array([[x * .20 + .05 * R.normal(), .05 * R.normal(), .06 * abs(x)]]); V.append(boru(e, np.linspace(.015, .008, 9), t, n=6))
    for z in ((-.06, -.14, -.22, -.30) if iri else (-.10, -.20)): halatb(np.c_[cember(.30 - .05 * (z > -.15), 120)[:, 0], cember(.17, 120)[:, 2], np.full(120, z)], .03, M('ip', Base_Color='c8321f' if iri else '9c2f22', Roughness=.8), kapali=True)
    u = .74 if iri else 1.1; boru([[0, 0, .0], [0, 0, u * .45], [.01, 0, u]], [.17, .15, .16] if iri else [.085, .075, .08], ahsap('c08a4e' if iri else 'b0804c', '5a3a1e', 'Z', .4)); g = kure(4); g.data.shade_smooth(); g.location = (.01, 0, u + .02); g.scale = (.185 if iri else .095,) * 3; ver(pirinc(), g); h = bpy.data.objects.new('g', None); bpy.context.scene.collection.objects.link(h)
    for o in list(bpy.context.scene.objects):
        if o.type == 'MESH': o.parent = h
    h.rotation_euler = (0, .60 if iri else .52, 0); return dict(gen=2.75, merkez=(-.14, 0, -.20)) if iri else dict(gen=3.0, merkez=(-.12, 0, -.05))
def zarf():
    k = keten('efe5cf', 'd8c49c', 120.); o = nesne('z', [], np.zeros((0, 4), int)) if 0 else None
    def levha(pts, y, kal=.016, bol=30):
        import bmesh; b = bmesh.new(); f = b.faces.new([b.verts.new((x, y, z)) for x, z in pts]); bmesh.ops.triangulate(b, faces=[f]); bmesh.ops.subdivide_edges(b, edges=b.edges[:], cuts=bol, use_grid_fill=True); m = bpy.data.meshes.new('l'); b.to_mesh(m); b.free(); q = bpy.data.objects.new('l', m); bpy.context.scene.collection.objects.link(q); v = kose(q); v[:, 1] += .02 * fbm(v * 1.3 + y * 9, 3, 3) - .05 * np.exp(-((v[:, 0] ** 2 + v[:, 2] ** 2) / .5)); yaz_kose(q, v); m.shade_smooth(); duzenle(q, 'SOLIDIFY', thickness=kal); ver(k, q); return q
    W, H = 1.02, .70; levha([(-W, -H), (W, -H), (W, H), (-W, H)], .03); levha([(-W, -H), (0, .10), (W, -H)], -.022); levha([(-W, -H), (-W, H), (-.02, -.02)], -.006); levha([(W, H), (W, -H), (.02, -.02)], -.006); levha([(-W, H), (0, -.18), (W, H)], -.052)
    P, lo = izg(.42, .16, .42, .010); r = np.hypot(P[..., 0], P[..., 2]); a = np.arctan2(P[..., 0], P[..., 2]); d = .285 + .022 * np.sin(3 * a + 1) + .016 * np.sin(7 * a); D = np.maximum(r - d, np.abs(P[..., 1]) - .055); D = yumk(D, np.hypot(r - d + .03, P[..., 1] + .03) - .045, .05); D = np.maximum(D, -(np.maximum(r / yildiz2(a, .5) - .15, -(P[..., 1] + .052)) if 0 else np.maximum((r / yildiz2(a, .5) - .155) * .7, P[..., 1] + .030))); m = duzel(sdf_ag(D, .010, lo), 4); m.location = (0, -.13, -.14)
    ver(M('mum', lambda a_: dict(Normal=a_.kab(a_.gur(5, 4), .14, .04)), Base_Color='8f1218', Roughness=.26, Subsurface_Weight=.4, Subsurface_Scale=.08, Subsurface_Radius=(1, .15, .1), Coat_Weight=.6, Coat_Roughness=.12), m); return dict(gen=2.35, yuks=.05, egim=(-.05, .10, -.12))
def harita_resmi(yol):
    n = 900; y, x = np.mgrid[0:n, 0:n] / n; p = np.stack([x * 3.2, y * 3.2, np.zeros_like(x)], -1).reshape(-1, 3); f = fbm(p, 6, 11).reshape(n, n); d = .33 - np.hypot((x - .5) * 1., (y - .5) * 1.18) + .15 * f; k = lin([.90, .80, .60]); k = np.array(k); C = np.ones((n, n, 3)) * hx('e6d2a4'); l = fbm(p * 2.2, 6, 4).reshape(n, n)[..., None]; C *= .92 + .22 * l; den = ss(.012, -.01, d)[..., None]; C = mix(C, hx('7fa9a2') * (1 + .25 * l), den * .75 * ss(-.42, -.02, d)[..., None]); ce = np.exp(-(d / .0055) ** 2)[..., None]; C = mix(C, hx('3a2410'), ce * .9)
    for q in (.03, .058, .09): C = mix(C, hx('3f6f6c'), (np.exp(-((d + q) / .0028) ** 2) * .55)[..., None])
    ye = ss(.05, .16, d + .04 * fbm(p * 3, 4, 9).reshape(n, n))[..., None]; C = mix(C, hx('8c9a55'), ye * .55); r = np.random.default_rng(3)
    for _ in range(150):
        cx, cy = r.random(2); i, j = int(cy * n), int(cx * n)
        if d[i, j] > .07 and np.hypot(cx - .60, cy - .40) > .12: q = np.hypot(x - cx, (y - cy) * 1.0); C = mix(C, hx('4c5f2a'), (ss(.014, .010, q))[..., None] * .8); C = mix(C, hx('9bab5f'), (ss(.009, .004, np.hypot(x - cx + .003, y - cy + .003)))[..., None] * .7)
    for cx, cy, s in ((.55, .37, .075), (.63, .40, .095), (.70, .43, .06)): t = (y - (cy - s)) / (1.5 * s); g = np.abs(x - cx) - t * s * .8; ic = (t > 0) * (t < 1) * (g < 0); C = mix(C, np.where((x > cx + .004 * np.sin(y * 300))[..., None], hx('7a6244'), hx('cdb78c')), ic[..., None] * .95); C = mix(C, hx('3a2410'), (np.exp(-(g / .0035) ** 2) * (t > 0) * (t < 1))[..., None])
    for q in np.linspace(0, 1, 15): cx, cy = .30 + .30 * q, .66 - .10 * np.sin(q * 4) - .05 * q; C = mix(C, hx('8f1a12'), ss(.010, .006, np.hypot(x - cx, y - cy))[..., None] * (q < .97))
    for s in (1, -1): u, v = (x - .645) + s * (y - .585), (x - .645) - s * (y - .585); C = mix(C, hx('a3160f'), (ss(.012, .008, np.abs(u)) * ss(.052, .046, np.abs(v)))[..., None])
    a = np.arctan2(x - .17, .20 - y); rr = np.hypot(x - .17, y - .20); C = mix(C, hx('4a2c12'), (ss(.0, -.004, rr - .085 * yildiz2(a, .26, 4)) * (np.sin(a * 4 + .0) > -.0) * .9 + np.exp(-((rr - .062) / .003) ** 2) * .7).clip(0, 1)[..., None])
    kn = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) + .02 * f; C = mix(hx('8a6232'), C, ss(-.01, .07, kn)[..., None]); im = bpy.data.images.new('h', n, n); im.pixels.foreach_set(np.dstack([srgb(C[::-1]).clip(0, 1), np.ones((n, n))]).astype(np.float32).ravel()); im.filepath_raw = yol; im.file_format = 'PNG'; im.save()
def harita():
    y = os.path.join(ARG[0], '_harita.png'); harita_resmi(y); nu, nv = 260, 90; s = np.linspace(-1, 1, nu); r0 = .19; px, py = [], []
    for q in s:
        t = abs(q); sg = np.sign(q)
        if t < .60: px.append(q * 1.27); py.append(-.05 * np.cos(q * 2.4))
        else: a = (t - .60) / .40 * 2 * np.pi * 1.45; r = r0 * (1 - .32 * (t - .60) / .40); px.append(sg * (.762 + r * np.sin(a))); py.append(-.02 + r0 - r * np.cos(a))
    u = np.linspace(0, 1, nv); V = np.array([[x, -yy_ - .12, (w - .5) * 1.5 + .012 * np.sin(x * 9 + w * 3)] for x, yy_ in zip(px, py) for w in u]); UV = np.array([[(q + .62) / 1.24, w] for q in s for w in u]); F = np.array([[i * nv + j, (i + 1) * nv + j, (i + 1) * nv + j + 1, i * nv + j + 1] for i in range(nu - 1) for j in range(nv - 1)]); o = nesne('h', V, F, UV); duzenle(o, 'SOLIDIFY', thickness=.012); ver(keten(doku=y, leke='c9a869', tel=150.), o)
    return dict(gen=2.45, egim=(-.08, 0, -.10), yuks=.10)
def canta():
    d = deri(); P, lo = izg(1.05, .55, .95, .02); g = ykutu(P - np.array([0, 0, -.12]), (.86 - .0, .34, .66), .20) + .012 * fbm((P * 2.1).reshape(-1, 3), 3, 2).reshape(P.shape[:3]); ver(d, duzel(sdf_ag(g, .02, lo), 3))
    K = np.array([0, 0, .10]); k = np.maximum(ykutu(P - np.array([0, -.02, .05]), (.90, .385, .57), .22), .055 - 0 - (P[..., 2] + .20 - .20 * (1 - (P[..., 0] / .9) ** 2) * -1 + 0)); k = np.maximum(k, -ykutu(P - np.array([0, .06, -.03]), (.85, .335, .57), .18)); ver(deri('8a5230', '452312'), duzel(sdf_ag(k, .02, lo), 3))
    ip = M('dikis', Base_Color='e2cfa2', Roughness=.8); n = 44
    for i in range(n): x = -.80 + 1.6 * (i + .5) / n; z = -.095 - .20 * (1 - (x / .9) ** 2); boru([[x - .012, -.415, z], [x, -.424, z], [x + .012, -.415, z]], .0085, ip, n=8)
    b = pirinc('cf9d45', '50300f')
    for sx in (-.42, .42):
        q, l = izg(.13, .06, .46, .012); D = ykutu(q, (.075, .022, .40), .02); o = duzel(sdf_ag(D, .012, l), 2); o.location = (sx, -.435, -.24); ver(deri('6b3a1d', '331808'), o); t = np.linspace(0, 2 * np.pi, 80, endpoint=False); c = lambda v, m: np.sign(np.cos(v)) * abs(np.cos(v)) ** .35 * m; boru([[sx + c(v, .125), -.475, -.30 + c(v - np.pi / 2, .10)] for v in t], .020, b, True); boru([[sx - .11, -.485, -.30], [sx + .02, -.492, -.30]], .014, b)
        for z in (-.46, -.54): w = kure(3); w.location = (sx, -.462, z); w.scale = (.014,) * 3; ver(M('d', Base_Color='140a05', Roughness=.9), w)
    t = np.linspace(np.pi * .02, np.pi * .98, 60); boru(np.c_[.42 * np.cos(t), np.full(60, 0.), .54 + .42 * np.sin(t) ** .8], .055, deri('6b3a1d', '331808'))
    for sx in (-.42, .42): boru(cember(.075, 40, cx=sx, cz=.58), .018, b, True)
    return dict(gen=2.45, merkez=(0, 0, .13), egim=(0, 0, .24))
def zipla():
    n = 1000; P, lo = izg(1.12, .22, 1.12, .016); r = np.hypot(P[..., 0], P[..., 2]); D = np.hypot(np.maximum(r - .93, 0), np.maximum(np.abs(P[..., 1]) - .10, 0)) - .06; D = np.maximum(D, -(np.hypot(np.maximum(r - .74, 0), np.maximum(-(P[..., 1] + .115), 0)) * -1 + 0) if 0 else D); D = np.maximum(D, -np.maximum(r - .76, P[..., 1] + .115)); o = duzel(sdf_ag(D, .016, lo), 3)
    def f(a):
        y = a.yer(); rad = a('VectorMath', 1, operation='LENGTH', i0=a('VectorMath', operation='MULTIPLY', i0=y, i1=(1, 0, 1))); h = a.mat('ADD', rad, a.mat('MULTIPLY', a.gur(1.6, 5), .13)); w = a.mat('SINE', a.mat('MULTIPLY', h, 52.)); e = a.gur(1, 6, .7, a.yer((26, 26, 26))); c = a.ramp(a.mat('ADD', a.mat('MULTIPLY', w, .13), a.mat('MULTIPLY', a.gur(2, 6), 1.)), (.25, '8a5a30'), (.5, 'b98650'), (.8, 'd8ae77')); c = a.kar(a.ramp(e, (.35, .5), (.6, 0.)), c, '5b371a', 'MULTIPLY'); c = a.kar(a.ramp(a.sivri(), (.52, 0.), (.62, .6)), c, 'ecd2a2'); c = a.kar(a.ramp(a.oyuk(.2), (.4, .85), (.92, 0.)), c, '2a170a'); return dict(Base_Color=c, Normal=a.kab(e, .2, .02, a.kab(w, .10, .02)), Roughness=.46, Coat_Weight=.45, Coat_Roughness=.22)
    ver(M('kutuk', f), o); halatb(cember(.845, 300, -.175), .052, halat(), kapali=True)
    A = np.array([(0, .60), (.50, .06), (.21, .06), (.21, -.52), (-.21, -.52), (-.21, .06), (-.50, .06)]); X, l = izg(.62, .12, .72, .010); q = np.stack([X[:, 0, :, 0], X[:, 0, :, 2]], -1); d = np.full(q.shape[:2], 9.); s = np.ones(q.shape[:2])
    for i in range(7):
        a, b = A[i], A[i - 1]; e = b - a; w = q - a; h = w - e * np.clip((w @ e) / (e @ e), 0, 1)[..., None]; d = np.minimum(d, np.linalg.norm(h, axis=-1)); c = np.stack([q[..., 1] >= a[1], q[..., 1] < b[1], e[0] * w[..., 1] > e[1] * w[..., 0]], -1); s = np.where(c.all(-1) | (~c).all(-1), -s, s)
    d = (d * s - .035)[:, None, :] * np.ones((1, X.shape[1], 1)); u = np.abs(X[..., 1]) - .035; o = duzel(sdf_ag(np.minimum(np.maximum(d + .035, u + .0), 0) + np.hypot(np.maximum(d + .035, 0), np.maximum(u, 0)) - .035, .010, l), 3); o.location = (0, -.155, -.02); ver(pirinc('dba94a', '5a3510', .35), o); return dict(gen=2.3)
def cakil():                                                                       # oynatma kolunun başı: cilalı deniz taşı
    P, lo = izg(1.1, .6, 1.1, .024); D = (np.linalg.norm(P / [1., .46, .96], axis=-1) - 1) * .5 + .04 * fbm((P * 1.2).reshape(-1, 3), 3, 8).reshape(P.shape[:3]); o = duzel(sdf_ag(D, .024, lo), 4)
    def f(a): g = a.gur(1.4, 8, .6, bur=.8); w = a('TexWave', 1, Vector=a.yer(don=(.5, .7, .2)), Scale=.55, Distortion=3.4, Detail=4.); c = a.ramp(g, (.3, '5f6f73'), (.55, '93a09d'), (.75, 'c3c6ba')); c = a.kar(a.ramp(w, (.93, 0.), (.985, .9)), c, 'f1ece0'); c = a.kar(a.ramp(a.gur(70, 3, .8), (.36, .6), (.44, 0.)), c, '39464a'); return dict(Base_Color=c, Normal=a.kab(a.gur(6, 5), .06, .04))
    ver(M('cakil', f, Roughness=.30, Coat_Weight=.7, Coat_Roughness=.10), o); return dict(gen=2.25)
def tik(): return None

if __name__ == '__main__':
    B, O = int(os.environ.get('BOY', 640)), int(os.environ.get('ORN', 160))
    for ad in ARG[1:]:
        temiz(); k = globals()[ad]() or {}; e = k.pop('egim', None)
        if e:
            h = bpy.data.objects.new('e', None); bpy.context.scene.collection.objects.link(h); [setattr(o, 'parent', h) for o in bpy.context.scene.objects if o is not h and o.parent is None]; h.rotation_euler = e
        isik(); foto(os.path.join(ARG[0], ad + '.png'), B, B, orn=O, **k); say(ad)
