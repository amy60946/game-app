# Fener Nöbeti, Kristal Işığı ve Mercan Koyu oyunlarının modelleri (22 Aralık 2026). Hepsi kodla (Blender bpy), dış varlık yok.
#   python -I yerler.py -- <ad> [--draft png] [--preview png]        çıktı: Assets/_Pofi/Resources/Env/<ad>
# Yön: +Y ileri (oyunda +Z). Ölçü metre. Ortak malzemeler runner/uzay_kit + egypt_kit + assets_town'dan.
import os, sys, math, random
HERE = os.path.dirname(os.path.abspath(__file__))
for p in ('', 'runner', 'bld', 'v6'):
    q = os.path.normpath(os.path.join(HERE, '..', p))
    if q not in sys.path: sys.path.insert(0, q)
import egypt_kit as EK, uzay_kit as UK
from egypt_kit import np, bpy, bmesh, V, MN, TAU, EG
import kit, assets_v3 as A, assets_town as AT
from kit import blob, tube, cyl
_sh = EK._shade
BUILD = {}


def model(budget, tex=512, decim=(), weights=(), exclude=(), ao=0.35, **kw):
    def deco(fn):
        def run():
            hi = fn()
            return hi, dict(decim=list(decim), weights=list(weights), tex=tex, budget=budget, exclude=list(exclude), ao_dist=ao, **kw)
        BUILD[fn.__name__] = run
        return fn
    return deco


# ------------------------------------------------------------------ malzemeler

def m_skin(name, top, belly, spot=None, sscale=3.0, amt=0.75, line=(-0.35, 0.3)):
    """Deniz canlısı: sırt rengi → açık karın (yüz yönüne göre), yumuşak ton dalgası, isteğe bağlı iri benek."""
    def b(nt, bsdf):
        G = EG(nt); cw = G.coords(); nz = G.nz()
        t = G.mix(G.rng(G.noise4(cw, 1.6, 3), 0.3, 0.7), _sh(top, 0.9), _sh(top, 1.1))
        if spot: t = G.mix(G.rng(G.vor4(cw, sscale), 0.34, 0.24, 0, amt), t, spot)
        t = G.mix(G.rng(nz, 0.45, 1.0, 0, 0.35), t, _sh(top, 1.35))
        col = G.mix(G.rng(nz, line[0], line[1]), belly, t)
        col = G.mix(G.rng(G.ao(0.12), 0.8, 0.3, 0, 0.35), col, _sh(top, 0.45))
        G.l.new(col, bsdf.inputs['Base Color'])
    return EK.nodes_mat(name, b)


def m_coral(name, c0, c1, tip, z0=0.0, z1=0.8):
    """Mercan: dipte koyu, uçta açık; gözenek benekleri kabartmalı."""
    def b(nt, bsdf):
        G = EG(nt); cw = G.coords(); x, y, z = G.sep(G.pos())
        col = G.mix(G.rng(z, z0, z1), c0, c1)
        col = G.mix(G.rng(G.noise4(cw, 2.0, 3), 0.35, 0.7, 0, 0.35), col, _sh(c1, 1.15))
        col = G.mix(G.rng(G.vor4(cw, 16.0), 0.22, 0.06, 0, 0.55), col, tip)
        col = G.mix(G.rng(G.nz(), 0.4, 1.0, 0, 0.3), col, tip)
        col = G.mix(G.rng(G.ao(0.15), 0.85, 0.3, 0, 0.6), col, _sh(c0, 0.5))
        G.l.new(col, bsdf.inputs['Base Color'])
        G.l.new(EK.bump_noise(G, None, None, 0.35, 26.0, 0.01), bsdf.inputs['Normal'])
    return EK.nodes_mat(name, b)


def m_searock(name, base='#6d6f86', wet='#3d4560', moss='#5f8f6a', line=0.32):
    """Deniz kayası: su çizgisinin altı ıslak-koyu ve yosunlu, üstü açık, tepede tuz ve güneş izi."""
    def b(nt, bsdf):
        G = EG(nt); cw = G.coords(); x, y, z = G.sep(G.pos())
        col = G.mix(G.rng(G.noise4(cw, 1.4, 4), 0.3, 0.7), _sh(base, 0.8), _sh(base, 1.2))
        col = G.mix(0.25, col, G.noise4(cw, 14.0, 3, 0.6, 'Color'), 'OVERLAY')
        zz = G.math('ADD', z, G.math('MULTIPLY', G.noise4(cw, 3.0, 3), 0.22))
        col = G.mix(G.math('MULTIPLY', G.rng(zz, line + 0.35, line + 0.1), G.rng(G.noise4(cw, 5.0, 3), 0.4, 0.55)), col, moss)
        col = G.mix(G.rng(zz, line + 0.12, line - 0.05), col, wet)
        col = G.mix(G.math('MULTIPLY', G.rng(G.nz(), 0.5, 0.95), 0.5), col, '#d9d3e0')
        col = G.mix(G.rng(G.ao(0.2), 0.85, 0.3, 0, 0.6), col, '#262b42')
        G.l.new(col, bsdf.inputs['Base Color'])
        G.l.new(EK.bump_noise(G, None, None, 0.4, 9.0, 0.02), bsdf.inputs['Normal'])
    return EK.nodes_mat(name, b)


def flat(hexc, var=0.1): return A.m_flat(hexc, var, 8, 'f' + hexc[1:])


# ------------------------------------------------------------------ parçalar

def rock(name, size, m, seed, cuts=11, flat_z=None, sub=4):
    """Yontulmuş iri kaya: küre + rastgele düzlem kesimleri + yüzey pürüzü; taban z=0'da."""
    R = random.Random(seed); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1.0); o = bpy.context.object; o.name = name
    planes = []
    for _ in range(cuts):
        n = V((R.gauss(0, 1), R.gauss(0, 1), R.gauss(0, 0.8))).normalized(); planes.append((n, R.uniform(0.66, 0.88)))
    so = V((seed * 3.1, seed * 1.7, seed))
    for v in o.data.vertices:
        p = v.co.normalized()
        for n, d in planes:
            k = p.dot(n)
            if k > d: p = p - n * (k - d)
        p = p * (1.0 + 0.10 * MN.noise(p * 1.7 + so) + 0.035 * MN.noise(p * 5.0 + so))
        v.co = (p.x * size[0], p.y * size[1], max(0.0 if flat_z is None else flat_z, (p.z + 0.35) * size[2] / 1.2))
    o.data.materials.append(m); A.smooth(o); return o


def loft(name, rings, m, n=20):
    """Boyuna gövde: rings = [(y, z, yarı en, yarı boy)] kuyruktan başa."""
    P = np.zeros((len(rings), n + 1, 3))
    for i, (y, z, rx, rz) in enumerate(rings):
        for j in range(n + 1):
            a = j / n * TAU; P[i, j] = (math.cos(a) * rx, y, z + math.sin(a) * rz)
    o = EK.grid_obj(name, P, None, [m]); EK.weld(o)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free(); A.smooth(o)
    s = o.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 1
    return o


def eyes(x, y, z, r, look=(0.6, 0.6, 0.25)):
    W, B = flat('#fbfbf5', 0.02), flat('#20243a', 0.02); out = []
    for s in (-1, 1):
        d = V((look[0] * s, look[1], look[2])).normalized()
        out.append(blob('eye', (x * s, y, z), (r, r, r), W, seg=14))
        c = V((x * s, y, z)) + d * r * 0.42; out.append(blob('pupil', tuple(c), (r * 0.68,) * 3, B, seg=12))
        g = c + d * r * 0.5 + V((0, 0, r * 0.28)); out.append(blob('glint', tuple(g), (r * 0.2,) * 3, W, seg=8))
    return out


