"""
"Oyna" oyuncakları ve ödül anı görselleri (22 Aralık 2026): toy_ball, toy_bubble, toy_hide, mo_chest(_open), mo_oyster(_open).
Resources/Icons altına, saydam zemin. act_walk.png ile aynı yumuşak oyuncak dili; hepsi kodla (Blender Cycles), kredi harcanmaz.
Kullanım: python3.11 -I art/scripts/moment_icons.py <çıkış klasörü> [ad ...]   (bpy + Pillow)
"""
import math, os, sys
import bpy
from mathutils import Vector
from PIL import Image

OUT = sys.argv[1]; ONLY = sys.argv[2:]


def srgb(h):
    h = h.lstrip("#"); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def mat(hexc, rough=0.4, metal=0.0, coat=0.3, alpha=1.0, emit=0.0):
    m = bpy.data.materials.new("m"); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"].inputs
    b["Base Color"].default_value = (*srgb(hexc), 1); b["Roughness"].default_value = rough; b["Metallic"].default_value = metal
    b["Coat Weight"].default_value = coat; b["Coat Roughness"].default_value = 0.15; b["Alpha"].default_value = alpha
    if emit: b["Emission Color"].default_value = (*srgb(hexc), 1); b["Emission Strength"].default_value = emit
    return m


def smooth(o, m):
    if m: o.data.materials.append(m)
    bpy.context.view_layer.objects.active = o
    for p in o.data.polygons: p.use_smooth = True
    return o


def sphere(r, loc, m, scale=(1, 1, 1), rot=(0, 0, 0), seg=64):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, radius=r, location=loc, rotation=rot)
    o = bpy.context.object; o.scale = scale; return smooth(o, m)


def box(size, loc, m, bevel=0.06, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot); o = bpy.context.object
    o.scale = size; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 6; b.limit_method = "NONE"
    o.parent = parent
    return smooth(o, m)


def toy_ball():
    o = sphere(1, (0, 0, 1), None, rot=(math.radians(28), math.radians(24), 0), seg=96)
    cols = ["#E8454A", "#FFFFFF", "#FFC93D", "#FFFFFF", "#3D8CEB", "#FFFFFF"]
    for c in cols: o.data.materials.append(mat(c, 0.25))
    for p in o.data.polygons:
        a = (math.atan2(p.center.y, p.center.x) / (2 * math.pi)) % 1
        p.material_index = 1 if abs(p.center.z) > 0.95 else int(a * 6)


def toy_bubble():
    def bub(r, loc, h):
        m = bpy.data.materials.new("b"); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
        lw = nt.nodes.new("ShaderNodeLayerWeight"); lw.inputs["Blend"].default_value = 0.32
        ramp = nt.nodes.new("ShaderNodeValToRGB"); e = ramp.color_ramp.elements
        e[0].position = 0.0; e[0].color = (*srgb("#D8F4FF"), 1); e[1].position = 1.0; e[1].color = (*srgb(h), 1)
        x = ramp.color_ramp.elements.new(0.55); x.color = (*srgb("#8FDCFF"), 1)
        nt.links.new(lw.outputs["Facing"], ramp.inputs["Fac"]); nt.links.new(ramp.outputs["Color"], b.inputs["Base Color"]); nt.links.new(ramp.outputs["Color"], b.inputs["Emission Color"])
        b.inputs["Emission Strength"].default_value = 0.45
        mr = nt.nodes.new("ShaderNodeMapRange"); mr.inputs["To Min"].default_value = 0.35; mr.inputs["To Max"].default_value = 1.0
        nt.links.new(lw.outputs["Facing"], mr.inputs["Value"]); nt.links.new(mr.outputs["Result"], b.inputs["Alpha"])
        b.inputs["Roughness"].default_value = 0.08
        sphere(r, loc, m, seg=96)
        w = mat("#FFFFFF", 0.3, emit=1.0)
        sphere(r * 0.17, (loc[0] - r * 0.42, loc[1] - r * 0.8, loc[2] + r * 0.45), w, (1.3, 0.3, 0.8), (0, math.radians(-35), 0))
        sphere(r * 0.07, (loc[0] - r * 0.14, loc[1] - r * 0.86, loc[2] + r * 0.6), w, (1, 0.3, 1))
    bub(0.86, (-0.15, 0, 0.95), "#FF9BD2"); bub(0.42, (0.85, -0.2, 1.7), "#FFD76B"); bub(0.27, (0.95, -0.3, 0.55), "#9BE08A")


