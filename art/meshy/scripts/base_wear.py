"""
Okti'nin temel giysisi (sarı tişört + mercan şort), vücudun kendi ağından (24 Ekim 2026, kullanıcı: "ilk kıyafetler karakterin
vücuduna optimal oturmuyor"). Eski yol: tek parça katı tişört/şort modeli kemiğe takılıyordu; kollar kumaşın içinden çıkıyor,
şortun beli tişörtün ortasına geliyordu.

Bu betik evre modelini (Resources/Pets/pet_13_<evre>/pet_13_<evre>.fbx) açar, gövde ağından giysi bölgesini keser:
  tişört: gövde + omuz + üst kolun yarısı (kısa kol), boyun başın eteğinin altında kalır, etek bel hizasının biraz altında;
  şort:   kalça + uyluğun üst kısmı, beli tişörtün altında kalır.
Kesimler kemik ağırlıkları + düz kesim düzlemleriyle (kol ve bacak kemiğine dik, etek yatay) yapılır: kenarlar düzgün.
Parçalar yüzey normali boyunca biraz dışarı itilir, hafif yumuşatılır ve kalınlık verilir (Solidify). Kemik ağırlıkları vücuttan
gelir: oyunda vücutla aynı kemiklere bağlanır (CosmeticModels.BuildBase), her harekette vücutla birlikte esner.

  python3.11 -I art/meshy/scripts/base_wear.py -- <evre klasörü> [önizleme.png]
Çıktı: <evre klasörü>/<ad>_wear.fbx (iskelet + base_top + base_bottom; animasyon yok).
"""
import math
import os
import sys

import bpy
import bmesh  # bpy'den sonra (PyPI bpy)
from mathutils import Vector as V

args = sys.argv[sys.argv.index("--") + 1:]
STAGE_DIR = os.path.abspath(args[0])
PREVIEW = args[1] if len(args) > 1 else None
# Takım kipi (22 Aralık 2026): WEAR_SET=<kimlik> → aynı kesimle kol/paça boyu ve deseni farklı tam takım; okti_sets.py çağırır.
SET = os.environ.get("WEAR_SET")
SLEEVE = float(os.environ.get("WEAR_SLEEVE", "0.5"))      # üst kol boyu katı (0,5 kısa kol · 1,8 uzun kol)
LEGCUT = os.environ.get("WEAR_LEG")                        # paça: 0 bacak arası · 1 ayak bileği (yok: kısa şort)
NAME = os.path.basename(STAGE_DIR.rstrip("/"))

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(STAGE_DIR, NAME + ".fbx"))
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
body = next(o for o in bpy.context.scene.objects if o.type == "MESH")
if body.data.shape_keys: body.shape_key_clear()            # yüz biçimleri giyside işe yaramaz


def short(n):
    return n.split(":")[-1]


def bone(n):
    for b in arm.data.bones:
        if short(b.name) == n:
            return arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local
    raise KeyError(n)


HEAD = {"Head", "HeadTop_End", "headfront"}
TORSO = {"Spine", "Spine1", "Spine2", "Neck", "LeftShoulder", "RightShoulder"}
ARM = {"L": {"LeftArm", "LeftForeArm", "LeftHand", "Bone_029", "Bone_020", "Bone_019"},
       "R": {"RightArm", "RightForeArm", "RightHand", "Bone_030", "Bone_025", "Bone_024"}}
LEG = {"L": {"LeftUpLeg", "LeftLeg", "LeftFoot", "LeftToeBase"}, "R": {"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"}}
YENI = any(short(b.name).startswith("ek_") for b in arm.data.bones)
# yeni karakterlerin ek kemikleri (baş kolları, kulak, yaprak → baş; kuyruk → giysinin dışında kalır): atasına göre
TAIL = set()
for _b in arm.data.bones:
    if short(_b.name).startswith("ek_"):
        _p = _b
        while _p and short(_p.name).startswith("ek_"): _p = _p.parent
        (HEAD if _p and short(_p.name) in HEAD | {"Neck"} else TAIL).add(short(_b.name))
GNAME = {g.index: short(g.name) for g in body.vertex_groups}

