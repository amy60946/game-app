"""Ebeveyn yüzleri, yeni Okti ile (24 Aralık 2026): oyundaki uzun Okti (Pets/pet_13_genc) + oyundaki eşyalar + kodla süsler.
Kimlikler, süsler ve zemin renkleri make_drafts.py'deki onaylı altı yüzle aynı; yalnız karakter yenilendi.

  <bpy + Pillow kurulu python> art/parent_avatars/yuzler.py [kimlik …] [ornek=96]     → drafts/<kimlik>.png + drafts/seffaf/<kimlik>.png
  python3 -I art/parent_avatars/to_game.py                                          → Resources/UI/Avatars"""
import json, math, os, sys
KOK = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); os.chdir(KOK)
sys.path[:0] = [os.path.join(KOK, 'art/code3d/space_wear'), os.path.join(KOK, 'art/parent_avatars'), os.path.join(KOK, 'art/arkadas'), os.path.join(KOK, 'art/gercekci/arayuz')]
import bpy
from mathutils import Matrix, Vector as V
import make_drafts as D
import space_preview as P
P.flatten = lambda p: None
import numpy as np, portre                                                                # ıslak deri (26 Aralık 2026)
D.K = 2.0                                                    # süs ölçeği: yeni başta göz → tepe 0,39 m
RES, CIK = 'Assets/_Pofi/Resources', 'art/parent_avatars/drafts'
OTUR = json.load(open(RES + '/Data/esya_oturma.json'))
GX, GZ, GR = .142, 1.305, .090                               # göz ortası ve kapak çevresi (m; uzun Okti)
SAPKA = {'hat_straw': .035, 'set_captain_hat': .03, 'hat_cap': .10}         # şapkanın alt ucundan başın içeri çekildiği yere (m)
# renk: (ton, doygunluk, parlaklık); kadraj: (orta z / boy, yükseklik / boy)
KADRAJ = (.735, .66)
Y = {
    'okti': dict(),
    'okti_anne_1': dict(ust='#E8584F', kirpik=1, yanak='#EE9CBE', cicek=('#FF6F7D', '#FFD45A')),
    'okti_anne_2': dict(ten=(.475, 1.05, 1.02), ust='#5CC79A', kirpik=1, yanak='#EE9CBE', esya=[('hat_straw', None)], kadraj=(.765, .72)),
    'okti_anne_3': dict(ten=(.55, .95, 1.04), ust='#F2BF3C', kirpik=1, yanak='#EE9CBE', fiyonk=('#FF7FA8', '#FF5C8E'), esya=[('glasses_round', '#F0588C')], kadraj=(.75, .69)),
    'okti_baba_1': dict(ten=(.52, 1.08, .92), ust='#4C7FA6', biyik='#3A2A22', esya=[('glasses_round', '#8A5E3C')]),
    'okti_baba_2': dict(ten=(.46, 1.05, .97), ust='#F4F6F8', esya=[('set_captain_hat', None)], kadraj=(.785, .80)),
    'okti_baba_3': dict(ten=(.51, 1.06, .95), ust='#F08A34', kas=1, esya=[('hat_cap', None)], kadraj=(.765, .76)),
}


def nokta(x, z):
    loc, nor = D.surface(x, z); return loc, nor


def kirpik(m):
    for s in (-1, 1):
        Y = []
        for a in (16, 32, 48, 64):                           # göz kapağının üst dış kenarı: kökten uca yukarı kıvrılır
            r = math.radians(a); x, z = s * (GX + GR * math.cos(r) * .97), GZ + GR * math.sin(r) * .97
            loc, _ = nokta(x, z)
            if loc is None: continue
            d = V((s * math.cos(r), -.35, math.sin(r) * .75)).normalized(); L = .062 - .0004 * abs(a - 36); Y.append([loc - d * .010, loc + d * L * .35, loc + d * L * .7 + V((0, -.004, .008)), loc + d * L + V((0, -.004, .024))])
        teller('kirpik', Y, .0052, m, .12)


