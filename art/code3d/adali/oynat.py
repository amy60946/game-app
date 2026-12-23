"""Oyundaki hareket kurallarının videosu.  python oynat.py yol|yuz <model klasörü> <kare klasörü> <çıktı.mp4|.png> [kare no ...]
Kareler tools/adali-kare'den gelir (oyunla aynı C# kodu). Kare numarası verilirse yalnız o kareler png olarak çizilir."""
import sys, os, json, math, bpy; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ciz import pose
from mathutils import Vector
kip, mdl, kare, out, *nos = sys.argv[1:]; KOK = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..'))
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; FPS = 24


def al(ad):
    with bpy.data.libraries.load(f'{mdl}/res_{ad}/res_{ad}.blend') as (s, d): d.objects = list(s.objects)
    ar = next(o for o in d.objects if o and o.type == 'ARMATURE'); me = next(o for o in d.objects if o and o.type == 'MESH'); [sc.collection.objects.link(o) for o in (ar, me)]; return ar, me


def uygula(ar, me, f):
    for b in ar.pose.bones: b.matrix_basis.identity()
    for n, v in f['b'].items(): pose(ar, n, *v)
    if me.data.shape_keys:
        for n, v in zip(('sevinc', 'uzgun', 'saskin', 'ac'), f['k']): me.data.shape_keys.key_blocks[n].value = v


def mat(ad, renk, r=.8, tex=None):
    m = bpy.data.materials.new(ad); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*renk, 1); b.inputs['Roughness'].default_value = r
    if tex: t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(tex); m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    return m


def isik(gok):
    for e, r, c, g in ((3.4, (.75, .12, .55), (1, .95, .86), True), (.8, (1.1, 0, -1.2), (.8, .9, 1), False)):
        l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = .06; l.color = c; l.use_shadow = g; o = bpy.data.objects.new('l', l); o.rotation_euler = r; sc.collection.objects.link(o)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*gok, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
    sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 16; sc.view_settings.view_transform = 'Standard'; sc.render.fps = FPS


def fbx(p):
    a = set(bpy.data.objects); k = set(bpy.data.actions); bpy.ops.import_scene.fbx(filepath=p); return [o for o in bpy.data.objects if o not in a], [x for x in bpy.data.actions if x not in k]


def kamera(sc_, lens): c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.lens = lens; return c