zs = [(body.matrix_world @ v.co).z for v in body.data.vertices]
H = max(zs) - min(zs)
hips, spine = bone("Hips")[0], bone("Spine")[0]
Z_HEM = hips.z + 0.30 * (spine.z - hips.z)          # tişört eteği: belin biraz altı
Z_TOP = hips.z + 1.25 * (spine.z - hips.z)          # şort beli: eteğin altında kalır
Z_NECK = bone("Neck")[0].z + 0.02 * H                 # yaka
_u = [bone(n + "UpLeg")[0].z for n in ("Left", "Right")]; _k = [bone(n + "Leg")[0].z for n in ("Left", "Right")]
Z_LEG = sum(_u) / 2 - 0.40 * (sum(_u) / 2 - sum(_k) / 2)   # şort paçası: uyluğun üst kısmı
# paça bacak arasının altına iner: şort iki bacaklı görünür (22 Aralık 2026; önce tek parça kuşak gibiydi)
_mid = [(body.matrix_world @ v.co) for v in body.data.vertices]
_cx = (bone("LeftUpLeg")[0].x + bone("RightUpLeg")[0].x) / 2
_cr = [p.z for p in _mid if abs(p.x - _cx) < 0.012 * H and p.z > min(zs) + 0.05 * H]
Z_CROTCH = min(_cr) if _cr else Z_LEG
Z_LEG = min(Z_LEG, Z_CROTCH - 0.035 * H)
if LEGCUT:
    _f = sum(bone(n + "Foot")[0].z for n in ("Left", "Right")) / 2 + 0.02 * H
    Z_LEG = min(Z_LEG, Z_CROTCH + (_f - Z_CROTCH) * float(LEGCUT))
print("boy %.3f etek %.3f bel %.3f" % (H, Z_HEM, Z_TOP))


def cats(v, dl):
    d = v[dl]
    s = {"head": 0.0, "torso": 0.0, "hips": 0.0, "armL": 0.0, "armR": 0.0, "legL": 0.0, "legR": 0.0, "tail": 0.0}
    for gi, w in d.items():
        n = GNAME.get(gi, "")
        if n in HEAD: s["head"] += w
        elif n in TAIL: s["tail"] += w
        elif n in TORSO: s["torso"] += w
        elif n == "Hips": s["hips"] += w
        elif n in ARM["L"]: s["armL"] += w
        elif n in ARM["R"]: s["armR"] += w
        elif n in LEG["L"]: s["legL"] += w
        elif n in LEG["R"]: s["legR"] += w
    return s


def face_cat(f, dl, key):
    return sum(cats(v, dl)[key] for v in f.verts) / len(f.verts)


def delete_faces(bm, faces):
    bmesh.ops.delete(bm, geom=list(set(faces)), context="FACES")


def cut(bm, faces, co, no):
    """Yalnız bu yüzleri düzlemle böl; düzlemin no yönündeki tarafını sil."""
    faces = [f for f in faces if f.is_valid]
    if not faces:
        return
    geom = list({e for f in faces for e in f.edges}) + list({v for f in faces for v in f.verts}) + faces
    bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-5, plane_co=co, plane_no=no)
    region = set()
    # bölünen yüzler artık yeni yüzler; kesimden sonra aynı bölgedeki yüzleri yeniden seç (ağırlığa göre çağıran yapar)
    return region


def keep_big(bm, frac=0.03):
    faces = set(bm.faces)
    comps = []
    while faces:
        f0 = faces.pop(); comp = {f0}; stack = [f0]
        while stack:
            f = stack.pop()
            for e in f.edges:
                for g in e.link_faces:
                    if g in faces:
                        faces.discard(g); comp.add(g); stack.append(g)
        comps.append(comp)
    total = len(bm.faces)
    for c in comps:
        if len(c) < frac * total:
            delete_faces(bm, c)


def sus_payi(bm, body, pay, r):
    """Vücuda yapışık süsler (göbek boncuğu) kumaşı delmesin: kumaş o bölgede yumuşak bir kubbeyle biraz kabarır."""
    from mathutils.kdtree import KDTree
    b0 = bmesh.new(); b0.from_mesh(body.data); b1 = b0.copy(); dl = b0.verts.layers.deform.active; main_part(b1)
    ana = {tuple(round(c, 5) for c in v.co) for v in b1.verts}
    sus = [v.co.copy() for v in b0.verts if tuple(round(c, 5) for c in v.co) not in ana and v[dl] and GNAME[max(v[dl].items(), key=lambda q: q[1])[0]] in ("Spine", "Spine1", "Spine2", "Hips")]
    b0.free(); b1.free()
    if not sus: return
    kd = KDTree(len(sus)); [kd.insert(c, i) for i, c in enumerate(sus)]; kd.balance(); bm.normal_update(); bm.verts.ensure_lookup_table(); bm.verts.index_update()
    need = [0.0] * len(bm.verts)
    for v in bm.verts:
        for c, i, d in kd.find_range(v.co, r):
            h = (c - v.co).dot(v.normal); yan = max(0.0, 1 - ((c - v.co) - v.normal * h).length / r)
            if h > -pay: need[v.index] = max(need[v.index], (h + pay) * min(1.0, 1.6 * yan))
    alan = list(need)
    for _ in range(6): alan = [max(need[v.index] * 0.98, (alan[v.index] + sum(alan[e.other_vert(v).index] for e in v.link_edges)) / (1 + len(v.link_edges))) for v in bm.verts]
    for v in bm.verts: v.co += v.normal * alan[v.index]