def dokulu(ad, renk, olcek=60., derin=.0012, puruz=.75, tuy=.5, tip='orgu'):
    """kumaş: ince örgü kabartması + yumuşak tüy ışığı; tel: düz parlak"""
    m = D.flat_material(ad, renk, rough=puruz); N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; b.inputs['Sheen Weight'].default_value = tuy; b.inputs['Sheen Roughness'].default_value = .4
    c = N.new('ShaderNodeTexCoord'); s = N.new('ShaderNodeSeparateXYZ'); L.new(c.outputs['Object'], s.inputs[0]); e = []
    for i, k in ((0, olcek), (2, olcek * .8)): q = N.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; q.inputs[1].default_value = k * 2 * math.pi; w = N.new('ShaderNodeMath'); w.operation = 'SINE'; L.new(s.outputs[i], q.inputs[0]); L.new(q.outputs[0], w.inputs[0]); e.append(w.outputs[0])
    x = N.new('ShaderNodeMath'); x.operation = 'MULTIPLY'; L.new(e[0], x.inputs[0]); L.new(e[1], x.inputs[1]); g = N.new('ShaderNodeTexNoise'); g.inputs['Scale'].default_value = 9; g.inputs['Detail'].default_value = 6; L.new(c.outputs['Object'], g.inputs['Vector']); y = N.new('ShaderNodeMath'); y.operation = 'MULTIPLY_ADD'; y.inputs[1].default_value = 4.; L.new(g.outputs[0], y.inputs[0]); L.new(x.outputs[0], y.inputs[2])
    k = N.new('ShaderNodeBump'); k.inputs['Distance'].default_value = derin; k.inputs['Strength'].default_value = .8; L.new(y.outputs[0], k.inputs['Height']); L.new(k.outputs[0], b.inputs['Normal']); return m