def smile(y, z, w, r, m, drop=0.03):
    pts = [(math.sin(a) * w, y - (1 - math.cos(a)) * w * 0.8, z - drop * math.cos(a * 1.5)) for a in np.linspace(-1.0, 1.0, 9)]
    return tube('smile', pts, [r] * 9, m, res=3)


# ------------------------------------------------------------------ Fener Nöbeti

def _boat(paint, stripe, flag):
    L = 2.4; hi = []
    HM = A.m_wood('#b98a5a', 'hull', paint=paint, age=0.3, grime=(0.02, 0.25))
    hull, sec = AT.hull_mesh('hull', L, 1.05, 0.62, HM, strakes=5); hi.append(hull)
    IN = A.m_wood('#c89a68', 'inner', age=0.7)
    TR = A.m_wood('#d8b888', 'gun', paint='#f6ead0', age=0.7)
    for s in (1, -1):
        pts = []
        for i in range(11):
            p = sec(-0.97 + 1.94 * i / 10, 1.0); pts.append((p.x, s * (p.y + 0.055), p.z + 0.02))
        hi.append(EK.sweep('gunwale', pts, [0.045] * 11, [TR], sides=8))
    top = [sec(-0.96 + 1.92 * i / 14, 0.93) for i in range(15)]                # güverte: gövdenin içini kapatan tek parça (arka yüz görünmesin)
    dv = [(p.x, p.y + 0.02, p.z - 0.05) for p in top] + [(p.x, -p.y - 0.02, p.z - 0.05) for p in top]
    hi.append(EK.mesh_obj('deck', dv, [(i + 15, i + 16, i + 1, i) for i in range(14)], [IN]))
    MW = A.m_wood('#8a5f3c', 'mast', age=0.7)
    hi.append(EK.sweep('mast', [(0.15, 0, 0.3), (0.15, 0, 1.6), (0.15, 0, 2.95)], [0.055, 0.05, 0.035], [MW], sides=10))
    hi.append(EK.sweep('boom', [(0.18, 0, 0.82), (-0.95, 0, 0.88)], [0.035, 0.028], [MW], sides=8))
    # yelken: rüzgârla dolmuş üçgen, iki renk şerit
    def b(nt, bsdf):
        G = EG(nt); x, y, z = G.sep(G.pos()); cw = G.coords()
        s1 = G.math('MULTIPLY', G.rng(z, 1.28, 1.30), G.rng(z, 1.62, 1.60)); s2 = G.math('MULTIPLY', G.rng(z, 1.78, 1.80), G.rng(z, 1.92, 1.90))
        col = G.mix(G.math('ADD', s1, s2), '#fdf3dc', stripe)
        col = G.mix(G.rng(G.noise4(cw, 3.0, 3), 0.35, 0.7, 0, 0.18), col, '#e6cfa6'); col = G.mix(G.rng(G.ao(0.1), 0.85, 0.4, 0, 0.35), col, '#8b7a92')
        G.l.new(col, bsdf.inputs['Base Color'])
    SM = EK.nodes_mat('sail', b)
    def sail(name, a, bb, c, belly):
        nu, nv = 13, 15; P = np.zeros((nv, nu, 3)); a, bb, c = np.array(a), np.array(bb), np.array(c)
        for i in range(nv):
            t = i / (nv - 1)
            for j in range(nu):
                u = j / (nu - 1); q = (a * (1 - u) + bb * u) * (1 - t) + c * t
                q = q + np.array([0, belly * math.sin(math.pi * u) * math.sin(math.pi * min(1, t * 1.1)) * (1 - t * 0.5), 0]); P[i, j] = q
        o = EK.grid_obj(name, P, None, [SM]); EK.weld(o); m = o.modifiers.new('sol', 'SOLIDIFY'); m.thickness = 0.02; return o
    hi.append(sail('mainsail', (0.08, 0, 0.92), (-0.92, 0, 0.95), (0.1, 0, 2.8), 0.26))
    hi.append(sail('jib', (0.26, 0, 0.8), (1.12, 0, 0.72), (0.2, 0, 2.45), 0.18))
    FL = flat(flag); hi.append(blob('flag', (-0.02, 0, 2.93), (0.17, 0.02, 0.09), FL, seg=12)); hi.append(blob('knob', (0.15, 0, 3.0), (0.06,) * 3, UK.m_metal('brass', '#e0b04a', dust=0), seg=12))
    hi += UK.lamp('bow', (1.0, 0, 0.68), 0.1, '#ffd56a', cage=False)
    # pruvada küçük gülen yüz
    for s in (1, -1):
        hi.append(blob('beye', (0.86, s * 0.34, 0.5), (0.085, 0.05, 0.085), flat('#fdfaf0', 0.02), seg=12)); hi.append(blob('bpup', (0.89, s * 0.375, 0.5), (0.045, 0.03, 0.05), flat('#24283e', 0.02), seg=10))
    RB = UK.m_rubber('buoyring', '#f2775a')
    bpy.ops.mesh.primitive_torus_add(major_radius=0.17, minor_radius=0.05, major_segments=20, minor_segments=8, location=(-0.35, 0.53, 0.42), rotation=(math.radians(80), 0, 0)); r = bpy.context.object; r.name = 'ring'; r.data.materials.append(RB); hi.append(r)
    for o in hi:                                             # boy X idi → ileri +Y
        o.matrix_world = __import__('mathutils').Matrix.Rotation(math.radians(90), 4, 'Z') @ (o.matrix_basis.copy())
    return hi

_BD = [(r'^hull', 300), (r'^inner', 90), (r'^gunwale', 60), (r'^deck', 1.0), (r'^mast', 24), (r'^boom', 14), (r'^mainsail', 90), (r'^jib', 60), (r'^(beye|bpup|knob|flag)', 24), (r'^bow_bulb', 40), (r'^bow_base', 16), (r'^ring', 90)]
_BW = [(r'sail|jib', 1.3), (r'^hull', 1.3), (r'^(beye|bpup)', 2.0)]

@model(1500, decim=_BD, weights=_BW)
def fn_boat_a(): return _boat('#e2583e', '#e2583e', '#3fcad6')
@model(1500, decim=_BD, weights=_BW)
def fn_boat_b(): return _boat('#2f8fb8', '#f5b533', '#f2775a')
@model(1500, decim=_BD, weights=_BW)
def fn_boat_c(): return _boat('#3f9f6c', '#8a5fc0', '#f5bf33')


@model(620, decim=[(r'^r', 260)], ao=0.6)
def fn_rock_a():
    M = m_searock('srock'); return [rock('r0', (1.0, 0.9, 1.7), M, 4), rock('r1', (0.55, 0.6, 0.8), M, 9, sub=3), rock('r2', (0.4, 0.38, 0.5), M, 12, sub=3)] and _place([(0, 0), (0.75, -0.35), (-0.7, -0.45)])
@model(620, decim=[(r'^r', 260)], ao=0.6)
def fn_rock_b():
    M = m_searock('srock', base='#7a6f88'); return [rock('r0', (1.15, 0.8, 1.15), M, 21), rock('r1', (0.6, 0.55, 1.35), M, 27, sub=3), rock('r2', (0.35, 0.4, 0.4), M, 33, sub=3)] and _place([(0, 0), (-0.65, 0.2), (0.8, -0.4)])

def _place(xy):
    out = []
    for k, (x, y) in enumerate(xy):
        o = bpy.data.objects['r%d' % k]; o.location.x += x; o.location.y += y; out.append(o)
    return out