def main_part(bm):
    """Yalnız en büyük bağlı parça: göbek boncuğu, tırnak gibi süsler kumaşta kabarmaz."""
    left = set(bm.faces); best = set()
    while left:
        f0 = left.pop(); comp = {f0}; stack = [f0]
        while stack:
            for e in stack.pop().edges:
                for g in e.link_faces:
                    if g in left: left.discard(g); comp.add(g); stack.append(g)
        if len(comp) > len(best): best = comp
    delete_faces(bm, [f for f in bm.faces if f not in best])


def smooth_weights(bm, dl, rounds):
    """Kemik ağırlıklarını kumaş boyunca yumuşat: yürürken etek ve kol ağzı parça parça ayrılmasın."""
    for _ in range(rounds):
        new = {}
        for v in bm.verts:
            acc = dict(v[dl].items()); n = 1
            for e in v.link_edges:
                n += 1
                for g, w in e.other_vert(v)[dl].items(): acc[g] = acc.get(g, 0.0) + w
            new[v] = sorted(((g, w / n) for g, w in acc.items()), key=lambda t: -t[1])[:4]
        for v, ws in new.items():
            tot = sum(w for _, w in ws) or 1.0
            d = v[dl]; d.clear()
            for g, w in ws: d[g] = w / tot


def hem(bm, dl, r, seg=8, skip_above=None):
    """Kıvrılmış kenar: her açık kenar halkasına ince yuvarlak biye (kesim tırtığını örter, dikilmiş kumaş gibi durur)."""
    left = {e for e in bm.edges if e.is_boundary}
    loops = []
    while left:
        e = left.pop(); a, b = e.verts; loop = [a, b]
        while loop[-1] is not a:
            nx = [x for x in loop[-1].link_edges if x in left]
            if not nx: break
            left.discard(nx[0]); loop.append(nx[0].other_vert(loop[-1]))
        if loop[-1] is a and len(loop) > 9: loops.append(loop[:-1])
    for loop in loops:
        # eşit aralıkla yeniden örnekle + iki tur yumuşat: düzgün halka
        P = [v.co.copy() for v in loop]; W = [dict(v[dl].items()) for v in loop]
        L = [(P[i] - P[i - 1]).length for i in range(len(P))]; total = sum(L)
        if total < 12 * r: continue
        m = max(20, min(56, int(total / (r * 1.6)))); pts, ws = [], []
        acc, i = 0.0, 0
        for k in range(m):
            want = total * k / m
            while i < len(P) - 1 and acc + L[(i + 1) % len(P)] < want: acc += L[(i + 1) % len(P)]; i += 1
            step = L[(i + 1) % len(P)] or 1e-6
            pts.append(P[i].lerp(P[(i + 1) % len(P)], min(1.0, (want - acc) / step))); ws.append(W[i])
        for _ in range(3): pts = [pts[k] * 0.5 + (pts[k - 1] + pts[(k + 1) % m]) * 0.25 for k in range(m)]
        c = sum(pts, V((0, 0, 0))) / m
        if skip_above is not None and c.z > skip_above: continue      # şort beli tişörtün altında: biye kumaştan taşmasın
        rings = []
        for k in range(m):
            t = (pts[(k + 1) % m] - pts[k - 1]).normalized(); u = (pts[k] - c); u = (u - t * u.dot(t)).normalized(); w = t.cross(u)
            ring = []
            for q in range(seg):
                a = 2 * math.pi * q / seg
                v = bm.verts.new(pts[k] + (u * math.cos(a) + w * math.sin(a)) * r); d = v[dl]
                for g, x in ws[k].items(): d[g] = x
                ring.append(v)
            rings.append(ring)
        for k in range(m):
            A, B = rings[k], rings[(k + 1) % m]
            for q in range(seg):
                f = bm.faces.new((A[q], A[(q + 1) % seg], B[(q + 1) % seg], B[q])); f.smooth = True; f.material_index = 1
    bm.normal_update()