def teller(ad, yollar, r, m, uc=.25):
    """kıl, kirpik: ucu incelen eğri teller"""
    c = bpy.data.curves.new(ad, 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = 2; c.materials.append(m)
    for y in yollar:
        s = c.splines.new('NURBS'); s.points.add(len(y) - 1); s.use_endpoint_u = True; s.order_u = 4
        for i, (q, a) in enumerate(zip(s.points, y)): q.co = (*a, 1); q.radius = 1 - (1 - uc) * (i / (len(y) - 1)) ** 2
    o = bpy.data.objects.new(ad, c); bpy.context.scene.collection.objects.link(o); return o


def biyik(renk):
    """kıvrık bıyık: ortadan yana taranmış, ucu yukarı bakan 1 100 tel"""
    g = np.random.default_rng(4); Y = []; A = {}
    for s in (-1, 1):
        for _ in range(900):
            a, h, d = g.random() ** .8, g.normal() * .60, g.random(); x0 = .006 + .070 * a; boy = .095 + .034 * g.random(); k = 1 - .55 * a; p = []
            for t in np.linspace(0, 1, 6):
                x = x0 + boy * t * (1 + .1 * h); z = 1.208 + .022 * k * h * (1 - .75 * t) - .020 * math.sin(math.pi * min(x / .15, 1)) + .95 * max(0, x - .098) ** 1.35
                ky = (round(x * 200), round(z * 200))
                if ky not in A: A[ky] = nokta(x, z)
                loc = A[ky][0]; yy = loc.y if loc is not None else p[-1][1]; p.append((s * x, yy - .016 - .046 * d * math.sin(math.pi * min(1, .25 + .75 * (1 - t))) * k, z))
            Y.append(p)
    c = V(D.srgb(renk)[:3]); m1, m2 = D.flat_material('kil1', renk, rough=.42), D.flat_material('kil2', renk, rough=.42); m2.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (c.x * 2.2, c.y * 2., c.z * 1.8, 1); teller('b1', Y[::3], .0016, m2); teller('b2', Y[1::3] + Y[2::3], .0018, m1)


def allik(m, renk):
    """derinin içinden gelen yumuşak yanak pembesi (kenarı belirsiz)"""
    N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; g = N.new('ShaderNodeNewGeometry')
    for s in (-1, 1):
        w = N.new('ShaderNodeVectorMath'); w.operation = 'SUBTRACT'; w.inputs[1].default_value = (s * .222, 0, 1.180); L.new(g.outputs['Position'], w.inputs[0]); w2 = N.new('ShaderNodeVectorMath'); w2.operation = 'MULTIPLY'; w2.inputs[1].default_value = (1, 0, 1.5); L.new(w.outputs[0], w2.inputs[0]); l = N.new('ShaderNodeVectorMath'); l.operation = 'LENGTH'; L.new(w2.outputs[0], l.inputs[0])
        r = N.new('ShaderNodeMapRange'); r.interpolation_type = 'SMOOTHSTEP'; r.inputs[1].default_value, r.inputs[2].default_value, r.inputs[3].default_value, r.inputs[4].default_value = .008, .066, .72, 0.; L.new(l.outputs['Value'], r.inputs[0]); x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; k = b.inputs['Base Color'].links[0].from_socket; x.inputs[7].default_value = D.srgb(renk); L.new(r.outputs[0], x.inputs[0]); L.new(k, x.inputs[6]); L.new(x.outputs[2], b.inputs['Base Color'])


def yuzde(ad, x, z, olcu, m, egim=0.):
    loc, nor = nokta(x, z)
    if loc is None: return
    rot = D.facing(nor); rot.y += math.radians(egim); D.blob(ad, loc + nor * olcu[1] * .35, olcu, m, rot)


def gercek(kim):
    """oyundaki eşyanın kendi dokusu: renk + kabartma + A'daki parlaklık"""
    Q = f'{KOK}/{RES}/Items/{kim}/{kim}'; m = bpy.data.materials.new(kim); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; t, k = N.new('ShaderNodeTexImage'), N.new('ShaderNodeTexImage'); t.image, k.image = bpy.data.images.load(Q + '_basecolor.png'), bpy.data.images.load(Q + '_normal.png'); t.image.alpha_mode = 'CHANNEL_PACKED'; k.image.colorspace_settings.name = 'Non-Color'
    n = N.new('ShaderNodeNormalMap'); L.new(k.outputs[0], n.inputs[1]); L.new(n.outputs[0], b.inputs['Normal']); L.new(t.outputs[0], b.inputs['Base Color']); r = N.new('ShaderNodeMapRange'); L.new(t.outputs[1], r.inputs[0]); r.inputs[3].default_value, r.inputs[4].default_value = .85, .12; L.new(r.outputs[0], b.inputs['Roughness']); return m


def cicek(loc, r):
    """masadaki gerçekçi amber çiçeği, saça takılı"""
    import masa; once = set(bpy.data.objects); masa.ebegumeci(0, 0, r, 20); yeni = [o for o in bpy.data.objects if o not in once]; bpy.context.view_layer.update(); k = [o.matrix_world @ V(c) for o in yeni for c in o.bound_box]; T = Matrix.Translation(loc) @ Matrix.Rotation(math.radians(-14), 4, 'X') @ Matrix.Translation(V((0, .86, 0)))
    for o in [o for o in yeni if o.parent is None]: o.matrix_world = T @ o.matrix_world


def esya(kim, renk, H, bas):
    kem, w, yan, ileri, yuk = OTUR['genc:' + kim][:5]; once = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f'{RES}/Items/{kim}/{kim}.fbx'); yeni = [o for o in bpy.data.objects if o not in once]; ms = [o for o in yeni if o.type == 'MESH']
    bpy.context.view_layer.update(); k = [o.matrix_world @ v.co for o in ms for v in o.data.vertices]
    lo, hi = V([min(p[i] for p in k) for i in range(3)]), V([max(p[i] for p in k) for i in range(3)]); w0 = max(hi.x - lo.x, hi.y - lo.y)
    M = Matrix.Translation(bas + V((yan, -ileri, yuk)) * H) @ Matrix.Scale(w * H / w0, 4) @ Matrix.Translation(-(lo + hi) / 2)
    m = D.flat_material('camgoz', renk, rough=.16) if renk else gercek(kim)
    dunya = [(o, o.matrix_world.copy()) for o in ms]
    if kim in SAPKA:         # şapkanın içinde kalan baş içeri çekilir: şeritten ve siperden taşmasın
        zb = min((M @ p).z for p in k) + SAPKA[kim]; g = bpy.data.objects['govde']; T, TI = g.matrix_world, g.matrix_world.inverted()
        for kb in g.data.shape_keys.key_blocks:
            for v in kb.data:
                q = T @ v.co; t = min(max((q.z - zb) / .05, 0), 1)
                if t: f = 1 - .30 * t; q.x *= f; q.y = bas.y + (q.y - bas.y) * f; q.z = zb + (q.z - zb) * (1 - .25 * t); v.co = TI @ q
    for o, x in dunya:
        o.parent = None; o.matrix_world = M @ x
        if not (renk and len(o.data.materials) > 1): o.data.materials.clear(); o.data.materials.append(m)
        for p in o.data.polygons: p.use_smooth = True


