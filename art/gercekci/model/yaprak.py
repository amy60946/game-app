"""Gerçek yapraklı dal kartları (25 Aralık 2026). Yaprak tek tek kurulur: türüne göre biçim, dişli kenar, damar, kıvrım; sonra tepeden çekilir.

  $PY -I art/gercekci/model/yaprak.py <çıktı klasörü> [broad] [pine] [boy=2048] [ornek=64]
Çıktı: leaf_broad.png / leaf_pine.png (renk + kesim) ve leaf_broad_n.png / leaf_pine_n.png (rg yaprağın eğimi, b yaprakların birbirine gölgesi).
Kart düzeni art/code3d/foliage/yaprak_atlasi.py ile aynı (2 x 2, altı gövdeye bağlanan yer): ağaç ağları değişmeden kullanır.
"""
import math, os, random, sys
import numpy as np

ARG = sys.argv[1:]; OUT = ARG[0]; os.makedirs(OUT, exist_ok=True)
SEC = dict(a.split('=') for a in ARG[1:] if '=' in a); AD = [a for a in ARG[1:] if '=' not in a] or ['broad', 'pine']; BOY = int(SEC.get('boy', 2048)); ORN = int(SEC.get('ornek', 64))
import bpy
from PIL import Image
KOK = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))

def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]; return np.array([x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c])
def karis(a, b, t): return a + (b - a) * t
def yum(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- yaprağın kendisi
def en(tur, u):
    """Yarı en (boyun oranı), u sap dibi 0 → uç 1."""
    u = np.clip(u, 0, 1)
    if tur == 'ihlamur': return .36 * np.sin(np.pi * u ** .66) ** .80 * (1 - .10 * u) * np.where(u > .80, (1 - (u - .80) / .20 * .55), 1)
    if tur == 'hus': return .40 * np.where(u < .30, (u / .30) ** .62, np.clip((1 - u) / .70, 0, 1) ** 1.12)
    if tur == 'defne': return .235 * np.sin(np.pi * u ** .86) ** .78
    if tur == 'kiraz': return .25 * np.sin(np.pi * u ** .92) ** .85 * np.where(u > .78, (1 - (u - .78) / .22 * .6), 1)
    return .40 * np.sin(np.pi * u ** 1.55) ** .62          # taç yaprağı
DIS = {'ihlamur': (17, .085), 'hus': (15, .13), 'defne': (0, 0), 'kiraz': (19, .07), 'tac': (0, 0)}

def yaprak_resmi(tur, w=512, h=256):
    """Damar ve doku: renk çarpanı (3) + yükseklik (1); x boy, y en (−1..1)."""
    u, v = np.meshgrid(np.linspace(0, 1, w), np.linspace(-1, 1, h)); a = np.abs(v); rs = np.random.RandomState(len(tur) * 7)
    def gur(k):
        g = rs.rand(h // k + 3, w // k + 3); im = Image.fromarray((g * 255).astype('uint8')).resize((w, h), Image.BICUBIC); return np.asarray(im) / 255.
    n1, n2, n3 = gur(64), gur(20), gur(5)
    if tur == 'tac':
        q = np.abs(np.modf((v * (1 - .35 * u) * 5.5 + .5) % 1)[0] - .5) * 2; d = (1 - yum(0, .22, q)) * yum(1, .3, u)
        r = np.stack([1 + 0 * u, 1 - .10 * d - .34 * yum(.45, .0, u), 1 - .07 * d - .22 * yum(.45, .0, u)], -1) * (0.94 + .10 * n1)[..., None]; return r, .5 + .3 * q * (1 - a) - .1 * d
    N = {'ihlamur': 8, 'hus': 7, 'defne': 11, 'kiraz': 9}[tur]; q = u - .30 * a ** .92 + .012 * np.sin(a * 9 + n1 * 5); f = (q * N) % 1.0; ff = np.abs(f - .5) * 2          # 1 damarın üstü
    yan = yum(.86, .985, ff) * yum(1.02, .55, a) * yum(-.02, .05, q); orta = yum(.055, .012, a * (1 + u * .8)); ag = yum(.60, .75, gur(4)) * .5
    kubbe = np.sqrt(np.clip(1 - ff ** 2.2, 0, 1)); yuk = .35 + .42 * kubbe * (1 - .3 * a) - .20 * yan + .05 * ag + .04 * n3 - .30 * orta
    dam = np.clip(orta * .95 + yan * .55, 0, 1)[..., None]; c = np.ones((h, w, 3)) * (0.90 + .14 * n1 + .06 * n3)[..., None]
    c = c * (1 + .10 * (kubbe - .5))[..., None]; c = c * (1 - dam) + np.array([1.75, 1.42, 1.70]) * dam
    ken = yum(.80, 1.0, a) * .5; c = c * (1 - ken[..., None]) + c * np.array([1.30, 1.05, .80]) * ken[..., None]          # kenar biraz sararır
    leke = yum(.80, .86, n2) * yum(.5, .8, n1); c = c * (1 - .55 * leke[..., None]) + np.array([.9, .55, .35]) * .55 * leke[..., None]
    return c, yuk


class Kart:
    def __init__(s, tohum): s.r = random.Random(tohum); s.v, s.f, s.c, s.uv, s.m = [], [], [], [], []
    def ekle(s, v, f, c, uv, m): b = len(s.v); s.v += v; s.f += [tuple(b + i for i in q) for q in f]; s.c += c; s.uv += uv; s.m += [m] * len(f)

    def cubuk(s, p, q, w0, w1, z0, z1, c):
        dx, dy = q[0] - p[0], q[1] - p[1]; n = math.hypot(dx, dy) or 1e-6; nx, ny = -dy / n, dx / n; v = []; u = []
        for (x, y), w, z in ((p, w0, z0), (q, w1, z1)):
            for k in range(5): a = math.pi * k / 4; v.append((x + nx * w * math.cos(a), y + ny * w * math.cos(a), z + w * math.sin(a))); u.append((.5, .5))
        if max(abs(a[0] - .5) for a in v) > .488 or min(a[1] for a in v) < -.02 or max(a[1] for a in v) > .988: return
        s.ekle(v, [(k, k + 1, k + 6, k + 5) for k in range(4)], [tuple(c)] * 10, u, 0)

    def yaprak(s, x, y, z, aci, boy, tur, renk, m, egim=0., yat=0., kivrim=.18, kat=.30, sap=.16):
        """Dişli kenarlı, orta damarından hafif katlanan, ucu aşağı kıvrılan yaprak."""
        r = s.r; di, da = DIS[tur]; nu = max(12, di * 2) if di else 14; vs = (-1, -.62, -.22, 0, .22, .62, 1); ph = r.uniform(0, 6); dal = r.uniform(.02, .06)
        ca, sa = math.cos(aci), math.sin(aci); ce, se = math.cos(egim), math.sin(egim); cy, sy = math.cos(yat), math.sin(yat); v, u_, c = [], [], []
        for i in range(nu + 1):
            u = i / nu; w = float(en(tur, u)); dis = (1 + da * (1 if i % 2 else -1)) if di else 1
            for q in vs:
                a = q * w * (dis if abs(q) == 1 else 1); X = u + sap - (.045 * da / .08 * (i % 2) if di and abs(q) == 1 else 0); Z = kat * abs(a) * (1 - .4 * u) - kivrim * u * u + dal * math.sin(u * 9 + ph + (3 if q > 0 else 0)) * q * q
                if tur == 'tac' and u > .93: X -= .10 * (1 - abs(q)) * (u - .93) / .07
                a, Z = a * cy - Z * sy, a * sy + Z * cy; X, Z = X * ce - Z * se, X * se + Z * ce
                v.append((x + (X * ca - a * sa) * boy, y + (X * sa + a * ca) * boy, z + Z * boy)); u_.append((u, q * .5 + .5)); c.append(tuple(renk))
        if min(a[0] for a in v) < .014 or max(a[0] for a in v) > .986 or min(a[1] for a in v) < .006 or max(a[1] for a in v) > .986: return False
        n = len(vs); s.ekle(v, [(i * n + k, i * n + k + 1, (i + 1) * n + k + 1, (i + 1) * n + k) for i in range(nu) for k in range(n - 1)], c, u_, m)
        if sap: s.cubuk((x, y), (x + sap * boy * ca, y + sap * boy * sa), .0016, .0011, z, z + sap * boy * se, renk * np.array([1.5, 1.05, .8]))
        return True


def dal(tohum, tur, boy, renkler, sik, kol=8, govde='#6B4F38', cicek=None, bosluk=.18):
    """Yapraklı sürgün: ana çubuktan yelpaze gibi ayrılan ince dallar, üstünde sırayla dizilen yapraklar; kenarda tek tek seçilir, aralarından gök görünür."""
    k = Kart(tohum); r = k.r; g = lin(govde); uclar = []; f0, f1, f2 = (r.uniform(0, 6.28) for _ in range(3)); bos = [(r.uniform(.14, .86), r.uniform(.30, .95), r.uniform(.045, .085)) for _ in range(7)]
    def disari(x, y):      # dalın dış çizgisi: yuvarlak ama girintili çıkıntılı, bir yanda uzamış sürgünler
        X, Y = (x - .5) / .47, (y - .50) / .48; a = math.atan2(Y, X); return math.hypot(X, Y) / (.86 + .09 * math.sin(a * 3 + f0) + .07 * math.sin(a * 5 + f1) + .05 * math.sin(a * 9 + f2))
    def surgun(x, y, a, L, w, z, d):
        n = max(4, int(L / .035)); kv = r.uniform(-.30, .30)
        for i in range(n):
            t = i / n; a += kv / n + r.uniform(-.07, .07); z += r.uniform(-.006, .008); X, Y = x + math.cos(a) * L / n, y + math.sin(a) * L / n
            if disari(X, Y) > .97 and (Y > .12 or abs(X - .5) > .10): break
            k.cubuk((x, y), (X, Y), w * (1 - .7 * t), w * (1 - .7 * (t + 1 / n)), z, z, g * r.uniform(.7, 1.2)); x, y = X, Y
            uclar.append((x, y, a, z, t, d, i))
            if d < 2 and i > 0 and r.random() < (.62 if d == 0 else .34): surgun(x, y, a + r.choice((-1, 1)) * r.uniform(.45, .95), L * r.uniform(.34, .58) * (1 - .3 * t), w * .6, z + r.uniform(-.03, .03), d + 1)
        uclar.append((x, y, a, z, 1.2, d, 0))
    surgun(.5, .0, math.pi / 2, .30, .0085, -.05, 1)
    for i in range(kol):
        f = (i - (kol - 1) / 2) / ((kol - 1) / 2); surgun(.5 + f * .015, .05 + abs(f) * .02, math.pi / 2 - f * 1.12 + r.uniform(-.1, .1), (.74 - .20 * abs(f)) * r.uniform(.86, 1.08), .0070, r.uniform(-.07, .05), 0)
    r.shuffle(uclar); sayi = 0
    for tur_no in range(sik):
        for (x, y, a, z, t, d, i) in uclar:
            dd = disari(x, y)
            if dd > 1.02 or r.random() < bosluk or any(math.hypot(x - a_, y - b_) < c_ for a_, b_, c_ in bos): continue
            yon = 1 if (i + tur_no) % 2 else -1; aa = a + (0 if t > 1.1 else yon * r.uniform(.45, 1.15)) + r.uniform(-.25, .25); b = boy * r.uniform(.70, 1.16) * (1 if t < 1.1 else .85)
            zz = z + r.uniform(-.035, .055) - .02 * tur_no; ton = np.clip(-.06 + dd * .58 + (zz + .07) * 3.4 + r.gauss(0, .20), 0, 1); re = karis(renkler[0], renkler[1], ton * 2) if ton < .5 else karis(renkler[1], renkler[2], ton * 2 - 1)
            if cicek and tur_no == 0 and r.random() < cicek[1]:
                for _ in range(r.choice((1, 2, 2, 3))):
                    cx, cy_ = x + r.gauss(0, .028), y + r.gauss(0, .028); fr = karis(cicek[0][r.randrange(3)], np.ones(3) * .92, r.uniform(0, .45)); s0 = cicek[2] * r.uniform(.85, 1.15); dn = r.uniform(0, 6.28); eg = r.uniform(-.25, .25); z2 = zz + .075 + r.uniform(0, .03)
                    ex, ey = r.uniform(-.45, .45), r.uniform(-.45, .45); tamam = True
                    for q in range(5): b_ = dn + q * 1.2566; tamam &= k.yaprak(cx, cy_, z2 + .0012 * q, b_, s0, 'tac', fr * r.uniform(.94, 1.04), 2, .34 + ex * math.cos(b_) + ey * math.sin(b_), r.uniform(-.12, .12), -.10, .16, 0)
                    if tamam:
                        for q in range(11): b_ = q * .5712 + dn; l = s0 * r.uniform(.22, .42); k.cubuk((cx, cy_), (cx + math.cos(b_) * l, cy_ + math.sin(b_) * l), .0008, .0008, z2 + .004, z2 + .022, lin('#F6E7B8')); k.cubuk((cx + math.cos(b_) * l, cy_ + math.sin(b_) * l), (cx + math.cos(b_) * (l + .0035), cy_ + math.sin(b_) * (l + .0035)), .0022, .0018, z2 + .022, z2 + .022, lin('#E0A53A'))
                continue
            sayi += k.yaprak(x, y, zz, aa, b, tur, re * r.uniform(.88, 1.10), 1, r.uniform(-.55, .42), r.uniform(-.55, .55), r.uniform(.06, .34), r.uniform(.16, .46))
    return k


# ---------------------------------------------------------------- çekim
def sahne():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = ORN; s.cycles.use_denoising = False; s.cycles.use_adaptive_sampling = False
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices()
    for d in p.devices: d.use = True
    s.cycles.device = 'GPU'; s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = BOY; s.cycles.max_bounces = 1; s.cycles.pixel_filter_type = 'BLACKMAN_HARRIS'; s.cycles.filter_width = 1.15
    s.render.image_settings.color_mode = 'RGBA'; s.render.image_settings.color_depth = '16'; s.render.image_settings.compression = 5
    c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 2.0; o = bpy.data.objects.new('c', c); o.location = (1, 1, 5); s.collection.objects.link(o); s.camera = o; return s

def malzeme(ad, resim, kabart):
    """Aynı malzemenin iki hâli: renk (komşu yaprakların gölgesi hafifçe içinde) ve eğim."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; t = m.node_tree; N = t.nodes; L = t.links; N.clear(); out = N.new('ShaderNodeOutputMaterial'); em = N.new('ShaderNodeEmission'); L.new(em.outputs[0], out.inputs[0])
    at = N.new('ShaderNodeVertexColor'); at.layer_name = 'c'; ao = N.new('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = .11; ren = at.outputs[0]; nrm = N.new('ShaderNodeNewGeometry').outputs['Normal']
    if resim is not None:
        rk, yk = resim; h, w = yk.shape; im = bpy.data.images.new(ad, w, h, alpha=True, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; px = np.concatenate([rk, yk[..., None]], -1).astype('float32'); im.pixels.foreach_set(px.ravel()); im.alpha_mode = 'CHANNEL_PACKED'; im.update()
        ti = N.new('ShaderNodeTexImage'); ti.image = im; ti.interpolation = 'Cubic'; ti.extension = 'EXTEND'; mu = N.new('ShaderNodeMix'); mu.data_type = 'RGBA'; mu.blend_type = 'MULTIPLY'; mu.inputs[0].default_value = 1; mu.clamp_result = False
        L.new(at.outputs[0], mu.inputs[6]); L.new(ti.outputs[0], mu.inputs[7]); ren = mu.outputs[2]; bu = N.new('ShaderNodeBump'); bu.inputs['Strength'].default_value = 1; bu.inputs['Distance'].default_value = kabart; L.new(ti.outputs[1], bu.inputs['Height']); nrm = bu.outputs[0]
    g = N.new('ShaderNodeMapRange'); g.inputs[1].default_value = 0; g.inputs[2].default_value = 1; g.inputs[3].default_value = .26; g.inputs[4].default_value = 1.10; L.new(ao.outputs['AO'], g.inputs[0])
    vm = N.new('ShaderNodeVectorMath'); vm.operation = 'SCALE'; L.new(ren, vm.inputs[0]); L.new(g.outputs[0], vm.inputs['Scale'])
    sp = N.new('ShaderNodeSeparateXYZ'); L.new(nrm, sp.inputs[0]); cb = N.new('ShaderNodeCombineXYZ')
    for i in (0, 1): k = N.new('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value = .5; k.inputs[2].default_value = .5; L.new(sp.outputs[i], k.inputs[0]); L.new(k.outputs[0], cb.inputs[i])
    L.new(ao.outputs['AO'], cb.inputs[2]); return m, (t, em, vm.outputs[0], cb.outputs[0])

def koy(s, mats, k, ox, oy):
    me = bpy.data.meshes.new('k'); me.from_pydata(k.v, [], k.f); li = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', li); c = np.concatenate([np.array(k.c, 'f4'), np.ones((len(k.c), 1), 'f4')], 1)[li]
    me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', c.ravel()); me.uv_layers.new(name='u').data.foreach_set('uv', np.array(k.uv, 'f4')[li].ravel())
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index', np.array(k.m, 'i4')); me.polygons.foreach_set('use_smooth', np.ones(len(k.f), bool)); o = bpy.data.objects.new('k', me); o.location = (ox, oy, 0); s.collection.objects.link(o); return len(k.f)

def tasir(a):
    """Saydam yerlere komşu yaprağın rengi yayılır: küçülen resimde koyu çerçeve olmaz."""
    ren, al = a[..., :3], a[..., 3:4]; kat = [(ren * al, al)]
    while kat[-1][0].shape[0] > 1: c, w = kat[-1]; f = lambda x: (x[0::2, 0::2] + x[1::2, 0::2] + x[0::2, 1::2] + x[1::2, 1::2]) / 4; kat.append((f(c), f(w)))
    dol = kat[-1][0] / np.maximum(kat[-1][1], 1e-6)
    for c, w in kat[-2::-1]: b = np.repeat(np.repeat(dol, 2, 0), 2, 1); k = np.clip(w * 8, 0, 1); dol = b * (1 - k) + c / np.maximum(w, 1e-6) * k
    return np.concatenate([np.where(al > .5, ren, dol), al], -1)

def eski_igneler():
    """İğneli dalların kuruluşu aynı (oyunda beğenilen siluet); iğne daha sık ve ince, ton daha doğal."""
    arg = sys.argv; sys.argv = ['x', OUT, 'yok']; g = {}; src = open(os.path.join(KOK, 'art/code3d/foliage/yaprak_atlasi.py')).read(); src = src[:src.index('\nfor name in WHICH')]
    src = src.replace('SRGB("#1C4A34"), SRGB("#38703F"), SRGB("#8FA64E")', 'SRGB("#1B3A28"), SRGB("#3D6637"), SRGB("#8C9E50")').replace('0.0032, 0.0012, zz', '0.0021, 0.0007, zz').replace('0.003, 0.001, z + 0.01', '0.0021, 0.0007, z + 0.01').replace('l = needle * r.uniform(0.75, 1.2)', 'l = needle * r.uniform(0.80, 1.45)').replace('for k in range(5):      # uç', 'for k in range(14):      # uç'); exec(compile(src, 'eski', 'exec'), g); sys.argv = arg; ks = [g['pine_branch'](3, .06, .52, 620), g['pine_branch'](11, .22, .48, 560), g['pine_top'](5), g['dead'](8)]; o = []
    for c in ks: k = Kart(1); k.v, k.f, k.c = c.v, c.f, c.c; k.uv = [(.5, .5)] * len(c.v); k.m = [0] * len(c.f); o.append(k)
    return o

def kartlar(ad):
    if ad == 'pine': return eski_igneler()
    P = (lin('#E88FAF'), lin('#F7C6D6'), lin('#F2A9C2'))
    return [dal(2, 'ihlamur', .084, (lin('#1E3A1C'), lin('#47702E'), lin('#93AE4E')), 2, 9), dal(4, 'hus', .064, (lin('#2F4E22'), lin('#658A37'), lin('#B2BE58')), 2, 9, '#5B4538', bosluk=.25),
            dal(6, 'defne', .088, (lin('#183420'), lin('#37602E'), lin('#86A24C')), 2, 10, '#5E4A34'), dal(21, 'kiraz', .086, (lin('#33552A'), lin('#557F38'), lin('#93A850')), 1, 9, '#5A3E34', (P, .52, .036), .06)]

for ad in AD:
    s = sahne(); ms = [malzeme('govde', None, 0), malzeme('yaprak', None, 0), malzeme('tac', yaprak_resmi('tac'), .0025)]; ks = kartlar(ad); ek = []
    n = 0
    for i, k in enumerate(ks):
        tur = ('ihlamur', 'hus', 'defne', 'kiraz')[i]; y = malzeme('y' + tur, yaprak_resmi(tur), .0050); ek.append(y); n += koy(s, [ms[0][0], y[0], ms[2][0]], k, i % 2, i // 2)
    for kip in ('renk', 'egim'):
        for _, (t, em, a, b) in ms + ek:
            for l in list(em.inputs[0].links): t.links.remove(l)
            t.links.new(a if kip == 'renk' else b, em.inputs[0])
        s.view_settings.view_transform = 'Standard' if kip == 'renk' else 'Raw'; f = os.path.join(OUT, f'_{ad}_{kip}.png'); s.render.filepath = f; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(f); im.colorspace_settings.name = 'Non-Color'; w, h = im.size; a = np.empty(w * h * 4, 'f4'); im.pixels.foreach_get(a); a = a.reshape(h, w, 4)[::-1]; bpy.data.images.remove(im); os.remove(f); a = tasir(a)
        if kip == 'egim': a = a[..., :3]
        else: kaplama = [a[(1 - i // 2) * h // 2:(2 - i // 2) * h // 2, i % 2 * w // 2:(i % 2 + 1) * w // 2, 3].mean() for i in range(4)]
        Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('uint8')).save(os.path.join(OUT, f'leaf_{ad}' + ('' if kip == 'renk' else '_n') + '.png'), optimize=True)
    print('KART', ad, n, 'yüz; doluluk', [round(float(x), 2) for x in kaplama], flush=True)