@model(3400, tex=1024, ao=0.5, exclude=[r'^(bolt|rivet)$'],
       decim=[(r'^plank', 12), (r'^pile', 40), (r'^beam', 12), (r'^mole', 130), (r'^h.*_bulb', 40), (r'^h.*_base', 16), (r'^h.*_cage', 40), (r'^rope', 70), (r'^arch', 90), (r'^lpost', 24), (r'^buoy', 60)])
def fn_harbor():
    """Liman ağzı: iki taş mendirek kolu, ahşap iskele, fenerli kapı. Ağız +Y'ye (denize) açık, merkez orijin."""
    hi = []; R = random.Random(3); W = [A.m_wood(c, 'w%d' % i, age=1.0, grime=(0.0, 0.3)) for i, c in enumerate(('#a87a4e', '#b98a5a', '#96693f'))]
    for i in range(17):
        hi.append(EK.rounded_box('plank', (0.42, 2.5, 0.09), 0.02, 0.14, [W[i % 3]], loc=(-3.6 + i * 0.45, -2.1 + R.uniform(-0.05, 0.05), 0.62), rot=(0, 0, R.uniform(-1.2, 1.2)), chips=0.02, seed=i))
    for x in (-3.5, -1.2, 1.2, 3.5):
        for y in (-3.1, -1.1): hi.append(EK.sweep('pile', [(x, y, -0.8), (x, y, 0.3), (x + 0.03, y, 1.05)], [0.15, 0.15, 0.13], [W[2]], sides=12))
    for y in (-3.0, -1.2): hi.append(EK.rounded_box('beam', (7.6, 0.16, 0.18), 0.03, 0.2, [W[2]], loc=(0, y, 0.47)))
    M = m_searock('mole', base='#8b8698', line=0.1)
    for s in (-1, 1):
        for k in range(8):
            a = k / 7; x = s * (4.4 - 1.3 * a ** 2); y = -2.6 + 4.6 * a
            o = rock('mole', (R.uniform(0.62, 0.8), R.uniform(0.55, 0.72), R.uniform(0.7, 0.95)), M, 40 + k + (s > 0) * 20, sub=3); o.location.x = x; o.location.y = y; o.location.z = -0.25; hi.append(o)
        hi.append(EK.sweep('lpost', [(s * 3.1, 2.0, 0.2), (s * 3.1, 2.0, 2.0)], [0.1, 0.08], [W[2]], sides=10)); hi += UK.lamp('h%d' % s, (s * 3.1, 2.0, 2.0), 0.24, '#ff8a5c' if s < 0 else '#7fd6ae', cage=True, base_h=0.08)
        hi.append(EK.sweep('lpost', [(s * 3.5, -1.1, 0.9), (s * 3.5, -1.1, 1.9)], [0.07, 0.06], [W[1]], sides=8)); hi += UK.lamp('hh%d' % s, (s * 3.5, -1.1, 1.9), 0.17, '#ffd56a', cage=True, base_h=0.06)
    RP = AT.m_rope()
    for a, b in ((-3.5, -1.2), (-1.2, 1.2), (1.2, 3.5)):
        hi.append(EK.sweep('rope', [(a + (b - a) * t, -1.1, 1.0 - 0.28 * math.sin(math.pi * t)) for t in np.linspace(0, 1, 9)], [0.035] * 9, [RP], sides=6))
    for x, c in ((-2.4, '#f2775a'), (2.3, '#f5bf33')): hi.append(blob('buoy', (x, -0.95, 0.42), (0.2, 0.12, 0.26), UK.m_rubber('bu' + c, c), seg=14))
    return hi