def yap(ad, c, ornek):
    B = P.stage_scene('genc'); sc = bpy.context.scene; P.setup(sc, (1024, 1024)); sc.cycles.samples = ornek; H = B.H
    portre.islak(B.body, 'pet_13_genc'); K_ = B.body.data.shape_keys.key_blocks
    for k, v in dict(awG=.35).items(): K_[k].value = v
    if 'ten' in c:                                           # gövdenin tonu: göz ve ağız kendi renginde kalsın diye yalnız mavi-yeşil kayar
        m = B.body.data.materials[0]; nt = m.node_tree; b = nt.nodes['Principled BSDF']; src = b.inputs['Base Color'].links[0].from_socket
        hs = nt.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Hue'].default_value, hs.inputs['Saturation'].default_value, hs.inputs['Value'].default_value = c['ten']
        se = nt.nodes.new('ShaderNodeSeparateColor'); fk = nt.nodes.new('ShaderNodeMath'); fk.operation = 'SUBTRACT'; kt = nt.nodes.new('ShaderNodeMath'); kt.operation = 'MULTIPLY'; kt.inputs[1].default_value = 6; kt.use_clamp = True
        mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; L = nt.links.new
        L(src, se.inputs[0]); L(se.outputs[2], fk.inputs[0]); L(se.outputs[0], fk.inputs[1]); L(fk.outputs[0], kt.inputs[0]); L(src, hs.inputs['Color'])
        L(kt.outputs[0], mx.inputs[0]); L(src, mx.inputs[6]); L(hs.outputs[0], mx.inputs[7]); L(mx.outputs[2], b.inputs['Base Color'])
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); bas = arm.matrix_world @ next(b for b in arm.data.bones if b.name.endswith('Head')).head_local
    once = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=RES + '/Pets/pet_13_genc/pet_13_genc_wear.fbx')
    for o in [o for o in bpy.data.objects if o not in once and o.type == 'MESH']:
        o.data.materials.clear(); o.data.materials.append(dokulu('ust', c.get('ust', '#F4BE2E')))
        for p in o.data.polygons: p.use_smooth = True
    bpy.context.view_layer.update()
    if c.get('kirpik'): kirpik(D.flat_material('kirpik', '#22264A', rough=.4))
    if c.get('yanak'):
        allik(B.body.data.materials[0], c['yanak'])
    if c.get('kas'):
        for s in (-1, 1): yuzde('kas', s * .150, 1.436, (.062, .015, .017), D.flat_material('kas', '#22305E', rough=.6), 8 * s)
    if c.get('biyik'):
        biyik(c['biyik'])
    if c.get('cicek'): loc, nor = nokta(-.17, 1.53); cicek(loc + nor * .02 + V((0, -.02, 0)), .135)
    if c.get('fiyonk'): D.bow(nokta(-.17, 1.585), dokulu('fiyonk', c['fiyonk'][0], 90., .0008, .55), dokulu('dugum', c['fiyonk'][1], 90., .0008, .55), size=.27, roll=-.45)
    for e, renk in c.get('esya', []): esya(e, renk, H, bas)
    yum = B.body.modifiers.new('yum', 'SUBSURF'); yum.levels = yum.render_levels = 1      # kol uçlarında köşe kalmasın
    z, boy = c.get('kadraj', KADRAJ); P.lights(sc, V((0, 0, H * .55)), H); os.makedirs(CIK + '/seffaf', exist_ok=True); ham = os.path.abspath(f'{CIK}/seffaf/{ad}.png')
    P.shoot(sc, ham, V((0, 0, H * z)), H * boy, 10, pitch=3, lens=75, fill=1.0); D.composite(ham, f'{CIK}/{ad}.png', D.VARIANTS[ad]['bg'], 1024); print('yüz', ad, flush=True)


if __name__ == '__main__':
    a = sys.argv[1:]; n = next((int(x[6:]) for x in a if x.startswith('ornek=')), 96)
    for ad in [x for x in a if '=' not in x] or Y: yap(ad, Y[ad], n)
