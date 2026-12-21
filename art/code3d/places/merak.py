"""Merak Dolabı hatıraları (22 Aralık 2026): 20 küçük nesne kodla modellenir ve doğrudan simge olarak çizilir (Resources/Icons/cu_*.png).
python -I art/code3d/places/merak.py -- <çıktı klasörü> [ad ...]
"""
import bpy, math, os, random, sys
from mathutils import Vector as V
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.dirname(HERE))
import kit
from kit import mat, blob, rbox, tube


def cyl(name, loc, r, depth, m, rot=(0, 0, 0), verts=16, bevel=0.01):
    o = kit.cyl(name, (0, 0, 0), r, depth, m, verts=verts, bevel=bevel); o.rotation_euler = rot; o.location = loc; return o


def cone(loc, r0, r1, d, m, rot=(0, 0, 0), n=24, sm=True):
    bpy.ops.mesh.primitive_cone_add(vertices=n, radius1=r0, radius2=r1, depth=d, location=loc, rotation=rot); o = bpy.context.object
    o.data.materials.append(m)
    if sm: bpy.ops.object.shade_smooth()
    return o


def rock(loc, size, m, seed, n=2, cuts=9):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=n, radius=1, location=loc); o = bpy.context.object; rng = random.Random(seed)
    for v in o.data.vertices: v.co *= 1 + rng.uniform(-0.13, 0.13)
    o.scale = size; o.data.materials.append(m); return o


def glass(hexc): 
    m = mat('g' + hexc, hexc, 0.08, 0.8); m.node_tree.nodes['Principled BSDF'].inputs['Transmission Weight'].default_value = 0.35; return m


def urchin():
    m = mat('u', '#7a4fb0', 0.5); t = mat('t', '#a880d8', 0.4); blob('b', (0, 0, 0), (0.55, 0.55, 0.45), m)
    for i in range(70):
        z = 1 - (i + 0.5) / 70 * 1.55; a = i * 2.39996; r = math.sqrt(max(0, 1 - z * z)); d = V((r * math.cos(a), r * math.sin(a), z))
        cone(d * 0.68, 0.045, 0.006, 0.5, t, d.to_track_quat('Z', 'Y').to_euler(), 8)
def oyster():
    s = mat('s', '#8fa6b8', 0.6); i = mat('i', '#f6e6ea', 0.15, 0.8); blob('l', (0, 0, -0.15), (0.85, 0.7, 0.2), s); blob('li', (0, -0.03, -0.03), (0.74, 0.6, 0.12), i)
    blob('u', (0, 0.5, 0.4), (0.85, 0.2, 0.65), s, (-0.35, 0, 0)); blob('ui', (0, 0.4, 0.38), (0.74, 0.14, 0.56), i, (-0.35, 0, 0)); blob('p', (0, -0.18, 0.18), (0.2, 0.2, 0.2), mat('p', '#ffffff', 0.05, 1))
def seaglass():
    for k, (c, p, s, e) in enumerate([('#4fc3a8', (-0.35, 0, 0.1), (0.42, 0.3, 0.2), 1), ('#6fb7f0', (0.35, -0.1, 0.05), (0.38, 0.32, 0.18), 2), ('#b6e07a', (0.05, -0.1, 0.42), (0.34, 0.26, 0.18), 3)]): blob('g%d' % k, p, s, glass(c), (0.4 * e, 0.2, e))
def ammonite():
    m = mat('a', '#c99a62', 0.45); d = mat('d', '#a8713f', 0.5)
    for i in range(46):
        a = i * 0.36; r = 0.05 + 0.0165 * i; blob('s%d' % i, (r * math.cos(a), 0, r * math.sin(a)), (0.05 + 0.0052 * i,) * 3, m if i % 2 else d, seg=12, sub=1)
def ice():
    m = glass('#bfe9ff'); m2 = glass('#8fd0f5')
    for x, h, r, t in [(0, 1.5, 0.28, 0), (-0.38, 1.0, 0.2, -0.35), (0.38, 1.1, 0.21, 0.32), (0.12, 0.7, 0.17, 0.75)]:
        o = cone((x, 0, h * 0.42), r, r, h * 0.8, m if x <= 0 else m2, (0, t, 0), 6, False); q = o.rotation_euler.to_matrix(); cone(V((x, 0, h * 0.42)) + q @ V((0, 0, h * 0.4 + r * 0.6)), r, 0, r * 1.2, m if x <= 0 else m2, (0, t, 0), 6, False)
