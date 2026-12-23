"""
Okti'nin yeni takımları (22 Aralık 2026): pijama, ada forması, bahçıvan tulumu, dalgıç. Kesim base_wear.py'den (vücudun kendi ağı,
kemik ağırlıkları, biyeli kenar); burada desen dokusu, düğme gibi kabartmalar ve dışa aktarma var. Her evre için
Resources/Items/<id>/skin_<evre>.fbx + _basecolor.png; dükkân/dolap ağı <id>.fbx = çocuk evresi (iskeletsiz). Hepsi kodla.

  python3.11 -I art/code3d/okti_sets.py [id ...] [--preview klasör]
"""
import math, os, random, subprocess, sys

VUCUT = {"yavru": "pet_13_yavru", "genc": "pet_13_genc", "pet_14": "pet_14", "pet_15": "pet_15", "pet_16": "pet_16", "pet_17": "pet_17"}      # skin_<ad> → Pets klasörü (24 Aralık 2026: beş karakter)
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.normpath(os.path.join(HERE, "../../Assets/_Pofi/Resources"))
T, SQ, PAD = 1024, 488, 4          # doku; dört kare: üst giysi ön/arka, alt giysi ön/arka; altta renk şeridi (biye, düğme)
SETS = {                            # kol boyu, paça, şerit renkleri: biye üst, biye alt, düğme, vurgu
    "set_pajama": ("1.75", "0.85", ["#FFF3D6", "#FFF3D6", "#FFD45C", "#FFFFFF"]),
    "set_team": ("0.62", None, ["#FFFFFF", "#F2692E", "#FFFFFF", "#FFD23F"]),
    "set_garden": ("0.55", "0.8", ["#3FA35B", "#2F5C94", "#FFC93C", "#FF7D9C"]),
    "set_diver": ("1.75", "0.9", ["#FFC83A", "#FFC83A", "#E9EEF5", "#FF6B57"]),
}
# 23 Aralık 2026: gömlek, kapüşonlu, yağmurluk, yelek, önlük, kaptan (eski katı modellerin yerine) ve dört yeni kıyafet; boyaları okti_desen.py'de
sys.path.insert(0, HERE)
import okti_desen  # noqa: E402
import okti_takilar  # noqa: E402
SETS.update({k: (v[0], v[1], v[3]) for k, v in okti_desen.GIYSI.items()}); SETS.update({k: ("0.5", None, []) for k in okti_takilar.KARO})   # aksesuarlar: vücudun üstünde örülür


