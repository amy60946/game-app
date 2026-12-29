"""Arkadaş portreleri: oyundaki modelden 512 px, saydam zemin → Resources/Portraits/pet_13..17.png
python art/arkadas/portre.py [pet_14 ...]   (bpy)"""
import sys, os, json, numpy as np
sys.path.insert(0, 'art/code3d/space_wear')
import space_preview as P, bpy
from mathutils import Vector as V
P.flatten = lambda p: None
# ad: (beden, bakış açısı, kadraj ortası z/H, kadraj boyu/H, yüz biçimleri)
K = {'pet_13': ('yavru', 12, .665, .92), 'pet_14': ('pet_14', 12, .70, .86), 'pet_15': ('pet_15', 14, .80, .57), 'pet_16': ('pet_16', 12, .72, .90), 'pet_17': ('pet_17', 18, .71, .72)}
YUZ = {'awG': .35}      # göz kapağı biçimleri yarım değerde gözü keser: portrede yalnız ağız
def gercek(o, n):
    """gerçekçi arkadaş (gercek.py): pul kabartması ve ıslak göz de portrede görünür"""
    P_ = f'Assets/_Pofi/Resources/Pets/{n}/{n}'; m = bpy.data.materials.new('gercek'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; uv = [N.new('ShaderNodeUVMap') for _ in (0, 1)]
    for u, l in zip(uv, o.data.uv_layers): u.uv_map = l.name
    t, k = N.new('ShaderNodeTexImage'), N.new('ShaderNodeTexImage'); t.image, k.image = bpy.data.images.load(os.path.abspath(P_ + '_basecolor.jpg')), bpy.data.images.load(os.path.abspath(P_ + '_normal.png')); k.image.colorspace_settings.name = 'Non-Color'; nm = N.new('ShaderNodeNormalMap'); nm.uv_map = o.data.uv_layers[0].name
    [L.new(uv[0].outputs[0], q.inputs[0]) for q in (t, k)]; L.new(t.outputs[0], b.inputs['Base Color']); L.new(k.outputs[0], nm.inputs[1]); L.new(nm.outputs[0], b.inputs['Normal']); x = N.new('ShaderNodeSeparateXYZ'); r = N.new('ShaderNodeMapRange'); L.new(uv[1].outputs[0], x.inputs[0]); L.new(x.outputs[0], r.inputs[0]); r.inputs[3].default_value, r.inputs[4].default_value = .48, .04; L.new(r.outputs[0], b.inputs['Roughness'])
    b.inputs['Subsurface Weight'].default_value = .12; b.inputs['Subsurface Radius'].default_value = (.03, .012, .006); o.data.materials.clear(); o.data.materials.append(m)
def islak(o, n):
    """yeni yüzeyli arkadaşlar (kurk.py): renk dokusunun A'sı parlaklık (1 göz, 0,6 ağız, 0,4 burun); Okti'de ıslak deri"""
    P_ = os.path.abspath(f'Assets/_Pofi/Resources/Pets/{n}/{n}'); m = bpy.data.materials.new('islak'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; uv = N.new('ShaderNodeUVMap'); uv.uv_map = o.data.uv_layers[0].name
    t, k = N.new('ShaderNodeTexImage'), N.new('ShaderNodeTexImage'); t.image, k.image = bpy.data.images.load(P_ + '_basecolor.png'), bpy.data.images.load(P_ + '_normal.png'); t.image.alpha_mode = 'CHANNEL_PACKED'; k.image.colorspace_settings.name = 'Non-Color'; nm = N.new('ShaderNodeNormalMap'); nm.uv_map = o.data.uv_layers[0].name
    [L.new(uv.outputs[0], q.inputs[0]) for q in (t, k)]; L.new(t.outputs[0], b.inputs['Base Color']); L.new(k.outputs[0], nm.inputs[1]); L.new(nm.outputs[0], b.inputs['Normal']); nm.inputs[0].default_value = .45 if 'pet_13' in n else 1; r = N.new('ShaderNodeMapRange'); L.new(t.outputs[1], r.inputs[0]); r.inputs[3].default_value, r.inputs[4].default_value = (.50 if 'pet_13' in n else .62), .05; L.new(r.outputs[0], b.inputs['Roughness'])
    b.inputs['Subsurface Weight'].default_value = .16 if 'pet_13' in n else .05; b.inputs['Subsurface Radius'].default_value = (.03, .014, .010); o.data.materials.clear(); o.data.materials.append(m)
def tuy(o, n, H, say=230000):
    """oyundaki kürk haritasından (_kurk.png: RG yatış yönü, B boy / 0,05, A öbek) gerçek kıl telleri"""
    from PIL import Image
    oku = lambda f: np.asarray(Image.open(f'Assets/_Pofi/Resources/Pets/{n}/{n}_{f}.png').convert('RGBA'), np.float32)[::-1] / 255; kr, rk = oku('kurk'), oku('basecolor'); dg = bpy.context.evaluated_depsgraph_get(); ev = o.evaluated_get(dg); me = ev.to_mesh(); me.calc_loop_triangles(); T = me.loop_triangles; M = np.array(o.matrix_world)
    v = np.array([x.co for x in me.vertices]) @ M[:3, :3].T + M[:3, 3]; nv = np.array([x.normal for x in me.vertices]) @ np.linalg.inv(M[:3, :3]); nv /= np.linalg.norm(nv, axis=1)[:, None]; f = np.array([t.vertices for t in T]); lp = np.array([t.loops for t in T]); uv = np.zeros(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)[lp]
    al = lambda I, u: I[np.clip((u[:, 1] % 1 * I.shape[0]).astype(int), 0, I.shape[0] - 1), np.clip((u[:, 0] % 1 * I.shape[1]).astype(int), 0, I.shape[1] - 1)]
    e1, e2 = v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]; ag = np.linalg.norm(np.cross(e1, e2), axis=1) * (al(kr, uv.mean(1))[:, 2] > .03); d1, d2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]; de = d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]; de = np.where(np.abs(de) < 1e-12, 1e-12, de)[:, None]; tu = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / de; tv = (e2 * d1[:, :1] - e1 * d2[:, :1]) / de
    rg = np.random.default_rng(4); i = rg.choice(len(f), say, p=ag / ag.sum()); a, b = rg.random(say), rg.random(say); a, b = np.where(a + b > 1, 1 - a, a), np.where(a + b > 1, 1 - b, b); w = np.stack([1 - a - b, a, b], 1)[:, :, None]; p = (v[f[i]] * w).sum(1); q = (nv[f[i]] * w).sum(1); q /= np.linalg.norm(q, axis=1)[:, None]; u = (uv[i] * w).sum(1); K_, R_ = al(kr, u), al(rk, u)
    bir = lambda x: x / (np.linalg.norm(x, axis=1)[:, None] + 1e-9); X = bir(tu[i] - q * (tu[i] * q).sum(1)[:, None]); Y = np.cross(q, X); Y *= np.sign((Y * tv[i]).sum(1))[:, None]; yat = X * (K_[:, :1] * 2 - 1) + Y * (K_[:, 1:2] * 2 - 1); boy = K_[:, 2] * .026 * H / 1.75 * 1.75 * (.7 + .5 * rg.random(say)) * (.8 + .4 * K_[:, 3]); tamam = boy > .0016 * H; p, q, yat, boy, R_ = p[tamam], q[tamam], yat[tamam], boy[tamam], R_[tamam]; s = len(p); sap = rg.normal(size=(s, 3)) * .16
    c = bpy.data.hair_curves.new('tuy'); c.add_curves([5] * s); t = np.linspace(0, 1, 5)[None, :, None]; yer = p[:, None] - q[:, None] * .0015 * H + boy[:, None, None] * (q[:, None] * (.62 * t - .22 * t * t) + (yat + sap)[:, None] * (.35 * t + .65 * t * t)); c.position_data.foreach_set('vector', yer.astype(np.float32).ravel()); kal = c.attributes.new('radius', 'FLOAT', 'POINT'); kal.data.foreach_set('value', (np.tile([1, .9, .7, .42, .08], s) * .00115 * H).astype(np.float32))
    ren = np.where(R_[:, :3] <= .04045, R_[:, :3] / 12.92, ((R_[:, :3] + .055) / 1.055) ** 2.4) * (.82 + .36 * rg.random((s, 1))); at = c.attributes.new('renk', 'FLOAT_COLOR', 'CURVE'); at.data.foreach_set('color', np.c_[ren, np.ones(s)].astype(np.float32).ravel()); m = bpy.data.materials.new('kil'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); y = N.new('ShaderNodeOutputMaterial'); h = N.new('ShaderNodeBsdfPrincipled'); g = N.new('ShaderNodeAttribute'); g.attribute_name = 'renk'
    L.new(g.outputs[0], h.inputs['Base Color']); h.inputs['Roughness'].default_value = .55; h.inputs['Sheen Weight'].default_value = .25; h.inputs['Transmission Weight'].default_value = 0; L.new(h.outputs[0], y.inputs[0]); c.materials.append(m); k = bpy.data.objects.new('tuy', c); bpy.context.scene.collection.objects.link(k); ev.to_mesh_clear(); print(n, 'tel', s)