def snowflake():
    m = mat('s', '#dff4ff', 0.15, 0.7)
    for i in range(6):
        a = i * math.pi / 3; d = V((math.sin(a), 0, math.cos(a))); tube('a%d' % i, [(0, 0, 0), d * 0.95], [0.07, 0.05], m)
        for r in (0.45, 0.72):
            for s in (-1, 1): b = a + s * 0.9; tube('b%d%s%d' % (i, r, s), [d * r, d * r + V((math.sin(b), 0, math.cos(b))) * 0.26], [0.05, 0.03], m)
def mitten():
    m = mat('m', '#e2583e', 0.8); w = mat('w', '#fff3e0', 0.9); blob('p', (0, 0, 0.25), (0.45, 0.22, 0.6), m); blob('t', (0.46, 0, 0.1), (0.17, 0.17, 0.34), m, (0, 0.6, 0)); cyl('c', (0, 0, -0.42), 0.4, 0.28, w, bevel=0.08)
    for i in range(6): a = i * math.pi / 3; tube('f%d' % i, [(0, -0.23, 0.3), (0.2 * math.sin(a), -0.21, 0.3 + 0.2 * math.cos(a))], [0.03, 0.025], w)
def iceberg():
    m = mat('m', '#e8f7ff', 0.3); b = mat('b', '#6fc0ea', 0.2); rock((0, 0, 0.35), (0.55, 0.4, 0.5), m, 4); rock((0, 0, -0.35), (0.85, 0.6, 0.6), b, 7); cyl('w', (0, 0, 0), 1.05, 0.05, mat('w', '#2f8fc8', 0.1))
def obsidian(): 
    m = mat('o', '#4a4068', 0.02, 1); rock((0, 0, 0), (0.75, 0.5, 0.65), m, 12, 2); rock((0.55, -0.2, -0.35), (0.3, 0.25, 0.28), m, 5, 2)
def pumice():
    m = mat('p', '#c9c2b8', 0.95); d = mat('d', '#8f877d', 0.95); blob('b', (0, 0, 0.1), (0.75, 0.55, 0.5), m); rng = random.Random(3)
    for i in range(34): 
        z = rng.uniform(-0.3, 1); a = rng.uniform(math.pi, 2 * math.pi); r = math.sqrt(1 - z * z); blob('h%d' % i, (0.73 * r * math.cos(a), 0.54 * r * math.sin(a), 0.1 + 0.48 * z), (rng.uniform(0.03, 0.08),) * 3, d, seg=10, sub=1)
    cyl('w', (0, 0, -0.18), 1.0, 0.04, mat('w', '#3fa6d8', 0.1))
def volcano():
    m = mat('m', '#6b4a44', 0.8); l = mat('l', '#ff7a2f', 0.4, emit=2.0); cone((0, 0, 0), 0.95, 0.28, 1.0, m); cyl('k', (0, 0, 0.5), 0.25, 0.06, l)
    for a in (-2.0, -1.45, -0.9): tube('l%s' % a, [(0.27 * math.cos(a), 0.27 * math.sin(a), 0.5), (0.5 * math.cos(a + 0.1), 0.5 * math.sin(a + 0.1), 0.17), (0.72 * math.cos(a), 0.72 * math.sin(a), -0.15)], [0.07, 0.06, 0.05], l)
    for x, z, r in [(0, 0.8, 0.2), (0.2, 1.0, 0.24), (-0.05, 1.2, 0.28)]: blob('s%s' % z, (x, 0, z), (r,) * 3, mat('s', '#e8e2ee', 0.9))
