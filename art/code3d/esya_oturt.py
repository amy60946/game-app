"""Sert takıların (şapka, gözlük, sırt, el, kostüm) beş karaktere yerleşimi (24 Aralık 2026).

Eski çocuk Okti'de elle ayarlanmış oranlar başın ve gövdenin ölçüsüne göre yeni vücutlara taşınır; AYAR ile tek tek düzeltilir.
Ardından art/code3d/esya_delik.py --yaz (şapkadan taşan baş). Çıktı Resources/Data/esya_oturma.json: "<vücut>:<eşya>" → [kemik, boy, yan, ileri, yukarı]; boy ve uzaklıklar petin boyuna oran,
konum = eşya kutusunun ortası eksi kemik (dinlenme duruşunda; ileri = petin önü). Oyun: World/CosmeticModels.BuildFitted.

  python art/code3d/esya_oturt.py <eski Okti klasörü (pet_13_yavru)> [önizleme klasörü] [vücut,…] [eşya,…]"""
import bpy, json, os, re, sys, math, numpy as np
R = 'Assets/_Pofi/Resources'; ESKI, ON = sys.argv[1], (sys.argv[2] if len(sys.argv) > 2 else None)
VUC = {'yavru': 'pet_13_yavru', 'genc': 'pet_13_genc', 'pet_14': 'pet_14', 'pet_15': 'pet_15', 'pet_16': 'pet_16', 'pet_17': 'pet_17'}
SV = sys.argv[3].split(',') if len(sys.argv) > 3 and sys.argv[3] else list(VUC)
O = json.load(open('art/code3d/vucut.json')); EO = json.load(open('art/code3d/eski_oturma.json')); DERI, ESK = set(EO['deri']), EO['yer']
L = json.load(open(R + '/Data/items.json')); L = L if isinstance(L, list) else L['items']
IT = [(i['id'], i['slot'], bool(i.get('pair'))) for i in L if i.get('slot') in ('eyes', 'head', 'back', 'body', 'hand') and i['id'] not in DERI]
SI = sys.argv[4].split(',') if len(sys.argv) > 4 else [i[0] for i in IT]
KUR = dict(head=(.62, -.14, 0), back=(.36, -.04, -.2), body=(.62, -.03, 0), hand=(.2, 0, 0))
# elle ince ayar: (boy çarpanı, yukarı, ileri) boya oran; "vücut:eşya" ya da "eşya"
AYAR = json.load(open('art/code3d/esya_ayar.json')) if os.path.exists('art/code3d/esya_ayar.json') else {}


def yukle(f, ad):
    once = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); y = [o for o in bpy.data.objects if o not in once]
    return next((o for o in y if o.type == 'ARMATURE'), None), [o for o in y if o.type == 'MESH']


def koseler(ms): return np.vstack([np.array([x.co for x in o.data.vertices]) @ np.array(o.matrix_world)[:3, :3].T + np.array(o.matrix_world)[:3, 3] for o in ms])


def vucut(f):
    arm, ms = yukle(f, ''); m = max(ms, key=lambda o: len(o.data.vertices)); v = koseler([m]); g = {x.index: x.name.split(':')[-1] for x in m.vertex_groups}
    dom = np.array([g[max(x.groups, key=lambda w: w.weight).group] if x.groups else '' for x in m.data.vertices])
    kp = {b.name.split(':')[-1]: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}
    return dict(arm=arm, ms=ms, v=v, dom=dom, k=kp, H=np.ptp(v[:, 2]), z0=v[:, 2].min())


def dilim(B, z, kume, h=.03):
    s = B['v'][np.isin(B['dom'], kume) & (np.abs(B['v'][:, 2] - z) < h)]
    return (np.percentile(np.abs(s[:, 0]), 97), s[:, 1].min(), s[:, 1].max()) if len(s) > 4 else None