@model(2600, tex=1024, ao=0.3, exclude=[r'^(bolt|rivet)$'], decim=[(r'^floor', 260), (r'^rail', 150), (r'^bal', 20), (r'^knob', 24), (r'^lip', 150), (r'^rose', 40)])
def fn_gallery():
    """Fenerin üst balkonu (ön yay): taş döşeme, demir korkuluk; bakan orijinde, +Y deniz."""
    hi = []; IR = UK.m_paint('iron', '#2f4a6e', chips=0.5, dust=0.0, under='#9ca5b0'); BR = UK.m_metal('brass', '#d9a548', dust=0)
    ST = EK.m_stone('gst', EK.LIMESTONE, dust=0.2)
    def arc(name, r, z, rad, m, a0=-74, a1=74, n=40, sides=10):
        return EK.sweep(name, [(math.sin(math.radians(a)) * r, math.cos(math.radians(a)) * r, z) for a in np.linspace(a0, a1, n)], [rad] * n, [m], sides=sides)
    P = np.zeros((6, 41, 3))
    for i, r in enumerate((1.2, 1.8, 2.4, 2.9, 3.16, 3.2)):
        for j in range(41):
            a = math.radians(-76 + 152 * j / 40); P[i, j] = (math.sin(a) * r, math.cos(a) * r, 0.0 if i < 5 else -0.32)
    f = EK.grid_obj('floor', P, None, [ST], flip=False); EK.weld(f); hi.append(f)
    bm = bmesh.new(); bm.from_mesh(f.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(q.normal.z for q in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(f.data); bm.free()
    hi += [arc('lip', 3.16, -0.02, 0.07, ST), arc('rail', 3.0, 1.02, 0.06, BR), arc('rail', 3.0, 0.16, 0.035, IR), arc('rail', 3.0, 0.82, 0.03, IR)]
    for k in range(25):
        a = math.radians(-72 + 6 * k); x, y = math.sin(a) * 3.0, math.cos(a) * 3.0
        big = k % 6 == 0
        hi.append(EK.sweep('bal', [(x, y, 0.0), (x, y, 1.0 if big else 0.84)], [0.05 if big else 0.02] * 2, [IR], sides=8))
        if big: hi.append(blob('knob', (x, y, 1.12), (0.09, 0.09, 0.1), BR, seg=14))
        elif k % 6 == 3:
            bpy.ops.mesh.primitive_torus_add(major_radius=0.12, minor_radius=0.018, major_segments=20, minor_segments=6, location=(x, y, 0.49), rotation=(math.radians(90), 0, -a)); t = bpy.context.object; t.name = 'rose'; t.data.materials.append(BR); hi.append(t)
    return hi


# ------------------------------------------------------------------ deniz dostları (Fener + Mercan Koyu)

FD = [(r'^(eye|pupil|glint)', 26), (r'^smile', 24)]; FW = [(r'^(eye|pupil|glint)', 2.2), (r'^body', 1.3)]

@model(1100, decim=FD + [(r'^body', 420), (r'^fin', 60)], weights=FW)
def sf_whale():
    M = m_skin('wh', '#4f7fc4', '#eaf3f8', '#7fb0e2', 2.4, 0.5); hi = []
    hi.append(loft('body', [(-1.75, 0.55, 0.05, 0.05), (-1.4, 0.48, 0.16, 0.14), (-0.95, 0.42, 0.36, 0.32), (-0.3, 0.42, 0.68, 0.58), (0.4, 0.44, 0.82, 0.68), (1.0, 0.44, 0.74, 0.6), (1.35, 0.42, 0.5, 0.42), (1.5, 0.41, 0.2, 0.18)], M, 28))
    for s in (-1, 1):
        hi.append(blob('fin', (s * 0.42, -1.85, 0.6), (0.48, 0.2, 0.05), M, rot=(8, 0, s * -28), seg=18)); hi.append(blob('fin', (s * 0.92, 0.45, 0.12), (0.42, 0.2, 0.06), M, rot=(0, s * 28, s * -30), seg=18))
    hi.append(blob('fin', (0, -0.75, 0.86), (0.05, 0.2, 0.14), M, rot=(-25, 0, 0), seg=14))
    hi += eyes(0.63, 0.98, 0.52, 0.1, (0.9, 0.45, 0.2)); hi.append(smile(1.42, 0.3, 0.42, 0.02, flat('#33538c'), 0.05))
    for s in (-1, 1): hi.append(blob('cheek', (s * 0.62, 1.12, 0.32), (0.07, 0.07, 0.05), flat('#ff9d9d'), seg=10))
    return hi

@model(900, decim=FD + [(r'^body', 380), (r'^fin', 50)], weights=FW)
def sf_dolphin():
    M = m_skin('do', '#5f93c9', '#f1f6fa'); hi = []
    hi.append(loft('body', [(-1.1, 0.3, 0.04, 0.05), (-0.8, 0.3, 0.1, 0.12), (-0.35, 0.33, 0.21, 0.24), (0.15, 0.36, 0.27, 0.3), (0.55, 0.36, 0.25, 0.27), (0.82, 0.34, 0.18, 0.2), (0.95, 0.29, 0.09, 0.09), (1.15, 0.27, 0.075, 0.06), (1.24, 0.27, 0.03, 0.03)], M, 22))
    for s in (-1, 1):
        hi.append(blob('fin', (s * 0.2, -1.17, 0.3), (0.24, 0.1, 0.03), M, rot=(0, 0, s * -32), seg=14)); hi.append(blob('fin', (s * 0.32, 0.25, 0.16), (0.21, 0.09, 0.03), M, rot=(0, s * 35, s * -35), seg=14))
    hi.append(blob('fin', (0, -0.08, 0.68), (0.03, 0.14, 0.17), M, rot=(32, 0, 0), seg=14))
    hi += eyes(0.19, 0.72, 0.4, 0.055, (0.9, 0.5, 0.15)); hi.append(smile(1.12, 0.245, 0.1, 0.012, flat('#33538c'), 0.02)); return hi

@model(1100, decim=FD + [(r'^shell', 260), (r'^plate', 30), (r'^(head|body)', 110), (r'^fin', 60)], weights=FW)
def sf_turtle():
    SK = m_skin('tu', '#6fae5c', '#e8e2a8', '#4b8a46', 7.0, 0.7); SH = m_skin('sh', '#a8743f', '#e9cf94', '#7c4f2c', 3.4, 0.0); PL = m_skin('pl', '#c48d4c', '#c48d4c'); hi = []
    hi.append(blob('shell', (0, 0, 0.3), (0.56, 0.68, 0.33), SH, seg=30)); hi.append(blob('body', (0, 0, 0.2), (0.5, 0.62, 0.16), SK, seg=20))
    for k, (x, y, r) in enumerate([(0, 0, 0.2), (0, 0.36, 0.16), (0, -0.37, 0.16), (0.31, 0.19, 0.15), (-0.31, 0.19, 0.15), (0.31, -0.2, 0.15), (-0.31, -0.2, 0.15)]):
        n = V((x / 0.56 ** 2, y / 0.68 ** 2, 1.0 / 0.33 * math.sqrt(max(0.05, 1 - (x / 0.56) ** 2 - (y / 0.68) ** 2)))).normalized(); z = 0.3 + 0.33 * math.sqrt(max(0.02, 1 - (x / 0.56) ** 2 - (y / 0.68) ** 2))
        o = cyl('plate', (0, 0, 0), r, 0.05, PL, verts=6, bevel=0.02); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = n.to_track_quat('Z', 'Y'); o.location = (x, y, z); hi.append(o)
    hi.append(blob('head', (0, 0.86, 0.36), (0.2, 0.24, 0.19), SK, seg=20))
    for s in (-1, 1): hi.append(blob('fin', (s * 0.62, 0.42, 0.2), (0.36, 0.14, 0.05), SK, rot=(0, s * 14, s * -32), seg=16)); hi.append(blob('fin', (s * 0.42, -0.62, 0.17), (0.2, 0.11, 0.045), SK, rot=(0, s * 10, s * 40), seg=14))
    hi += eyes(0.13, 0.98, 0.43, 0.062, (0.6, 0.75, 0.2)); hi.append(smile(1.08, 0.31, 0.1, 0.012, flat('#3f6d3a'), 0.02)); return hi

@model(900, decim=FD + [(r'^bell', 260), (r'^skirt', 160), (r'^arm', 60)], weights=FW)
def sf_jelly():
    M = m_skin('je', '#e58fd0', '#ffd9f2', '#ffc2ec', 4.0, 0.7); M2 = m_skin('je2', '#b98af0', '#e3cdfc'); hi = []
    hi.append(EK.lathe_grid('bell', [(0.0, 1.32), (0.16, 1.3), (0.32, 1.22), (0.44, 1.07), (0.5, 0.9), (0.49, 0.78), (0.42, 0.76), (0.3, 0.8), (0.0, 0.88)][::-1], 36, [M], uv=False, rfn=lambda t, z, r: r * (1 + 0.05 * math.sin(t * 8) * (1 if z < 0.95 else 0))))
    for k in range(7):
        a = k / 7 * TAU; r = 0.3 if k % 2 else 0.2; ph = k * 1.3
        hi.append(EK.sweep('arm', [(math.cos(a) * r + 0.06 * math.sin(ph + t * 7), math.sin(a) * r + 0.06 * math.cos(ph + t * 6), 0.82 - t * (0.8 if k % 2 else 0.66)) for t in np.linspace(0, 1, 10)], list(np.linspace(0.045, 0.012, 10)), [M2], sides=7))
    hi += eyes(0.17, 0.42, 1.0, 0.065, (0.25, 0.95, 0.1)); hi.append(smile(0.49, 0.9, 0.07, 0.012, flat('#9c4f8c'), 0.02)); return hi

@model(800, decim=FD + [(r'^body', 420), (r'^tail', 40)], weights=FW)
def sf_ray():
    M = m_skin('ra', '#7a6fc2', '#f3eefc', '#a99fe6', 4.5, 0.75); nu, nv = 41, 25; T = np.zeros((nv, nu, 3)); B = np.zeros((nv, nu, 3))
    for i in range(nv):
        for j in range(nu):
            u = -1 + 2 * j / (nu - 1); w = -1 + 2 * i / (nv - 1); span = 1 - abs(u) ** 1.6
            y = w * 0.62 * max(0.0, span) ** 0.75 - abs(u) * 0.12; th = 0.17 * max(0.0, span) ** 1.3 * max(0.0, 1 - w * w) ** 0.6; z = 0.25 + 0.16 * abs(u) ** 2.2
            T[i, j] = (u * 1.05, y, z + th); B[i, j] = (u * 1.05, y, z - th * 0.45)
    a = EK.grid_obj('body', T, None, [M]); b = EK.grid_obj('bodyb', B, None, [M], flip=True); EK.weld(a); EK.weld(b); hi = [a, b]
    hi.append(EK.sweep('tail', [(0, -0.5 - t, 0.26 + 0.1 * math.sin(t * 3)) for t in np.linspace(0, 1.0, 10)], list(np.linspace(0.05, 0.012, 10)), [M], sides=8))
    hi += eyes(0.16, 0.42, 0.4, 0.06, (0.4, 0.8, 0.45)); return hi

@model(900, decim=FD + [(r'^body', 330), (r'^(crest|fin)', 40), (r'^snout', 40), (r'^head', 90)], weights=FW)
def sf_seahorse():
    M = m_skin('sea', '#f2a23c', '#ffe7a8', '#ffc766', 6.0, 0.7, line=(-0.9, -0.2)); F = m_skin('seaf', '#ff7f5c', '#ffb08c'); hi = []
    pts = [(0, 0.05 + 0.13 * math.cos(a), 0.17 + 0.13 * math.sin(a)) for a in np.linspace(0.2, 4.6, 12)][::1]
    path = [(0, 0.1, 0.14), (0, 0.2, 0.1), (0, 0.26, 0.2), (0, 0.18, 0.28), (0, 0.06, 0.24), (0, -0.06, 0.34), (0, -0.1, 0.55), (0, -0.02, 0.78), (0, 0.02, 0.96), (0, -0.05, 1.14)]
    rad = [0.02, 0.035, 0.045, 0.055, 0.07, 0.1, 0.16, 0.2, 0.15, 0.12]
    dense, dr = [], []
    for i in range(len(path) - 1):
        for t in (0, 0.34, 0.67):
            dense.append(tuple(path[i][k] * (1 - t) + path[i + 1][k] * t for k in range(3))); dr.append((rad[i] * (1 - t) + rad[i + 1] * t) * (1.08 if t == 0.34 else 1.0))
    hi.append(EK.sweep('body', dense, dr, [M], sides=16)); hi.append(blob('head', (0, 0.0, 1.22), (0.15, 0.19, 0.15), M, seg=20)); hi.append(EK.sweep('snout', [(0, 0.12, 1.2), (0, 0.3, 1.14), (0, 0.36, 1.13)], [0.07, 0.05, 0.06], [M], sides=12))
    for k in range(4): hi.append(blob('crest', (0, -0.1 - 0.03 * k, 1.36 - k * 0.1), (0.03, 0.07, 0.06), F, rot=(-30, 0, 0), seg=10))
    hi.append(blob('fin', (0, -0.25, 0.75), (0.02, 0.13, 0.15), F, seg=14)); hi += eyes(0.12, 0.08, 1.26, 0.055, (0.85, 0.5, 0.1)); return hi

def _fish(top, belly, band):
    M = m_skin('fi', top, belly); F = m_skin('fif', band, band); hi = []
    def b(nt, bsdf):
        G = EG(nt); x, y, z = G.sep(G.pos()); nz = G.nz(); col = G.mix(G.rng(nz, -0.5, 0.3), belly, top)
        for c in (-0.1, 0.17): col = G.mix(G.math('MULTIPLY', G.rng(y, c - 0.055, c - 0.04), G.rng(y, c + 0.055, c + 0.04)), col, '#fdf8ee')
        G.l.new(col, bsdf.inputs['Base Color'])
    M = EK.nodes_mat('fishb', b)
    hi.append(loft('body', [(-0.36, 0.26, 0.03, 0.06), (-0.22, 0.26, 0.08, 0.13), (0, 0.26, 0.14, 0.22), (0.2, 0.26, 0.14, 0.2), (0.33, 0.25, 0.09, 0.12), (0.39, 0.25, 0.03, 0.05)], M, 20))
    for s in (-1, 1): hi.append(blob('fin', (0, -0.46, 0.26 + s * 0.08), (0.02, 0.12, 0.08), F, rot=(s * -35, 0, 0), seg=12)); hi.append(blob('fin', (s * 0.16, 0.06, 0.2), (0.08, 0.05, 0.02), F, rot=(0, s * 30, s * -30), seg=10))
    hi.append(blob('fin', (0, -0.02, 0.5), (0.02, 0.14, 0.07), F, seg=12)); hi += eyes(0.11, 0.26, 0.31, 0.05, (0.85, 0.5, 0.1)); return hi
@model(600, tex=256, decim=FD + [(r'^body', 200), (r'^fin', 30)], weights=FW)
def sf_fish(): return _fish('#ff8a3c', '#ffd08a', '#ff6a3c')
@model(600, tex=256, decim=FD + [(r'^body', 200), (r'^fin', 30)], weights=FW)
def sf_fish_b(): return _fish('#3f9fe0', '#c9ecff', '#f5d33f')


# ------------------------------------------------------------------ Kristal Işığı (mağara)

def m_cave(name, a='#4a4468', b_='#6d6590', c='#948bb4', moss=None):
    def b(nt, bsdf):
        G = EG(nt); cw = G.coords()
        col = G.mix(G.rng(G.noise4(cw, 1.1, 4), 0.32, 0.68), a, b_); col = G.mix(0.25, col, G.noise4(cw, 12.0, 3, 0.6, 'Color'), 'OVERLAY')
        col = G.mix(G.rng(G.nz(), 0.3, 1.0, 0, 0.6), col, c); col = G.mix(G.math('MULTIPLY', G.edges(0.53, 0.64), 0.45), col, _sh(c, 1.25))
        col = G.mix(G.rng(G.ao(0.2), 0.85, 0.3, 0, 0.7), col, '#241f3a')
        G.l.new(col, bsdf.inputs['Base Color']); G.l.new(EK.bump_noise(G, None, None, 0.35, 10.0, 0.015), bsdf.inputs['Normal'])
    return EK.nodes_mat(name, b)

def gem(name, pts, m, thick):
    """Yassı kesme taş: pts 2B dış çizgi (x,z), iki yüzü pahlı."""
    n = len(pts); cx = sum(p[0] for p in pts) / n; cz = sum(p[1] for p in pts) / n; v = []; f = []
    for y, k in ((-thick, 0.68), (0, 1.0), (thick, 0.68)): v += [(cx + (p[0] - cx) * k, y, cz + (p[1] - cz) * k) for p in pts]
    for r in (0, 1):
        for i in range(n): j = (i + 1) % n; f.append((r * n + i, r * n + j, (r + 1) * n + j, (r + 1) * n + i))
    f.append(tuple(range(n))[::1]); f.append(tuple(reversed(range(2 * n, 3 * n))))
    o = EK.mesh_obj(name, v, f, [m], smooth=False); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o

@model(420, decim=[(r'^base', 150), (r'^ring', 90), (r'^claw', 24)], weights=[(r'^blade', 1.6)])
def kr_mirror():
    """Çevrilebilir ayna kristali: yuvarlak taş kaide, pirinç halka, dik duran kesme kristal (yüzü ±Y)."""
    hi = [EK.lathe_grid('base', [(0.0, 0.0), (0.42, 0.0), (0.44, 0.06), (0.4, 0.14), (0.3, 0.17), (0.0, 0.18)], 32, [m_cave('cb')], uv=False)]
    BR = UK.m_metal('brass', '#e0b04a', dust=0); bpy.ops.mesh.primitive_torus_add(major_radius=0.31, minor_radius=0.03, major_segments=28, minor_segments=6, location=(0, 0, 0.18)); t = bpy.context.object; t.name = 'ring'; t.data.materials.append(BR); hi.append(t)
    hi.append(gem('blade', [(-0.4, 0.3), (-0.42, 0.72), (-0.2, 1.02), (0.0, 1.1), (0.2, 1.02), (0.42, 0.72), (0.4, 0.3), (0.0, 0.17)], UK.m_crystal('cm', '#3f7fd6', '#a6f3ff', 0.2, 1.0, local=False), 0.075))
    for s in (-1, 1): hi.append(EK.sweep('claw', [(s * 0.3, 0, 0.17), (s * 0.44, 0, 0.3), (s * 0.45, 0, 0.5)], [0.045, 0.04, 0.02], [BR], sides=8))
    return hi

@model(420, decim=[(r'^base', 150), (r'^ring', 90)])
def kr_prism():
    hi = [EK.lathe_grid('base', [(0.0, 0.0), (0.42, 0.0), (0.44, 0.06), (0.4, 0.14), (0.3, 0.17), (0.0, 0.18)], 32, [m_cave('cb')], uv=False)]
    v = [(0.36 * math.cos(a), 0.36 * math.sin(a), z) for z in (0.2, 0.85) for a in (math.radians(90 + 120 * k) for k in range(3))] + [(0, 0, 1.12)]
    o = EK.mesh_obj('blade', v, [(0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5), (3, 4, 6), (4, 5, 6), (5, 3, 6), (2, 1, 0)], [UK.m_crystal('cp', '#e87ad0', '#ffe6a6', 0.2, 1.1, local=False)], smooth=False)
    b = o.modifiers.new('b', 'BEVEL'); b.width = 0.03; b.segments = 1; hi.append(o); return hi

@model(700, decim=[(r'^petal', 26), (r'^stem', 60), (r'^core', 40), (r'^base', 120)])
def kr_flower():
    """Hedef: taş çanakta kristal çiçek (oyunda sönük → ışık gelince parlar)."""
    hi = [EK.lathe_grid('base', [(0.0, 0.0), (0.4, 0.0), (0.44, 0.1), (0.36, 0.16), (0.2, 0.2), (0.0, 0.2)], 28, [m_cave('cb')], uv=False)]; C1 = UK.m_crystal('fl', '#ff9a4a', '#fff0a8', 0.2, 0.95, local=False); C2 = UK.m_crystal('fl2', '#ff6a8a', '#ffd0b0', 0.2, 0.85, local=False)
    for ring, (n, tilt, ln, m) in enumerate(((6, 62, 0.44, C2), (6, 34, 0.55, C1))):
        for k in range(n):
            a = (k + ring * 0.5) / n * TAU; t = math.radians(tilt); d = V((math.cos(a) * math.sin(t), math.sin(a) * math.sin(t), math.cos(t)))
            o = gem('petal', [(0, 0), (-0.11, ln * 0.45), (0, ln), (0.11, ln * 0.45)], m, 0.045); q = d.to_track_quat('Z', 'Y'); o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = q; o.location = (d.x * 0.08, d.y * 0.08, 0.24); hi.append(o)
    hi.append(blob('core', (0, 0, 0.42), (0.13, 0.13, 0.2), UK.m_glow('fc', '#ffe27a'), seg=14)); return hi

@model(700, ao=0.4, decim=[(r'^r', 200)])
def kr_rock():
    M = m_cave('cr'); rock('r0', (0.42, 0.4, 0.75), M, 5); rock('r1', (0.28, 0.26, 0.42), M, 8, sub=3); return _place([(0, 0.02), (0.22, -0.2)])

@model(260, tex=512, decim=[(r'^tile', 120)])
def kr_tile(): return [EK.rounded_box('tile', (0.97, 0.97, 0.3), 0.07, 0.05, [m_cave('ct', '#4d476c', '#625a86', '#8279a4')], loc=(0, 0, -0.15), chips=0.035, lump=0.012, seed=6)]

@model(900, decim=[(r'^body', 80), (r'^cap', 60), (r'^glass', 60), (r'^bar', 12), (r'^base', 60), (r'^ring', 60)])
def kr_lantern():
    """Işık kaynağı: Okti'nin gezgin feneri (yönü oyunda +Y)."""
    IR = UK.m_paint('lan', '#e2583e', chips=0.35, dust=0); BR = UK.m_metal('brass', '#e0b04a', dust=0); GL = UK.m_glow('lg', '#ffd56a'); L = EK.lathe_grid
    hi = [L('base', [(0, 0), (0.36, 0), (0.38, 0.08), (0.28, 0.16), (0, 0.18)], 28, [IR], uv=False), L('glass', [(0.0, 0.18), (0.22, 0.18), (0.27, 0.42), (0.22, 0.66), (0, 0.66)], 24, [GL], uv=False), L('cap', [(0.0, 0.64), (0.31, 0.64), (0.29, 0.72), (0.14, 0.86), (0.07, 0.94), (0.0, 0.95)], 28, [IR], uv=False)]
    for k in range(4): a = math.radians(45 + 90 * k); hi.append(EK.sweep('bar', [(math.cos(a) * 0.29, math.sin(a) * 0.29, 0.12), (math.cos(a) * 0.29, math.sin(a) * 0.29, 0.68)], [0.025] * 2, [BR], sides=6))
    hi.append(EK.lathe_grid('body', [(0.13, 0.0), (0.17, 0.1), (0.2, 0.16), (0.17, 0.15), (0.0, 0.1)], 20, [BR], uv=False)); hi[-1].rotation_euler = (math.radians(-90), 0, 0); hi[-1].location = (0, 0.26, 0.42)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.15, minor_radius=0.022, major_segments=22, minor_segments=6, location=(0, 0, 1.06), rotation=(math.radians(90), 0, 0)); t = bpy.context.object; t.name = 'ring'; t.data.materials.append(BR); hi.append(t); return hi

def _cluster(c0, c1, seed):
    """Zeminden çıkan altıgen kristal öbeği (oda çevresi)."""
    R = random.Random(seed); CM = UK.m_crystal('kc%d' % seed, c0, c1, 0.0, 1.5); hi = []
    for q in range(8):
        L = R.uniform(0.6, 1.1) * (1.75 if q == 0 else 1.15 if q < 3 else 0.7); w = 0.17 * (0.7 + L * 0.35); a = q * 2.4 + seed; d = 0 if q == 0 else 0.2 + 0.07 * q
        prof = [(0.0, 0.0), (w * 0.86, 0.02), (w, L * 0.7), (0.0, L)]
        o = EK.lathe_grid('c%d' % q, prof, 6, [CM], uv=False, loc=(math.cos(a) * d, math.sin(a) * d, -0.06)); tilt = 0.0 if q == 0 else 0.28 + 0.05 * q
        o.rotation_euler = (-math.sin(a) * tilt, math.cos(a) * tilt, R.uniform(0, 1)); [setattr(p, 'use_smooth', False) for p in o.data.polygons]; hi.append(o)
    rock('r0', (0.5, 0.46, 0.2), m_cave('kr%d' % seed), seed + 3, sub=3); hi.append(bpy.data.objects['r0']); return hi

@model(700, ao=0.4, decim=[(r'^r', 160)])
def kr_cluster_a(): return _cluster('#3a5fb8', '#8ff2ff', 4)

@model(700, ao=0.4, decim=[(r'^r', 160)])
def kr_cluster_b(): return _cluster('#8a3f9c', '#ffb0e0', 9)

@model(900, ao=0.4)
def kr_shroom():
    """Parlayan mağara mantarları."""
    ST = A.m_flat('#cfe6e0', 0.08, 8, 'mst'); CP = UK.m_crystal('mcap', '#1f8f8a', '#8dffd2', 0.0, 0.6); hi = []
    for q, (x, y, h, r) in enumerate(((0, 0, 0.55, 0.3), (0.34, 0.12, 0.34, 0.2), (-0.28, 0.2, 0.28, 0.17), (0.1, -0.3, 0.2, 0.13))):
        hi.append(EK.lathe_grid('s%d' % q, [(0.0, 0.0), (r * 0.34, 0.0), (r * 0.22, h * 0.5), (r * 0.24, h)], 10, [ST], uv=False, loc=(x, y, 0)))
        hi.append(EK.lathe_grid('k%d' % q, [(0.0, h * 0.94), (r * 0.9, h * 0.9), (r, h * 0.98), (r * 0.82, h + r * 0.35), (r * 0.42, h + r * 0.62), (0.0, h + r * 0.7)], 18, [CP], uv=False, loc=(x, y, 0)))
    return hi

@model(5200, tex=1024, ao=0.9, decim=[(r'^wall', 1500), (r'^st', 60), (r'^c\d', 40), (r'^fl', 700)])
def kr_cavern():
    """Mağara salonu: arka duvar + yanlar (yarım çanak), sarkıt ve dikitler, duvarda kristal öbekleri. Orijin zemin ortası, arka +Y."""
    M = m_cave('cw', '#3b3560', '#574d80', '#7d72a6'); hi = []; n = 72; nv = 30; P = np.zeros((nv, n + 1, 3)); R = random.Random(8)
    for i in range(nv):
        t = i / (nv - 1); z = -1.2 + 10.5 * t
        for j in range(n + 1):
            a = math.radians(-12 + 204 * j / n); r = 9.2 * (1 - 0.35 * max(0, t - 0.55) ** 1.2 * 2) + 1.1 * MN.noise(V((math.cos(a) * 2.2, math.sin(a) * 2.2, z * 0.35))) + 0.5 * MN.noise(V((math.cos(a) * 6, math.sin(a) * 6, z * 0.9 + 4)))
            P[i, j] = (math.cos(a) * r * 1.35, math.sin(a) * r * 0.85, z)
    hi.append(EK.grid_obj('wall', P, None, [M], flip=True))
    n2 = 40; F = np.zeros((n2, n2, 3))
    for i in range(n2):
        for j in range(n2):
            x = -13.5 + 27 * j / (n2 - 1); y = -7 + 16 * i / (n2 - 1); F[i, j] = (x, y, -0.62 + 0.28 * MN.noise(V((x * 0.5, y * 0.5, 2))) + 0.12 * MN.noise(V((x * 1.6, y * 1.6, 7))) + max(0, abs(x) - 6.5) * 0.12)
    hi.append(EK.grid_obj('fl', F, None, [M]))
    for k in range(26):
        a = math.radians(R.uniform(4, 176)); d = R.uniform(0.78, 0.95); x, y = math.cos(a) * 11.6 * d, math.sin(a) * 7.4 * d; up = k % 2; h = R.uniform(1.0, 3.2); r = R.uniform(0.28, 0.6); z0 = -0.7 if up else R.uniform(7.0, 8.4)
        prof = [(r * (1 - t) ** 0.8 * (1 + 0.12 * math.sin(t * 17 + k)) + 0.03, t * h) for t in np.linspace(0, 1, 12)]
        o = EK.lathe_grid('st', prof if up else [(q[0], -q[1]) for q in prof][::-1], 14, [M], uv=False, loc=(x, y, z0)); hi.append(o)
    cols = (('#5b4ca0', '#3fcad6'), ('#8a3f9c', '#ff9ad0'), ('#2f6f9f', '#a6f3c8'))
    for k in range(13):
        a = math.radians(8 + 164 * k / 12 + R.uniform(-4, 4)); x, y = math.cos(a) * 11.2 * 0.9, math.sin(a) * 7.3 * 0.9; c = cols[k % 3]; CM = UK.m_crystal('cc%d' % (k % 3), c[0], c[1], 0.0, 1.5)
        for q in range(5):
            L = R.uniform(0.7, 1.7) * (1.3 if q == 0 else 0.8); w = L * 0.15; o = EK.mesh_obj('c%d' % q, [(w * math.cos(i * TAU / 6), w * math.sin(i * TAU / 6), z) for z in (0, L * 0.78) for i in range(6)] + [(0, 0, L)], [(i, (i + 1) % 6, 6 + (i + 1) % 6, 6 + i) for i in range(6)] + [(6 + i, 6 + (i + 1) % 6, 12) for i in range(6)], [CM], smooth=False)
            o.rotation_euler = (R.uniform(-0.6, 0.6), R.uniform(-0.6, 0.6), R.uniform(0, 3)); o.location = (x + R.uniform(-0.4, 0.4), y + R.uniform(-0.3, 0.3), -0.55 + (R.uniform(1.5, 5.0) if k % 4 == 3 else 0)); hi.append(o)
    return hi


# ------------------------------------------------------------------ Mercan Koyu (yüzme koyu, su altı)

@model(1100, decim=[(r'^br', 34), (r'^foot', 60)], ao=0.3)
def rf_coral_a():
    """Dallı mercan (mercan-pembe)."""
    M = m_coral('ca', '#c23f5e', '#ff7f7a', '#ffd9c2', 0, 1.1); hi = [blob('foot', (0, 0, 0.05), (0.32, 0.3, 0.14), M, seg=16)]; R = random.Random(2)
    def grow(p, d, L, r, k):
        q = p + d * L; hi.append(EK.sweep('br', [tuple(p), tuple((p + q) / 2 + V((R.uniform(-1, 1), R.uniform(-1, 1), 0)) * 0.03), tuple(q)], [r, r * 0.86, r * 0.78], [M], sides=9)); 
        if k == 0: hi.append(blob('br', tuple(q), (r * 0.95,) * 3, M, seg=10)); return
        for s in range(2 if k < 3 else 3): grow(q, (d + V((R.uniform(-0.8, 0.8), R.uniform(-0.8, 0.8), R.uniform(0.1, 0.5)))).normalized(), L * 0.78, r * 0.76, k - 1)
    for a in (0.3, 2.4, 4.4): grow(V((math.cos(a) * 0.1, math.sin(a) * 0.1, 0.08)), V((math.cos(a) * 0.5, math.sin(a) * 0.5, 1)).normalized(), 0.36, 0.095, 2)
    return hi

@model(900, decim=[(r'^tu', 90)], ao=0.3)
def rf_coral_b():
    """Boru mercan (mor-turuncu)."""
    M = m_coral('cb', '#5b3fa6', '#a77af0', '#ffd98a', 0, 0.9); hi = []; R = random.Random(5)
    for k in range(9):
        a = k * 2.4; d = 0.09 * math.sqrt(k) * 1.5; h = R.uniform(0.45, 1.0) * (1.15 - d); r = R.uniform(0.09, 0.14)
        o = EK.lathe_grid('tu', [(r * 0.8, 0), (r * 0.86, h * 0.5), (r * 1.12, h), (r * 0.95, h + 0.03), (r * 0.72, h - 0.04), (r * 0.6, h - 0.2), (0.0, h - 0.22)], 16, [M], uv=False); o.location = (math.cos(a) * d * 1.6, math.sin(a) * d * 1.6, 0); o.rotation_euler = (-math.sin(a) * d * 0.9, math.cos(a) * d * 0.9, 0); hi.append(o)
    return hi

@model(700, decim=[(r'^dome', 420), (r'^leaf', 80)], ao=0.3)
def rf_coral_c():
    """Beyin mercanı + yaprak mercan (sarı-yeşil)."""
    M = m_coral('cc', '#c98a1e', '#ffc94a', '#fff2b0', 0, 0.6); M2 = m_coral('cc2', '#2f8f7a', '#6fe0b8', '#e2ffd9', 0, 0.8); hi = []
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=1); o = bpy.context.object; o.name = 'dome'
    for v in o.data.vertices:
        p = v.co.copy(); k = abs(MN.noise(p * 3.4)) * 0.22; v.co = (p.x * (0.46 + k * 0.3), p.y * (0.42 + k * 0.3), max(0, p.z * (0.42 + k * 0.35) + 0.05))
    o.data.materials.append(M); A.smooth(o); hi.append(o)
    for k in range(5):
        a = 0.5 + k * 0.55; hi.append(blob('leaf', (math.cos(a) * 0.52, math.sin(a) * 0.5, 0.24 + 0.06 * (k % 2)), (0.24, 0.05, 0.26), M2, rot=(18, 0, math.degrees(a) + 90), seg=16))
    return hi