def toy_hide():
    import random
    random.seed(4)
    g = [mat("#4FAE4A", 0.6, coat=0), mat("#6CC95A", 0.6, coat=0), mat("#3B9444", 0.6, coat=0)]
    for i in range(46):
        a = random.uniform(0, math.pi * 2); r = random.uniform(0.2, 0.85)
        x, y, z = math.cos(a) * r, math.sin(a) * r * 0.7 + 0.15, 0.3 + random.random() * (0.95 - r * 0.45)
        sphere(random.uniform(0.24, 0.36), (x, y, z), g[i % 3], seg=20)
    # yaprakların arasından bakan mavi baş
    blue = mat("#3E9BE8", 0.35)
    sphere(0.55, (0.05, -0.35, 1.12), blue, (1.05, 0.95, 0.98))
    for s in (-1, 1):
        sphere(0.17, (0.05 + s * 0.22, -0.84, 1.16), mat("#FFFFFF", 0.2), (0.9, 0.5, 1.15))
        sphere(0.10, (0.05 + s * 0.2, -0.93, 1.15), mat("#1B2440", 0.15), (0.9, 0.5, 1.1))
        sphere(0.035, (0.09 + s * 0.2, -0.985, 1.2), mat("#FFFFFF", 0.2, emit=1))
        sphere(0.09, (0.05 + s * 0.4, -0.72, 0.99), mat("#FF9FB4", 0.5), (1, 0.4, 0.7))
    for i in range(15):
        x = -0.85 + i * 0.122
        sphere(random.uniform(0.2, 0.28), (x, -0.72 - random.random() * 0.15, 0.62 + 0.16 * math.sin(i * 2.1)), g[i % 3], seg=20)
    for x, z in ((-0.6, 0.85), (0.72, 0.8), (-0.2, 0.55)):
        for k in range(5): sphere(0.055, (x + 0.075 * math.cos(k * 1.257), -1.04, z + 0.075 * math.sin(k * 1.257)), mat("#FFF3F6", 0.5), seg=12)
        sphere(0.045, (x, -1.08, z), mat("#FFCF3F", 0.5), seg=12)


def chest(opened):
    wood, wood2, gold, dark = mat("#A9642F", 0.5), mat("#8C4F24", 0.55), mat("#FFC744", 0.25, 0.35), mat("#5A3216", 0.7)
    box((2.0, 1.2, 0.95), (0, 0, 0.5), wood, 0.09)
    for z in (0.28, 0.6): box((2.02, 1.22, 0.05), (0, 0, z), wood2, 0.015)
    for x in (-0.72, 0.72): box((0.24, 1.28, 1.0), (x, 0, 0.5), gold, 0.05)
    box((2.08, 1.28, 0.14), (0, 0, 0.98), gold, 0.05); box((2.08, 1.28, 0.14), (0, 0, 0.07), gold, 0.05)
    h = bpy.data.objects.new("h", None); bpy.context.collection.objects.link(h); h.location = (0, 0.62, 1.05)
    def lidpart(x0, x1, r, m):
        bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=r, depth=x1 - x0, location=((x0 + x1) / 2, -0.62, 0.02), rotation=(0, math.radians(90), 0))
        o = bpy.context.object; bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
        import bmesh
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0), plane_no=(0, 0, 1), clear_inner=True)
        bmesh.ops.holes_fill(bm, edges=bm.edges[:]); bm.to_mesh(o.data)
        b = o.modifiers.new("b", "BEVEL"); b.width = 0.04; b.segments = 4; b.angle_limit = 0.9
        smooth(o, m); o.parent = h
        e = o.modifiers.new("e", "EDGE_SPLIT"); e.split_angle = 0.9
    lidpart(-1.0, 1.0, 0.60, wood)
    for x in (-0.72, 0.72): lidpart(x - 0.12, x + 0.12, 0.65, gold)
    lidpart(-1.05, -0.98, 0.64, gold); lidpart(0.98, 1.05, 0.64, gold)
    if opened:
        h.rotation_euler = (math.radians(-68), 0, 0)
        box((1.8, 1.0, 0.05), (0, 0, 1.0), mat("#FFE48A", 0.4, emit=1.6), 0.01)
        import random; random.seed(2)
        for i in range(16):
            sphere(random.uniform(0.09, 0.15), (random.uniform(-0.75, 0.75), random.uniform(-0.42, 0.3), 1.06), mat(["#FFD75E", "#7FE3E8", "#FFB3D1", "#FFFFFF"][i % 4], 0.2, emit=0.15), seg=24)
    else:
        box((0.36, 0.12, 0.42), (0, -0.66, 0.98), gold, 0.05); sphere(0.06, (0, -0.74, 1.0), dark, (1, 0.5, 1)); box((0.05, 0.06, 0.14), (0, -0.73, 0.92), dark, 0.01)