MUZ = [(.080, .86), (.092, .74), (.15, .60), (.275, .42), (.40, .20), (.47, -.03), (.545, -.18), (.68, -.31), (.88, -.41), (1.08, -.45), (1.24, -.39), (1.33, -.26)]      # ikisi de takilar4.py ile aynı
ROKET_ASKI = [(0, -.20, .32), (0, -.46, .44), (0, -.78, .43), (0, -1.00, .25), (0, -1.05, -.05), (0, -.96, -.30), (0, -.66, -.46), (0, -.20, -.47)]
def kostum(i, B, Q):
    """takilar4.py'nin eşyaları kendi ölçülerinden oturur → (boy: 1 model birimi kaç metre, model noktası, vücuttaki karşılığı)."""
    H, z0, k = B['H'], B['z0'], B['k']; ez, er = Q['goz'][2], Q['gozr']; bas = B['v'][np.isin(B['dom'], BAS)]; gv = B['v'][np.isin(B['dom'], GOV)]; ayak = z0 + .055 * H; yari = lambda z: np.abs(bas[np.abs(bas[:, 2] - z) < .02 * H][:, 0]).max()
    boyun = k['Head'][2] + .02 * H; gy = (np.percentile(gv[:, 1], 2) + np.percentile(gv[:, 1], 98)) / 2; gx = np.abs(gv[:, 0]).max()
    if i == 'hat_banana':      # kabuk başın üstüne oturur: hiçbir baş köşesi kabuğu delmez
        g = np.abs(bas[:, 0]).max(); u = bas[bas[:, 2] > ez - er]; s = .82 * g; cy = (u[:, 1].min() + u[:, 1].max()) / 2; cy = .5 * cy + .5 * k['Head'][1]; m = np.array(MUZ)[::-1]; q = np.hypot(u[:, 0], u[:, 1] - cy) / s; ic = q < 1.3; h = np.interp(q[ic], m[::-1, 0], m[::-1, 1]) - .05; return s, (0, 0, 0), (0, cy, np.percentile(u[ic, 2] - h * s, 99))
    if i == 'hat_shark':       # ağız kenarı gözün üstünde
        z = max(min(ez + er * 1.62, bas[:, 2].max() - .06 * H), ez + er * 1.30); u = bas[bas[:, 2] > z - .04 * H]; s = max(np.abs(u[:, 0]).max() / .53, np.ptp(u[:, 1]) / 2 / .64); return s, (0, .08, -.02), (0, (u[:, 1].min() + u[:, 1].max()) / 2, z)
    if i == 'outfit_burger': s = min(max((boyun - ayak) / 1.60, gx / .80), .62 * H / 1.9); return s, (0, 0, .79), (0, gy, boyun)
    if i == 'outfit_chicken': s = min(max((boyun - ayak) / 1.26, gx / .63), .70 * H / 1.9); return s, (0, .02, .575), (0, gy, boyun)
    if i == 'float_flamingo':
        z = k['Hips'][2] + .02 * H; q = gv[np.abs(gv[:, 2] - z) < .03 * H]; s = max(np.abs(q[:, 0]).max() / .40, .22 * H / .543); return s, (0, .055, -.478), (0, (q[:, 1].min() + q[:, 1].max()) / 2, z)
    from mathutils.bvhtree import BVHTree; from mathutils import Vector      # roket: askılar omuzdan geçer, göğse değer; gövdesi sırta yaslanır
    om = [a for a in k if 'Shoulder' in a or a.endswith('Arm') and 'Fore' not in a] + GOV; mk = np.isin(B['dom'], om); m0 = max(B['ms'], key=lambda o: len(o.data.vertices)); m0.data.calc_loop_triangles(); f = np.array([t.vertices for t in m0.data.loop_triangles]); f = f[mk[f].all(1)]; bv = BVHTree.FromPolygons(B['v'].tolist(), f.tolist())
    y = np.array(ROKET_ASKI, float); t = np.linspace(0, 1, 40); L = np.array([[np.interp(a, np.linspace(0, 1, len(y)), y[:, j]) for j in range(3)] for a in t]); L[:, 0] = .25 + .05 * np.sin(math.pi * t); L = L[5:30]; T = B['v'][mk & (B['dom'] != 'Neck')]; en = None
    def uz(p): c, n, _, d = bv.find_nearest(Vector(p)); return d if (Vector(p) - c).dot(n) > 0 else -d
    for s in np.linspace(.24, .42, 19) * H:
        o_ = T[np.abs(np.abs(T[:, 0]) - .27 * s) < .025 * H]; sh = o_[:, 2].max()
        for dz in np.linspace(-.05, .03, 9) * H:
            z = sh - .41 * s + dz; a_ = gv[(np.abs(gv[:, 2] - z) < .06 * H) & (np.abs(gv[:, 0]) < .07 * H)]
            if len(a_) < 3 or z - .955 * s < z0 + .025 * H: continue
            yy = np.percentile(a_[:, 1], 97) + .30 * s; u = np.array([uz(p) for p in L * s + [0, yy, z]]) / H - .012; c = (np.minimum(u, 0) ** 2).sum() * 4 + (np.maximum(u, 0) ** 2).sum()
            if en is None or c < en[0]: en = (c, s, yy, z)
    print('ROKET', round(en[0], 5), round(en[1] / H, 3)); return en[1], (0, 0, 0), (0, en[2], en[3])