@model(520, decim=[(r'^k', 90)], ao=0.2)
def rf_kelp():
    hi = []; R = random.Random(4); M = m_coral('ke', '#1f6b4c', '#4fb86a', '#c9ef8a', 0, 2.0)
    for k in range(5):
        a = k * 1.26; h = R.uniform(1.3, 2.3); n = 13; P = np.zeros((n, 3, 3))
        for i in range(n):
            t = i / (n - 1); w = 0.13 * math.sin(math.pi * min(1, 0.12 + t * 0.88)) + 0.01; x = math.cos(a) * 0.16 + 0.12 * math.sin(t * 5 + k); y = math.sin(a) * 0.16 + 0.1 * math.cos(t * 4 + k)
            for j in range(3): P[i, j] = (x + math.cos(a + 1.2) * w * (j - 1), y + math.sin(a + 1.2) * w * (j - 1), t * h)
        o = EK.grid_obj('k', P, None, [M]); s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = 0.02; hi.append(o)
    return hi

@model(1500, tex=1024, decim=[(r'^r', 330)], ao=0.7)
def rf_arch():
    """Kaya kemeri: iki ayak + üst taş; altından yüzülür (açıklık 3,4 m)."""
    M = m_cave('ar', '#3f6f7a', '#5f97a0', '#a8d0c4'); hi = []
    for k, (x, z, s, seed) in enumerate(((-2.3, -0.2, (0.95, 0.9, 1.9), 3), (2.3, -0.2, (0.9, 0.95, 1.8), 6), (-1.5, 1.5, (0.95, 0.8, 0.9), 9), (0.0, 1.95, (1.15, 0.8, 0.8), 13), (1.5, 1.45, (0.95, 0.8, 0.95), 17))):
        o = rock('r%d' % k, s, M, seed, flat_z=-0.4); o.location.x = x; o.location.z = z; hi.append(o)
    return hi

