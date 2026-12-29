# Yapıların oyun modeli hattı (24 Ekim 2026; kullanıcı: "haritadaki kulübe, sirk, mağaza, ev gibi bütün yapılar ayrıntılı ve ada
# hayatına uygun eskitmeli olsun"). Eski yol (kit.export_baked_fbx, assets_town.py ana bölümü): bütün yapı tek ağa birleşip 6–10 bin
# üçgene KÜRESEL sadeleşiyor, yalnız renk + AO pişiyordu → tahta damarı, çivi, yosun, kiremit kenarı, halat burgusu eriyordu; normal
# haritası yoktu. Tapınaktaki yol (v6/temple_game.py) genelleştirildi:
#   kaynak (high) = ayrıntılı taslak: assets_town / house_cottage yapıcıları + bld/<ad>.py eskitme eklemeleri (tam çözünürlük);
#   hedef (low)   = AYNI ağ; yalnız eğri/yoğun parçalar kendi içinde sadeleşir (decim tablosu), görünmeyen yüzler silinir,
#                   UV adaları önem katsayısıyla büyür (weights tablosu; aşağı bakan yüz ×0,45), adalar sıkı paketlenir;
#   pişirme       = v6/proxy_bake.export_proxy: renk × yumuşak AO + teğet uzayı normal haritası, ada kenarı taşırma (dikiş yok).
# Çıktı: <klasör>/<ad>.fbx, <ad>_basecolor.png, <ad>_normal.png (eksen/ölçek eski FBX ile aynı: -Z ileri, Y yukarı, dünya koordinatı).
# Oyuna: export_game.py (ASSETS: betik bld/<ad>.py). Önizleme: render_low() (yalnız oyun modeli + dokular, Cycles).
import os, sys, re, math
HERE = os.path.dirname(os.path.abspath(__file__))
for p in (os.path.join(HERE, '..'), os.path.join(HERE, '..', 'v6')):
    if p not in sys.path: sys.path.insert(0, p)
import bpy, bmesh
import proxy_bake as PB


def _key(name):
    return re.sub(r'\.\d+$', '', name)


def _lookup(table, name, default):
    k = _key(name)
    for pat, v in table:
        if re.search(pat, k): return v
    return default


# ---------------------------------------------------------------- yüzey bilgisi (25 Aralık 2026): her parça hangi malzeme, damarı ne yana
# Oyunda gerçek ahşap / kumaş / taş dokusu bu bilgiyle döşenir (Shaders/PofiMalzeme.hlsl; Pofi/Toon _Yapi). Sayılar oradakiyle aynı.
YOK = 10
SINIF = [(1, r'^(sitew|lumber|sitesign|hammer|cf_char|dw.*)$'), (7, r'^cf_st$'), (5, r'^(huskA|half2?_husk|calyx)$'), (9, r'^greennut$'),
         (3, r'^tmp_(.*roof.*_[mr]|.*_wm|wall_m)$'), (7, r'^tmp_(s[0-9]_m|pave_m|joint_m|wall_c.*|rock.*)$'), (2, r'^tmp_(?!f[bdpy][0-9])(.*_c?[cb]?m|.*_dm|brk_m)$'), (YOK, r'^tmp_'),
         (YOK, r'^(glass|dark ?glass|shell|star(fish|dot|gold)|fruit|tom_|jar|pin|heart|p_|fcenter|paw|cheek|nut|ban|palmleaf|lich|moss|lush|grass|leaf|stem|beanf|cab|rose|baseleaf|boxleaf|petal|fc|glow|lhlens|hedge|rust|buoy|bobber|paper|note|ink|crown|sun|egg|fish)'),
         (9, r'^(brass|gold|bell)'), (0, r'^(iron|nail|lhiron|anchor|metal|steel|ribm|hinge)'),
         (5, r'(straw|thatch|^hutin|rope|basket|wicker|twine|reed)'), (4, r'(awning|shirt|burlap|cloth|curtain|flag|sail|canvas|cushion|towel|sack|ribbon|bunting|fabric)'),
         (3, r'^(roof[0-9]|roofold|roofnew|roofw|brf|lhtower|lhroof|pot|tile|clay|plaster|chimney|cork|boardcork)'), (7, r'(stone|rock|lhstep|brick|gravel|pebble)'),
         (2, r'^(teal|trim|shoppaint|shoptop|lhdoor|lhshutter|lhrail|shopsign|sign(?!post|roof)|flowerbox|sb[0-9]|bedpost|hutdoor|paint)'),
         (1, r'(wood|deck|plank|log|pole|beam|pile|picket|board|bedw|^step|trellis|compw|barrel|crate|shopw|surf(w|floor|dark|sign)|hutend|endgrain|backw|bark|fender|trunk|oar|mast|frame|ladder|fence|lampw|signpost|signroof)')]


