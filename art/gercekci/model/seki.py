"""Seki, gerçekçi hâli: bugünkü oranlar ve renkler, gerçek leopar geko derisi (tane pullar, kabarcıklar, göz kapağı, dilimli kuyruk, tutunma yastıkları).
Ön −y, yukarı z, boy ≈1,65. Aşamalar: bak (hızlı görüntü) | hepsi (pişir + iskelet + GLB)"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from arac import *
C = ARG[0]; KIP = ARG[1] if len(ARG) > 1 else 'bak'; H = .0062 if KIP == 'bak' else .0050
LO, HI = np.array([-.74, -.50, -.03]), np.array([.62, .80, 1.76]); NN = np.ceil((HI - LO) / H).astype(int); AX = [LO[i] + np.arange(NN[i]) * H for i in range(3)]
D = np.full(NN, .15, np.float32)
def kutu(a, b): i0 = np.clip(((np.asarray(a) - LO) / H).astype(int), 0, NN - 1); i1 = np.clip(((np.asarray(b) - LO) / H).astype(int) + 1, 1, NN); return tuple(slice(i0[k], i1[k]) for k in range(3))
def izg(s): return np.ix_(*[AX[k][s[k]].astype(np.float32) for k in range(3)])
def smin(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h * h * k * .25
def smax(a, b, k): return -smin(-a, -b, k)
def don(e): x, y, z = np.radians(e); cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z); return np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
def elips(c, r, k=.05, e=None, cikar=False, ayna=False):
    for s_ in ((1, -1) if ayna else (1,)):
        cc = np.array(c, float) * [s_, 1, 1]; R = don(e if e else (0, 0, 0)); R = np.diag([s_, 1, 1]) @ R @ np.diag([s_, 1, 1]); m = max(r) + k + .03; s = kutu(cc - m, cc + m); X, Y, Z = izg(s); q = [R[0, i] * (X - cc[0]) + R[1, i] * (Y - cc[1]) + R[2, i] * (Z - cc[2]) for i in range(3)]
        k0 = np.sqrt(sum((q[i] / r[i]) ** 2 for i in range(3))); k1 = np.sqrt(sum((q[i] / r[i] ** 2) ** 2 for i in range(3))) + 1e-6; d = k0 * (k0 - 1) / k1; D[s] = smax(D[s], -d, k) if cikar else smin(D[s], d, k)
def boru(P, k=.05, ayna=False, halka=None):
    P = np.array(P, float)
    for s_ in ((1, -1) if ayna else (1,)):
        Q = P * [s_, 1, 1, 1]; m = P[:, 3].max() + k + .03; s = kutu(Q[:, :3].min(0) - m, Q[:, :3].max(0) + m); X, Y, Z = izg(s); d = None; L0 = 0
        for a, b in zip(Q[:-1], Q[1:]):
            v = b[:3] - a[:3]; L = np.linalg.norm(v); t = np.clip(((X - a[0]) * v[0] + (Y - a[1]) * v[1] + (Z - a[2]) * v[2]) / L ** 2, 0, 1); r = a[3] + (b[3] - a[3]) * t
            if halka: u = (L0 + t * L) / halka[0]; r = r * (1 - halka[1] * np.exp(-((u - np.round(u)) / .13) ** 2) + halka[1] * .35 * np.cos((u - np.round(u)) * 6.283) * -1)
            e = np.sqrt((X - a[0] - t * v[0]) ** 2 + (Y - a[1] - t * v[1]) ** 2 + (Z - a[2] - t * v[2]) ** 2) - r; d = e if d is None else smin(d, e, .03 if not halka else .012); L0 += L
        D[s] = smin(D[s], d, k)
def yay(P, n=8):                                                     # Catmull–Rom: köşesiz eğri
    P = np.array(P, float); Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]]); o = []
    for i in range(1, len(Q) - 2):
        for t in np.arange(n) / n: a, b, c, d = Q[i - 1:i + 3]; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(o + [P[-1]])
# ---------- gövde
elips((0, .012, .905), (.195, .160, .215)); elips((0, -.004, .690), (.232, .200, .205), .09); elips((0, -.055, .72), (.175, .165, .22), .06); elips((0, .02, .555), (.185, .165, .12), .07)
boru([(0, .035, .98, .150), (0, .030, 1.10, .128), (0, .015, 1.21, .150)], .08)
KUY = yay([(0, .10, .605, .120), (-.01, .25, .475, .118), (-.05, .42, .330, .128), (-.16, .565, .205, .112), (-.33, .625, .125, .078), (-.485, .585, .085, .048), (-.590, .490, .075, .026), (-.630, .385, .095, .011)]); boru(KUY, .075, halka=(.052, .085))
# ---------- kafa: geniş, yassı; önde küt burun
elips((0, .045, 1.375), (.335, .285, .205), .06); elips((0, -.185, 1.318), (.232, .215, .122), .11); elips((0, -.110, 1.235), (.262, .240, .092), .055); elips((.235, .015, 1.290), (.140, .175, .125), .08, ayna=True); elips((.205, -.055, 1.478), (.140, .150, .105), .07, ayna=True); elips((0, .02, 1.50), (.16, .20, .075), .09); elips((0, -.130, 1.400), (.150, .200, .085), .12)
GOZ = np.array([.236, -.148, 1.432]); GR = .122; gd = np.array([.60, -.80, .035]); gd /= np.linalg.norm(gd); gw = np.cross([0, 0, 1.], gd); gw /= np.linalg.norm(gw); gu = np.cross(gd, gw)
for s_ in (1, -1):                                                   # göz kapağı: kürenin üstünde kalın deri, badem açıklık
    c = GOZ * [s_, 1, 1]; s = kutu(c - .21, c + .21); X, Y, Z = izg(s); q = [X - c[0], Y - c[1], Z - c[2]]; R = np.sqrt(q[0] ** 2 + q[1] ** 2 + q[2] ** 2) + 1e-6; f = lambda a: (q[0] * a[0] * s_ + q[1] * a[1] + q[2] * a[2]) / R
    dx, dy, dz = f(gw), f(gu), f(gd); al = dx / np.maximum(dz, .08); be = (dy + .045 + .07 * dx - 0 * dx) / np.maximum(dz, .08); ac = (np.sqrt((al / 1.02) ** 2 + (be / np.where(be > 0, .68, .80)) ** 2) - 1) * R * .62; ac = np.where(dz < .08, .2, ac)
    D[s] = smin(D[s], R - (GR + .021), .045); kat = np.exp(-((ac - .040) / .009) ** 2) * .0055 + np.exp(-((ac - .066) / .010) ** 2) * .0035; D[s] = D[s] + kat * (np.abs(R - GR - .02) < .05); D[s] = smax(D[s], -smax(ac, GR - .035 - R, .004), .017); D[s] = smax(D[s], -(R - GR - .001), .004)
# ağız: yanlara doğru yükselen kapalı gülümseme; dudak pulları
s = kutu((-.42, -.46, 1.12), (.42, .20, 1.44)); X, Y, Z = izg(s); th = np.arctan2(np.abs(X), -(Y - .06)); TM = 1.18; zm = 1.262 + .062 * np.clip(th / TM, 0, 1.2) ** 2.4 - .010 * np.exp(-(th / .22) ** 2); mk = 1 - ss(TM - .10, TM + .05, th); dz = Z - zm; seg = np.abs(np.sin(th * 15.5 + .0)); seg2 = np.abs(np.sin(th * 13.5 + .8))
yz = np.exp(-(D[s] / .03) ** 2); D[s] = D[s] + yz * mk * ((0. if KIP == 'oyun' else .021) * np.exp(-(dz / .0075) ** 2) - .0085 * np.exp(-((dz + .024) / .017) ** 2) - .0070 * np.exp(-((dz - .026) / .018) ** 2) + .0040 * (np.exp(-((dz - .024) / .013) ** 2) * (1 - ss(0, .28, seg)) + np.exp(-((dz + .022) / .012) ** 2) * (1 - ss(0, .28, seg2)))); D[s] = D[s] - yz * .010 * np.exp(-((th - TM - .03) / .07) ** 2 - (dz / .035) ** 2)
BYZ = [AX[1][np.where(D[int((.050 - LO[0]) / H), :, int((1.352 - LO[2]) / H)] < 0)[0][0]]][0]; elips((.050, BYZ + .006, 1.354), (.017, .012, .014), .022, ayna=True); elips((.054, BYZ - .002, 1.353), (.0085, .013, .0062), .006, (0, 0, 25), True, True)
BON = [(0, 1.565, .030), (.062, 1.598, .025), (-.062, 1.598, .025), (.036, 1.640, .020), (-.036, 1.640, .020), (.098, 1.632, .016), (-.098, 1.632, .016)]
def yuzey(x, z, onden=True):
    i, k = int((x - LO[0]) / H), int((z - LO[2]) / H); c = np.where(D[i, :, k] < 0)[0]; return AX[1][c[0]] if len(c) else 0
def ustu(x, y): i, j = int((x - LO[0]) / H), int((y - LO[1]) / H); c = np.where(D[i, j, :] < 0)[0]; return AX[2][c[-1]]
BY = [(0, -.205, .030), (.060, -.150, .024), (-.060, -.150, .024), (.034, -.085, .021), (-.034, -.085, .021), (0, -.028, .016), (.082, -.072, .014), (-.082, -.072, .014)]; BP = []
for x, y, r in BY: z = ustu(x, y); BP.append((x, y, z + r * .20, r)); elips((x, y, z + r * .05), (r * 1.55, r * 1.55, r * .50), .02)
for x, y, z, r in BP: elips((x, y, z), (r * .95, r * .95, r * 1.12), .006, (18, 0, 0))
# ---------- kol, el
boru(yay([(.125, .015, 1.000, .072), (.225, .020, .925, .062), (.305, .015, .800, .050), (.350, -.060, .715, .041), (.385, -.140, .650, .033)], 5), .055, True)
def parmak(P, uc, ped, pence, k=.018):
    boru(yay(P, 5), k, True); P = np.array(P); v = P[-1, :3] - P[-2, :3]; v /= np.linalg.norm(v); e = P[-1, :3]; elips(e + v * uc * .15, ped, .012, None, False, True); boru([(*(e + v * uc * .7 + [0, 0, .004]), .0055), (*(e + v * (uc * .7 + pence * .6) + [0, 0, .002]), .0040), (*(e + v * (uc * .7 + pence) + [0, 0, -.004]), .0012)], .004, True)
el = np.array([.402, -.178, .612]); elips(el, (.036, .025, .038), .035, (25, 0, 20), ayna=True)
for a, L, dy in ((-78, .105, -.050), (-27, .142, -.034), (14, .146, -.022), (56, .122, -.012)):
    w = np.radians(a); d = np.array([np.sin(w) * .92, -.34, -np.cos(w)]); d /= np.linalg.norm(d); parmak([(*(el + d * .022), .0160), (*(el + d * L * .55 + [0, dy * .3, .004]), .0112), (*(el + d * L + [0, dy * .5, 0]), .0105)], .014, (.0185, .0125, .0185), .017, .010)
# ---------- bacak, ayak
boru(yay([(.105, .020, .570, .118), (.165, -.030, .420, .098), (.182, -.035, .300, .076), (.170, .025, .185, .055), (.172, .020, .095, .050)], 5), .065, True); elips((.178, -.030, .046), (.058, .086, .040), .045, ayna=True)
for a, L in ((-58, .115), (-20, .150), (14, .154), (50, .128)):
    w = np.radians(a + 6); d = np.array([np.sin(w), -np.cos(w), -.02]); b = np.array([.178, -.070, .040]); parmak([(*(b + d * .02), .024), (*(b + d * L * .6 + [0, 0, .008]), .0160), (*(b + d * L), .0140)], .020, (.0245, .0245, .0140), .021, .012)
s = kutu((-.7, -.5, -.03), (.62, .8, .06)); X, Y, Z = izg(s); D[s] = smax(D[s], .004 - Z, .012)
say('SDF', NN)
temiz(); o = sdf_ag(D, H, LO, 'seki'); v = kose(o); sec(o); duzenle(o, 'SMOOTH', factor=.5, iterations=2); say('ağ', len(v)); v = kose(o); n = dik(o)
# ---------- boya: alçak frekans köşede, pul ayrıntısı düğümlerle
S, P2, K = hx('EE9A1E'), hx('B4481A'), hx('F4DDB0'); ax = np.abs(v[:, 0]); bas = ss(1.16, 1.24, v[:, 2]); on = -n[:, 1]
karin = ss(.0, .75, on - .35 * n[:, 2] * 0) * (1 - ss(.07, .215, ax + .035 * fbm(v * 11, 3, 8))) * (1 - bas) * ss(.42, .50, v[:, 2]) * (1 - ss(1.12, 1.20, v[:, 2])); thv = np.arctan2(ax, -(v[:, 1] - .06)); zmv = 1.262 + .062 * np.clip(thv / 1.18, 0, 1.2) ** 2.4; cene = bas * (1 - ss(-.004, .060, v[:, 2] - zmv - .016 * fbm(v * 9, 3, 2))); ic = ss(.1, .8, -n[:, 2]) * (v[:, 2] > .07) * .55; ayak = (1 - ss(.05, .20, v[:, 2] + .03 * fbm(v * 14, 3, 5))) * (v[:, 1] < .16); elm = 1 - ss(.13, .22, np.linalg.norm(np.stack([ax, v[:, 1], v[:, 2]], -1) - (el + [.01, -.03, -.05]), axis=1) + .03 * fbm(v * 14, 3, 5))
acik = np.clip(np.maximum.reduce([karin, cene, ic * (1 - bas), .55 * ayak * (ax > .02), .50 * elm]), 0, 1); sr = np.clip(1 - acik * 1.5, 0, 1) * (1 - np.maximum(ayak * (ax > .02), elm))
col = mix(S, hx('F5B23A'), np.clip(.5 + fbm(v * 5, 4, 4) * .9, 0, 1)[:, None]); col = mix(col, hx('DD7A18'), (ss(.2, .9, n[:, 1] + .5 * n[:, 2]) * .55)[:, None]); col = mix(col, K, acik[:, None]); col = mix(col, hx('EFB79A'), (np.maximum(ayak * (ax > .02), elm) * .42)[:, None])
yanak = np.exp(-(((ax - .300) / .070) ** 2 + ((v[:, 2] - 1.300) / .050) ** 2)) * (v[:, 1] < .05); col = mix(col, hx('E58A5C'), (yanak * .45)[:, None])
gz_ = np.minimum(*[np.linalg.norm(v - GOZ * [q, 1, 1], axis=1) for q in (1, -1)]); kpk = 1 - ss(GR + .004, GR + .020, gz_); q_ = np.abs((v - GOZ * np.stack([np.sign(v[:, 0] + 1e-9), 0 * ax + 1, 0 * ax + 1], -1))); lid = 1 - ss(.004, .024, np.abs(gz_ - GR - .008)); col = mix(col, hx('F6E3BB'), (lid * .75 * bas)[:, None]); col = mix(col, hx('3A2418'), (ss(.0035, -.001, gz_ - GR) * bas)[:, None])
f1, f2, idd = voronoi(v * 7.4 + np.stack([fbm(v * 6, 3, 30 + i) for i in range(3)], -1) * .28, 12); r_ = .20 + .20 * idd; ben = ss(r_ + .10, r_ - .06, f1) * sr * ss(-.15, .35, n[:, 1] + .55 * n[:, 2] + .55 * np.abs(n[:, 0]) + .25 * (v[:, 2] < .5)); ben *= 1 - lid * bas; ben *= 1 - .85 * bas * ss(.02, .4, on) * (v[:, 2] < 1.47); kh = (v[:, 1] > .12) & (v[:, 2] < .62)
bon = np.zeros(len(v))
for x, y, z, r in BP: bon = np.maximum(bon, 1 - ss(1.00, 1.10, np.linalg.norm((v - [x, y, z]) / [r, r, r * 1.16], axis=1)))
pn_ = np.zeros(len(v)); boya(o, np.clip(col, 0, 1)); kck = np.clip(np.maximum(bas * ss(.0, .5, on), np.maximum(ayak, elm)), 0, 1); boya(o, np.stack([ben, sr, bon], -1), 'M1'); boya(o, np.stack([kck, lid * bas, np.where(kh, 1., 0.)], -1), 'M2')
def deri(o, renk):
    """pullar düğümle: ince tane, sırtta kabarcık, kırışık; beneğin kenarı pulu izler"""
    m = bpy.data.materials.new('deri'); m.use_nodes = True; o.data.materials.clear(); o.data.materials.append(m); t = m.node_tree; N = t.nodes; L = t.links; N.clear()
    def d(tip, **k): x = N.new('ShaderNode' + tip); [setattr(x, a, b) for a, b in k.items()]; return x
    def mt(op, a, b=0., c=0., sinir=False):
        x = d('Math', operation=op, use_clamp=sinir)
        for i, q in enumerate((a, b, c)): L.new(q, x.inputs[i]) if hasattr(q, 'links') else setattr(x.inputs[i], 'default_value', q)
        return x.outputs[0]
    def ara(x, a, b): z = d('MapRange', interpolation_type='SMOOTHSTEP'); L.new(x, z.inputs[0]); z.inputs[1].default_value = a; z.inputs[2].default_value = b; return z.outputs[0]
    def oz(ad): a = d('VertexColor', layer_name=ad); s = d('SeparateColor'); L.new(a.outputs[0], s.inputs[0]); return a.outputs[0], s.outputs
    kc = d('TexCoord').outputs['Object']; _, M1 = oz('M1'); _, M2 = oz('M2'); cl, _ = oz('Col')
    def vor(sc, f, k=1.): x = d('TexVoronoi', feature=f); L.new(kc, x.inputs['Vector']); x.inputs['Scale'].default_value = sc; x.inputs['Randomness'].default_value = k; return x
    e1, e2 = vor(84, 'DISTANCE_TO_EDGE', .74), vor(132, 'DISTANCE_TO_EDGE', .82); r1, r2 = vor(84, 'F1', .74), vor(132, 'F1', .74); tb = vor(23, 'F1', .9); ny = d('TexNoise'); L.new(kc, ny.inputs['Vector']); ny.inputs['Scale'].default_value = 330; ny.inputs['Detail'].default_value = 3; nb = d('TexNoise'); L.new(kc, nb.inputs['Vector']); nb.inputs['Scale'].default_value = 26; nb.inputs['Detail'].default_value = 5
    p1 = ara(e1.outputs['Distance'], 0, .32); p2 = ara(e2.outputs['Distance'], 0, .32); pul = mt('ADD', mt('MULTIPLY', p1, mt('SUBTRACT', 1., M2[0])), mt('MULTIPLY', p2, M2[0])); kab = mt('MULTIPLY', ara(tb.outputs['Distance'], .40, .10), mt('MULTIPLY', M1[1], mt('SUBTRACT', 1., mt('MULTIPLY', M2[0], .85)))); duz = mt('SUBTRACT', 1., M1[2]); duz = mt('MULTIPLY', duz, mt('SUBTRACT', 1., mt('MULTIPLY', M2[1], .55)))
    if renk:
        s1, s2 = d('SeparateColor'), d('SeparateColor'); L.new(r1.outputs['Color'], s1.inputs[0]); L.new(r2.outputs['Color'], s2.inputs[0]); rs = mt('ADD', mt('MULTIPLY', s1.outputs[0], mt('SUBTRACT', 1., M2[0])), mt('MULTIPLY', s2.outputs[0], M2[0]))
        bn = ara(mt('ADD', M1[0], mt('MULTIPLY', mt('SUBTRACT', rs, .5), .55)), .42, .58); mx = d('MixRGB'); L.new(mt('MULTIPLY', bn, .90), mx.inputs[0]); L.new(cl, mx.inputs[1]); mx.inputs[2].default_value = (*P2, 1); m3 = d('MixRGB'); L.new(mt('MULTIPLY', kab, .42), m3.inputs[0]); L.new(mx.outputs[0], m3.inputs[1]); m3.inputs[2].default_value = (*hx('F8D98C'), 1); m4 = d('MixRGB'); L.new(M1[2], m4.inputs[0]); L.new(m3.outputs[0], m4.inputs[1]); m4.inputs[2].default_value = (*hx('2C3E86'), 1)
        br = mt('MULTIPLY', mt('ADD', .76, mt('MULTIPLY', mt('ADD', mt('MULTIPLY', pul, duz), M1[2], 0., True), .27)), mt('ADD', .84, mt('ADD', mt('MULTIPLY', rs, .20), mt('MULTIPLY', nb.outputs[0], .20)))); hs = d('MixRGB', blend_type='MULTIPLY'); hs.inputs[0].default_value = 1; L.new(m4.outputs[0], hs.inputs[1]); cb = d('CombineColor'); [L.new(br, cb.inputs[i]) for i in range(3)]; L.new(cb.outputs[0], hs.inputs[2]); son = hs.outputs[0]
        if renk == 'bak': b = d('BsdfPrincipled'); L.new(son, b.inputs['Base Color']); b.inputs['Roughness'].default_value = .46; b.inputs['Subsurface Weight'].default_value = .22; b.inputs['Subsurface Radius'].default_value = (.03, .012, .006)
        else: b = d('Emission'); L.new(son, b.inputs[0])
    else: b = d('BsdfPrincipled')
    if renk != 'pis':
        y = mt('ADD', mt('MULTIPLY', mt('MULTIPLY', pul, duz), .0017), mt('ADD', mt('MULTIPLY', kab, .0062), mt('ADD', mt('MULTIPLY', ny.outputs[0], .0007), mt('MULTIPLY', nb.outputs[0], .0040)))); bm = d('Bump'); bm.inputs['Strength'].default_value = 1; bm.inputs['Distance'].default_value = 1; L.new(y, bm.inputs['Height']); L.new(bm.outputs[0], b.inputs['Normal'])
    ou = d('OutputMaterial'); L.new(b.outputs[0], ou.inputs[0]); return m
def goz_koy():
    for q in (1, -1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=256, ring_count=128, radius=GR, location=GOZ * [q, 1, 1]); g = bpy.context.object; bpy.ops.object.shade_smooth(); w = kose(g) / GR; gdq = gd * [q, 1, 1]; u = w @ gdq; x = w @ (gw * [q, 1, 1]); y = w @ gu; r = np.hypot(x, y); c = np.where((u > 0)[:, None] & (r < .80)[:, None], hx('2F79B8'), hx('E8E2D6')); c = np.where(((u > 0) & (np.hypot(x / .34, y / .60) < 1))[:, None], 0.004, c); boya(g, c); m = bpy.data.materials.new('goz'); m.use_nodes = True; g.data.materials.append(m); a = m.node_tree.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; b = m.node_tree.nodes['Principled BSDF']; m.node_tree.links.new(a.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .05
if KIP == 'bak':
    deri(o, 'bak'); goz_koy(); cek(f'{C}/seki_on.png', 760, 1000, (1.35, -5.2, 1.35), (0, 0, .84), 95, 40); cek(f'{C}/seki_yuz.png', 1000, 760, (.45, -3.0, 1.52), (0, 0, 1.36), 110, 40); cek(f'{C}/seki_arka.png', 760, 1000, (1.6, -2.2, .75), (.30, 0, .38), 80, 32)

if KIP in ('hepsi', 'oyun'):                                           # oyun: gövde + dokular → arkadas/gercek.py (yüz, iskelet, klipler)
    from mathutils import Vector
    if KIP == 'oyun':                                                  # ağız çizgisi, göz çevresi, el ve ayak sık kalır; gövde seyrelir
        lo = kopya(o, 'Seki'); q_ = kose(lo); th_ = np.arctan2(np.abs(q_[:, 0]), -(q_[:, 1] - .06)); yk_ = lambda P, r: np.minimum.reduce([np.linalg.norm(q_ - np.array(p[:3]), axis=1) / (r if r else p[3] * 1.5) for p in P]) < 1; BL_ = [float(x) for x in os.environ.get('PAY', '.46 .55 .46 .46 .50 .34 .70 .70 .26').split()]; w_ = np.zeros(len(q_)); uz_ = np.minimum(*[np.linalg.norm(q_ - GOZ * [k, 1, 1], axis=1) for k in (1, -1)])      # dudak, göz çevresi, el, ayak, gövde ve uzuv, kuyruk, kabarcık, burun, baş
        for b, m_ in zip(BL_, (np.exp(-((q_[:, 2] - 1.262 - .062 * np.clip(th_ / 1.18, 0, 1.2) ** 2.4) / .030) ** 2) * (th_ < 1.25), np.exp(-((uz_ - GR - .012) / .022) ** 2), (np.abs(q_[:, 0]) > .30) * (q_[:, 2] < .66) * (q_[:, 1] < .1), (q_[:, 2] < .10) * (q_[:, 1] < .15), (q_[:, 2] > .10) & (q_[:, 2] < 1.14) & (q_[:, 1] < .30) & ((np.abs(q_[:, 0]) < .30) | (q_[:, 2] > .66)), (q_[:, 1] >= .30) & (q_[:, 2] < .80), yk_(BP, 0), yk_([(k * .050, BYZ, 1.354) for k in (1, -1)], .030), q_[:, 2] > 1.12)): w_ = np.maximum(w_, b * m_)
        g_ = lo.vertex_groups.new(name='sik'); w_ = np.round(w_, 1); [g_.add(np.flatnonzero(w_ == k).tolist(), float(k), 'REPLACE') for k in np.unique(w_) if k > 0]
        duzenle(lo, 'DECIMATE', ratio=24000 / sum(len(p.vertices) - 2 for p in lo.data.polygons), vertex_group='sik', invert_vertex_group=True, vertex_group_factor=1.2); duzenle(lo, 'TRIANGULATE'); lo.vertex_groups.clear()
        if os.environ.get('PAY'):
            q_ = kose(lo); say('pay', dict(dudak=int(((np.abs(q_[:, 2] - 1.27) < .05) & (q_[:, 1] < 0)).sum()), bas=int((q_[:, 2] > 1.12).sum()), el=int(((np.abs(q_[:, 0]) > .30) & (q_[:, 2] < .66) & (q_[:, 1] < .1)).sum()), ayak=int(((q_[:, 2] < .10) & (q_[:, 1] < .15)).sum()), kuyruk=int(((q_[:, 1] >= .30) & (q_[:, 2] < .8)).sum()), kabarcik=int((q_[:, 2] > 1.56).sum()), hepsi=len(q_))); sys.exit(0)
    else: lo = sadelestir(o, 21000, 'Seki')
    uvac(lo, 72, .003); N = 2048 if KIP == 'hepsi' else 4096
    if KIP == 'oyun': q = np.empty(len(lo.data.loops) * 2, np.float32); lo.data.uv_layers.active.data.foreach_get('uv', q); lo.data.uv_layers.active.data.foreach_set('uv', q * .86)      # sağ ve üst şerit: göz, kapak, ağız içi
    say('sade', len(lo.data.polygons))
    deri(o, ''); nm = pisir(o, lo, N, 'NORMAL', 12, .02, 8); say('normal'); ao = pisir(o, lo, N, 'AO', 24, .02, 8)[..., :1]; deri(o, 'pis'); rk = pisir(o, lo, N, 'renk', 12, .02, 8) if 0 else None
    if rk is None:                                                    # 'renk' köşe boyasını bekler; düğümlü boyayı doğrudan pişir
        im = bpy.data.images.new('r', N, N, alpha=True, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; m = bpy.data.materials.new('l'); m.use_nodes = True; lo.data.materials.clear(); lo.data.materials.append(m); q = m.node_tree.nodes.new('ShaderNodeTexImage'); q.image = im; m.node_tree.nodes.active = q; b = bpy.context.scene.render.bake; b.use_selected_to_active = True; b.cage_extrusion = .02; b.max_ray_distance = .05; b.margin = 8; b.margin_type = 'EXTEND'; bpy.context.scene.cycles.samples = 12; sec(o, lo); bpy.ops.object.bake(type='EMIT'); a = np.empty(N * N * 4, np.float32); im.pixels.foreach_get(a); rk = a.reshape(N, N, 4)
    say('renk'); resim_yaz(srgb(np.clip(rk[..., :3] * (.42 + .58 * ao), 0, 1)), f'{C}/seki_c.webp', 90); resim_yaz(nm, f'{C}/seki_n.webp', 92)
    if KIP == 'oyun':
        rk_ = srgb(np.clip(rk[..., :3] * (.42 + .58 * ao), 0, 1)); q = np.empty(len(lo.data.loops) * 2, np.float32); lo.data.uv_layers.active.data.foreach_get('uv', q); f_ = np.empty(len(lo.data.polygons) * 3, np.int32); lo.data.polygons.foreach_get('vertices', f_)
        yr = lambda a: a.reshape(N // 2, 2, N // 2, 2, -1).mean((1, 3)); np.savez_compressed(f'{C}/seki_oyun.npz', v=kose(lo), f=f_.reshape(-1, 3), uv=q.reshape(-1, 3, 2), c=(yr(rk_) * 255 + .5).astype(np.uint8), n=(np.clip(yr(nm[..., :3]), 0, 1) * 255 + .5).astype(np.uint8), goz=GOZ, gr=GR, gd=gd, gw=gw, gu=gu, kuy=np.array(KUY)[:, :4], tm=TM); say('npz'); sys.exit(0)
    # iskelet
    KM = {'kok': ((0, .03, .60), (0, .02, .74), None), 'govde': ((0, .02, .74), (0, .02, .98), 'kok'), 'boyun': ((0, .03, .98), (0, .02, 1.17), 'govde'), 'kafa': ((0, .02, 1.17), (0, .02, 1.55), 'boyun')}
    for q, e in ((1, 'L'), (-1, 'R')): f = lambda x, y, z: (x * q, y, z); KM.update({'kol' + e: (f(.140, .015, .985), f(.305, .015, .800), 'govde'), 'on' + e: (f(.305, .015, .800), f(.385, -.140, .650), 'kol' + e), 'el' + e: (f(.385, -.140, .650), f(.420, -.22, .520), 'on' + e), 'uyluk' + e: (f(.110, .02, .560), f(.180, -.035, .310), 'kok'), 'bacak' + e: (f(.180, -.035, .310), f(.172, .020, .095), 'uyluk' + e), 'ayak' + e: (f(.172, .020, .095), f(.185, -.15, .035), 'bacak' + e)})
    KQ = KUY[::8][:, :3]; KQ = [tuple(map(float, x)) for x in KQ]
    for i in range(6): KM[f'kuyruk{i}'] = (KQ[i], KQ[i + 1], f'kuyruk{i - 1}' if i else 'kok')
    ar = bpy.data.armatures.new('ar'); ao_ = bpy.data.objects.new('iskelet', ar); bpy.context.scene.collection.objects.link(ao_); sec(ao_); bpy.ops.object.mode_set(mode='EDIT')
    for k, (a, b, u) in KM.items(): e = ar.edit_bones.new(k); e.head = a; e.tail = b; e.parent = ar.edit_bones[u] if u else None
    bpy.ops.object.mode_set(mode='OBJECT'); lo.data.materials.clear(); o.hide_set(True); sec(lo, ao_); bpy.ops.object.parent_set(type='ARMATURE_AUTO'); say('iskelet', [g.name for g in lo.vertex_groups if not any(g.index in [x.group for x in w.groups] for w in lo.data.vertices)])
    # kafa ve göz çevresi tek kemikte kalsın: göz küresi kaymasın
    vv = kose(lo); gi = {g.name: g for g in lo.vertex_groups}; w = ss(1.17, 1.235, vv[:, 2]); idx = np.where(w > 0)[0]
    for i in idx.tolist():
        for g in list(lo.data.vertices[i].groups): lo.vertex_groups[g.group].add([i], g.weight * float(1 - w[i]), 'REPLACE')
        gi['kafa'].add([i], float(w[i]) + float(1 - w[i]) * sum(g.weight for g in lo.data.vertices[i].groups if lo.vertex_groups[g.group].name == 'kafa'), 'REPLACE')
    sec(lo, ao_); bpy.ops.export_scene.gltf(filepath=f'{C}/seki.glb', use_selection=True, export_format='GLB', export_yup=True, export_materials='NONE', export_skins=True, export_animations=False, export_all_influences=False); say('seki.glb', os.path.getsize(f'{C}/seki.glb') // 1024, 'KB')
    import json; json.dump(dict(goz=GOZ.tolist(), r=GR, d=gd.tolist(), u=gu.tolist(), w=gw.tolist()), open(f'{C}/seki_goz.json', 'w'))
