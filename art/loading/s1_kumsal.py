# 1. yükleme görseli: kum hizasında kumsal — Okti eğilmiş, yavru yengeçle göz göze (load_beach.jpg).
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
import bitki as B

def shore(x): return 1.30 - 0.70 * x + 0.20 * np.sin(1.1 * x + 0.5) + 0.07 * np.sin(2.7 * x + 1.0)      # deniz bu y'den sonra
def sd(x, y): return (y - shore(x)) * 0.82
CAM = (0.1, -4.6, 0.66)
OK = (-0.62, 0.0); CR = (0.72, -0.42)

def sand_h(x, y):
    d = sd(x, y); h = np.where(d < 0, 0.16 * (1 - np.exp(d / 2.6)), -0.07 * d)
    h = h + 0.05 * fbm(x, y, 0.35, 3, 3) * ss(-0.4, -2.0, d) + 0.012 * fbm(x, y, 1.7, 5, 3) * ss(-0.2, -1.0, d)
    return h

def ripples(x, y, d):
    """Rüzgâr dalgası: hafif eğik, çatallanan sırtlar; ıslak kumda söner."""
    w = y * 1.0 + 0.32 * x + 0.22 * fbm(x, y, 0.8, 11, 3) + 0.05 * fbm(x, y, 3.0, 12, 2); ph = w / 0.105 * 2 * np.pi
    r = np.sin(ph) * 0.5 + 0.5; r = r ** 1.5
    return r, (0.35 + 0.65 * ss(-0.25, 0.25, fbm(x, y, 0.55, 14, 2))) * ss(-0.75, -1.5, d)

def sand_mat():
    m, g = new_mat('kum'); o = g.pos(); d = g.attr('sd'); rip = g.attr('rip'); fp = g.attr('fp')
    col = g.ramp(g.noise(g.mapping(o, (0.8, 1.2, 1)), 1.4, 4), [(0.3, '#e2b777'), (0.5, '#efcb90'), (0.72, '#f8deac')])
    col = g.mix(g.math('MULTIPLY', rip, 0.35), g.mix(0.4, col, '#c89a5e'), col); col = g.mix(g.rng(rip, 0.65, 1.0, 0, 0.3), col, '#fff0cf')
    gr = g.noise(o, 420.0, 2, 0.7); col = g.mix(g.rng(gr, 0.35, 0.7, 0.0, 0.32), col, '#b98a52')
    v = g.vor(o, 260.0, 'F1', 'Color'); vs = g.xyz(v)
    col = g.mix(g.rng(vs['X'], 0.9, 0.93, 0, 0.8), col, '#fff8e6'); col = g.mix(g.rng(vs['Y'], 0.93, 0.95, 0, 0.7), col, '#8d6a45'); col = g.mix(g.rng(vs['Z'], 0.96, 0.97, 0, 0.7), col, '#d98a6a')
    col = g.mix(g.math('MULTIPLY', fp, 0.5), col, '#b98850')
    edge = g.math('MULTIPLY', g.math('SUBTRACT', g.noise(g.mapping(o, (1, 1, 1)), 1.1, 3), 0.5), 0.9); dd = g.math('ADD', d, edge)
    wet = g.rng(dd, -1.15, -0.75); wet2 = g.rng(dd, -0.7, -0.15)
    col = g.mix(g.math('MULTIPLY', wet, 0.55), col, '#a87a4a'); col = g.mix(g.math('MULTIPLY', wet2, 0.45), col, '#8a6440')
    # son dalganın dantel köpük izi
    lace = g.rng(g.vor(g.mapping(o, (1, 1.6, 1)), 7.0, 'DISTANCE_TO_EDGE'), 0.07, 0.0); lace2 = g.rng(g.vor(g.mapping(o, (1, 1.4, 1)), 17.0, 'DISTANCE_TO_EDGE'), 0.1, 0.0)
    ln = g.rng(g.math('ABSOLUTE', g.math('ADD', dd, 0.98)), 0.13, 0.0)
    fo = g.math('MULTIPLY', ln, g.math('MAXIMUM', lace, g.math('MULTIPLY', lace2, 0.6))); col = g.mix(g.math('MULTIPLY', fo, 0.85), col, '#fffdf6')
    rough = g.math('SUBTRACT', 0.93, g.math('ADD', g.math('MULTIPLY', wet, 0.35), g.math('MULTIPLY', wet2, 0.45)))
    nrm = g.bump(g.math('ADD', g.math('MULTIPLY', gr, 0.5), g.math('MULTIPLY', vs['X'], 0.4)), g.math('SUBTRACT', 0.55, g.math('MULTIPLY', wet, 0.5)), 0.004)
    g.out(col, rough, nrm); g.b.inputs['Specular IOR Level'].default_value = 0.45
    return m