def bak(c, p, h): c.location = p; c.rotation_euler = (Vector(h) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()


if kip == 'yol':
    F = json.load(open(f'{kare}/yol.json')); ar, me = al('mavi'); isik((.50, .74, .88)); sc.render.resolution_x, sc.render.resolution_y = 1280, 720
    d = f'{KOK}/Assets/_Pofi/Resources/Pets/pet_13_yavru/pet_13_yavru'; obs, _ = fbx(d + '.fbx'); oa = next(o for o in obs if o.type == 'ARMATURE'); tex = mat('okti', (1, 1, 1), .5, d + '_basecolor.jpg')
    for o in obs:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(tex)
    act = {}
    for k in ('idle', 'walk', 'run'):
        n, a = fbx(f'{d}@{k}.fbx'); act[k] = max(a, key=lambda x: x.frame_range[1] - x.frame_range[0]) if a else None; [bpy.data.objects.remove(o) for o in n]
    bos = bpy.data.objects.new('okti', None); sc.collection.objects.link(bos)
    for o in obs:
        if o.parent is None: o.parent = bos
    bpy.context.view_layer.update(); zs = [(o.matrix_world @ Vector(c)).z for o in obs if o.type == 'MESH' for c in o.bound_box]; olc = 1.45 / (max(zs) - min(zs)); bos.scale = (olc,) * 3; taban = -min(zs) * olc
    print('klip', {k: tuple(a.frame_range) for k, a in act.items() if a}, 'okti boy', max(zs) - min(zs))
    # zemin: çim, patika ve çakıllar (hız gözle okunsun)
    import random; random.seed(4); bpy.ops.mesh.primitive_plane_add(size=160); bpy.context.object.data.materials.append(mat('cim', (.24, .46, .13), .95)); tas = [mat(f't{i}', c, .9) for i, c in enumerate(((.62, .58, .50), (.40, .62, .20), (.90, .78, .36), (.86, .42, .42)))]
    yol = [(-f['o'][0], -f['o'][1]) for f in F]
    for i in range(420):
        x, y = random.choice(yol); a = random.random() * 6.28; r = 2.2 + random.random() * 9; k = random.choice((0, 1, 1, 1, 2, 3)); px, py = x + math.cos(a) * r, y + math.sin(a) * r
        if min((px - q[0]) ** 2 + (py - q[1]) ** 2 for q in yol[::6]) < 3.6: continue
        s = random.uniform(.05, .16) if k != 1 else random.uniform(.10, .30); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=s, location=(px, py, s * .4)); o = bpy.context.object; o.scale.z = .6 if k != 1 else 1.0; bpy.ops.object.shade_smooth(); o.data.materials.append(tas[k])
    cam = kamera(sc, 42); durum = {'f': 0., 'k': None}; cp = None

    def kur(i):
        global cp
        f = F[i]; ox, oz, oy, sp = f['o']; mx, my, mz, myaw, fly = f['m']; bos.location = (-ox, -oz, taban); bos.rotation_euler.z = -math.radians(oy)
        k = 'idle' if sp < .3 else 'walk' if sp < 3.6 else 'run'; a = act[k]; oa.animation_data_create(); oa.animation_data.action = a
        durum['f'] += {'idle': 1., 'walk': 1.25, 'run': 1.25}[k]; n = a.frame_range[1] if k == 'idle' else min(a.frame_range[1], 26); sc.frame_set(int(a.frame_range[0] + durum['f'] % max(1, n - a.frame_range[0])))
        ar.location = (-mx, -mz, my); ar.rotation_euler.z = -math.radians(myaw); uygula(ar, me, f)
        # kamera önden-yandan, yumuşak izler
        h = Vector(((-ox - mx) / 2, (-oz - mz) / 2, .95 + my * .35)); r = math.radians(oy - 152); q = Vector((-math.sin(r) * -1, math.cos(r), 0)); q = Vector((math.sin(math.radians(oy) + 2.55) * -1, -math.cos(math.radians(oy) + 2.55), 0)) * -1
        hedef = h + q * 6.2 + Vector((0, 0, .75)); cp = hedef if cp is None else cp.lerp(hedef, .10); cp2 = Vector((h.x, h.y, 0)) + (Vector((cp.x, cp.y, 0)) - Vector((h.x, h.y, 0))).normalized() * 6.2; bak(cam, (cp2.x, cp2.y, h.z + .7), h)
else:
    AD = ('mavi', 'pus', 'tosbi', 'kiskac', 'pitir', 'hisir', 'nur'); F = {a: json.load(open(f'{kare}/yuz_{a}.json')) for a in AD}; isik((.55, .72, .78)); sc.render.resolution_x, sc.render.resolution_y = 1400, 760
    # portre benzeri: her karakter kendi karesinde (ölçek, alt kesim, dönüş)
    A = dict(mavi=(1.28, 0, 24), pus=(1.5, -.25, 10), tosbi=(1.28, 0, 22), kiskac=(1.55, -.05, 16), pitir=(1.75, .9, 22), hisir=(1.6, .62, 20), nur=(1.62, 0, 18)); R = {}
    for i, a in enumerate(AD):
        ar, me = al(a); s, z, yaw = A[a]; k = 1 / s; ar.scale = (k,) * 3; ar.rotation_euler.z = math.radians(yaw); c, r = (i, 0) if i < 4 else (i - 4 + .5, 1); ar.location = (c * 1.05, 0, (1 - r) * 1.05 - z * k); R[a] = (ar, me)
        if z > 0: bpy.ops.mesh.primitive_cube_add(size=1, location=(c * 1.05, -1.2, (1 - r) * 1.05 - .53)); bpy.context.object.hide_render = True
    N = len(F['mavi']); cam = kamera(sc, 50); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 4.25; bak(cam, (1.575, -20, 1.03), (1.575, 0, 1.03)); F_ = F; F = F['mavi']

    def kur(i):
        for a in AD: uygula(*R[a], F_[a][i])
if nos:
    for n in map(int, nos):
        if kip == 'yol': durum['f'] = n * 1.2; cp = None
        kur(n); sc.render.filepath = f'{out}_{n:04d}.png'; bpy.ops.render.render(write_still=True)
else:
    os.makedirs(out + '_k', exist_ok=True)
    for i in range(len(F)): kur(i); sc.render.filepath = f'{out}_k/{i:04d}.png'; bpy.ops.render.render(write_still=True)