def build(kind):
    me = body.data.copy()
    bm = bmesh.new(); bm.from_mesh(me)
    dl = bm.verts.layers.deform.active
    # baş (etek) ve karşı bölge
    delete_faces(bm, [f for f in bm.faces if face_cat(f, dl, "head") > 0.5 or face_cat(f, dl, "tail") > 0.10])
    if YENI: main_part(bm)
    if kind == "top":
        # yaka: boyun hizasında düz kesim (başın eteğinin altında kalır)
        cut(bm, list(bm.faces), V((0, 0, Z_NECK)), V((0, 0, 1)))
        delete_faces(bm, [f for f in bm.faces if f.calc_center_median().z > Z_NECK])
        for side in ("L", "R"):
            a0 = bone(("Left" if side == "L" else "Right") + "Arm")[0]
            hand = bone(("Left" if side == "L" else "Right") + "Hand")[0]
            fore = bone(("Left" if side == "L" else "Right") + "ForeArm")[0]
            d = (hand - a0).normalized()
            co = a0 + d * (SLEEVE * (fore - a0).length)          # kısa kol: üst kolun yarısı
            key = "arm" + side
            faces = [f for f in bm.faces if face_cat(f, dl, key) > 0.4]
            cut(bm, faces, co, d)
            delete_faces(bm, [f for f in bm.faces if face_cat(f, dl, key) > 0.4 and (f.calc_center_median() - co).dot(d) > 0])
        cut(bm, list(bm.faces), V((0, 0, Z_HEM)), V((0, 0, -1)))
        delete_faces(bm, [f for f in bm.faces if f.calc_center_median().z < Z_HEM])
    else:
        delete_faces(bm, [f for f in bm.faces if face_cat(f, dl, "armL") + face_cat(f, dl, "armR") > 0.4])
        cut(bm, list(bm.faces), V((0, 0, Z_TOP)), V((0, 0, 1)))
        delete_faces(bm, [f for f in bm.faces if f.calc_center_median().z > Z_TOP])
        # paça: iki bacakta aynı yükseklikte yatay kesim (Meshy iskeleti asimetrik: kemiğe dik kesim paçaları eğri yapıyordu)
        cut(bm, list(bm.faces), V((0, 0, Z_LEG)), V((0, 0, -1)))
        delete_faces(bm, [f for f in bm.faces if f.calc_center_median().z < Z_LEG])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    keep_big(bm)
    # kumaş: iç noktaları yumuşat (Meshy yüzey pürüzü); kenarlar kesim düzleminde kalır (düz etek, düz kol ağzı)
    inner = [v for v in bm.verts if not v.is_boundary]
    for _ in range(4):
        bmesh.ops.smooth_vert(bm, verts=inner, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()
    smooth_weights(bm, dl, int(os.environ.get("WEAR_SMOOTH", "9" if NAME.endswith("yavru") else "5")) if kind == "top" else 1)
    off = (0.0165 if kind == "top" else 0.0125 if LEGCUT else 0.0095) * H      # tişört bol, şort altında kalır
    # dışarı itme yönü: iç noktada yüzey normali; kenarda komşu iç noktaların normal ortalaması (kenar normali dağınık → tırtık)
    push = {}
    for v in bm.verts:
        if not v.is_boundary:
            push[v] = v.normal.copy()
    for v in bm.verts:
        if v.is_boundary:
            ns = [e.other_vert(v).normal for e in v.link_edges if not e.other_vert(v).is_boundary]
            n = sum(ns, V((0, 0, 0))) if ns else v.normal.copy()
            push[v] = n.normalized() if n.length > 1e-6 else v.normal.copy()
    for v in bm.verts:
        # şortun tişört altında kalan beli vücuda yapışık: koşarken tişörtün içinden taşmaz
        tuck = 0.3 if kind == "bottom" and v.co.z > Z_HEM - 0.01 * H else 1.0
        v.co += push[v] * off * tuck * (1.25 if v.is_boundary else 1.0)   # kenar biraz açık: kumaş gibi dursun
    # deri kumaşın üstüne çıkmasın (yumuşatma göbeği içeri çekiyordu): her nokta vücudun en az bir kumaş payı dışında
    from mathutils.bvhtree import BVHTree
    bb = bmesh.new(); bb.from_mesh(body.data); bdl = bb.verts.layers.deform.active
    bmesh.ops.delete(bb, geom=[f for f in bb.faces if face_cat(f, bdl, "head") > 0.5], context="FACES")
    if YENI: main_part(bb)
    bb.normal_update()
    tree = BVHTree.FromBMesh(bb); mat = body.matrix_world.to_scale()[0] or 1.0
    for v in bm.verts:
        tuck = v.co.z * mat > Z_HEM - 0.01 * H and kind == "bottom"
        need = off * (0.3 if tuck else 0.8) / mat
        hit = tree.find_nearest(v.co)
        if hit[0] is None: continue
        d = (v.co - hit[0]).dot(hit[1])
        if d < need and (v.co - hit[0]).length < 0.06 * H / mat: v.co += hit[1] * (need - d)
    bb.free()
    if YENI: sus_payi(bm, body, off / mat, 0.09 * H / mat)
    # kenar halkası boyunca hafif düzle (kesim tırtığı kalmasın)
    ring = [v for v in bm.verts if v.is_boundary]
    for _ in range(14):
        new = {}
        for v in ring:
            nb = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
            if len(nb) == 2:
                new[v] = v.co * 0.5 + (nb[0].co + nb[1].co) * 0.25
        for v, c in new.items():
            v.co = c
    hem(bm, dl, (0.0085 if kind == "top" else 0.0075) * H, skip_above=None if kind == "top" else (Z_TOP + Z_LEG) / 2)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new("base_" + ("top" if kind == "top" else "bottom"), me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = body.parent; ob.matrix_world = body.matrix_world.copy()
    for g in body.vertex_groups:
        if g.name not in ob.vertex_groups:
            ob.vertex_groups.new(name=g.name)
    sol = ob.modifiers.new("kalınlık", "SOLIDIFY")
    sol.thickness = off * 0.6; sol.offset = -1.0; sol.use_rim = True; sol.use_even_offset = False; sol.use_quality_normals = True
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier=sol.name)
    ob.select_set(False)
    mod = ob.modifiers.new("Armature", "ARMATURE"); mod.object = arm
    bpy.ops.object.select_all(action="DESELECT")
    if not SET: ob.data.materials.clear()
    print(kind, "köşe", len(ob.data.vertices), "yüz", len(ob.data.polygons))
    return ob


top = build("top")
bottom = build("bottom")

out = os.path.join(STAGE_DIR, NAME + "_wear.fbx")
if SET:
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "code3d"))
    import okti_sets
    okti_sets.dress(SET, arm, body, top, bottom, dict(H=H, neck=Z_NECK, hem=Z_HEM, waist=Z_TOP, leg=Z_LEG, crotch=Z_CROTCH, cx=_cx),
                    (NAME[7:] if NAME.startswith("pet_13_") else NAME), os.environ["WEAR_OUT"])
