"""Ebeveyn yüzleri, yeni Okti ile (24 Aralık 2026): oyundaki uzun Okti (Pets/pet_13_genc) + oyundaki eşyalar + kodla süsler.
Kimlikler, süsler ve zemin renkleri make_drafts.py'deki onaylı altı yüzle aynı; yalnız karakter yenilendi.

  <bpy + Pillow kurulu python> art/parent_avatars/yuzler.py [kimlik …] [ornek=96]     → drafts/<kimlik>.png + drafts/seffaf/<kimlik>.png
  python3 -I art/parent_avatars/to_game.py                                          → Resources/UI/Avatars"""
import json, math, os, sys
KOK = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); os.chdir(KOK)
sys.path[:0] = [os.path.join(KOK, 'art/code3d/space_wear'), os.path.join(KOK, 'art/parent_avatars')]
import bpy
from mathutils import Matrix, Vector as V
import make_drafts as D
import space_preview as P
P.flatten = lambda p: None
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
        for a in (22, 42, 62):                               # göz kapağının üst dış kenarı
            r = math.radians(a); x, z = s * (GX + GR * math.cos(r) * .96), GZ + GR * math.sin(r) * .96
            loc, _ = nokta(x, z)
            if loc is None: continue
            d = V((s * math.cos(r) * .8, -.45, math.sin(r))).normalized(); L = .066
            bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=.013, radius2=.002, depth=L, location=loc + d * (L / 2 - .016))
            o = bpy.context.active_object; o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = V((0, 0, 1)).rotation_difference(d); bpy.ops.object.shade_smooth(); o.data.materials.append(m)


def yuzde(ad, x, z, olcu, m, egim=0.):
    loc, nor = nokta(x, z)
    if loc is None: return
    rot = D.facing(nor); rot.y += math.radians(egim); D.blob(ad, loc + nor * olcu[1] * .35, olcu, m, rot)


def esya(kim, renk, H, bas):
    kem, w, yan, ileri, yuk = OTUR['genc:' + kim][:5]; once = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f'{RES}/Items/{kim}/{kim}.fbx'); yeni = [o for o in bpy.data.objects if o not in once]; ms = [o for o in yeni if o.type == 'MESH']
    bpy.context.view_layer.update(); k = [o.matrix_world @ v.co for o in ms for v in o.data.vertices]
    lo, hi = V([min(p[i] for p in k) for i in range(3)]), V([max(p[i] for p in k) for i in range(3)]); w0 = max(hi.x - lo.x, hi.y - lo.y)
    M = Matrix.Translation(bas + V((yan, -ileri, yuk)) * H) @ Matrix.Scale(w * H / w0, 4) @ Matrix.Translation(-(lo + hi) / 2)
    m = D.flat_material('camgoz', renk, rough=.3) if renk else P.tex_mat(kim, f'{RES}/Items/{kim}/{kim}_basecolor.jpg')
    dunya = [(o, o.matrix_world.copy()) for o in ms]
    if kim.startswith('hat') or kim.endswith('hat'):         # şapkanın içinde kalan baş içeri çekilir: şeritten ve siperden taşmasın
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
    B.body.data.shape_keys.key_blocks['awG'].value = .35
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
        o.data.materials.clear(); o.data.materials.append(D.flat_material('ust', c['ust'], rough=.8) if 'ust' in c else P.tex_mat('ust', RES + '/Items/base_top/shell_basecolor.png'))
        for p in o.data.polygons: p.use_smooth = True
    bpy.context.view_layer.update()
    if c.get('kirpik'): kirpik(D.flat_material('kirpik', '#22264A', rough=.4))
    if c.get('yanak'):
        for s in (-1, 1): yuzde('yanak', s * .222, 1.185, (.036, .004, .022), D.flat_material('yanak', c['yanak'], rough=.6))
    if c.get('kas'):
        for s in (-1, 1): yuzde('kas', s * .150, 1.436, (.062, .015, .017), D.flat_material('kas', '#22305E', rough=.6), 8 * s)
    if c.get('biyik'):
        m = D.flat_material('biyik', c['biyik'], rough=.7)
        for s in (-1, 1): yuzde('biyik', s * .052, 1.212, (.070, .030, .030), m, 16 * s); yuzde('biyik_uc', s * .128, 1.222, (.032, .020, .018), m, -28 * s)
    if c.get('cicek'): loc, nor = nokta(-.17, 1.53); D.hibiscus((loc, nor + V((0, -.9, 0))), D.flat_material('yaprak', c['cicek'][0]), D.flat_material('oz', c['cicek'][1]), size=.17)
    if c.get('fiyonk'): D.bow(nokta(-.17, 1.585), D.flat_material('fiyonk', c['fiyonk'][0]), D.flat_material('dugum', c['fiyonk'][1]), size=.27, roll=-.45)
    for e, renk in c.get('esya', []): esya(e, renk, H, bas)
    z, boy = c.get('kadraj', KADRAJ); P.lights(sc, V((0, 0, H * .55)), H); os.makedirs(CIK + '/seffaf', exist_ok=True); ham = os.path.abspath(f'{CIK}/seffaf/{ad}.png')
    P.shoot(sc, ham, V((0, 0, H * z)), H * boy, 10, pitch=3, lens=75, fill=1.0); D.composite(ham, f'{CIK}/{ad}.png', D.VARIANTS[ad]['bg'], 1024); print('yüz', ad, flush=True)


if __name__ == '__main__':
    a = sys.argv[1:]; n = next((int(x[6:]) for x in a if x.startswith('ornek=')), 96)
    for ad in [x for x in a if '=' not in x] or Y: yap(ad, Y[ad], n)