def sea_mat():
    """Deniz: köşe öznitelikleri — sd (kıyıdan uzaklık), crest (dalga sırtı), foam (köpük ağı ağırlığı)."""
    m, g = new_mat('deniz'); o = g.pos(); d = g.attr('sd'); cr = g.attr('crest'); fm = g.attr('foam')
    col = g.ramp(g.math('DIVIDE', d, 60.0), [(0.0, '#b9f2dc'), (0.012, '#8aebd6'), (0.05, '#3fd8d2'), (0.14, '#12b9d6'), (0.4, '#0b8fd0'), (1.0, '#0c6cba')])
    col = g.mix(g.math('MULTIPLY', g.rng(g.noise(g.mapping(o, (0.25, 0.8, 1)), 1.2, 4), 0.42, 0.7), 0.35), col, '#0aa0c6')
    col = g.mix(g.math('MULTIPLY', cr, 0.6), col, '#8ff5e2')                                               # sırtta ışık geçer
    p = g.mapping(o, (1, 0.8, 1)); w = g.n.new('ShaderNodeVectorMath'); w.operation = 'MULTIPLY_ADD'; w.inputs[1].default_value = (0.35, 0.35, 0)
    nz = g.n.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 1.6; g.l.new(p, nz.inputs['Vector']); g.l.new(nz.outputs['Color'], w.inputs[0]); g.l.new(p, w.inputs[2]); q = w.outputs[0]
    l1 = g.vor(q, 2.6, 'DISTANCE_TO_EDGE'); l2 = g.vor(q, 6.5, 'DISTANCE_TO_EDGE'); l3 = g.vor(q, 19.0, 'DISTANCE_TO_EDGE')
    lace = g.math('MAXIMUM', g.rng(l1, 0.13, 0.0), g.math('MAXIMUM', g.math('MULTIPLY', g.rng(l2, 0.18, 0.0), 0.8), g.math('MULTIPLY', g.rng(l3, 0.25, 0.0), 0.6)))
    cl = g.noise(g.mapping(q, (0.8, 2.0, 1)), 2.6, 8, 0.68)                                                    # köpük kümesi: ağırlık arttıkça eşik düşer
    foam = g.math('MINIMUM', g.math('ADD', g.math('MULTIPLY', g.math('MULTIPLY', g.rng(fm, 0.0, 0.7), lace), 0.42), g.rng(g.math('ADD', cl, g.math('MULTIPLY', fm, 0.42)), 0.66, 0.84)), 1.0)
    bub = g.noise(o, 60.0, 4, 0.7)
    col = g.mix(foam, col, g.mix(g.rng(bub, 0.35, 0.65, 0, 1), '#d4eef2', '#ffffff'))
    n = g.bump(g.noise(g.mapping(o, (1.0, 1.9, 1)), 3.2, 6, 0.6), 0.35, 0.06); n = g.bump(g.math('MULTIPLY', foam, g.math('ADD', 0.7, bub)), 0.6, 0.03, n)
    g.out(col, g.math('MULTIPLY_ADD', foam, 0.6, 0.12), n); g.b.inputs['Specular IOR Level'].default_value = 0.0
    g._in(g.b.inputs['Emission Color'], col); g.b.inputs['Emission Strength'].default_value = 0.16
    gl = g.n.new('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = 0.07; g.l.new(n, gl.inputs['Normal'])
    fr = g.n.new('ShaderNodeFresnel'); fr.inputs[0].default_value = 1.33; g.l.new(n, fr.inputs['Normal'])
    mx = g.n.new('ShaderNodeMixShader'); g._in(mx.inputs[0], g.math('MULTIPLY', g.math('MINIMUM', fr.outputs[0], 0.34), g.math('SUBTRACT', 1.0, foam)))
    g.l.new(g.b.outputs[0], mx.inputs[1]); g.l.new(gl.outputs[0], mx.inputs[2])
    # kıyıda incelen su: altındaki ıslak kum görünür
    tr = g.n.new('ShaderNodeBsdfTransparent'); m2 = g.n.new('ShaderNodeMixShader'); g._in(m2.inputs[0], g.math('MAXIMUM', g.rng(d, -0.1, 1.5, 0.12, 1.0), foam))
    g.l.new(tr.outputs[0], m2.inputs[1]); g.l.new(mx.outputs[0], m2.inputs[2]); g.l.new(m2.outputs[0], g.n['Material Output'].inputs['Surface'])
    return m

def wave(x, y, d):
    """Kıyıya gelen üç dalga (önü dik, sırtı köpüklü) + yayvan ölü dalga. Döner: yükseklik, sırt, köpük ağırlığı."""
    h = 0.02 * fbm(x, y, 1.1, 41, 3) * ss(0.5, 2.5, d) + 0.07 * fbm(x * 0.5, y, 0.35, 42, 3) * ss(3, 9, d); cr = np.zeros_like(x); fo = np.zeros_like(x)
    dw = d + 0.55 * fbm(x, y * 0.3, 0.32, 43, 3)
    for c, H, wf, wb, brk in ((1.35, 0.09, 0.20, 0.8, 0.9), (4.2, 0.24, 0.40, 2.0, 0.72), (10.0, 0.40, 0.9, 4.0, 0.42), (21.0, 0.5, 1.5, 6.0, 0.30)):
        u = dw - c; amp = H * (0.55 + 0.45 * ss(-0.35, 0.3, fbm(x, y * 0.1, 0.16, int(c * 10), 2)))
        p = np.where(u < 0, np.exp(-(u / wf) ** 2), np.exp(-(u / wb) ** 2)); h = h + amp * p; cr = np.maximum(cr, np.where(u < 0, np.exp(-((u + wf * 0.3) / (wf * 0.7)) ** 2), np.exp(-(u / (wb * 0.35)) ** 2)) * amp / 0.42)
        k = ss(-0.15, 0.25, fbm(x, y * 0.2, 0.3, int(c * 7), 3) + 0.35 * brk - 0.12)
        fo = np.maximum(fo, k * brk * np.where(u < 0, np.exp(-((u + wf * 0.5) / (wf * 1.1)) ** 2), np.exp(-(u / (wb * 0.16)) ** 2)))
        fo = np.maximum(fo, 0.42 * k * brk * np.where(u > 0, np.exp(-(u / (wb * 0.75)) ** 2), 0))
    fo = np.maximum(fo, ss(0.16, 0.02, d) * 1.0); fo = np.maximum(fo, 0.55 * ss(1.1, 0.1, d))
    return h * ss(-0.05, 0.9, d), cr, fo * ss(60, 25, d)

def footprint(X, Y, steps):
    """Okti'nin yuvarlak, üç boğumlu ahtapot ayağı izi: çukur + kenarda kabarık sırt."""
    dz = np.zeros_like(X); mk = np.zeros_like(X)
    for cx, cy, a, s in steps:
        sel = (np.abs(X - cx) < 0.3) & (np.abs(Y - cy) < 0.3)
        if not sel.any(): continue
        lx = (X[sel] - cx) * math.cos(a) + (Y[sel] - cy) * math.sin(a); ly = -(X[sel] - cx) * math.sin(a) + (Y[sel] - cy) * math.cos(a)
        r = np.minimum(np.hypot(lx / 0.115, ly / 0.075), np.minimum(np.hypot((lx - 0.075) / 0.05, (ly - 0.04) / 0.036), np.minimum(np.hypot((lx - 0.09) / 0.05, ly / 0.036), np.hypot((lx - 0.075) / 0.05, (ly + 0.04) / 0.036)))) / s
        dep = np.clip(1.12 - r ** 2, 0, 1) ** 0.7; rim = np.exp(-((r - 1.28) / 0.17) ** 2)
        dz[sel] += -0.034 * dep + 0.012 * rim; mk[sel] = np.maximum(mk[sel], dep)
    return dz, mk

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=0.0)
    camera(CAM, (0.1, 0, 0.70), 35, focus=(-0.3, -0.3, 0.5), fstop=opt('f', 3.4))
    # --------------------------------------------------- kum (kamera ışını boyunca eşit yoğunlukta ağ)
    q = 1.0 if opt('ince', 1) else 0.5; nd, nu = int(1500 * q), int(1900 * q)
    dist = np.geomspace(0.8, 16.0, nd); u = np.linspace(-0.75, 0.75, nu); D, U = np.meshgrid(dist, u, indexing='ij')
    X = (CAM[0] + U * D).astype(np.float32); Y = (CAM[1] + D).astype(np.float32); d = sd(X, Y); Z = sand_h(X, Y); r, rw = ripples(X, Y, d); Z = Z + 0.0105 * r * rw
    steps = []; pts = [tuple(frame_ground(u_, v_, 0.05))[:2] for u_, v_ in ((-.02, .045), (.07, .085), (.16, .125), (.24, .165), (.295, .212), (.325, .250))]      # Okti soldan, arkasından gelmiş
    n = 8
    for i in range(n):
        t = i / (n - 1) * (len(pts) - 1); k = min(int(t), len(pts) - 2); f = t - k; p = V(pts[k]).lerp(V(pts[k + 1]), f); a = math.atan2(pts[k + 1][1] - pts[k][1], pts[k + 1][0] - pts[k][0]); s = 1 if i % 2 else -1
        steps.append((p.x - math.sin(a) * 0.1 * s, p.y + math.cos(a) * 0.1 * s, a + 0.12 * s, 1.0))
    # yengecin noktacık izleri
    dz, mk = footprint(X, Y, steps); R = random.Random(4)
    for i in range(46):
        t = i / 45; px = CR[0] + 0.25 + t * 2.0; py = CR[1] - 0.05 + 0.5 * math.sin(t * 2.2)
        for s in (-1, 1):
            qx, qy = px + R.uniform(-.012, .012), py + s * R.choice((0.1, 0.14)); rr = np.hypot(X - qx, Y - qy); dz -= 0.007 * np.exp(-(rr / 0.011) ** 2)
    Z = Z * 1.0 + dz
    for (cx, cy, rad) in ((OK[0], OK[1], 0.3), (CR[0], CR[1], 0.2)):
        rr = np.hypot(X - cx, Y - cy); Z += 0.012 * np.exp(-((rr - rad) / 0.07) ** 2) - 0.01 * np.exp(-(rr / rad) ** 4)
    grid('kum', X, Y, Z, sand_mat(), {'sd': d, 'rip': r * rw + (1 - rw) * 0.6, 'fp': mk}); log('kum', X.size)
    # --------------------------------------------------- deniz
    dist = np.geomspace(3.6, 1500.0, int(1300 * q)); u = np.linspace(-0.8, 0.8, int(1500 * q)); D, U = np.meshgrid(dist, u, indexing='ij'); X = (CAM[0] + U * D).astype(np.float32); Y = (CAM[1] + D).astype(np.float32)
    d = sd(X, Y); h, cr, fo = wave(X, Y, d); h = h * ss(400, 60, d)
    keep = np.where(d < -0.12, -0.3, 0.004); grid('deniz', X, Y, h + keep, sea_mat(), {'sd': d, 'crest': cr, 'foam': fo}); log('deniz')
    # --------------------------------------------------- Okti + yengeç
    hz = float(sand_h(np.array([OK[0]]), np.array([OK[1]]))[0])
    okti('idle', 1, 1.0, (OK[0], OK[1], hz - 0.012), yaw=46, pose=dict(Hips=(20, 0, 0), LeftUpLeg=(-66, 0, 10), RightUpLeg=(-66, 0, -10), LeftLeg=(74, 0, 0), RightLeg=(74, 0, 0), LeftFoot=(-26, 0, 0), RightFoot=(-26, 0, 0),
         Spine=(12, 0, 0), Spine2=(6, 0, 0), Head=(-8, 0, 6), LeftArm=(-58, 22, 0), RightArm=(-34, -30, 0), LeftForeArm=(-24, 0, 0)))
    root = B.baby_crab(); cz = float(sand_h(np.array([CR[0]]), np.array([CR[1]]))[0]); s = opt('yb', 1.12); root.location = (CR[0], CR[1], cz - .002); root.scale = (s, s, s); root.rotation_euler = (math.radians(-6), 0, math.radians(-46)); log('oyuncular')
    # --------------------------------------------------- kabuk, taş, deniz yıldızı
    def put(o, u, v, sink=0.0, rot=0.0, tilt=(0, 0)):
        p = frame_ground(u, v, 0.05); p.z = float(sand_h(np.array([p.x]), np.array([p.y]))[0]) + 0.006 - sink; o.location = p; o.rotation_euler = (tilt[0], tilt[1], rot); return o
    put(CS.scallop('sc1', 0.15, '#f29a8a', 1), 0.655, 0.205, 0.008, 0.4, (0.1, 0)); put(CS.scallop('sc2', 0.1, '#f3dcc6', 2), 0.715, 0.225, 0.004, -0.7)
    put(CS.scallop('sc3', 0.12, '#c9a2e8', 3), 0.115, 0.215, 0.006, 0.9, (0.05, 0.1)); put(CS.scallop('sc4', 0.09, '#8fc6ee', 4), 0.90, 0.255, 0.004, 0.2)
    c = put(CS.conch('co1', 0.15, '#f6dcb6', 6), 0.17, 0.175, -0.035, 2.3); c.rotation_euler = (math.radians(-80), 0, 2.0)
    c = put(CS.conch('co2', 0.1, '#f4c9a4', 7), 0.93, 0.19, -0.022, 0); c.rotation_euler = (math.radians(-82), 0, 0.6)
    s1 = grab(lambda: K2.starfish('sf1', r=0.17, seed=3)); put(s1, 0.835, 0.165, -0.008, 0.5)
    s1 = grab(lambda: K2.starfish('sf2', r=0.11, seed=5)); put(s1, 0.05, 0.29, -0.008, 1.5)
    peb = ['#cfc6bb', '#e8e1d6', '#8f949c', '#d8b9a0', '#b9aaa0', '#7c8790']; R = random.Random(9)
    for i in range(70):
        u, v = R.uniform(0, 1), 0.05 + 0.3 * R.random() ** 0.8
        if 0.24 < u < 0.7 and v > 0.2 or (0.15 < u < 0.85 and v < 0.13): continue
        s_ = R.uniform(0.008, 0.03) * (1.5 if R.random() < 0.15 else 1); pr_ = put(CS.pebble('pb%d' % i, s_, R.choice(peb), i), u, v, s_ * 0.15, R.uniform(0, 6))
        if min(math.hypot(pr_.location.x - a_[0], pr_.location.y - a_[1]) for a_ in steps) < .2: bpy.data.objects.remove(pr_)      # ayak izinin içinde taş olmasın
    # kum taneleri: yakın planda tek tek seçilen iri taneler
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.5); base = bpy.context.object; protos = []
    for i, hx in enumerate(('#f6dfb2', '#e3b677', '#fff4dc', '#b98f60', '#d99a72')):
        o = base.copy(); o.data = base.data.copy(); sc.collection.objects.link(o); m, g = new_mat('tane%d' % i); g.out(hx, 0.35, coat=0.4); o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); protos.append(o)
    bpy.data.objects.remove(base); Rn = np.random.default_rng(3); n = int(90000 * (1 if q == 1 else 0.3))
    D = 1.0 + 3.6 * Rn.random(n) ** 1.3; U = Rn.uniform(-0.62, 0.62, n); x, y = CAM[0] + U * D, CAM[1] + D; dd = sd(x, y); ok = dd < -0.9; x, y = x[ok], y[ok]
    rr, w = ripples(x, y, sd(x, y)); z = sand_h(x, y) + 0.0105 * rr * w; dz, _ = footprint(x, y, steps); S = 0.0018 + 0.0034 * Rn.random(len(x)) ** 3
    scatter_faces('tane', protos, np.stack([x, y, z + dz + S * 0.1], -1).astype(np.float32), S, Rn.uniform(0, 6.3, len(x))); log('süs')
    # --------------------------------------------------- arka plan: yelkenli, burun, palmiyeler
    b = model('fn_boat_a', (0, 0, 0), h=4.6, yaw=62, rough=0.5); p = frame_ground(0.735, 0.0, -0.05); o_, dr = frame_ray(0.705, 0.43); b.location = (CAM[0] + 0.265 * 27, CAM[1] + 27, -0.25)
    b2 = model('fn_boat_b', (CAM[0] - 0.13 * 70, CAM[1] + 70, -0.3), h=5.0, yaw=-60, rough=0.5)
    rk = rock_soft('burun', moss=('#4f8f2c', '#a4d04a'))
    for i, (x, y, w) in enumerate(((-13.6, 21, 3.0), (-10.6, 22.5, 1.9), (-16.6, 24, 4.2), (-8.9, 21.5, 1.0), (-19.5, 22, 3.4))): o = K.boulder('br%d' % i, (w, w * .8, w * .85), 20 + i, cuts=12, mat=rk, bevel=.12, top_flat=.2); o.location = (x, y, w * .22); md = o.modifiers.new('s', 'SUBSURF'); md.subdivision_type = 'SIMPLE'; md.levels = 0; md.render_levels = 2
    CS.toy_palm('pb1', (-14.2, 21.4, 2.6), 5.2, 31, 30, lean=.25, nfr=10); CS.toy_palm('pb2', (-16.8, 23.6, 4.0), 5.6, 32, 160, lean=.2, nfr=10)
    for i, (x, y, h_, sd_, lt) in enumerate(((-4.05, 1.5, 3.55, 7, -10), (-5.2, 4.6, 5.0, 12, 60))):
        CS.toy_palm('pl%d' % i, (x, y, float(sand_h(np.array([x]), np.array([y]))[0]) - 0.05), h_, sd_, lt, lean=0.3, nfr=11)
    # çekim dışında, sağ önde bir palmiye: kumun önüne yaprak gölgesi düşer
    CS.toy_palm('pg', (6.5, -7.5, 0.0), 6.2, 21, 150, lean=0.3, nfr=11)
    # --------------------------------------------------- gökyüzü + bulut
    so, sdv = sun(34, 118, 3.9, 0.9, '#ffeccb')
    sky([(0.0, '#d3f0fb'), (0.05, '#a6dcf8'), (0.16, '#62b8f1'), (0.4, '#2f8fe3'), (1.0, '#1d6fd0')], 1.0, amb='#b9d6f3', amb_strength=0.85, wisps=0.35)
    BL = lambda n: os.path.join(CACHE, 'bulut', n + '.png')
    hz_ = '#c6e8fa'
    lk = dict(lift=.42)
    plate('c4', BL('g4'), 0.24, 0.55, 900, 0.95, 1.0, haze=(hz_, 0.42), **lk); plate('c2', BL('g2'), 0.88, 0.60, 800, 0.95, 1.05, haze=(hz_, 0.24), flip=True, **lk); plate('c7', BL('g4'), 0.62, 0.52, 950, 0.7, 1.0, haze=(hz_, 0.5), flip=True, **lk)
    plate('c1', BL('g1'), 0.50, 0.76, 700, 0.66, 1.08, haze=(hz_, 0.06), **lk); plate('c5', BL('g5'), 0.20, 0.90, 600, 0.30, 1.05, **lk); plate('c6', BL('g5'), 0.93, 0.92, 600, 0.26, 1.05, flip=True, **lk)
    render()
main()
