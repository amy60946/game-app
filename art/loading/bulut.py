# Hacimli bulut levhaları (gerçek hacim saçılması, saydam PNG). Sahneler bunları gökyüzüne kendinden ışıklı levha olarak asar:
# bulut sahne çekimini yavaşlatmaz, her sahne kendi ışık yönünü seçer.
#   <bpy python> -I art/loading/bulut.py -- <klasör/ad.png> tohum=3 gun=gunduz|batim|gece azim=-60 elev=40 boy=1.0 [ornek=96] [olcek=1]
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
from ortak import _co

def bank_mesh(name, size, seed, tall, towers=5, width=1.0):
    """Yığma bulut gövdesi: yayvan taban, ortada yükselen kuleler, yüzeyde üç kademe karnabahar yumrusu (küre birleşimi → voksel ağ)."""
    R = random.Random(seed); S = []; body = []
    for t in range(towers):
        u = (t + 0.5) / towers * 2 - 1; x0 = u * size * 0.42 * width + R.uniform(-0.05, 0.05) * size
        ht = size * tall * (0.42 - 0.3 * abs(u) ** 1.2) * R.uniform(0.7, 1.15); y0 = R.uniform(-0.1, 0.1) * size; n = 3 + int(5 * ht / size)
        for k in range(n):
            f = k / max(1, n - 1); r = size * (0.15 - 0.055 * f) * R.uniform(0.85, 1.15)
            c = V((x0 + R.gauss(0, 0.03) * size, y0 + R.gauss(0, 0.03) * size, r * 0.45 + ht * f)); body.append((c, r)); S.append((c, r))
    for n, f, keep in ((50 + towers * 8, (0.35, 0.6), 1.0), (150 + towers * 24, (0.2, 0.36), 0.7), (350 + towers * 50, (0.12, 0.24), 0)):
        nb = []
        for i in range(n):
            c, r = R.choice(body); d = V((R.gauss(0, 1), R.gauss(0, 0.9), R.gauss(0.35, 0.8))).normalized(); rr = r * R.uniform(*f); q = c + d * (r - rr * 0.35)
            if q.z < rr * 0.1: continue
            S.append((q, rr)); nb.append((q, rr))
        body += nb[:int(len(nb) * keep)]
    ico = K._ico(3); F = K._ICO_F[3]; vs, fs = [], []
    for i, (c, r) in enumerate(S): vs.append(ico * r + np.array(c, np.float32)); fs.append(F + i * len(ico))
    a = np.concatenate(vs).astype(np.float32); z0 = size * 0.03; low = a[:, 2] < z0; a[low, 2] = z0 + (a[low, 2] - z0) * 0.2
    f = np.concatenate(fs).astype(np.int32); me = bpy.data.meshes.new(name); me.vertices.add(len(a)); me.vertices.foreach_set('co', a.ravel())
    me.loops.add(f.size); me.loops.foreach_set('vertex_index', f.ravel()); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.arange(0, f.size, 3, dtype=np.int32)); me.update(calc_edges=True)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    md = o.modifiers.new('r', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = size * 0.0065
    bpy.context.view_layer.update(); m2 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = m2
    log('bulut ağı', len(m2.vertices)); return o

def cloud_volume(name, size, seed, tall, loc=(0, 0, 0), dens=0.5, erode=0.55, voxel=260, towers=5, width=1.0):
    src = bank_mesh(name + '_m', size, seed, tall, towers, width); src.hide_render = True; src.location = loc
    vol = bpy.data.volumes.new(name); o = bpy.data.objects.new(name, vol); bpy.context.scene.collection.objects.link(o); o.location = loc
    md = o.modifiers.new('m2v', 'MESH_TO_VOLUME'); md.object = src; md.density = 1.0; md.resolution_mode = 'VOXEL_AMOUNT'; md.voxel_amount = voxel; md.interior_band_width = size * 0.05
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = CSG(nt)
    out = nt.nodes.new('ShaderNodeOutputMaterial'); pv = nt.nodes.new('ShaderNodeVolumePrincipled')
    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'density'
    p = g.obj(); k = 1.0 / size
    n1 = g.noise(p, 9 * k, 5, 0.58); n2 = g.noise(p, 34 * k, 4, 0.6)
    er = g.math('ADD', g.math('MULTIPLY', g.math('SUBTRACT', n1, 0.38), 1.6 * erode), g.math('MULTIPLY', g.math('SUBTRACT', n2, 0.4), 0.7 * erode))
    d = g.rng(g.math('SUBTRACT', at.outputs['Fac'], g.math('MAXIMUM', er, 0.0)), 0.02, 0.35)
    nt.links.new(g.math('MULTIPLY', d, dens * 60 / size), pv.inputs['Density'])
    pv.inputs['Density Attribute'].default_value = ''; pv.inputs['Color'].default_value = (0.985, 0.985, 0.99, 1); pv.inputs['Anisotropy'].default_value = 0.35
    nt.links.new(pv.outputs[0], out.inputs['Volume']); vol.materials.append(m)
    return o

class CSG(G):
    def __init__(self, nt): self.nt = nt; self.n = nt.nodes; self.l = nt.links; self.b = None

if __name__ == '__main__':
    sc = scene(int(opt('en', 1400)), int(opt('boyp', 800)), view='Standard', look='None'); c = sc.cycles
    c.volume_bounces = int(opt('sicrama', 14)); c.max_bounces = 16; c.volume_step_rate = opt('adim', 1.0); c.volume_max_steps = 512; c.sample_clamp_indirect = 0
    sc.render.film_transparent = True
    gun = OPT.get('gun', 'gunduz'); size = 60.0; seed = int(opt('tohum', 3)); R = random.Random(seed)
    # ışık: güneş + gök dolgusu (dünya yalnız ışık verir, film saydam)
    pal = {'gunduz': ('#fff3dc', 5.2, '#8fc4f5', 0.75, 38), 'batim': ('#ffb072', 5.0, '#8a7fc4', 0.55, 12), 'aksam': ('#ffb47e', 7.0, '#c59be0', 0.95, 10), 'gece': ('#cfe0ff', 1.6, '#24408a', 0.35, 40)}[gun]
    sun(opt('elev', float(pal[4])), opt('azim', -140.0), pal[1], 0.6, pal[0])
    w, nt, N, L = world_nodes(); b = N.new('ShaderNodeBackground'); b.inputs[0].default_value = C(pal[2]); b.inputs[1].default_value = pal[3]
    o = N.new('ShaderNodeOutputWorld'); L.new(b.outputs[0], o.inputs[0])
    n = int(opt('adet', 1)); tall = opt('boy', 1.0)
    for i in range(n):
        s = size * (1.0 if i == 0 else R.uniform(0.35, 0.6)); x = 0 if i == 0 else R.choice((-1, 1)) * R.uniform(0.5, 0.9) * size
        cloud_volume('bulut%d' % i, s, seed + i * 7, tall * (1 if i == 0 else 0.8), (x, 0 if i == 0 else R.uniform(-8, 8), 0), dens=opt('yog', 1.6), erode=opt('asin', 0.4), towers=int(opt('kule', 5)) if i == 0 else 3, width=opt('gen', 1.0) if i == 0 else 0.8)
    dist = opt('uzak', 150.0); camera((0, -dist, 4), (0, 0, 14 * tall + opt('kay', 0.0)), opt('lens', 60.0))
    sc.render.image_settings.color_mode = 'RGBA'
    s = sc.render.image_settings; s.file_format = 'PNG'; s.color_mode = 'RGBA'; s.color_depth = '16'; sc.render.filepath = OUT; os.makedirs(os.path.dirname(OUT), exist_ok=True)
    log('çekim'); bpy.ops.render.render(write_still=True); log('bitti', OUT)