if not SET and (PREVIEW is None or os.environ.get("WEAR_EXPORT") == "1"):
    body_hidden = body
    bpy.ops.object.select_all(action="DESELECT")
    for o in (arm, top, bottom):
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, path_mode="RELATIVE", embed_textures=False,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             add_leaf_bones=False, bake_anim=False, object_types={"ARMATURE", "MESH"})
    print("YAZILDI", out, os.path.getsize(out))

if PREVIEW:
    # önizleme: dinlenme önden/yandan + yürüme, el sallama, dans kareleri (klip dosyalarından)
    sc = bpy.context.scene
    def mat(name, rgba, tex=None):
        m = bpy.data.materials.new(name); m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        if tex:
            t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(tex)
            m.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
            nt = tex.replace("_basecolor.png", "_normal.png")
            if nt != tex and os.path.exists(nt):
                u = m.node_tree.nodes.new("ShaderNodeTexImage"); u.image = bpy.data.images.load(nt); u.image.colorspace_settings.name = "Non-Color"
                k = m.node_tree.nodes.new("ShaderNodeNormalMap"); m.node_tree.links.new(u.outputs["Color"], k.inputs["Color"]); m.node_tree.links.new(k.outputs["Normal"], b.inputs["Normal"])
        else:
            b.inputs["Base Color"].default_value = rgba
        b.inputs["Roughness"].default_value = 0.6
        return m
    body.data.materials.clear(); body.data.materials.append(mat("skin", None, next(p for p in (os.path.join(STAGE_DIR, NAME + "_basecolor" + u) for u in (".jpg", ".png")) if os.path.exists(p))))
    body.hide_render = os.environ.get("WEAR_HIDE_BODY") == "1"   # yalnız giysiyi gör (boşluk denetimi)
    if SET:
        m = mat("set", None, os.path.join(os.environ["WEAR_OUT"], "skin_" + (NAME[7:] if NAME.startswith("pet_13_") else NAME) + "_basecolor.png"))
        top.data.materials.clear(); top.data.materials.append(m)      # iki parça okti_sets içinde birleşti
    else:
        top.data.materials.append(mat("top", (0.98, 0.76, 0.16, 1)))
        bottom.data.materials.append(mat("bottom", (1.0, 0.40, 0.33, 1)))
    if os.environ.get("WEAR_TUCK", "1") == "1":   # oyundaki World/BodyTuck'un aynısı: giysinin altında kalan deri içeri çekilir, kumaşı delmez
        from mathutils.kdtree import KDTree
        import numpy as np
        alt = bpy.data.objects.get("alt_ust"); gs = [alt, bottom] if alt else [top] if SET else [top, bottom]   # aksesuarın altı çekilmez
        G = [(body.matrix_world.inverted() @ o.matrix_world) @ v.co for o in gs for v in o.data.vertices]
        kd = KDTree(len(G)); [kd.insert(g, i) for i, g in enumerate(G)]; kd.balance(); k = 1 / body.matrix_world.to_scale().x; Hb = H * k
        me = body.data; cov = [False] * len(me.vertices)
        for v in me.vertices:
            for g, _, _ in kd.find_range(v.co + v.normal * 0.018 * Hb, 0.030 * Hb):
                w = g - v.co; a = w.dot(v.normal)
                if 0 < a and (w - v.normal * a).length < 0.020 * Hb: cov[v.index] = True; break
        nb = [[] for _ in cov]
        for e in me.edges: a, b2 = e.vertices; nb[a].append(b2); nb[b2].append(a)
        deep = [c and all(cov[j] for j in nb[i]) for i, c in enumerate(cov)]; deep2 = [c and all(deep[j] for j in nb[i]) for i, c in enumerate(deep)]
        nor = [v.normal.copy() for v in me.vertices]
        for v in me.vertices: v.co -= nor[v.index] * Hb * (0.022 if deep2[v.index] else 0.008 if deep[v.index] else 0)
        print("CEKILEN", sum(deep2), len(cov))
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam)
    cam.data.type = "ORTHO"; cam.data.ortho_scale = H * 1.15; sc.camera = cam
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = 16; sc.cycles.use_denoising = False
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.85, 0.9, 0.95, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sc.collection.objects.link(sun)
    sc.render.resolution_x = 360; sc.render.resolution_y = 480
    shots = [("rest", None, 0, 0), ("rest_yan", None, 0, 90), ("rest_arka", None, 0, 180)]
    for clip, fr in [tuple(x.split(":")) for x in os.environ.get("WEAR_SHOTS", "walk:6,walk:18,wave:20,happy:25,dance:30,dance:60,run:8,jump:15").split(",") if x]:
        fr = int(fr)
        if os.path.exists(os.path.join(STAGE_DIR, "%s@%s.fbx" % (NAME, clip))):
            shots.append((clip + "_%d" % fr, clip, fr, 20))
    actions = {}
    import glob
    out_files = []
    for label, clip, fr, yaw in shots:
        if clip and clip not in actions:
            before = set(bpy.data.objects); acts = set(bpy.data.actions)
            bpy.ops.import_scene.fbx(filepath=os.path.join(STAGE_DIR, "%s@%s.fbx" % (NAME, clip)))
            new = [a for a in bpy.data.actions if a not in acts]
            for o in [o for o in bpy.data.objects if o not in before]:
                bpy.data.objects.remove(o, do_unlink=True)
            actions[clip] = new[0] if new else None
        if arm.animation_data is None:
            arm.animation_data_create()
        arm.animation_data.action = actions.get(clip) if clip else None
        if not clip:
            for pb in arm.pose.bones:
                pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.rotation_euler = (0, 0, 0); pb.scale = (1, 1, 1)
        sc.frame_set(fr)
        r = math.radians(yaw)
        cam.location = (math.sin(r) * 6, -math.cos(r) * 6, H * 0.5); cam.rotation_euler = (math.radians(90), 0, r)
        f = PREVIEW.replace(".png", "_%s.png" % label)
        sc.render.filepath = f; bpy.ops.render.render(write_still=True); out_files.append(f)
    print("ONIZLEME", " ".join(out_files))