def geode():
    s = mat('s', '#8a7a70', 0.8); c = glass('#b070f0'); w = mat('w', '#efe4f8', 0.3); blob('o', (0, 0.12, 0), (0.85, 0.5, 0.75), s); blob('w', (0, -0.22, 0), (0.7, 0.24, 0.6), w); rng = random.Random(2)
    for i in range(40): a = i * 2.4; r = 0.095 * math.sqrt(i); cone((r * math.cos(a), -0.5 + r * 0.25, r * math.sin(a) * 0.85), 0.13, 0.0, rng.uniform(0.3, 0.5), c, (math.pi / 2 + rng.uniform(-.3, .3), rng.uniform(-.3, .3), 0), 6, False)
def pinecone():
    m = mat('m', '#8a5a34', 0.6); t = mat('t', '#c08a50', 0.6); blob('b', (0, 0, 0), (0.42, 0.42, 0.75), m)
    for i in range(80):
        k = i / 80; z = -0.68 + 1.36 * k; a = i * 2.4; r = 0.5 * math.sqrt(max(0.03, 1 - (z / 0.8) ** 2)); blob('s%d' % i, (r * math.cos(a), r * math.sin(a), z), (0.16, 0.13, 0.07), t if i % 3 else m, (0, -0.5, a), seg=10, sub=1)
def acorn():
    blob('n', (0, 0, -0.15), (0.42, 0.42, 0.6), mat('n', '#c98a3f', 0.25, 0.6)); c = mat('c', '#7a5230', 0.8); blob('c', (0, 0, 0.32), (0.52, 0.52, 0.27), c); tube('s', [(0, 0, 0.5), (0.08, 0, 0.8)], [0.06, 0.05], c)
    for i in range(50): a = i * 2.4; z = i / 50; r = math.sqrt(1 - z * z * 0.98); blob('k%d' % i, (0.52 * r * math.cos(a), 0.52 * r * math.sin(a), 0.32 + 0.27 * z), (0.07, 0.07, 0.05), c, seg=8, sub=1)
def amber():
    blob('a', (0, 0, 0), (0.7, 0.42, 0.6), glass('#ffab2e'), (0, 0.4, 0)); d = mat('d', '#3a2418', 0.5)
    for y, r in [(-0.12, 0.07), (0.02, 0.09), (0.17, 0.11)]: blob('i%s' % y, (y, -0.41, 0.05), (r, r * 0.5, r), d)
    for s in (-1, 1):
        for x in (-0.1, 0.03, 0.15): tube('l%s%s' % (s, x), [(x, -0.42, 0.05), (x + 0.05, -0.41, 0.05 + s * 0.2)], [0.018, 0.012], d)
def feather():
    pts = []; m = mat('m', '#2fa88f', 0.5); y = mat('y', '#f5bf33', 0.5); q = mat('q', '#fff3dc', 0.4); tube('q', [(-0.5, 0, -0.9), (-0.1, 0, -0.1), (0.35, 0, 0.9)], [0.04, 0.035, 0.015], q)
    for i in range(24):
        k = i / 23; c = V((-0.28 + 0.62 * k, 0, -0.45 + 1.3 * k)); w = 0.42 * math.sin(math.pi * (0.12 + 0.85 * k)) + 0.05
        for s in (-1, 1): d = V((s * 0.85, 0, 0.55)).normalized(); tube('b%d%d' % (i, s), [c, c + d * w * 0.6, c + d * w + V((0, 0, 0.05))], [0.045, 0.05, 0.018], y if k > 0.72 else m)
def meteorite():
    m = mat('m', '#5b5563', 0.35, 0.5); rock((0, 0, 0), (0.72, 0.55, 0.6), m, 21, 3); d = mat('d', '#3a3542', 0.4); rng = random.Random(8)
    for i in range(12): z = rng.uniform(-0.6, 0.8); a = rng.uniform(math.pi * 1.1, math.pi * 1.9); r = math.sqrt(1 - z * z); blob('h%d' % i, (0.7 * r * math.cos(a), 0.54 * r * math.sin(a), 0.58 * z), (rng.uniform(0.07, 0.14),) * 3, d, seg=12)