def dress(sid, arm, body, top, bottom, z, stage, outdir):
    import bpy
    from mathutils import Vector as V
    from mathutils.bvhtree import BVHTree
    from mathutils.kdtree import KDTree
    os.makedirs(outdir, exist_ok=True)
    H = z["H"]
    if sid in okti_takilar.KARO: return taki(sid, arm, body, top, bottom, z, stage, outdir)
    # ---- kabartmalar (düğme, fermuar ucu, rozet): giysi yüzeyine önden ışınla oturur, en yakın köşenin ağırlığını alır
    def stud(ob, x, zz, r, slot, depth=0.45):
        me = ob.data; mw = ob.matrix_world; inv = mw.inverted()
        bvh = BVHTree.FromPolygons([mw @ v.co for v in me.vertices], [p.vertices for p in me.polygons])
        hit = bvh.ray_cast(V((x, -5 * H, zz)), V((0, 1, 0)))
        if hit[0] is None: return
        import bmesh
        kd = KDTree(len(me.vertices)); [kd.insert(mw @ v.co, v.index) for v in me.vertices]; kd.balance()
        src = me.vertices[kd.find(hit[0])[1]]; ws = [(g.group, g.weight) for g in src.groups]
        n = V((hit[1].x, hit[1].y, hit[1].z)); n = -n if n.y > 0 else n; q = V((0, 0, 1)).rotation_difference(n)
        bm = bmesh.new(); bm.from_mesh(me); dl = bm.verts.layers.deform.active
        new = bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=8, radius=r)["verts"]
        for v in new:
            v.co = inv @ (hit[0] + q @ V((v.co.x, v.co.y, v.co.z * depth)))
            for g, w in ws: v[dl][g] = w
        for f in {f for v in new for f in v.link_faces}: f.material_index = slot; f.smooth = True
        bm.to_mesh(me); bm.free()
    cx = z["cx"]; chest = z["neck"] - z["hem"]
    if sid == "set_pajama":
        for k in (0.22, 0.47, 0.72): stud(top, cx, z["hem"] + chest * k, 0.012 * H, 2)
    elif sid == "set_garden":
        for s in (-1, 1): stud(top, cx + s * 0.062 * H, z["hem"] + chest * 0.62, 0.014 * H, 2)
    elif sid == "set_diver":
        stud(top, cx, z["hem"] + chest * 0.66, 0.012 * H, 2, 0.8)
    elif sid in okti_desen.GIYSI:
        for x, h, r in okti_desen.GIYSI[sid][4]: stud(top, cx + x * H, z["hem"] + chest * h, r * H, 3)
    # ---- UV: önden/arkadan düz izdüşüm
    frames = {}
    for ob, row in ((top, 0), (bottom, 1)):
        me = ob.data; mw = ob.matrix_world; P = [mw @ v.co for v in me.vertices]
        xs = [p.x for p in P]; zs = [p.z for p in P]; D = max(max(xs) - min(xs), max(zs) - min(zs)) * 1.02
        ox, oz = (max(xs) + min(xs)) / 2 - D / 2, (max(zs) + min(zs)) / 2 - D / 2
        frames[row] = (ox, oz, D)
        for l in list(me.uv_layers): me.uv_layers.remove(l)
        uv = me.uv_layers.new(name="UVMap").data
        for f in me.polygons:
            if f.material_index:
                u = (f.material_index - 1 + (0 if f.material_index > 1 or row == 0 else 1) + 0.5) * 64 / T
                for li in f.loop_indices: uv[li].uv = (u, 12 / T)
                continue
            back = (mw.to_3x3() @ f.normal).y > 0
            for li in f.loop_indices:
                p = P[me.loops[li].vertex_index]
                px = PAD + (p.x - ox) / D * SQ + (512 if back else 0); py = PAD + (1 - (p.z - oz) / D) * SQ + row * 496
                uv[li].uv = (px / T, 1 - py / T)
        for f in me.polygons: f.material_index = 0
        me.materials.clear()
    paint(sid, frames, z, os.path.join(outdir, "skin_" + stage + "_basecolor.png"))
    m = bpy.data.materials.new(sid)
    for o in (top, bottom): o.data.materials.append(m)
    bpy.ops.object.select_all(action="DESELECT")
    if sid in okti_desen.GIYSI and okti_desen.GIYSI[sid][2]: bpy.data.objects.remove(bottom)   # yalnız üst: altına temel şort giyilir
    else: top.select_set(True); bottom.select_set(True); bpy.context.view_layer.objects.active = top; bpy.ops.object.join()
    top.name = sid
    yaz(sid, stage, outdir, arm, top)
    print("TAKIM", sid, stage, len(top.data.polygons))


def yaz(sid, stage, outdir, arm, top):
    """Deri ağı (skin_<evre>.fbx) ve ergen evresinden iskeletsiz dükkân ağı (<id>.fbx)."""
    import bpy, shutil
    def fbx(path, objs, types):
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs: o.select_set(True)
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, path_mode="RELATIVE", embed_textures=False, apply_scale_options="FBX_SCALE_UNITS",
                                 axis_forward="-Z", axis_up="Y", add_leaf_bones=False, bake_anim=False, object_types=types)
    fbx(os.path.join(outdir, "skin_" + stage + ".fbx"), (arm, top), {"ARMATURE", "MESH"})
    if stage != "genc": return   # dükkân ağı ergen bedende: oranı askıda en güzel duran
    still = top.copy(); still.data = top.data.copy(); still.modifiers.clear(); still.parent = None; still.matrix_world = top.matrix_world
    bpy.context.scene.collection.objects.link(still); fbx(os.path.join(outdir, sid + ".fbx"), (still,), {"MESH"}); bpy.data.objects.remove(still)
    for k in ("_basecolor.png", "_normal.png"):
        if os.path.exists(os.path.join(outdir, "skin_genc" + k)): shutil.copy(os.path.join(outdir, "skin_genc" + k), os.path.join(outdir, sid + k))