@model(600, decim=[(r'^r', 260)], ao=0.5)
def rf_rock():
    M = m_cave('rr', '#3f6f7a', '#5f97a0', '#a8d0c4'); rock('r0', (1.0, 0.85, 0.9), M, 31); rock('r1', (0.5, 0.5, 0.5), M, 36, sub=3); return _place([(0, 0), (0.85, -0.3)])

@model(300, tex=256, decim=[(r'^b', 90), (r'^cap', 24)])
def rf_bottle():
    M = UK.m_paint('bo', '#6fc7e8', chips=0, scratch=0.2, dust=0); C = UK.m_paint('bc', '#e2583e', chips=0, dust=0); L = UK.m_paint('bl', '#f3efe6', chips=0.3, dust=0)
    hi = [EK.lathe_grid('b', [(0, 0), (0.13, 0), (0.15, 0.04), (0.14, 0.2), (0.15, 0.36), (0.13, 0.44), (0.055, 0.54), (0.055, 0.6), (0, 0.6)], 20, [M], uv=False), EK.lathe_grid('blabel', [(0.153, 0.16), (0.153, 0.3)], 20, [L], uv=False), cyl('cap', (0, 0, 0.61), 0.066, 0.06, C, verts=14)]
    for o in hi: o.matrix_world = __import__('mathutils').Matrix.Translation((-0.28, 0, 0.16)) @ __import__('mathutils').Matrix.Rotation(math.radians(78), 4, 'Y') @ o.matrix_basis
    return hi