def compass():
    g = mat('g', '#e0a83a', 0.25, 0.8); w = mat('w', '#fff6e2', 0.5); r = mat('r', '#e2453a', 0.3); b = mat('b', '#3a5a9a', 0.3); R = (math.pi / 2, 0, 0); cyl('c', (0, 0, 0), 0.75, 0.25, g, R, 48, 0.05); cyl('f', (0, -0.12, 0), 0.62, 0.05, w, R, 48)
    for s, m in ((1, r), (-1, b)): cone((0.17 * s, -0.17, 0.24 * s), 0.1, 0.0, 0.5, m, (0, 0.6 + (math.pi if s < 0 else 0), 0), 4, False)
    blob('p', (0, -0.2, 0), (0.07,) * 3, g); bpy.ops.mesh.primitive_torus_add(major_radius=0.15, minor_radius=0.04, location=(0, 0, 0.9), rotation=R); bpy.context.object.data.materials.append(g)
def spyglass():
    g = mat('g', '#e0a83a', 0.25, 0.8); w = mat('w', '#8a4f2c', 0.45); d = V((0.8, -0.35, 0.5)).normalized(); R = d.to_track_quat('Z', 'Y').to_euler()
    for a, r, L, m in [(-0.55, 0.2, 0.6, w), (0.0, 0.25, 0.55, w), (0.55, 0.31, 0.55, w), (-0.86, 0.22, 0.08, g), (-0.27, 0.27, 0.08, g), (0.27, 0.33, 0.08, g), (0.84, 0.36, 0.1, g)]: cyl('k%s' % a, d * a, r, L, m, R, 32)
    cyl('l', d * 0.9, 0.29, 0.02, mat('l', '#9fdcff', 0.05), R, 32)
def starmap():
    p = mat('p', '#f3e0b5', 0.8); y = mat('y', '#e2862e', 0.4); b = mat('b', '#3a5a9a', 0.5); rbox('p', (0, 0, 0), (1.5, 0.05, 1.05), p)
    for s in (-1, 1): cyl('r%d' % s, (0.78 * s, -0.02, 0), 0.1, 1.15, p, verts=24)
    P = [(-0.5, 0.25), (-0.25, 0.32), (-0.02, 0.18), (0.18, 0.05), (0.2, -0.22), (0.5, -0.28), (0.52, 0.02)]
    for i, (x, z) in enumerate(P):
        blob('s%d' % i, (x, -0.05, z), (0.065, 0.03, 0.065), y); j = 3 if i == 6 else i + 1; tube('l%d' % i, [(x, -0.04, z), (P[j][0], -0.04, P[j][1])], [0.014, 0.014], b)


ALL = {k: v for k, v in list(globals().items()) if callable(v) and k in ('urchin oyster seaglass ammonite ice snowflake mitten iceberg obsidian pumice volcano geode pinecone acorn amber feather meteorite compass spyglass starmap').split()}


def render(name, out):
    kit.reset(); bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(); ALL[name](); bpy.context.view_layer.update()
    sc = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get(); pts = []
    for o in sc.objects:
        if o.type in ('MESH', 'CURVE'):
            e = o.evaluated_get(dg); me = e.to_mesh(); pts += [o.matrix_world @ v.co for v in me.vertices]; e.to_mesh_clear()
    d = V((0.28, -1, 0.42)).normalized(); rot = (-d).to_track_quat('-Z', 'Y'); q = [rot.inverted() @ p for p in pts]
    lo = [min(v[i] for v in q) for i in (0, 1, 2)]; hi = [max(v[i] for v in q) for i in (0, 1, 2)]
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = max(hi[0] - lo[0], hi[1] - lo[1]) * 1.08; co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
    co.rotation_mode = 'QUATERNION'; co.rotation_quaternion = rot; co.location = rot @ V(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2] + 5))
    for r, e, s in [((0.7, 0.2, 0.5), 3.2, 0.3), ((1.1, -0.2, -0.9), 1.4, 1.0)]: l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = s; lo2 = bpy.data.objects.new('l', l); lo2.rotation_euler = r; sc.collection.objects.link(lo2)
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.75, 0.86, 1, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.75
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 56; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 256; sc.render.image_settings.color_mode = 'RGBA'
    sc.render.filepath = os.path.join(out, 'cu_' + name + '.png'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for n in a[1:] or list(ALL): render(n, a[0])
