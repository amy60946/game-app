"""
Kumsal Ustası'nın alet simgeleri (23 Aralık 2026): Resources/Icons/tool_shovel.png ve tool_bucket.png, 256×256, saydam zemin.
Eylem simgeleriyle aynı yumuşak oyuncak dili; kodla (Blender Cycles), kredi harcanmaz. Kullanım: python -I art/scripts/sand_icons.py [çıkış klasörü]
"""
import math, os, sys
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[-1] if len(sys.argv) > 1 and os.path.isdir(sys.argv[-1]) else os.path.join(HERE, "..", "..", "Assets", "_Pofi", "Resources", "Icons")


def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def mat(hexc, rough=0.32, bump=0.0):
    m = bpy.data.materials.new(hexc); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*srgb(hexc), 1); b.inputs["Roughness"].default_value = rough
    if bump == 0.0:
        b.inputs["Coat Weight"].default_value = 0.35; b.inputs["Coat Roughness"].default_value = 0.15
    else:
        n = nt.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 38; n.inputs["Detail"].default_value = 6
        k = nt.nodes.new("ShaderNodeBump"); k.inputs["Strength"].default_value = bump; k.inputs["Distance"].default_value = 0.05
        nt.links.new(n.outputs["Fac"], k.inputs["Height"]); nt.links.new(k.outputs["Normal"], b.inputs["Normal"])
        r = nt.nodes.new("ShaderNodeValToRGB"); r.color_ramp.elements[0].color = (*[c * 0.72 for c in srgb(hexc)], 1); r.color_ramp.elements[1].color = (*srgb(hexc), 1); r.color_ramp.elements[0].position = 0.3; r.color_ramp.elements[1].position = 0.6
        nt.links.new(n.outputs["Fac"], r.inputs["Fac"]); nt.links.new(r.outputs["Color"], b.inputs["Base Color"])
    return m


def lathe(profile, m, seg=64, sub=2):
    v, f = [], []
    for r, z in profile:
        for s in range(seg):
            a = 2 * math.pi * s / seg; v.append((r * math.cos(a), r * math.sin(a), z))
    for i in range(len(profile) - 1):
        for s in range(seg):
            a, b = i * seg + s, i * seg + (s + 1) % seg; f.append((a, b, b + seg, a + seg))
    return mesh(v, f, m, sub)


def mesh(v, f, m, sub=2):
    d = bpy.data.meshes.new("m"); d.from_pydata(v, [], f); d.update(); o = bpy.data.objects.new("o", d); bpy.context.collection.objects.link(o)
    d.materials.append(m); d.shade_smooth()
    if sub:
        s = o.modifiers.new("s", "SUBSURF"); s.levels = s.render_levels = sub
    return o


def tube(pts, r, m):
    c = bpy.data.curves.new("c", "CURVE"); c.dimensions = "3D"; c.bevel_depth = r; c.bevel_resolution = 8; c.use_fill_caps = True
    s = c.splines.new("NURBS"); s.points.add(len(pts) - 1)
    for p, q in zip(s.points, pts): p.co = (*q, 1)
    s.use_endpoint_u = True; s.order_u = 4; s.resolution_u = 24
    o = bpy.data.objects.new("t", c); bpy.context.collection.objects.link(o); c.materials.append(m); return o


def scene(ortho, at):
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = 96; s.cycles.use_denoising = True; s.render.film_transparent = True
    s.render.resolution_x = s.render.resolution_y = 512; s.view_settings.view_transform = "Standard"
    w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.75, 0.86, 1, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.75
    for loc, e, size, col in (((-3, -4, 6), 420, 3, (1, 0.95, 0.86)), ((4, -3, 2), 130, 4, (0.8, 0.9, 1)), ((1, 5, 4), 260, 2, (1, 1, 1))):
        l = bpy.data.lights.new("l", "AREA"); l.energy = e; l.size = size; l.color = col; o = bpy.data.objects.new("l", l); o.location = loc
        o.rotation_euler = (Vector(at) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); bpy.context.collection.objects.link(o)
    c = bpy.data.cameras.new("c"); c.type = "ORTHO"; c.ortho_scale = ortho; o = bpy.data.objects.new("c", c); o.location = Vector(at) + Vector((0.9, -5.5, 3.0))
    o.rotation_euler = (Vector(at) - o.location).to_track_quat("-Z", "Y").to_euler(); bpy.context.collection.objects.link(o); s.camera = o


