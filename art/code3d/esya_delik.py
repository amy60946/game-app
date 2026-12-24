"""Şapkanın içinden taşan baş (24 Aralık 2026). Baş, eşyanın kabuğundan dışarı çıkıyorsa (kaptan şapkasının şeridi, kasketin önü) iki çare:
eşya biraz büyür, kapalı şapkada başın içeride kalan kısmı da oyunda içeri çekilir (World/BodyTuck.Head). Kulak ve boynuz kemikleri çekilmez.
Çıktı esya_oturma.json: "<beden>:<eşya>" → [kemik, boy, yan, ileri, yukarı, çekmenin başladığı yükseklik, çekme oranı] (yükseklik kemikten, boya oran).

  <bpy'li python> art/code3d/esya_delik.py [beden,…] [eşya,…] [--yaz]      esya_oturt.py'den SONRA çalışır; --yaz olmadan yalnız ölçer"""
import bpy, json, math, sys, numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
R = 'Assets/_Pofi/Resources'; VUC = {'yavru': 'pet_13_yavru', 'genc': 'pet_13_genc', 'pet_14': 'pet_14', 'pet_15': 'pet_15', 'pet_16': 'pet_16', 'pet_17': 'pet_17'}
A = [a for a in sys.argv[1:] if a != '--yaz']; YAZ = '--yaz' in sys.argv; CIK = R + '/Data/esya_oturma.json'
O = json.load(open(CIK)); L = json.load(open(R + '/Data/items.json')); L = L if isinstance(L, list) else L['items']
IT = [i['id'] for i in L if i.get('slot') == 'head']; SV = A[0].split(',') if A and A[0] else list(VUC); SI = A[1].split(',') if len(A) > 1 else IT
ACIK = {'hat_crown', 'hat_crown_tilt', 'hat_star_antenna', 'hat_pilot_goggles', 'headphones', 'hat_fishbowl', 'hat_astro_helmet'}      # içi görünen: baş çekilmez
TAMAM = .015


def al(f):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f); ms = [o for o in bpy.data.objects if o.type == 'MESH']; arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
    v, p, ek, n = [], [], [], 0
    for o in ms:
        g = {x.index for x in o.vertex_groups if x.name.split(':')[-1].startswith('ek_')}
        v += [o.matrix_world @ x.co for x in o.data.vertices]; ek += [sum(w.weight for w in x.groups if w.group in g) for x in o.data.vertices]; p += [tuple(i + n for i in q.vertices) for q in o.data.polygons]; n = len(v)
    return np.array(v), p, np.clip(ek, 0, 1), {b.name.split(':')[-1]: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones} if arm else {}


def cek(v, ek, kem, H, zb, s):
    """BodyTuck.Head ile aynı kural: zb'nin üstü, 0,03 boyda yumuşak geçişle, başın eksenine doğru s kadar; yükseklik bunun üçte ikisi kadar."""
    z0 = kem[2] + zb * H; t = np.clip((v[:, 2] - z0) / (.03 * H), 0, 1) * (1 - ek) * s; o = v.copy()
    o[:, :2] = kem[:2] + (v[:, :2] - kem[:2]) * (1 - t)[:, None]; o[:, 2] = np.where(t > 0, z0 + (v[:, 2] - z0) * (1 - t * 2 / 3), v[:, 2]); return o


def koy(v, kem, H, yer, s):
    w, yan, il, yuk = yer; lo, hi = v.min(0), v.max(0); f = w * H / max(hi[0] - lo[0], hi[1] - lo[1]); alt = kem[2] + yuk * H - f * (hi[2] - lo[2]) / 2
    q = (v - (lo + hi) / 2) * f * s + kem + np.array([yan, -il, yuk]) * H; q[:, 2] += alt - q[:, 2].min(); return q          # alt kenar yerinde kalır


def isinlar(q, p):
    e = BVHTree.FromPolygons([tuple(x) for x in q], p); z0, z1 = q[:, 2].min(), q[:, 2].max(); m = (q.min(0) + q.max(0)) / 2; W = max(np.ptp(q[:, 0]), np.ptp(q[:, 1])); c = []
    for a in np.linspace(0, 2 * math.pi, 40, endpoint=False):
        d = V((-math.sin(a), math.cos(a), -.05)).normalized(); yn = V((math.cos(a), math.sin(a), 0))
        for z in np.linspace(z0 + .02 * (z1 - z0), z1, 20):
            for u in np.linspace(-.42, .42, 9):
                o = V((m[0], m[1], z)) - d * 3 + yn * float(u * W); h = e.ray_cast(o, d)
                if h[0] is not None: c.append((o, d, h[3]))
    return c


def oran(v, p, ek, c):
    ag = BVHTree.FromPolygons([tuple(x) for x in v], p); n = 0
    for o, d, m in c:
        h = ag.ray_cast(o, d)
        if h[0] is not None and h[3] < m - .002 and max(ek[i] for i in p[h[2]]) < .3: n += 1
    return n / max(len(c), 1)


for b in SV:
    bv, bp, ek, k = al(f'{R}/Pets/{VUC[b]}/{VUC[b]}.fbx'); H = np.ptp(bv[:, 2]); ust = {i for i, z in enumerate(bv[:, 2]) if z > k['Head'][2]}; hp = [q for q in bp if any(i in ust for i in q)]
    for i in [i for i in SI if i not in ('hat_star_antenna', 'hat_pilot_goggles')]:         # bant: başa gömülü durması doğal
        y = O.get(f'{b}:{i}')
        if not y: continue
        kem = k[y[0]]; v, p, _, _ = al(f'{R}/Items/{i}/{i}.fbx'); eniyi = None; ilk = None
        for s in (1, 1.06, 1.12, 1.18, 1.24):
            q = koy(v, kem, H, y[1:5], s); c = isinlar(q, p); r = oran(bv, hp, ek, c); ilk = r if ilk is None else ilk; alt = (q[:, 2].min() - kem[2]) / H; boy = np.ptp(q[:, 2]) / H
            dene = [(r, 0, 0, 0)]
            if i not in ACIK and r > TAMAM: dene += [(oran(cek(bv, ek, kem, H, alt + u * boy, cc), hp, ek, c), alt + u * boy, cc, u) for cc in (.1, .2, .3, .4, .5, .6) for u in (.02, .12, .24, .36)]
            for rr, zb, cc, u in dene:
                puan = 5 * max(0, rr - TAMAM) + .60 * cc + .8 * (s - 1) + (.12 * (.36 - u) if cc else 0)
                if eniyi is None or puan < eniyi[0] - 1e-6: eniyi = (puan, rr, s, zb, cc, q)
            if eniyi[1] <= TAMAM and .8 * (s + .06 - 1) > eniyi[0]: break
        _, rr, s, zb, cc, q = eniyi; yeni = y[:5]
        if s > 1: yeni[1] = round(y[1] * s, 4); yeni[4] = round(float(((q[:, 2].max() + q[:, 2].min()) / 2 - kem[2]) / H), 4)
        if cc: yeni += [round(float(zb), 4), cc]
        O[f'{b}:{i}'] = yeni; print(f'DELIK {b:7s} {i:20s} {ilk:.3f} -> {rr:.3f}  boy x{s:.2f}  cekme {cc:.1f}', flush=True)
if YAZ: json.dump(O, open(CIK, 'w'), separators=(',', ':'))
