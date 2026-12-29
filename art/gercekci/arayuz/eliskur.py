"""El işi (World/Craft) örgüleri Blender'a alır, yüzey türüne göre gerçek malzeme verir (26 Aralık 2026).
dotnet run --project tools/esya-bak -- <klasör> HomeCraft.Build:home_tent …   sonra   from eliskur import eliskur; eliskur('<klasör>/home_tent.esya')
Tek başına: bl.sh arayuz/eliskur.py <çıktı> [ad…] (ESYA=<klasör>)"""
import sys, os, struct; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim2 import *
import bmesh
def oku(yol):
    b = open(yol, 'rb').read(); n, = struct.unpack_from('<i', b, 0); k = 4; L = []
    for _ in range(n): v, t, iki = struct.unpack_from('<iii', b, k); k += 12; V = np.frombuffer(b, '<f4', v * 14, k).reshape(v, 14); k += v * 56; T = np.frombuffer(b, '<i4', t * 3, k).reshape(t, 3); k += t * 12; L.append((V, T, iki))
    return L
TUR = {0: 'boya', 1: 'siva', 2: 'ahsap', 3: 'toprak', 4: 'orgu', 6: 'kumas', 8: 'tas', 10: 'cila'}
def elmalzeme(tur, metal=0):
    def f(a):
        def oz(ad, c=0): d = a.n.nodes.new('ShaderNodeAttribute'); d.attribute_name = ad; return d.outputs[c]
        r, uv = oz('renk'), oz('uvm', 1); u, v = a('SeparateXYZ', 0, i0=uv), a('SeparateXYZ', 1, i0=uv); g, isi = a('SeparateXYZ', 0, i0=oz('ek', 1)), a('SeparateXYZ', 1, i0=oz('ek', 1)); koyu = a.kar(.62, r, '0a0604', 'MIX'); sac = lambda olc: a('VectorMath', 0, i0=uv, i1=(*olc, 1.), operation='MULTIPLY'); kir = a.ramp(a.oyuk(.09), (.25, .75), (.85, 0.)); P_ = dict(Roughness=.5)
        if tur == 'ahsap':
            d = a.gur(1., 7, .68, sac((46., 3.2)), .6); dl = a.gur(1., 4, .6, sac((13., 1.1)), 1.8); h = a.mat('ADD', a.mat('MULTIPLY', d, .6), a.mat('MULTIPLY', dl, .4)); c = a.kar(a.ramp(h, (.30, 1.), (.52, 0.)), r, koyu); c = a.kar(a.mat('MULTIPLY', a.ramp(h, (.52, 0.), (.72, .55)), 1.), c, a.kar(.45, r, 'fff0d4')); c = a.kar(a.ramp(a.sivri(), (.52, 0.), (.60, .45)), c, a.kar(.55, r, 'fff2dc')); P_ = dict(Roughness=.46, Coat_Weight=.30, Coat_Roughness=.22, Normal=a.kab(h, .55, .010))
        elif tur == 'orgu':
            F_ = 52.; q = a.mat('MULTIPLY', a.mat('ADD', u, v), F_ * math.pi); w = a.mat('MULTIPLY', a.mat('SUBTRACT', u, v), F_ * math.pi * .5); h = a.mat('MULTIPLY', a.mat('ABSOLUTE', a.mat('SINE', q)), a.mat('MULTIPLY_ADD', a.mat('ABSOLUTE', a.mat('COSINE', w)), .35, .65)); lif = a.gur(1., 5, .7, sac((160., 160.))); c = a.kar(a.ramp(h, (.05, .85), (.55, 0.)), a.kar(a.ramp(lif, (.35, .45), (.65, 0.)), r, koyu), koyu); c = a.kar(a.ramp(h, (.70, 0.), (1., .35)), c, a.kar(.6, r, 'fff4dc')); P_ = dict(Roughness=.72, Sheen_Weight=.15, Normal=a.kab(a.mat('ADD', h, a.mat('MULTIPLY', lif, .25)), .75, .012))
        elif tur == 'kumas':
            tl = a.mat('ADD', a.mat('ABSOLUTE', a.mat('SINE', a.mat('MULTIPLY', u, 900.))), a.mat('ABSOLUTE', a.mat('SINE', a.mat('MULTIPLY', v, 900.)))); kv = a.gur(1., 4, .55, sac((7., 2.4)), .6); c = a.kar(a.ramp(kv, (.30, .45), (.58, 0.)), r, koyu); c = a.kar(a.ramp(kv, (.55, 0.), (.8, .28)), c, a.kar(.6, r, 'ffffff')); P_ = dict(Roughness=.82, Sheen_Weight=.55, Sheen_Roughness=.4, Subsurface_Weight=.12, Subsurface_Scale=.03, Normal=a.kab(kv, .45, .03, a.kab(tl, .22, .002)))
        elif tur in ('tas', 'siva', 'toprak'):
            h = a.gur(9, 8, .72); c = a.kar(a.ramp(h, (.32, .75), (.55, 0.)), r, koyu); c = a.kar(a.ramp(h, (.55, 0.), (.75, .5)), c, a.kar(.55, r, 'fff8ea')); P_ = dict(Roughness=.88, Normal=a.kab(h, .7 if tur == 'tas' else .35, .03))
        elif tur == 'cila': c = a.kar(a.ramp(a.gur(7, 5), (.3, .20), (.6, 0.)), r, koyu); P_ = dict(Roughness=.20 if metal else .12, Metallic=.9 if metal else 0., Coat_Weight=.3 if metal else 1., Coat_Roughness=.03, Normal=a.kab(a.gur(6, 4), .06, .02))
        else: h = a.gur(1., 6, .65, sac((30., 5.))); c = a.kar(a.ramp(h, (.30, .22), (.5, 0.)), r, koyu); c = a.kar(a.ramp(a.sivri(), (.54, 0.), (.63, .35)), c, a.kar(.6, r, 'ffffff')); P_ = dict(Roughness=.36, Coat_Weight=.55, Coat_Roughness=.12, Normal=a.kab(h, .16, .006))
        c = a.kar(kir, c, a.kar(.5, r, '0a0604')); return dict(Base_Color=c, Emission_Color=r, Emission_Strength=isi, **P_)
    return M('el_' + tur + str(metal), f)