if __name__ == '__main__':
  for ad in (sys.argv[1:] or K):
      st, yaw, z, boy = K[ad]; B = P.stage_scene(st); sc = bpy.context.scene; P.setup(sc, (512, 512)); sc.cycles.samples = 48
      n = 'pet_13_' + st if ad == 'pet_13' else ad; yz = json.load(open(f'Assets/_Pofi/Resources/Pets/{n}/{n}_yuz.json')); ger = yz.get('gercek')
      yeni = not ger and os.path.exists(f'Assets/_Pofi/Resources/Pets/{n}/{n}_basecolor.png'); sc.render.film_transparent = True
      if ger: gercek(B.body, n)
      elif yeni: islak(B.body, n)
      sk = B.body.data.shape_keys
      for k, v in (dict(agY=.6, ahA=.35) if ger else YUZ).items():
          if sk and k in sk.key_blocks: sk.key_blocks[k].value = v
      H = B.H; bpy.context.view_layer.update()
      if yeni and os.path.exists(f'Assets/_Pofi/Resources/Pets/{n}/{n}_kurk.png'): tuy(B.body, n, H)
      c = V((0, 0, H * z)); P.lights(sc, V((0, 0, H * .55)), H)
      P.shoot(sc, os.path.abspath(f'Assets/_Pofi/Resources/Portraits/{ad}.png'), c, H * boy, yaw, pitch=3, lens=75, fill=1.0)