def sinif(ad):
    k = re.split(r'[.#]', ad)[0].lower()
    for no, pat in SINIF:
        if re.search(pat, k): return no
    return YOK


def yuzey_uv(c, me, sira):
    """'yapi' UV katmanı: x = tahtanın eni (metre) + 8 + 16·ton (0..15, parça parça değişen koyuluk); y = damar boyu + 32 + 64·malzeme."""
    import numpy as np
    if not me.vertices: return
    lay = me.uv_layers.get('yapi') or me.uv_layers.new(name='yapi'); lo, hi, _ = zip(*[(min(v.co[i] for v in me.vertices), max(v.co[i] for v in me.vertices), 0) for i in range(3)])
    sc = c.matrix_world.to_scale(); sz = [(hi[i] - lo[i]) * abs(sc[i]) for i in range(3)]; a = max(range(3), key=lambda i: sz[i]); mid = [(hi[i] + lo[i]) / 2 for i in range(3)]
    ton = (sira * 7 + sum(map(ord, c.name))) % 16; tur = [sinif(m.name) if m else YOK for m in me.materials] or [YOK]
    for p in me.polygons:
        n = [abs(p.normal[i]) / max(abs(sc[i]), 1e-6) for i in range(3)]; diger = [i for i in range(3) if i != a]
        if n[a] > max(n[diger[0]], n[diger[1]]) * 1.2: al, en = diger                      # tahtanın alnı: kesit
        else: al, en = a, min(diger, key=lambda i: n[i])
        k = tur[min(p.material_index, len(tur) - 1)]
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            x = max(-7.9, min(7.9, (co[en] - mid[en]) * abs(sc[en]))); y = max(-31.5, min(31.5, (co[al] - mid[al]) * abs(sc[al]) + (ton * .37) % 3))
            lay.data[li].uv = (x + 8 + 16 * ton, y + 32 + 64 * k)


def prepare():
    """Yapıcıdan sonra: eğriler ağa döner, 'grain' UV'si olmayan ağlara eklenir (assets_town malzemeleri ahşap damarını ondan okur)."""
    import kit
    kit.to_mesh_all()
    for o in bpy.context.scene.objects:
        if o.type == 'MESH' and 'grain' not in o.data.uv_layers: kit.grain_uv(o)
    return ayikla([o for o in bpy.context.scene.objects if o.type == 'MESH'])


# Yapının dibine işlenmiş iri çiçekler, çalılar ve kum lekesi (25 Aralık 2026): adanın gerçek bitkileri (World/Undergrowth) onların yerini aldı.
# Yalnız yerden çıkanlar kalkar; saksıdaki, penceredeki ve bahçe tarhındakiler durur. Eski sınır kutusu iki küçük üçgenle korunur (oyun boyu ondan ölçer).
_SINIR = []
EKSTRA = ()      # yapıya özel ayıklanacak parçalar (düzenli ifadeler)
YER_BITKISI = r'^(tufts?|lush|rosette|basebush|backbush|sprout)$'