@model(300, tex=256, decim=[(r'^b', 140)])
def rf_bag():
    M = UK.m_paint('bg', '#f3efe6', chips=0, scratch=0, dust=0, fade=0.4); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=1); o = bpy.context.object; o.name = 'b0'
    for v in o.data.vertices:
        p = v.co.copy(); k = 1 + 0.16 * MN.noise(p * 2.6) + 0.08 * MN.noise(p * 7); v.co = (p.x * 0.27 * k * (1 - 0.35 * max(0, p.z)), p.y * 0.2 * k, (p.z + 0.9) * 0.24 * k)
    o.data.materials.append(M); A.smooth(o); hi = [o]
    for s in (-1, 1): hi.append(EK.sweep('bh', [(s * 0.13, 0, 0.38), (s * 0.14, 0.02, 0.52), (s * 0.05, 0.03, 0.56), (s * 0.02, 0, 0.4)], [0.028] * 4, [M], sides=6))
    return hi

@model(420, tex=256, decim=[(r'^c', 90)])
def rf_can():
    M = UK.m_paint('cn', '#8fc24a', chips=0.6, dust=0); T = UK.m_metal('ct', '#c4cad2', dust=0)
    hi = [EK.lathe_grid('c0', [(0.12, 0.02), (0.15, 0.06), (0.148, 0.2), (0.135, 0.24), (0.15, 0.3), (0.15, 0.4), (0.12, 0.44)], 22, [M], uv=False), EK.lathe_grid('c1', [(0.0, 0.0), (0.11, 0.0), (0.125, 0.03)], 22, [T], uv=False), EK.lathe_grid('c2', [(0.125, 0.43), (0.11, 0.45), (0.0, 0.44)], 22, [T], uv=False)]
    for o in hi: o.matrix_world = __import__('mathutils').Matrix.Translation((-0.2, 0, 0.15)) @ __import__('mathutils').Matrix.Rotation(math.radians(84), 4, 'Y') @ o.matrix_basis
    return hi