KOSTUM = ('hat_banana', 'hat_shark', 'outfit_burger', 'outfit_chicken', 'float_flamingo', 'backpack_rocket')
SARAN = {'hat_astro_helmet': (1.12, -.03)}      # (genişlik / baş, alt kenar − Head kemiği)
BAS, GOV = ['Head'], ['Spine', 'Spine1', 'Spine2', 'Hips', 'Neck']
def mat(dok):
    m = bpy.data.materials.new('m'); m.use_nodes = True; n = m.node_tree.nodes; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = .6
    if dok and os.path.exists(dok): t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(dok)); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    return m
def doku(d): return next((d + u for u in ('_basecolor.png', '_basecolor.jpg') if os.path.exists(d + u)), None)


bpy.ops.wm.read_factory_settings(use_empty=True)
E = vucut(ESKI + '/pet_13_yavru.fbx'); H = E['H']; e_goz = E['z0'] + .817 * H; e_top = E['v'][np.isin(E['dom'], BAS)][:, 2].max(); TAS = {}
e_g = dilim(E, E['k']['Spine1'][2], GOV)
for i, s, p in IT:
    m = ESK.get(i, [1, 0, 0]); k = KUR.get(s)
    if s == 'head':
        W = k[0] * m[0] * H; zb = e_top + (k[1] + m[1]) * H; d = dilim(E, min(max(zb, e_goz), e_top - .05 * H), BAS)
        TAS[i] = dict(oran=W / (2 * d[0]), fz=(zb - e_goz) / (e_top - e_goz), y=(-(k[2] + m[2]) * H + E['k']['Head'][1] - (d[1] + d[2]) / 2) / (2 * d[0]))
    elif s in ('back', 'body'): TAS[i] = dict(oran=k[0] * m[0] * H / (2 * e_g[0]), z=(k[1] + m[1]), y=(-(k[2] + m[2]) * H + E['k']['Spine1'][1] - (e_g[2] if s == 'back' else (e_g[1] + e_g[2]) / 2)) / (2 * e_g[0]))
    elif s == 'hand': TAS[i] = dict(boy=k[0] * m[0], ileri=m[2])