def _kutu(o):
    P = [o.matrix_world @ v.co for v in o.data.vertices]
    return [min(p[i] for p in P) for i in range(3)], [max(p[i] for p in P) for i in range(3)]


def ayikla(objs):
    bpy.context.view_layer.update(); K = {o: _kutu(o) for o in objs if o.data.vertices}
    B = [k for o, k in K.items() if not re.search(r'_bk\b', re.sub(r'(\.\d+)+$', '', o.name))]      # yalnız pişen parçalar sınıra girmez
    _SINIR[:] = [[min(k[0][i] for k in B) for i in range(3)], [max(k[1][i] for k in B) for i in range(3)]]
    ad = lambda o: re.sub(r'(\.\d+)+$', '', o.name); sap = [(o, k) for o, k in K.items() if ad(o) == 'stem']; at = set()
    for o, (lo, hi) in K.items():
        a = ad(o)
        if re.match(YER_BITKISI, a) or (a == 'sand' and hi[2] < 0.10 and o.data.materials and o.data.materials[0].name.startswith('sand2')) or any(re.match(e, a) for e in EKSTRA): at.add(o)
        elif a == 'stem' and lo[2] < 0.05: at.add(o)
        elif a in ('fc', 'pet') and sap:
            c = [(lo[i] + hi[i]) / 2 for i in range(3)]
            s, k = min(sap, key=lambda e: min(sum((c[i] - (e[1][m][i] if i < 2 else e[1][1][2])) ** 2 for i in range(3)) for m in (0, 1)))
            if k[0][2] < 0.05: at.add(o)
    print('ayıklanan', len(at), '/', len(objs), flush=True)
    keep = [o for o in objs if o not in at]
    for o in at: bpy.data.objects.remove(o)
    return keep


def _sinir_isareti(L, H):
    if not _SINIR: return []
    v = []; e = 0.004
    for p, s in zip(_SINIR, (1, -1)): v += [tuple(p), (p[0] + s * e, p[1], p[2]), (p[0], p[1] + s * e, p[2])]
    me = bpy.data.meshes.new('sinir'); me.from_pydata(v, [], [(0, 1, 2), (3, 4, 5)]); me.uv_layers.new(name='UVMap'); o = bpy.data.objects.new('sinir', me); bpy.context.scene.collection.objects.link(o)
    return [o]


def build_low(high, decim=(), weights=(), down=0.45, default_weight=1.0):
    """Taslak nesnelerinden oyun hedefi (temple_game.build_low gibi): aynı ağ (değiştiriciler uygulanmış), decim'de eşleşen parçalar
    kendi içinde o oranda sadeleşir; her yüze UV katsayısı ('uvw'; aşağı bakan yüz × down); hepsi üçgen.
    decim / weights: [(düzenli ifade, değer), …] — nesne adına (sondaki .001 atılır) ilk eşleşen."""
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    col = bpy.context.scene.collection
    for o in high:
        if o.type != 'MESH': continue
        ratio = _lookup(decim, o.name, 1.0)
        if ratio < 1.0:
            d = o.modifiers.new('dec_low', 'DECIMATE'); d.ratio = ratio; d.use_collapse_triangulate = True
            dg.update()
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        if ratio < 1.0:
            o.modifiers.remove(o.modifiers['dec_low']); dg.update()
        if len(me.polygons) == 0:
            bpy.data.meshes.remove(me); continue
        c = bpy.data.objects.new(o.name + '_low', me); c.matrix_world = o.matrix_world.copy(); col.objects.link(c)
        w = _lookup(weights, o.name, default_weight)
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
        lay = bm.faces.layers.float.new('uvw'); bm.normal_update()
        mw3 = c.matrix_world.to_3x3()
        for f in bm.faces:
            nz = (mw3 @ f.normal).normalized().z if f.normal.length > 0 else 0.0
            f[lay] = w * (down if nz < -0.5 else 1.0)
        bm.to_mesh(me); bm.free(); yuzey_uv(c, me, len(out))
        out.append(c)
    return out