def oyster(opened):
    def shell(up, col, inner):
        n, k = 48, 22; v = []; f = []
        for j in range(k + 1):
            t = j / k
            for i in range(n + 1):
                a = math.pi * (i / n) ; r = 1.15 * t * (0.9 + 0.1 * math.sin(a)) * (1 + 0.035 * math.cos(i / n * math.pi * 18) * t)
                z = 0.55 * (1 - t ** 2.2) * (1 + 0.06 * math.cos(i / n * math.pi * 18)) * (1 if t > 0.001 else 1)
                v.append((r * math.cos(a) * 1.1, -r * math.sin(a) * 1.35, z * up * min(1, 0.25 + 1.5 * math.sin(a) * 0.9 + 0.2)))
        for j in range(k):
            for i in range(n):
                q = j * (n + 1) + i; f.append((q, q + 1, q + n + 2, q + n + 1))
        me = bpy.data.meshes.new("s"); me.from_pydata(v, [], f); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o)
        so = o.modifiers.new("t", "SOLIDIFY"); so.thickness = 0.07; so.offset = -1; so.material_offset = 1
        me.materials.append(col); me.materials.append(inner)
        for p in me.polygons: p.use_smooth = True
        return o
    out, inn = mat("#8E7CC3", 0.45, coat=0.4), mat("#FBE3F0", 0.2, coat=0.8)
    lo = shell(-1, out, inn); up = shell(1, out, inn)
    for o in (lo, up): o.location = (0, 0.7, 0.62)
    lo.rotation_euler = (math.radians(4), 0, 0)
    up.rotation_euler = (math.radians(-62 if opened else -5), 0, 0)
    if opened:
        sphere(0.36, (0, -0.12, 0.62), mat("#FDF3FA", 0.12, 0.1, 1.0, emit=0.15), seg=64)
        sphere(0.95, (0, -0.05, 0.4), mat("#F7B9D3", 0.35), (0.85, 0.75, 0.18))


ITEMS = {"toy_ball": (toy_ball, 2.5, 1.0, 256, 1.5), "toy_bubble": (toy_bubble, 2.8, 1.1, 256, 0.6), "toy_hide": (toy_hide, 2.6, 0.75, 256, 0.6),
         "mo_chest": (lambda: chest(False), 3.6, 0.85, 512, 1.9), "mo_chest_open": (lambda: chest(True), 3.6, 0.95, 512, 1.9),
         "mo_oyster": (lambda: oyster(False), 3.6, 0.6, 512, 3.2), "mo_oyster_open": (lambda: oyster(True), 3.6, 0.8, 512, 2.6)}

for name, (fn, scale, cz, px, camz) in ITEMS.items():
    if ONLY and name not in ONLY: continue
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    fn()
    cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = scale; co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (1.3 if name.startswith("mo_chest") else 0.0, -6.4, cz + camz); co.rotation_euler = (Vector((0, 0, cz)) - co.location).to_track_quat("-Z", "Y").to_euler()
    for loc, en, size in (((-3, -4, 6), 520, 4), ((5, -3, 2), 140, 6), ((1, 5, 4), 380, 4)):
        L = bpy.data.lights.new("l", "AREA"); L.energy = en; L.size = size; lo = bpy.data.objects.new("l", L); sc.collection.objects.link(lo); lo.location = loc
        lo.rotation_euler = (Vector((0, 0, 0.6)) - lo.location).to_track_quat("-Z", "Y").to_euler()
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.9, 0.93, 1, 1); w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.6
    sc.render.engine = "CYCLES"; sc.cycles.samples = 96; sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = px * 2; sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
    sc.render.image_settings.color_mode = "RGBA"
    tmp = os.path.join(OUT, name + ".raw.png"); sc.render.filepath = tmp; bpy.ops.render.render(write_still=True)
    im = Image.open(tmp).convert("RGBA")
    if not name.startswith("mo_"):           # oyuncaklar kırpılır; sandık/istiridye kapalı ve açık hâli aynı kadrajda kalır
        bb = im.getbbox(); side = int(max(bb[2] - bb[0], bb[3] - bb[1]) * 1.1); cx, cy = (bb[0] + bb[2]) // 2, (bb[1] + bb[3]) // 2
        im = im.crop((cx - side // 2, cy - side // 2, cx + side // 2, cy + side // 2))
    im.resize((px, px), Image.LANCZOS).save(os.path.join(OUT, name + ".png")); os.remove(tmp)