def main():
    args = sys.argv[sys.argv.index('--') + 1:]; name = args[0]
    if name == 'list': print(' '.join(BUILD)); return
    kit.reset(); hi, opt = BUILD[name](); bpy.context.view_layer.update(); kit.to_mesh_all()
    if '--draft' in args: EK.draft(args[args.index('--draft') + 1], yaw=150, pitch=24, size=(480, 400), samples=12); return
    EK.bake_auto(name, hi, **opt)
    if '--preview' in args: EK.preview(name, args[args.index('--preview') + 1], yaw=150, pitch=24, size=(480, 400), samples=16)


def icon(name, out, yaw, pitch, size=256):
    """Oyun modelinden saydam zeminli simge (Resources/Icons)."""
    import mathutils
    kit.reset(); p = EK.out_dir(name); bpy.ops.import_scene.fbx(filepath=p + '.fbx'); m = EK.game_mat(p, back=False)
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in obs: o.data.materials.clear(); o.data.materials.append(m)
    bpy.context.view_layer.update(); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = size; sc.render.image_settings.color_mode = 'RGBA'
    pts = [o.matrix_world @ v.co for o in obs for v in o.data.vertices]; yr, pr = math.radians(yaw), math.radians(pitch)
    d = V((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr))); rot = (-d).to_track_quat('-Z', 'Y'); inv = rot.inverted()
    q = [inv @ v for v in pts]; lo = [min(v[i] for v in q) for i in range(2)]; hi = [max(v[i] for v in q) for i in range(2)]
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = max(hi[0] - lo[0], hi[1] - lo[1]) * 1.06; co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
    co.rotation_mode = 'QUATERNION'; co.rotation_quaternion = rot; co.location = rot @ V(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, max(v.z for v in q) + 5))
    sc.render.filepath = out; bpy.ops.render.render(write_still=True)


ICONS = {'sea_whale': ('sf_whale', 125, 14), 'sea_dolphin': ('sf_dolphin', 115, 14), 'sea_turtle': ('sf_turtle', 140, 26), 'sea_jelly': ('sf_jelly', 165, 8), 'sea_ray': ('sf_ray', 160, 38),
         'sea_seahorse': ('sf_seahorse', 125, 8), 'sea_fish': ('sf_fish', 115, 10), 'sea_fish_b': ('sf_fish_b', 115, 10), 'ui_boat': ('fn_boat_a', 60, 12), 'ui_cflower': ('kr_flower', 160, 26), 'ui_litter': ('rf_bottle', 190, 40),
         'ui_cmirror': ('kr_mirror', 165, 14)}

if __name__ == '__main__':
    if '--icon' in sys.argv:
        for n in sys.argv[sys.argv.index('--icon') + 1:]:
            icon(ICONS[n][0], os.path.join(EK.ROOT, 'Assets', '_Pofi', 'Resources', 'Icons', n + '.png'), *ICONS[n][1:])
    else: main()
