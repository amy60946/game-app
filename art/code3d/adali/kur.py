"""Adalı modelini kurar: parçalar (yüksek ayrıntı) → sade ağ + tek doku (renk × gölge + normal) → iskelet + ağız biçimleri → FBX.
Pişirme numpy ile yapılır (ekran kartı gerekmez): her doku noktası, aynı parçanın en yakın yüksek ayrıntılı noktasından okunur;
iç içe geçen parçalar birbirinin rengini almaz. Parça = isim, kemik, yüksek ağ, oyun ağı."""
import math, os, time, numpy as np, bpy
from mathutils import Vector
from scipy.spatial import cKDTree
from scipy.ndimage import distance_transform_edt
from PIL import Image
from alan import *

T0 = time.time()


def log(*a): print(f'{time.time() - T0:6.1f}', *a, flush=True)


def bmesh_(name, v, f):
    me = bpy.data.meshes.new(name); v = np.asarray(v, np.float32); f = np.asarray(f, np.int32); k = len(f); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); me.loops.add(k * 3); me.loops.foreach_set('vertex_index', f.ravel())
    me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype=np.int32)); me.polygons.foreach_set('loop_total', np.full(k, 3, np.int32)); me.polygons.foreach_set('use_smooth', np.ones(k, bool)); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def arrays(o):
    me = o.data; v = np.zeros(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.zeros(len(me.polygons) * 3, np.int32); me.loops.foreach_get('vertex_index', f); return v.reshape(-1, 3).astype(float), f.reshape(-1, 3)


def only(*os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active = os_[-1]


class Model:
    def __init__(s, name, top):
        s.name, s.top, s.P, s.B = name, top, [], {}; bpy.ops.wm.read_factory_settings(use_empty=True)

    def bone(s, name, at, parent='body'): s.B[name] = (A(at, float), parent if s.B else None)

    def sdf(s, name, bone, F, color, tris, disp=None, w=1., mirror=False, weights=None, shade=True, soft=.8, step=None):
        """Yontulan parça. color(v, n) → renk; disp(v, n) → yüzeyden çıkma (m); weights(v) → {kemik: ağırlık}."""
        F0 = F; F = Field.__new__(Field); F.lo, F.h, F.n, F.d = F0.lo, F0.h, F0.n, F0.d.copy(); F.soft(soft); v, f = F.mesh(); n = F.grad(v); v0 = v
        if disp is not None: v = v + n * disp(v, n)[:, None]; n = normals(v, f)
        c = np.clip(color(v0, n) * np.ones((len(v), 3)), 0, 1); step = step or (2 if len(f) > 60000 else 1); lv, lf = F.mesh(step); o = bmesh_(name, lv, lf); only(o)
        if len(lf) > tris: m = o.modifiers.new('d', 'DECIMATE'); m.ratio = tris / len(lf); bpy.ops.object.modifier_apply(modifier='d')
        lv, lf = arrays(o); E = np.vstack([lf[:, [0, 1]], lf[:, [1, 2]], lf[:, [2, 0]]]); deg = np.maximum(np.bincount(E[:, 0], minlength=len(lv)), 1)[:, None]
        for it in range(5):
            if it < 3: q = np.zeros_like(lv); np.add.at(q, E[:, 0], lv[E[:, 1]]); lv = lv + .35 * (q / deg - lv)
            lv = lv - np.clip(F.sample(lv), -.02, .02)[:, None] * F.grad(lv)
        if disp is not None: g = F.grad(lv); lv = lv + g * disp(lv, g)[:, None]
        o.data.vertices.foreach_set('co', lv.astype(np.float32).ravel()); o.data.update(); o.data.uv_layers.new(name='uv')
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(68), island_margin=.01, area_weight=.2); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
        uv = np.zeros(len(lf) * 6, np.float32); o.data.uv_layers.active.data.foreach_get('uv', uv); bpy.data.objects.remove(o)
        s.P.append(dict(name=name, bone=bone, hv=v, hn=n, hc=c, F=F0, v=lv, f=lf, uv=uv.reshape(-1, 3, 2), w=w, mirror=mirror, weights=weights, key='pos', shade=shade)); log(name, 'yüksek', len(f), 'oyun', len(lf))

    def surf(s, name, bone, fn, hi, lo, w=1., mirror=False, shapes=None, area=None, weights=None, shade=.6):
        """Parametrik parça: fn(*hi), fn(*lo) → (v, f, uvf, renk). shapes: {ad: fn}."""
        v, f, uvf, c = fn(*hi); huv = np.zeros((len(v), 2)); huv[f.ravel()] = uvf.reshape(-1, 2); keep = np.unique(f); lv, lf, luv, _ = fn(*lo)
        # dikişte aynı köşe iki uv taşır: yüz köşelerini de ekle
        K = np.vstack([huv[keep], uvf.reshape(-1, 2)]); ix = np.r_[keep, f.ravel()]
        s.P.append(dict(name=name, bone=bone, hv=v[ix], hn=normals(v, f)[ix], hc=c[ix], huv=K, F=None, v=lv, f=lf, uv=A(luv, float), w=w, mirror=mirror, weights=weights, key='uv', shapes={k: g(*lo)[0] for k, g in (shapes or {}).items()}, area=area, shade=shade)); log(name, 'oyun', len(lf))

    # ---------------------------------------------------------------- kurulum
    def build(s, out, tex=2048):
        os.makedirs(out, exist_ok=True); P = s.P
        for n, (at, par) in list(s.B.items()):      # eksik sağ kemikler solun aynası
            if n.endswith('_l') and n[:-1] + 'r' not in s.B: s.B[n[:-1] + 'r'] = (at * [-1, 1, 1], par[:-1] + 'r' if par and par.endswith('_l') else par)
        for p in P:      # doku yoğunluğu: alan başına aynı (w: önem)
            e = p['v'][p['f']]; a3 = p.get('area') or .5 * np.linalg.norm(np.cross(e[:, 1] - e[:, 0], e[:, 2] - e[:, 0]), axis=1).sum(); u = p['uv']; d1, d2 = u[:, 1] - u[:, 0], u[:, 2] - u[:, 0]; a2 = .5 * np.abs(d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]).sum(); p['uvk'] = u * p['w'] * math.sqrt(a3 / a2)
        V, Fc, UV, n0, f0 = [], [], [], 0, 0
        for i, p in enumerate(P): V.append(p['v']); Fc.append(p['f'] + n0); UV.append(p['uvk'] * .2 + [i * 3 % 7, i % 5]); p['r'] = (n0, n0 + len(p['v']), f0, f0 + len(p['f'])); n0 += len(p['v']); f0 += len(p['f'])
        V, Fc, UV = np.vstack(V), np.vstack(Fc), np.vstack(UV); o = bmesh_('ag', V, Fc); ul = o.data.uv_layers.new(name='uv'); ul.data.foreach_set('uv', UV.astype(np.float32).ravel()); only(o)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin=.004, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
        uv = np.zeros(len(Fc) * 6, np.float32); o.data.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2).astype(float); uv = (uv - uv.min(0)) / (uv.max(0) - uv.min(0)).max(); uv = .002 + uv * .996; o.data.uv_layers.active.data.foreach_set('uv', uv.astype(np.float32).ravel()); UV = uv.reshape(-1, 3, 2)
        o.data.calc_tangents(); L = len(Fc) * 3; N, Tn, S = np.zeros(L * 3, np.float32), np.zeros(L * 3, np.float32), np.zeros(L, np.float32); o.data.loops.foreach_get('normal', N); o.data.loops.foreach_get('tangent', Tn); o.data.loops.foreach_get('bitangent_sign', S); N, Tn, S = N.reshape(-1, 3, 3), Tn.reshape(-1, 3, 3), S.reshape(-1, 3)[:, 0]
        log('köşe', len(V), 'yüz', len(Fc), 'doku doluluk %.2f' % (.5 * np.abs(np.cross(UV[:, 1] - UV[:, 0], UV[:, 2] - UV[:, 0])).sum()))
        # -- raster
        ssaa = 1; R = tex * ssaa; tri = np.full((R, R), -1, np.int32); bar = np.zeros((R, R, 3), np.float32); q = UV * R - .5
        for i in range(len(Fc)):
            a, b, c = q[i]; x0, y0 = np.floor(q[i].min(0)).astype(int); x1, y1 = np.ceil(q[i].max(0)).astype(int); x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, R - 1), min(y1, R - 1); D = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(D) < 1e-9 or x1 < x0 or y1 < y0: continue
            X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); w0 = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / D; w1 = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / D; w2 = 1 - w0 - w1; m = np.minimum(np.minimum(w0, w1), w2); t = tri[y0:y1 + 1, x0:x1 + 1]; ok = (m > -1e-4) & (t < 0) | (m > 0); t[ok] = i; bar[y0:y1 + 1, x0:x1 + 1][ok] = np.stack([w0, w1, w2], -1)[ok]
        col = np.zeros((R, R, 3)); gol = np.full((R, R), .2); import yuzey; nor = np.tile(A([.5, .5, 1.]), (R, R, 1)); full = tri >= 0; Fs = [p['F'] for p in P if p['F'] is not None and p['shade']]
        for p in P:
            a, b = p['r'][2:]; m = (tri >= a) & (tri < b)
            if not m.any(): continue
            t = tri[m]; w = bar[m]; pos = np.einsum('ij,ijk->ik', w, V[Fc[t]]); ln = np.einsum('ij,ijk->ik', w, N[t]); lt = np.einsum('ij,ijk->ik', w, Tn[t])
            if p['key'] == 'uv': k = np.einsum('ij,ijk->ik', w, p['uv'][t - a]); kd = cKDTree(p['huv'])
            else: q_ = .012 * s.top; k = np.hstack([pos, ln / (np.linalg.norm(ln, axis=1)[:, None] + 1e-9) * q_]); kd = cKDTree(np.hstack([p['hv'], p['hn'] * q_]))
            d, j = kd.query(k, k=3, workers=4); g = 1 / (d + 1e-6 + d[:, :1] * .3); g /= g.sum(1, keepdims=True); c = np.einsum('ij,ijk->ik', g, p['hc'][j]); hn = np.einsum('ij,ijk->ik', g, p['hn'][j])
            # gölge: komşu parçaların uzaklık alanından (köşe ve kıvrımlar koyulaşır)
            hn /= np.linalg.norm(hn, axis=1)[:, None] + 1e-9; occ = np.zeros(len(pos)); H = s.top
            for F in Fs:
                own = F is p['F']
                for st, wt in ((.012, .5), (.03, .32), (.07, .18)): e = st * H; occ += wt * np.clip((e - F.sample(pos + hn * e, 9)) / e - (.30 if own else .05), 0, 1.0) * 1.3
            ao = np.exp(-1.0 * occ * float(p['shade'])); c = c * mix(A([.60, .54, .70]), np.ones(3), ao)
            ln /= np.linalg.norm(ln, axis=1)[:, None] + 1e-9; lt /= np.linalg.norm(lt, axis=1)[:, None] + 1e-9; bt = np.cross(ln, lt) * S[t][:, None]; q3 = np.stack([(hn * lt).sum(1), (hn * bt).sum(1), (hn * ln).sum(1)], 1); q3[:, 2] = np.maximum(q3[:, 2], .15); q3 /= np.linalg.norm(q3, axis=1)[:, None]
            if p['key'] != 'pos': q3[:] = [0, 0, 1.]
            y = yuzey.bul(s.name, p['name'])
            if p['name'] == 'goz': c = yuzey.goz(pos, s.goz); gol[m] = 1.
            elif y:      # gerçek yüzey: renk + ince kabartı (iki teğet yönünde fark) + parlaklık
                e = .0012; Pd = pos.copy(); Pd[:, 0] = np.abs(Pd[:, 0]) if p['mirror'] else Pd[:, 0]; c, h0, g0 = y(Pd, hn, c); gol[m] = np.clip(g0, .10, .70); ha, hb = y(Pd + lt * e, hn, c)[1], y(Pd + bt * e, hn, c)[1]; q3 = q3 - np.stack([(ha - h0) / e, (hb - h0) / e, 0 * h0], 1); q3 /= np.linalg.norm(q3, axis=1)[:, None]
            nor[m] = q3 * .5 + .5; col[m] = np.clip(c, 0, 1); log(p['name'], 'yüzey', len(pos))
        ix = distance_transform_edt(~full, return_distances=False, return_indices=True); col = col[ix[0], ix[1]]; nor = nor[ix[0], ix[1]]; gol = gol[ix[0], ix[1]]
        Image.fromarray((np.clip(np.dstack([col, gol])[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{s.name}_basecolor.png'); nr = nor.reshape(R // 2, 2, R // 2, 2, 3).mean((1, 3)); Image.fromarray((np.clip(nr[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{s.name}_normal.png'); log('doku')
        s.finish(o, V, Fc, UV, out)

    def finish(s, o, V, Fc, UV, out):
        """Aynalar + iskelet + biçim anahtarları + FBX."""
        P = s.P; bpy.data.objects.remove(o); vs, fs, us, own, n0 = [V], [Fc], [UV], [], len(V); shapes = {}
        for p in P: own.append((p['r'][0], p['r'][1], p, False))
        for p in P:
            if not p['mirror']: continue
            a, b, c, d = p['r']; v = V[a:b] * [-1, 1, 1]; vs.append(v); fs.append((Fc[c:d] - a + n0)[:, ::-1]); us.append(UV[c:d][:, ::-1]); own.append((n0, n0 + b - a, p, True)); n0 += b - a
        v, f, uv = np.vstack(vs), np.vstack(fs), np.vstack(us); o = bmesh_(s.name, v, f); ul = o.data.uv_layers.new(name='uv'); ul.data.foreach_set('uv', uv.astype(np.float32).ravel())
        for a, b, p, mir in own:
            for k, sv in (p.get('shapes') or {}).items(): shapes.setdefault(k, v.copy())[a:b] = sv * ([-1, 1, 1] if mir else 1)
        s.B['top'] = (A([0, 0, float(v[:, 2].max())]), 'body'); s.v, s.f = v, f; m = bpy.data.materials.new(s.name); m.use_nodes = True; o.data.materials.append(m); nt = m.node_tree; bs = nt.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = .45; bs.inputs['Coat Weight'].default_value = .12
        ti = nt.nodes.new('ShaderNodeTexImage'); ti.image = bpy.data.images.load(f'{out}/{s.name}_basecolor.png'); ti.image.alpha_mode = 'CHANNEL_PACKED'; nt.links.new(ti.outputs[0], bs.inputs['Base Color'])
        tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = bpy.data.images.load(f'{out}/{s.name}_normal.png'); tn.image.colorspace_settings.name = 'Non-Color'; nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tn.outputs[0], nm.inputs[1]); nt.links.new(nm.outputs[0], bs.inputs['Normal'])
        if shapes:
            o.shape_key_add(name='Basis')
            for k, sv in shapes.items(): sk = o.shape_key_add(name=k); sk.data.foreach_set('co', sv.astype(np.float32).ravel()); sk.value = 0
        # Ağız kapalı kurulur: iç yüzün üçgenleri ezik, normalleri rastgele kalıyor, açılınca kırık ayna gibi parlıyordu (27 Aralık 2026). Işık yönü açık hâlinden alınır.
        nv = np.zeros(len(v) * 3, np.float32); o.data.vertex_normals.foreach_get('vector', nv); nv = nv.reshape(-1, 3)
        for a, b, p, mir in own:
            if 'ac' in (p.get('shapes') or {}):
                q = p['shapes']['ac']; n = normals(q, p['f']); ic = p['f'][p['f'].min(1) >= len(q) * 8 // 13]; n[np.unique(ic)] = (n[ic] * np.linalg.norm(np.cross(q[ic[:, 1]] - q[ic[:, 0]], q[ic[:, 2]] - q[ic[:, 0]]), axis=1)[:, None, None]).sum((0, 1))      # iç disk tek yöne bakar (ortası sivri)
                nv[a:b] = n / (np.linalg.norm(n, axis=1)[:, None] + 1e-12) * ([-1, 1, 1] if mir else 1)
        o.data.normals_split_custom_set_from_vertices(nv)
        cn = np.zeros(len(o.data.loops) * 3, np.float32); o.data.corner_normals.foreach_get('vector', cn); lv_ = np.zeros(len(o.data.loops), np.int32); o.data.loops.foreach_get('vertex_index', lv_); cn = cn.reshape(-1, 3)
        for a, b, p, mir in own:
            if 'ac' in (p.get('shapes') or {}): ic = a + np.unique(p['f'][p['f'].min(1) >= (b - a) * 8 // 13]); m_ = np.isin(lv_, ic); assert (cn[m_] @ nv[ic[0]] > .9 * np.linalg.norm(nv[ic[0]])).all(), s.name + ': ağız içi tek yöne bakmıyor'
        ar = bpy.data.objects.new('iskelet', bpy.data.armatures.new('iskelet')); bpy.context.scene.collection.objects.link(ar); only(ar); bpy.ops.object.mode_set(mode='EDIT'); eb = ar.data.edit_bones
        for n, (at, par) in s.B.items():
            e = eb.new(n); e.head = Vector(at); e.tail = Vector(at + [0, 0, s.top * .06]); e.roll = 0
        for n, (at, par) in s.B.items():
            if par: eb[n].parent = eb[par]
        bpy.ops.object.mode_set(mode='OBJECT'); G = {n: o.vertex_groups.new(name=n) for n in s.B}
        for a, b, p, mir in own:
            sw = lambda n: (n[:-2] + '_r' if n.endswith('_l') else n) if mir else n
            if p['weights']:
                W = p['weights'](v[a:b] * ([-1, 1, 1] if mir else 1)); tot = sum(W.values())
                for n, w in W.items():
                    w = w / tot; [G[sw(n)].add([a + int(i)], float(w[i]), 'REPLACE') for i in np.nonzero(w > .004)[0]]
            else: G[sw(p['bone'])].add(list(range(a, b)), 1., 'REPLACE')
        o.parent = ar; o.modifiers.new('a', 'ARMATURE').object = ar; s.o, s.ar = o, ar; log('oyun üçgeni', len(f), 'kemik', len(s.B), 'biçim', list(shapes))
        only(ar, o); bpy.ops.export_scene.fbx(filepath=f'{out}/{s.name}.fbx', use_selection=True, path_mode='RELATIVE', embed_textures=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE' if False else 'OFF')
        bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{s.name}.blend')