CIK = os.environ.get('CIKTI', R + '/Data/esya_oturma.json'); SON = json.load(open(CIK)) if os.path.exists(CIK) else {}
for vk in SV:
    bpy.ops.wm.read_factory_settings(use_empty=True); n = VUC[vk]; B = vucut(f'{R}/Pets/{n}/{n}.fbx'); Q = O[n]; H = B['H']; ex, ey, ez = Q['goz']; er = Q['gozr']; top = Q['bas_ust']; mm = mat(doku(f'{R}/Pets/{n}/{n}'))
    for o in B['ms']: o.data.materials.clear(); o.data.materials.append(mm)
    sc = bpy.context.scene; g1 = dilim(B, B['k']['Spine1'][2], ['Spine', 'Spine1', 'Spine2']) or dilim(B, B['k']['Spine1'][2], GOV)
    SON[f'{vk}:_boy'] = ['Hips', round(float(np.linalg.norm(B['k']['Head'] - B['k']['Hips']) / H), 5)]      # oyunda petin boyu: |Head − Hips| / oran
    g_ = O[VUC[vk]]; h_, q_ = B['k']['Head'][2], B['k']['Hips'][2]; SON[f'{vk}:_goz'] = ['Head', round(float((g_['goz'][2] + g_['gozr'] * 1.22 - h_) / (h_ - q_)), 4)]      # gözün üst çizgisi: şapka altında yalnız üstü çekilir (BodyTuck.UnderHat)
    if ON:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = 10; sc.cycles.use_denoising = True; sc.render.resolution_x = 220; sc.render.resolution_y = 240; sc.view_settings.view_transform = 'Standard'
        w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.8, .85, .9, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
        l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 2.2; l.rotation_euler = (.8, 0, -.5); sc.collection.objects.link(l)
        c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.type = 'ORTHO'; c.data.ortho_scale = 2.35
    for i, s, pair in IT:
        if i not in SI: continue
        arm, ms = yukle(f'{R}/Items/{i}/{i}.fbx', i)
        ek = [q for q in (f'{R}/Items/{i}/{i}_{e}.fbx' for e in ('glass', 'spin')) if os.path.exists(q)]; ekm = [o for q in ek for o in yukle(q, i)[1]]; tam = koseler(ms + ekm) if ek else None      # oyun kutuyu cam ve dönen parçayla birlikte ölçer
        for o in ekm: bpy.data.objects.remove(o)
        dd = mat(doku(f'{R}/Items/{i}/{i}'))
        for o in ms: o.data.materials.clear(); o.data.materials.append(dd)
        v = koseler(ms); lo, hi = v.min(0), v.max(0); c0 = (lo + hi) / 2; w0 = max(hi[0] - lo[0], hi[1] - lo[1]); bz = (hi - lo) / w0; ters = -1 if i in ('backpack_small', 'badge_patch', 'hand_flag') else 1
        A = AYAR.get(f'{vk}:{i}') or AYAR.get(i) or [1, 0, 0]; t = TAS.get(i); kem = dict(head='Head', eyes='Head', back='Spine1', body='Spine1', hand='RightHand')[s]
        if i in KOSTUM:
            bir_, yer, hedef = kostum(i, B, Q); bir_ *= A[0]; W = bir_ * w0; p = np.array(hedef) - (np.array(yer) - c0) * bir_ + np.array([0, -A[2] * H, A[1] * H])
        elif s == 'head':
            zb = max(ez + t['fz'] * (top - ez), ez + er * .72) + A[1] * H; d = dilim(B, min(zb, top - .05 * H), BAS); W = t['oran'] * 2 * d[0] * A[0]
            # dar şapka başın içine batmasın: ağzı başın o yükseklikteki kesitine sığana kadar yukarı kayar
            while i not in ('hat_pilot_goggles', 'hat_star_antenna', 'hat_shark', 'hat_cap') and zb < top - .035 * H:
                q = dilim(B, zb, BAS)
                if q is None or max(2 * q[0], (q[2] - q[1]) * .9) <= W * .98: break
                zb += .008 * H
            p = np.array([0, (d[1] + d[2]) / 2 + t['y'] * 2 * d[0], zb + W * bz[2] / 2])
            if i in SARAN:
                # yüz köşeleri çok sık, ense seyrek: yüzdelik değil gerçek sınır
                bv = B['v'][np.isin(B['dom'], BAS)]; bv = bv[bv[:, 2] > ez - 1.2 * er]; y0, y1 = bv[:, 1].min(), bv[:, 1].max(); gen = max(2 * np.abs(bv[:, 0]).max(), y1 - y0)
                W = gen * SARAN[i][0] * A[0]; p = np.array([0, (y0 + y1) / 2, B['k']['Head'][2] + (SARAN[i][1] + A[1]) * H + W * bz[2] / 2])
        elif s == 'eyes':
            W = 2 * (ex + er * 1.16) * A[0]; p = np.array([0, ey - .012 * H + W * bz[1] / 2, ez + A[1] * H])
        elif s in ('back', 'body'):
            W = t['oran'] * 2 * g1[0] * A[0]; p = np.array([0, (g1[2] if s == 'back' else (g1[1] + g1[2]) / 2) + t['y'] * 2 * g1[0], B['k']['Spine1'][2] + (t['z'] + A[1]) * H])
            if s == 'back': p[1] = g1[2] + W * bz[1] / 2 - (.30 * W if i in ('backpack_small', 'backpack_rocket') else .012 * H)      # askılı çantada askılar gövdeyi sarar
        else:
            W = t['boy'] * H * A[0]; p = B['k']['RightHand'] + np.array([0, 0, 0.])
            if pair: p = B['k']['RightHand'] + (B['k']['RightHand'] - B['k']['RightForeArm']) / np.linalg.norm(B['k']['RightHand'] - B['k']['RightForeArm']) * t['ileri'] * H
            if i == 'hand_flag':      # direk avuçtan geçer (direk kutunun %52 yanında, tutma yeri %55 altında); bayrak dışa açılır (oyunda ters: Reversed)
                a = B['k']['RightHand'] - B['k']['RightForeArm']; p = B['k']['RightHand'] + a / np.linalg.norm(a) * .055 * H + np.array([-.52, 0, .55]) * W / 1.24
        p = p + np.array([0, -A[2] * H, 0]); f = p - B['k'][kem]; f = f if tam is None else f + np.array([0, 0, ((tam.min(0) + tam.max(0)) / 2 - c0)[2] * W / w0]); SON[f'{vk}:{i}'] = [kem] + [round(float(x), 4) for x in (W / H, f[0] / H, -f[1] / H, f[2] / H)]
        if ON:
            from mathutils import Matrix, Vector as V
            M = Matrix.Translation(V(p)) @ Matrix.Diagonal((ters * W / w0, ters * W / w0, W / w0, 1)) @ Matrix.Translation(-V(c0))
            for o in ms:
                if o.parent is None or o.parent not in ms: x = o.matrix_world.copy(); o.parent = None; o.matrix_world = M @ x
            for ad, r in (('a', .35), ('b', 1.45)):
                r = r + (math.pi if s == 'back' and ad == 'a' else 0); c.location = (math.sin(r) * 5, -math.cos(r) * 5, .95); c.rotation_euler = (math.pi / 2, 0, r); sc.render.filepath = f'{ON}/{vk}_{i}_{ad}.png'; bpy.ops.render.render(write_still=True)
        for o in ms + ([arm] if arm else []): bpy.data.objects.remove(o, do_unlink=True)
json.dump(SON, open(CIK, 'w'), separators=(',', ':')); print('SON', len(SON))