def taki(sid, arm, body, top, bottom, z, stage, outdir):
    """Aksesuar: temel giysi yalnız önizlemede kalır; dışa yalnız aksesuarın ağı gider."""
    import bpy
    names = {g.index: g.name for g in body.vertex_groups}; short = {i: n.split(":")[-1] for i, n in names.items()}; cats = []
    part = lambda n: "head" if n in ("Head", "HeadTop_End", "headfront") else "hips" if n == "Hips" else "torso" if n in ("Spine", "Spine1", "Spine2", "Neck", "LeftShoulder", "RightShoulder") else ("leg" if "Leg" in n or "Foot" in n or "Toe" in n else "arm") + ("L" if n.startswith("Left") or n in ("Bone_029", "Bone_020", "Bone_019") else "R")
    for v in body.data.vertices:
        c = {}
        for g in v.groups: k = part(short[g.group]); c[k] = c.get(k, 0) + g.weight
        cats.append(c)
    from mathutils.bvhtree import BVHTree
    giyinik = []
    for o in (top, bottom):   # kol kısmı hariç
        P = [o.matrix_world @ v.co for v in o.data.vertices]; nm = {g.index: part(g.name.split(":")[-1]) for g in o.vertex_groups}; ok = [sum(g.weight for g in v.groups if nm[g.group].startswith("arm")) < .35 for v in o.data.vertices]
        giyinik.append(BVHTree.FromPolygons(P, [tuple(f.vertices) for f in o.data.polygons if all(ok[i] for i in f.vertices)]))
    me, doku, W = okti_takilar.build(sid, arm, body, z, stage, cats, giyinik); doku.save(os.path.join(outdir, "skin_" + stage + "_basecolor.png"))
    # önizlemede altta temel tişört ve şort görünür
    under = top.copy(); under.data = top.data.copy(); under.name = "alt_ust"; bpy.context.scene.collection.objects.link(under)
    for o, rgba in ((under, (0.98, 0.70, 0.12, 1)), (bottom, (1.0, 0.32, 0.25, 1))):
        m = bpy.data.materials.new("alt"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = rgba; o.data.materials.clear(); o.data.materials.append(m)
        for f in o.data.polygons: f.material_index = 0
    top.data = me; top.matrix_world = body.matrix_world; top.name = sid; top.vertex_groups.clear()
    for i in sorted(names): top.vertex_groups.new(name=names[i])
    for i, ws in enumerate(W):
        for g, w in ws: top.vertex_groups[names[g]].add([i], w, "REPLACE")
    me.materials.clear(); me.materials.append(bpy.data.materials.new(sid)); bpy.context.view_layer.update(); yaz(sid, stage, outdir, arm, top); print("TAKIM", sid, stage, len(me.polygons), len(me.vertices))


def paint(sid, frames, z, path):
    from PIL import Image, ImageDraw, ImageFilter
    if sid in okti_desen.GIYSI: return okti_desen.paint(sid, frames, z, path, SQ, PAD)
    SS = 2; im = Image.new("RGB", (T * SS, T * SS), "#888"); d = ImageDraw.Draw(im); H = z["H"]; cx = z["cx"]; rnd = random.Random(7)
    def at(row, back, x, zz):
        ox, oz, D = frames[row]
        return ((PAD + (x - ox) / D * SQ + (512 if back else 0)) * SS, (PAD + (1 - (zz - oz) / D) * SQ + row * 496) * SS)
    def ln(row, m): return m / frames[row][2] * SQ * SS
    def cell(row, back, c): x0, y0 = back * 512 * SS, row * 496 * SS; d.rectangle((x0, y0, x0 + 512 * SS, y0 + 496 * SS), fill=c)
    def star(x, y, r, c, rot=0.0, n=5, k=0.48):
        d.polygon([(x + math.sin(rot + i * math.pi / n) * (r if i % 2 == 0 else r * k), y - math.cos(rot + i * math.pi / n) * (r if i % 2 == 0 else r * k)) for i in range(2 * n)], fill=c)
    def rect(row, b, x0, z0, x1, z1, c, rad=0.0):
        a, e = at(row, b, x0, z1), at(row, b, x1, z0); d.rounded_rectangle((a[0], a[1], e[0], e[1]), ln(row, rad), fill=c)
    def scatter(row, b, step, fn):
        n = int(512 * SS / step) + 1
        for j in range(n):
            for i in range(n):
                x = b * 512 * SS + (i + (0.5 if j % 2 else 0)) * step + rnd.uniform(-.12, .12) * step; y = row * 496 * SS + j * step + rnd.uniform(-.12, .12) * step
                if y < (row * 496 + 490) * SS and b * 512 * SS + step * .3 < x < (b * 512 + 512) * SS - step * .3: fn(x, y, i + j)
    if sid == "set_pajama":
        for row in (0, 1):
            for b in (0, 1):
                cell(row, b, "#5E6CC9"); s = ln(row, 0.075 * H)
                def f(x, y, k):
                    if k % 3 == 0:
                        r = s * .27; d.ellipse((x - r, y - r, x + r, y + r), fill="#FFE9A8"); d.ellipse((x - r * .35, y - r * 1.15, x + r * 1.45, y + r * .65), fill="#5E6CC9")
                    elif k % 3 == 1: star(x, y, s * .26, "#FFD45C", .3)
                    else: r = s * .07; d.ellipse((x - r, y - r, x + r, y + r), fill="#C9D2FF")
                scatter(row, b, s, f)
        rect(0, 0, cx - .016 * H, z["hem"], cx + .016 * H, z["neck"], "#7C89DD")
        rect(0, 0, cx + .05 * H, z["hem"] + .4 * (z["neck"] - z["hem"]), cx + .115 * H, z["hem"] + .68 * (z["neck"] - z["hem"]), "#7C89DD", .012 * H)
    elif sid == "set_team":
        for b in (0, 1):
            cell(0, b, "#F2692E"); cell(1, b, "#FFFFFF")
            h = z["neck"] - z["hem"]
            rect(0, b, cx - H, z["hem"] + h * .02, cx + H, z["hem"] + h * .1, "#FFFFFF"); rect(0, b, cx - H, z["hem"] + h * .14, cx + H, z["hem"] + h * .18, "#FFD23F")
            # göğüste sekiz (sekiz kollu Okti): iki halka
            x, y = at(0, b, cx, z["hem"] + h * .47); R = ln(0, h * .15)
            for dy, r in ((-R * .82, R * .82), (R * .72, R)):
                d.ellipse((x - r * 1.05, y + dy - r, x + r * 1.05, y + dy + r), fill="#FFFFFF")
            for dy, r in ((-R * .82, R * .36), (R * .72, R * .48)):
                d.ellipse((x - r * 1.05, y + dy - r, x + r * 1.05, y + dy + r), fill="#F2692E")
            for s in (-1, 1): rect(1, b, cx + s * .125 * H - .02 * H, 0, cx + s * .125 * H + .02 * H, 9, "#F2692E")
    elif sid == "set_garden":
        h = z["neck"] - z["hem"]
        for b in (0, 1):
            cell(0, b, "#FFFFFF"); st = .032 * H; k = -40
            while k < 80: rect(0, b, cx - H, z["hem"] + k * st * 2, cx + H, z["hem"] + k * st * 2 + st, "#7CCB7F"); k += 1
            cell(1, b, "#3E76BA")
            w = .105 * H; zt = z["hem"] + h * (.62 if not b else .45)
            for s in (-1, 1): rect(0, b, cx + s * .062 * H - .017 * H, z["hem"] + h * .4, cx + s * .062 * H + .017 * H, z["neck"] + H, "#34669F")
            rect(0, b, cx - H, z["hem"] - H, cx + H, z["hem"] + h * .16, "#3E76BA"); rect(0, b, cx - w, z["hem"] - .1 * H, cx + w, zt, "#3E76BA", .018 * H)
            for q in (0.0,): rect(0, b, cx - w * .93, zt - .012 * H, cx + w * .93, zt - .008 * H, "#CFE0F5")
        rect(0, 0, cx - .052 * H, z["hem"] + h * .14, cx + .052 * H, z["hem"] + h * .44, "#5690D2", .016 * H)
        x, y = at(0, 0, cx, z["hem"] + h * .29); r = ln(0, .013 * H)
        for i in range(5): a = i * 1.2566; d.ellipse((x + math.cos(a) * r * 1.2 - r, y + math.sin(a) * r * 1.2 - r, x + math.cos(a) * r * 1.2 + r, y + math.sin(a) * r * 1.2 + r), fill="#FF9DB6")
        d.ellipse((x - r * .8, y - r * .8, x + r * .8, y + r * .8), fill="#FFD84F")
        for s in (-1, 1): rect(1, 0, cx + s * .07 * H - .035 * H, z["leg"] + .02 * H, cx + s * .07 * H + .035 * H, z["leg"] + .075 * H, "#F2A65A" if s > 0 else "#5690D2", .01 * H)
    elif sid == "set_diver":
        h = z["neck"] - z["hem"]
        for b in (0, 1):
            cell(0, b, "#22426B"); cell(1, b, "#22426B")
            rect(0, b, cx - H, z["hem"] + h * .68, cx + H, z["neck"] + H, "#19B5C4"); rect(0, b, cx - H, z["hem"] + h * .64, cx + H, z["hem"] + h * .68, "#FFC83A")
            for s in (-1, 1): rect(1, b, cx + s * .13 * H - .022 * H, 0, cx + s * .13 * H + .022 * H, 9, "#19B5C4")
            for e in (.2, .28): rect(0, b, cx - H, z["hem"] + h * (e - .02), cx + H, z["hem"] + h * (e + .02), "#2C5589")
        rect(0, 0, cx - .006 * H, z["hem"], cx + .006 * H, z["neck"], "#E9EEF5")
        x, y = at(0, 0, cx + .07 * H, z["hem"] + h * .47); star(x, y, ln(0, .034 * H), "#FF6B57", .2, 5, .55)
    # dokuma hissi: çok hafif yumuşak leke; kenar yumuşatma küçültmeden gelir
    n = Image.effect_noise((T // 8, T // 8), 22).resize(im.size, Image.BICUBIC).filter(ImageFilter.GaussianBlur(6)).convert("RGB")
    from PIL import ImageChops
    im = ImageChops.multiply(im, n.point(lambda v: 236 + (v - 128) // 6))
    d = ImageDraw.Draw(im)
    for i, c in enumerate(SETS[sid][2]): d.rectangle((i * 64 * SS, (T - 28) * SS, (i + 1) * 64 * SS, T * SS), fill=c)
    im.resize((T, T), Image.LANCZOS).save(path)


def sadele(out, sid):
    """Aynı resim iki kez pakete girmez: <id>_basecolor ile bire bir olan evre dokusu silinir (oyunda CosmeticModels.SkinTexture eşya dokusuna düşer)."""
    base = os.path.join(out, sid + "_basecolor.png")
    if not os.path.exists(base): return
    for st in VUCUT:
        q = os.path.join(out, "skin_" + st + "_basecolor.png")
        if os.path.exists(q) and open(q, "rb").read() == open(base, "rb").read():
            os.remove(q); n = q.replace("_basecolor", "_normal")
            if os.path.exists(n): os.remove(n)


if __name__ == "__main__":
    a = sys.argv[1:]; prev = None
    if "--preview" in a: i = a.index("--preview"); prev = a[i + 1]; del a[i:i + 2]
    for sid in a or SETS:
        sl, leg, _ = SETS[sid]; out = os.path.join(RES, "Items", sid)
        for st in VUCUT:
            env = dict(os.environ, WEAR_SET=sid, WEAR_SLEEVE=sl, WEAR_OUT=out, WEAR_SHOTS="walk:6,happy:25,run:8")
            env.pop("WEAR_LEG", None)
            if leg: env["WEAR_LEG"] = leg
            cmd = [sys.executable, "-I", os.path.join(HERE, "../meshy/scripts/base_wear.py"), "--", os.path.join(RES, "Pets", VUCUT[st])]
            if prev: cmd.append(os.path.join(prev, sid + "_" + st + ".png"))
            if os.environ.get("EVRE") and st not in os.environ["EVRE"].split(","): continue
            r = subprocess.run(cmd, env=env, capture_output=True, text=True)
            print("\n".join(l for l in (r.stdout + r.stderr).splitlines() if l.startswith("TAKIM") or "Error" in l or "line " in l), flush=True)
        sadele(out, sid)