def eliskur(yol, yum=2, sec=None, zar=()):
    """esya dosyası → türüne göre malzemeli, yuvarlatılmış tek nesne; zar: saydam cama çevrilecek (tür, en az açıklık) yok"""
    L = oku(yol); say = 0; V, T, K = [], [], []
    for v, t, iki in L: V.append(v); T.append(t + say); K.append(np.full(len(t), iki)); say += len(v)
    V, T = np.concatenate(V), np.concatenate(T); me = bpy.data.meshes.new('esya'); me.from_pydata(V[:, :3].tolist(), [], T.tolist()); lo = T.reshape(-1); at = me.attributes
    r = at.new('renk', 'FLOAT_COLOR', 'CORNER'); r.data.foreach_set('color', np.c_[V[lo, 10:13], np.ones(len(lo))].astype(np.float32).reshape(-1)); q = at.new('uvm', 'FLOAT_VECTOR', 'CORNER'); q.data.foreach_set('vector', np.c_[V[lo, 6:8], np.zeros(len(lo))].astype(np.float32).reshape(-1)); q = at.new('ek', 'FLOAT_VECTOR', 'CORNER'); q.data.foreach_set('vector', np.c_[V[lo, 8:10], np.zeros(len(lo))].astype(np.float32).reshape(-1))
    tur = np.round(V[T[:, 0], 13] * 10).astype(int); c = V[T[:, 0], 10:13]; mt = (tur == 10) & (c[:, 0] > c[:, 2] * 7.) & (c[:, 0] < .75) & (c[:, 1] > c[:, 0] * .30) & (c[:, 1] < c[:, 0] * .80); an = tur * 2 + mt; o = bpy.data.objects.new('esya', me); bpy.context.scene.collection.objects.link(o); tb = sorted(set(an.tolist()))
    for k in tb: me.materials.append(elmalzeme(TUR.get(k // 2, 'boya'), k % 2))
    me.polygons.foreach_set('material_index', np.array([tb.index(k) for k in an.tolist()], np.int32)); me.update()
    g = bmesh.new(); g.from_mesh(me); bmesh.ops.remove_doubles(g, verts=g.verts, dist=2e-4); bmesh.ops.recalc_face_normals(g, faces=g.faces); bmesh.ops.join_triangles(g, faces=g.faces, cmp_seam=False, cmp_sharp=False, cmp_uvs=False, cmp_vcols=False, cmp_materials=True, angle_face_threshold=.35, angle_shape_threshold=.9); cl = g.edges.layers.float.get('crease_edge') or g.edges.layers.float.new('crease_edge')
    for e in g.edges:
        a_ = math.degrees(e.calc_face_angle(3.2)) if len(e.link_faces) == 2 else 180.; e[cl] = 1. if a_ > 58 else max(0., (a_ - 34) / 24); e.smooth = a_ < 58
    for f in g.faces: f.smooth = True
    g.to_mesh(me); g.free()
    if yum: s = o.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = yum; s.boundary_smooth = 'PRESERVE_CORNERS'
    return o
if __name__ == '__main__':
    E_ = os.environ.get('ESYA', ''); AYAR = dict(home_rug=(0, .9), home_bed=(-30, .40), decor_sandcastle=(-20, .40), home_aquarium=(-22, .14), decor_umbrella=(-20, .16), decor_lanterns=(-18, .10), decor_ship=(-32, .16), home_telescope=(-30, .16), Boat=(-35, .35), Yacht=(-35, .15))
    def yap(i): d, y = AYAR.get(i, (-25, .20)); o = eliskur(f'{E_}/{i}.esya'); o.rotation_euler = (0, 0, math.radians(d)); return dict(yuks=y)
    cal({y[:-5]: (lambda i=y[:-5]: yap(i)) for y in sorted(os.listdir(E_)) if y.endswith('.esya')})