def tri_count(objs):
    dg = bpy.context.evaluated_depsgraph_get(); n = 0
    for o in objs:
        if o.type != 'MESH': continue
        me = o.evaluated_get(dg).to_mesh(); n += sum(len(p.vertices) - 2 for p in me.polygons); o.evaluated_get(dg).to_mesh_clear()
    return n


def bake(out_dir, name, high, decim=(), weights=(), tex=1024, budget=None, ao_dist=0.5, ao_strength=0.6, cage=0.03, ray=0.12, **kw):
    """high → oyun modeli. budget: üçgen üst sınırı (aşılırsa hedef bütünüyle o sınıra iner — son çare; önce decim tablosunu ayarla).
    Döner: üçgen sayısı."""
    os.makedirs(out_dir, exist_ok=True)
    tex = int(os.environ.get('POFI_TEX', '0') or 0) or tex
    low = build_low(high, decim, weights)
    kw.setdefault('extras', _sinir_isareti)
    tris = PB.export_proxy(os.path.join(out_dir, name), high, low, target=budget, size=tex, nsize=tex, cage=cage, ray=ray,
                           cull_hidden=True, uv_weight='uvw', dilate=16, ao_dist=ao_dist, ao_strength=ao_strength, **kw)
    print(name, 'üçgen', tris, flush=True)
    return tris


def render_low(fbx_noext, png, yaw=35.0, pitch=24.0, dist=None, size=(900, 700), target=None, lens=50):
    """Oyun modeli önizlemesi: FBX + _basecolor + _normal (oyundaki gibi tek doku), güneş + gök ışığı, Cycles (bu ortamda Workbench yok).
    dist None → sınır kutusuna göre. Tasarım denetimi ve önce/sonra kareleri için."""
    import kit
    from mathutils import Vector as V
    kit.reset()
    bpy.ops.import_scene.fbx(filepath=fbx_noext + '.fbx')
    obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    m = bpy.data.materials.new('game'); m.use_nodes = True; nt = m.node_tree; bsdf = nt.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = 0.8
    tc = nt.nodes.new('ShaderNodeTexImage'); tc.image = bpy.data.images.load(fbx_noext + '_basecolor.png')
    nt.links.new(tc.outputs['Color'], bsdf.inputs['Base Color'])
    if os.path.exists(fbx_noext + '_normal.png'):
        tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = bpy.data.images.load(fbx_noext + '_normal.png'); tn.image.colorspace_settings.name = 'Non-Color'
        nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tn.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    for o in obs:
        o.data.materials.clear(); o.data.materials.append(m)
    lo = V((1e9,) * 3); hi = V((-1e9,) * 3)
    for o in obs:
        for c in o.bound_box:
            w = o.matrix_world @ V(c); lo = V(map(min, lo, w)); hi = V(map(max, hi, w))
    ctr = target or (lo + hi) / 2
    r = (hi - lo).length * 0.5
    d = dist or r * 2.6
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 48
    sc.render.resolution_x, sc.render.resolution_y = size; sc.render.film_transparent = False
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True; bg = sc.world.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (0.62, 0.78, 0.95, 1); bg.inputs['Strength'].default_value = 0.9
    sun = bpy.data.lights.new('sun', 'SUN'); sun.energy = 3.2; sun.angle = math.radians(4)
    so = bpy.data.objects.new('sun', sun); sc.collection.objects.link(so); so.rotation_euler = (math.radians(50), 0, math.radians(yaw + 40))
    cam = bpy.data.cameras.new('cam'); cam.lens = lens
    co = bpy.data.objects.new('cam', cam); sc.collection.objects.link(co); sc.camera = co
    yr, pr = math.radians(yaw), math.radians(pitch)
    co.location = ctr + V((math.sin(yr) * math.cos(pr) * d, -math.cos(yr) * math.cos(pr) * d, math.sin(pr) * d))
    co.rotation_euler = (ctr - co.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = png
    bpy.ops.render.render(write_still=True)