def shoot(name):
    p = os.path.join(OUT, name + ".png"); bpy.context.scene.render.filepath = p; bpy.ops.render.render(write_still=True)
    from PIL import Image
    im = Image.open(p).convert("RGBA"); bb = im.getbbox(); side = int(max(bb[2] - bb[0], bb[3] - bb[1]) * 1.10); cx, cy = (bb[0] + bb[2]) // 2, (bb[1] + bb[3]) // 2
    im.crop((cx - side // 2, cy - side // 2, cx + side // 2, cy + side // 2)).resize((256, 256), Image.LANCZOS).save(p); print(p)


def bucket():
    teal, cream, sand = mat("#22B8B0"), mat("#FFF3D6"), mat("#F0CF8E", 0.9, 0.5)
    lathe([(0.0, 0), (0.60, 0), (0.64, 0.02), (0.66, 0.1), (0.86, 1.30), (0.96, 1.33), (0.97, 1.42), (0.88, 1.45), (0.82, 1.40), (0.62, 0.12), (0, 0.10)], teal)
    lathe([(0.745, 0.60), (0.765, 0.60), (0.80, 0.84), (0.78, 0.86), (0.76, 0.84)], cream, sub=1)
    lathe([(0.84, 1.30), (0.80, 1.42), (0.62, 1.60), (0.34, 1.72), (0.0, 1.76)], sand)
    tube([(-0.93, 0, 1.36), (-1.02, -0.15, 1.9), (-0.55, -0.45, 2.42), (0.55, -0.45, 2.42), (1.02, -0.15, 1.9), (0.93, 0, 1.36)], 0.055, cream)
    st = []  # önde yıldız
    for i in range(10):
        r = 0.24 if i % 2 == 0 else 0.11; a = math.pi / 2 + i * math.pi / 5; st.append((r * math.cos(a), r * math.sin(a)))
    v = [(x, 0, z) for x, z in st] + [(x, 0.06, z) for x, z in st] + [(0, -0.05, 0)]; f = [(i, (i + 1) % 10, 20) for i in range(10)] + [(i, i + 10, (i + 1) % 10 + 10, (i + 1) % 10) for i in range(10)]
    o = mesh(v, f, mat("#FFC83D"), 0); o.location = (0.05, -0.735, 0.38); o.rotation_euler = (-0.16, 0, 0.05); scene(3.1, (0, 0, 1.15)); shoot("tool_bucket")


def shovel():
    coral, cream, sand = mat("#FF6B57"), mat("#FFF3D6"), mat("#F0CF8E", 0.9, 0.5); n = 12; v, f = [], []
    for j in range(n + 1):      # kürek ağzı: içbükey, ucu yuvarlak
        k = j / n; z = -1.35 * k; w = 0.58 * (1 - 0.10 * k) * math.sqrt(max(0.0, 1 - max(0, (k - 0.55) / 0.45) ** 2.2)) + 0.02
        for i in range(n + 1):
            u = i / n * 2 - 1; v.append((u * w, -0.24 * (1 - u * u) * (1 - 0.4 * k) + 0.10 * k, z))
    for j in range(n):
        for i in range(n):
            a = j * (n + 1) + i; f.append((a, a + 1, a + n + 2, a + n + 1))
    o = mesh(v, f, coral, 1); s = o.modifiers.new("t", "SOLIDIFY"); s.thickness = 0.09; s.offset = 0; b = o.modifiers.new("b", "BEVEL"); b.width = 0.03; b.segments = 3
    parts = [o, tube([(0, -0.10, -0.25), (0, -0.05, 0.1), (0, 0, 0.5), (0, 0, 1.15)], 0.12, coral), tube([(0, 0, 1.0), (-0.2, 0, 1.14), (-0.42, 0, 1.35), (-0.40, 0, 1.72), (0, 0, 1.80), (0.40, 0, 1.72), (0.42, 0, 1.35), (0.2, 0, 1.14), (0, 0, 1.0)], 0.10, cream)]
    parts.append(lathe([(0.50, -0.05), (0.42, 0.08), (0.2, 0.2), (0, 0.24)], sand)); parts[-1].location = (0, -0.16, -0.95); parts[-1].scale = (0.86, 0.5, 0.95); parts[-1].rotation_euler = (1.35, 0, 0)
    e = bpy.data.objects.new("e", None); bpy.context.collection.objects.link(e)
    for p in parts: p.parent = e
    e.rotation_euler = (0.25, 0.62, 0.2); scene(3.6, (0, 0, 0.2)); shoot("tool_shovel")


def undo():
    """Geri al: sola kıvrılan kalın ok."""
    teal = mat("#22B8B0"); pts = [(0.75 * math.cos(math.radians(a)), 0, 0.75 * math.sin(math.radians(a))) for a in range(-125, 151, 25)]
    parts = [tube(pts, 0.20, teal)]; a = math.radians(152); at = (0.75 * math.cos(a), 0, 0.75 * math.sin(a))
    head = lathe([(0.0, 0.80), (0.05, 0.72), (0.58, 0.06), (0.58, -0.04), (0.0, -0.04)], teal, 32, 1); head.location = at; head.rotation_euler = (0, math.radians(-152), 0); parts.append(head)
    e = bpy.data.objects.new("e", None); bpy.context.collection.objects.link(e)
    for p in parts: p.parent = e
    e.rotation_euler = (0.1, 0.0, 0.2); scene(2.8, (0, 0, 0)); shoot("tool_undo")


for fn in [globals()[n] for n in os.environ.get("ONLY", "bucket shovel undo").split()]:
    bpy.ops.wm.read_factory_settings(use_empty=True); fn()
