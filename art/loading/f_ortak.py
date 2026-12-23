# Açılış filmi kareleri (f1–f4) — ortak parçalar (23 Aralık 2026): yükleme görsellerinin sahne betiklerinden işlev ödünç alma,
# oyunun ada maketi (v6 hattı), fener camı (yanık / sönük), pencere ışığı, baca dumanı, ışık dizisi, ton işlemi ve teslim.
# Teslim: <bpy python> art/loading/f_ortak.py <ham klasörü> <çıktı klasörü> [f1 ...]      ham: f1.png … f4.png → film_*.jpg (1376 × 768)
import os, sys, types, io
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
os.environ.setdefault('ROCK_SUB', '1')

def modul(ad):
    """s*_*.py sahnesinin işlevlerini, çekimi başlatmadan yükler (dosyanın sonundaki main() çağrısı atlanır)."""
    p = os.path.join(os.path.dirname(os.path.abspath(__file__)), ad + '.py'); src = open(p, encoding='utf-8').read().rstrip()
    assert src.endswith('main()'), ad; src = src[:-len('main()')]; m = types.ModuleType(ad); m.__file__ = p; exec(compile(src, p, 'exec'), m.__dict__); return m

if __name__ != '__main__':
    from ortak import *
    from ortak import _WG, _co
    import bitki as B

    import ortak as OM

    def xyz(g): return tuple(g.xyz(g.obj()))
    def bulut(n): return os.path.join(CACHE, 'bulut', n + '.png')

    # ------------------------------------------------------------------ oyun yapıları: cam ışığı, fener camı

    PENCERE = {   # model uzayında cam kutuları: (x0, x1, y0, y1, z0, z1)
        'b_home': [(.58, 1.16, -1.2, -.2, 1.18, 1.64), (1.2, 2.2, .30, 1.0, 1.20, 1.64), (-2.2, -1.2, .30, 1.0, 1.20, 1.64), (1.2, 2.2, .46, .80, 2.38, 2.72), (-2.2, -1.2, .46, .80, 2.38, 2.72), (-.80, -.62, -1.4, -.4, 1.62, 1.84)],
        'b_shop': [(-1.1, 1.1, -.6, 1.6, 1.15, 1.72)], 'b_hut': [(-.12, .12, -1.6, -.6, .42, .68)], 'b_game_hut': [(.78, 1.02, -1.6, -.4, .62, .92)], 'b_surf': [(-1.0, 1.0, -.6, 1.2, .95, 1.35)]}

    def kutu_maske(g, kutular):
        x, y, z = xyz(g); t = None
        def ic(s, a, b): return g.math('MULTIPLY', g.math('GREATER_THAN', s, a), g.math('LESS_THAN', s, b))
        for x0, x1, y0, y1, z0, z1 in kutular: k = g.math('MULTIPLY', g.math('MULTIPLY', ic(x, x0, x1), ic(y, y0, y1)), ic(z, z0, z1)); t = k if t is None else g.math('MAXIMUM', t, k)
        return t

    def cam_isigi(m, kutular, guc=2.6, renk='#ffa034'):
        """Dokunun pencere bölgesine ılık ışık: bölgenin kendi deseni (perde, kasa) ışığın içinde okunur kalır."""
        g = G(m); b = m.node_tree.nodes['Principled BSDF']; col = b.inputs['Base Color'].links[0].from_socket; k = kutu_maske(g, kutular)
        g._in(b.inputs['Emission Color'], g.mix(1.0, g.mix(.45, col, '#ffffff'), renk, 'MULTIPLY')); g._in(b.inputs['Emission Strength'], g.math('MULTIPLY', k, guc)); return m

    def yapi(ad, yer, w, yaw=0.0, isik=2.6, tilt=(0, 0), cati=None, **mat):
        """Oyun yapısı; pencereleri yanık (isik > 0). cati: çatı (z > 1,9 model birimi) renk tonu kayması 0..1 (0,5 = aynı)."""
        kw = dict(rough=.62, **mat)
        if isik: kw['val'] = kw.get('val', 1.0) + 1e-4 * round(isik * 10)          # ışıklı kopya ayrı malzeme (önbellek anahtarı)
        if cati is not None: kw['sat'] = kw.get('sat', 1.0) + 1e-4 * round(cati * 100)
        yeni = (ad, tuple(sorted((a, str(b)) for a, b in kw.items()))) not in OM._MODELS; r = model(ad, yer, w=w, yaw=yaw, tilt=tilt, **kw)
        if yeni:
            m = r.children[0].data.materials[0]
            if cati is not None:
                g = G(m); b = m.node_tree.nodes['Principled BSDF']; c0 = b.inputs['Base Color'].links[0].from_socket; hs = g.n.new('ShaderNodeHueSaturation'); hs.inputs['Hue'].default_value = cati; hs.inputs['Saturation'].default_value = .85; g.l.new(c0, hs.inputs['Color'])
                sp = g.n.new('ShaderNodeSeparateColor'); sp.mode = 'HSV'; g.l.new(c0, sp.inputs[0]); k = g.math('MULTIPLY', g.math('GREATER_THAN', sp.outputs[1], .62), g.math('GREATER_THAN', xyz(g)[2], 1.88)); g._in(b.inputs['Base Color'], g.mix(k, c0, hs.outputs[0]))
            if isik and ad in PENCERE: cam_isigi(m, PENCERE[ad], isik)
        return r

    LAMBA_Z = .828                                                        # lamba odasının ortası / model boyu
    def fener(yer, h, yanik=True, yaw=0.0, tilt=(0, 0), guc=9000., cam=16., yosun=None, val=1.0):
        """Oyunun deniz feneri. yanik: camlar parlar + nokta ışık; sönük: camlar koyu, soğuk ve boş. Döner: (kök, lamba noktası)."""
        r = model('b_lighthouse', yer, h=h, yaw=yaw, tilt=tilt, rough=.5, val=val + (1e-4 if yanik else 0.), moss=yosun); m = r.children[0].data.materials[0]; g = G(m); b = m.node_tree.nodes['Principled BSDF']
        x, y, z = xyz(g); rr = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', x, x), g.math('MULTIPLY', y, y))); c0 = b.inputs['Base Color'].links[0].from_socket
        sp = g.n.new('ShaderNodeSeparateColor'); g.l.new(c0, sp.inputs[0]); sari = g.math('GREATER_THAN', g.math('SUBTRACT', sp.outputs[0], sp.outputs[2]), .14)          # cam (sarı) — direkler koyu kalır
        k = g.math('MULTIPLY', g.math('MULTIPLY', g.math('GREATER_THAN', z, 3.96), g.math('LESS_THAN', z, 4.43)), g.math('MULTIPLY', g.math('LESS_THAN', rr, .42), sari))
        dn = g.math('MULTIPLY', g.math('MULTIPLY', g.math('GREATER_THAN', z, 1.8), g.math('LESS_THAN', z, 3.1)), g.math('MULTIPLY', g.math('GREATER_THAN', rr, .40), g.math('MULTIPLY', g.math('LESS_THAN', sp.outputs[0], .035), g.math('GREATER_THAN', g.math('SUBTRACT', sp.outputs[2], sp.outputs[0]), .02))))
        if yanik:
            g._in(b.inputs['Emission Color'], g.mix(k, '#ffb040', '#ffdc8a')); g._in(b.inputs['Emission Strength'], g.math('ADD', g.math('MULTIPLY', k, cam), g.math('MULTIPLY', dn, 3.0)))
        else:
            g._in(b.inputs['Base Color'], g.mix(k, c0, '#0d1730')); g._in(b.inputs['Roughness'], g.math('MULTIPLY_ADD', k, -.40, .5))
        bpy.context.view_layer.update(); p = r.matrix_world @ V((0, 0, LAMBA_Z * 5.07))
        if yanik and guc: light('POINT', p, guc, '#ffd884', h * .05)
        return r, p

    # ------------------------------------------------------------------ ada maketi (oyunun arazisi, ağaçları, yapıları)

    BUYUK = {'region_lighthouse': 3.0, 'region_home': 1.75, 'region_shop': 1.75, 'region_festival': 1.6, 'region_game_hut': 1.6, 'region_pier': 1.8, 'region_task_board': 1.35, 'region_surf_beach': 1.7, 'region_garden': 1.3}
    YAPI = {'region_home': 'b_home', 'region_shop': 'b_shop', 'region_task_board': 'b_task_board', 'region_surf_beach': 'b_surf', 'region_game_hut': 'b_game_hut', 'region_garden': 'b_garden', 'region_pier': 'b_pier', 'region_festival': 'b_festival'}

    def ada_kur(buyuk=BUYUK, isik=2.6, yanik=True, guc=9000., sil=()):
        """Bütün ada; yapılar maket okunurluğu için iri. sil: ağaç/çalı kaldırılacak kutular (x0, x1, y0, y1). Döner: (arazi, örnekler, fener lambası)."""
        import island_v6 as I, kit3_v6 as K3, terrain_v6 as TV
        L = I.Land(os.path.join(CACHE, 'ada', 'ada.npz')); BF = I.biome_fields(L); cols, rw = I.terrain_colors(L, BF)
        k = np.exp(-((L.X + 41) ** 2 + (L.Z - 49) ** 2) / (2 * 4.5 ** 2)).astype(np.float32); L.snw = L.snw * (1 - k); cols = cols + (np.array(K.srgb('#8f8794'), np.float32) - cols) * (k * .85)[..., None]      # karlı dağdaki düz beyaz teras
        I.terrain_mesh(L, cols, rw); I.water(L); P = I.make_protos(); I.place_world(L, BF, P); I.beach_life(L, P, random.Random(11)); K3.place_temple(L, lambda c, x, z, y, r, s: I.inst(c, x, z, y, r, s), *TV.SPOTS['temple'])
        for o in list(bpy.data.objects):
            if o.instance_collection and any(t in o.name for t in ('round', 'bush', 'cyp', 'bir', 'palm', 'pine')):
                if any(a <= o.location.x <= b and c <= o.location.y <= d for a, b, c, d in sil): bpy.data.objects.remove(o)
        lamba = None
        for r in L.lay['regions']:
            x, z = r['pos']; h = float(L.height(x, z)); w = r['size'] * buyuk.get(r['id'], 1.25)
            if r['id'] == 'region_lighthouse': _, lamba = fener((x, z, h), w * 5.07 / 2.7, yanik, guc=guc)
            elif r['id'] in YAPI: yapi(YAPI[r['id']], (x, z, .6 if 'pier' in r['id'] else h), w, -r['yaw'], isik)
        log('ada', len(bpy.data.objects)); return L, P, lamba

    # ------------------------------------------------------------------ duman, ışık dizisi, yağmur damlası gibi küçük öğeler

    def duman(p, boy, r0, r1, ruzgar=(1.0, 0.2), renk='#fff0dc', yog=.55, tohum=0, isima=.25):
        """İnce baca dumanı: yükseldikçe açılan, kıvrılan, kenarı yumuşak boru."""
        R = random.Random(tohum); n = 9; pts = []; w = V((ruzgar[0], ruzgar[1], 0))
        for i in range(n): t = i / (n - 1); q = V(p) + V((0, 0, boy * t ** .9)) + w * (boy * .5 * t ** 1.7) + V((math.sin(t * 7 + tohum), math.cos(t * 5 + tohum), 0)) * (r1 * .45 * t); pts.append((q.x, q.y, q.z, r0 + (r1 - r0) * t ** .8))
        m = bpy.data.materials.new('duman'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt); t = g.attr('t'); lw = nt.nodes.new('ShaderNodeLayerWeight'); lw.inputs[0].default_value = .45
        k = g.math('POWER', g.math('SUBTRACT', 1., lw.outputs['Facing']), 1.7); nz = g.rng(g.noise(g.pos(), 1.1 / r1, 2, .5), .25, .66); f = g.math('MULTIPLY', g.math('MULTIPLY', k, nz), g.math('MULTIPLY', g.rng(t, 0., .06), g.rng(t, 1., .35)))
        d = nt.nodes.new('ShaderNodeBsdfTranslucent'); d.inputs[0].default_value = C(renk); df = nt.nodes.new('ShaderNodeBsdfDiffuse'); df.inputs[0].default_value = C(renk); a1 = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(d.outputs[0], a1.inputs[1]); nt.links.new(df.outputs[0], a1.inputs[2])
        em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = C(renk); em.inputs[1].default_value = isima; ad = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(a1.outputs[0], ad.inputs[0]); nt.links.new(em.outputs[0], ad.inputs[1])
        tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(g.math('MULTIPLY', f, yog), mx.inputs[0]); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(ad.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
        o = B.tube('duman', pts, m, n=70, na=32); o.visible_shadow = False; o.visible_diffuse = o.visible_glossy = False; return o

    def isik_dizisi(a, b, sark, n, r, tohum=0, guc=5.0, renkler=('#ffcf6a', '#ff9a5a', '#ffe9a0', '#ff7f7f', '#8fe0d0')):
        """İki nokta arasında sarkan ip + ılık ampuller."""
        a, b = V(a), V(b); f = lambda t: a.lerp(b, t) - V((0, 0, sark * 4 * t * (1 - t))); m, g = new_mat('ip'); g.out('#5a3f28', .8); B.tube('ip', [tuple(f(i / 12)) + (r * .22,) for i in range(13)], m, n=60, na=8)
        for i in range(n):
            t = (i + .5) / n; h = renkler[(i + tohum) % len(renkler)]; m = bpy.data.materials.get('ampul' + h)
            if m is None: m, g = new_mat('ampul' + h); g.out(h, .3); g._in(g.b.inputs['Emission Color'], h); g.b.inputs['Emission Strength'].default_value = guc
            B.ball('ampul', f(t) - V((0, 0, r * 1.1)), (r, r, r * 1.25), m, seg=20)

    def sicrama(p, r, n, tohum=0, boy=1.0, renk='#ffffff', isima=.25, dam=1.0):
        """Su sıçraması: taç biçimli ince damlalar + dipte köpük halkası (tek ağ)."""
        R = np.random.default_rng(tohum); m, g = new_mat('sicrama'); g.out(renk, .35); g._in(g.b.inputs['Emission Color'], renk); g.b.inputs['Emission Strength'].default_value = isima
        ico = K._ico(1); F = np.array(K._ICO_F[1]); a = R.uniform(0, 2 * np.pi, n); hal = R.random(n) < .45; t = R.random(n); rr = np.where(hal, r * R.uniform(.75, 1.45, n), r * (.35 + .75 * t)); z = np.where(hal, .06, boy * 3.4 * t * (1.25 - .65 * t) * R.uniform(.5, 1., n)); s = dam * r * R.uniform(.022, .075, n) * np.where(hal, 1.5, 1.1 - .5 * t)
        P = np.stack([np.cos(a) * rr, np.sin(a) * rr, z], -1)[:, None] + ico[None] * s[:, None, None] * np.where(hal[:, None, None], np.array([1.6, 1.6, .35]), np.array([1, 1, 1.2])); f = (F[None] + np.arange(n)[:, None, None] * len(ico)).reshape(-1, 3)
        o = B.raw_mesh('sicrama', P.reshape(-1, 3), f, m); o.location = p; return o

    def serpinti(p, r, n, boy=3., ruzgar=(0, 0, 0), tohum=0, renk='#e4ecff', isima=.12, dam=1.0):
        """Kayaya çarpan dalganın serpintisi: her damla kendi fırlatma eğrisinde (dipte sık, tepede seyrek), rüzgârla yatar. boy: en yüksek damla."""
        R = np.random.default_rng(tohum); m, g = new_mat('serpinti'); g.out(renk, .3); g._in(g.b.inputs['Emission Color'], renk); g.b.inputs['Emission Strength'].default_value = isima
        ico = K._ico(1); F = np.array(K._ICO_F[1]); a = R.uniform(0, 2 * np.pi, n); th = np.abs(R.normal(0, .42, n)); v = R.beta(2.2, 2.6, n) * 1.25; t = R.random(n) ** .8 * 1.75; r0 = r * np.sqrt(R.random(n)) * .75
        h = np.clip(boy * (2 * v * np.cos(th) * t - t * t) * v, -.1, None); q = r0 + v * np.sin(th) * t * boy * .75; s = dam * (.012 + .05 * R.random(n) ** 3) * (1.25 - .5 * np.clip(h / boy, 0, 1)); X = np.stack([np.cos(a) * q, np.sin(a) * q, h], -1) + np.array(ruzgar) * (t * np.clip(h, 0, None) / boy)[:, None]
        P = X[:, None] + ico[None] * s[:, None, None]; f = (F[None] + np.arange(n)[:, None, None] * len(ico)).reshape(-1, 3); o = B.raw_mesh('serpinti', P.reshape(-1, 3), f, m); o.location = p; return o

    def parilti(yon, guc=8., us=60., renk='#ffdc90'):
        """Gökteki güneş ışımasına yalnız yansımada görünen parlaklık ekler: denizde yumuşak kenarlı yakamoz."""
        nt = bpy.context.scene.world.node_tree; g = _WG(nt); out = next(n for n in nt.nodes if n.type == 'OUTPUT_WORLD'); eski = out.inputs[0].links[0].from_socket
        tc = nt.nodes.new('ShaderNodeTexCoord').outputs['Generated']; dn = nt.nodes.new('ShaderNodeVectorMath'); dn.operation = 'DOT_PRODUCT'; nt.links.new(tc, dn.inputs[0]); dn.inputs[1].default_value = tuple(V(yon).normalized())
        lp = nt.nodes.new('ShaderNodeLightPath'); k = g.math('MULTIPLY', g.math('POWER', g.math('MAXIMUM', dn.outputs['Value'], 0.), us), g.math('MULTIPLY', lp.outputs['Is Glossy Ray'], guc))
        b = nt.nodes.new('ShaderNodeBackground'); b.inputs[0].default_value = C(renk); nt.links.new(k, b.inputs[1]); ad = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(eski, ad.inputs[0]); nt.links.new(b.outputs[0], ad.inputs[1]); nt.links.new(ad.outputs[0], out.inputs[0])

    def on_yaprak(ad, tac, h, tohum, dark=0.0, nfr=11):
        """Kamera önünde yalnız yaprak tacı (gövdesiz): kadraj köşesini dolduran bulanık ön plan. tac: tepe noktası."""
        for o in CS.toy_palm(ad, V(tac) - V((0, 0, h)), h, tohum, 0, lean=0., nfr=nfr, dark=dark):
            if not any(t in o.name for t in ('_fronds', '_ribs')): bpy.data.objects.remove(o)

    def kanat_ac(mv, deg, S4=[None]):
        if S4[0] is None: S4[0] = modul('s4_cayir')
        S4[0].spread(mv, deg)

# ---------------------------------------------------------------------- teslim

def dudak(pay=1.06, kal=.012):
    """Okti'nin dudağıyla başının birleştiği yerdeki ağ tırtığını örten pürüzsüz dudak halkası: yeri ve biçimi modelin kırmızı köşelerinden ölçülür."""
    from mathutils.bvhtree import BVHTree
    dg = bpy.context.evaluated_depsgraph_get(); bpy.context.view_layer.update()
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and any(m and m.name.startswith('okti_skin') for m in o.data.materials)]:
        t = next(n for n in o.data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE').image; W_, H_ = t.size; a = np.empty(W_ * H_ * 4, 'f4'); t.pixels.foreach_get(a); a = a.reshape(H_, W_, 4)
        e = o.evaluated_get(dg); me = e.to_mesh(); mt = np.array(e.matrix_world); P = _co(me) @ mt[:3, :3].T + mt[:3, 3]; uv = np.empty(len(me.loops) * 2, 'f4'); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); vi = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', vi)
        c = a[np.clip((uv[:, 1] * H_).astype(int), 0, H_ - 1), np.clip((uv[:, 0] * W_).astype(int), 0, W_ - 1), :3]; k = (c[:, 0] > .55) & (c[:, 1] < .38) & (c[:, 2] < .38); R_ = P[np.unique(vi[k])]; renk = np.median(c[k], 0)
        m0 = np.median(R_, 0); R_ = R_[np.linalg.norm(R_ - m0, axis=1) < 3 * np.median(np.linalg.norm(R_ - m0, axis=1))]; m0 = R_.mean(0); w, U = np.linalg.eigh(np.cov((R_ - m0).T)); n, u = U[:, 0], U[:, 2]
        if (m0 - P[np.linalg.norm(P - m0, axis=1) < 4 * math.sqrt(w[2])].mean(0)) @ n < 0: n = -n
        v = np.cross(n, u); b = BVHTree.FromPolygons([tuple(p) for p in P], [tuple(f.vertices) for f in me.polygons]); e.to_mesh_clear(); q = R_ - m0; th = np.arctan2(q @ v, q @ u); r = np.hypot(q @ u, q @ v); boy = r.max()
        T = np.linspace(-math.pi, math.pi, 97)[:-1]; ro = np.array([np.percentile(r[np.abs(np.angle(np.exp(1j * (th - x)))) < .16], 96) for x in T]); F = np.fft.rfft(ro); F[4:] = 0; ro = np.fft.irfft(F, 96)                       # dış hat: yalnız ilk 3 dalga
        S_ = np.linspace(.50, .90, 15); Hh = np.zeros((len(S_), 96))
        for i, s_ in enumerate(S_):
            for j, x in enumerate(T): y = m0 + (u * math.cos(x) + v * math.sin(x)) * ro[j] * s_ + n * boy * 2; h = b.ray_cast(V(y), V(-n)); Hh[i, j] = boy * 2 - (h[3] if h[0] else boy * 2)
        F = np.fft.rfft(Hh, axis=1); F[:, 5:] = 0; Hh = np.fft.irfft(F, 96, axis=1); hd = Hh[-1]; X_ = []
        for i, s_ in enumerate(S_): X_.append((ro * s_, Hh[i] + boy * (-.006 + (kal * 2 + .006) * (i / 14) ** 1.2)))
        for g_ in np.linspace(0, 1, 15)[1:]: ac = g_ * math.pi * .62; X_.append((ro * (.90 + (pay - .90) * math.sin(ac)), hd + boy * kal * 2 - (1 - math.cos(ac)) * boy * .30))
        rr_, hh_ = np.array([x[0] for x in X_]), np.array([x[1] for x in X_])
        for _ in range(26):                                                                                # kesit boyunca yumuşat (üst yüz → kenar geçişi izsiz)
            for z_ in (rr_, hh_): z_[4:-2] = z_[4:-2] * .5 + (z_[3:-3] + z_[5:-1]) * .25
        X_ = list(zip(rr_, hh_)); G_ = np.array([[m0 + (u * math.cos(x) + v * math.sin(x)) * rr[j] + n * hh[j] for j, x in enumerate(T)] for rr, hh in X_]); nr = len(G_); ring = lambda i, j: i * 96 + j % 96
        m, g = new_mat('dudak'); g.out('#ffffff', .30, coat=.4); g.b.inputs['Base Color'].default_value = tuple(float(z) for z in (np.where(renk <= .04045, renk / 12.92, ((renk + .055) / 1.055) ** 2.4) if t.colorspace_settings.name == 'sRGB' else renk)) + (1.,); g.b.inputs['Subsurface Weight'].default_value = .15; g.b.inputs['Subsurface Scale'].default_value = float(boy * .1)
        for l in list(g.b.inputs['Base Color'].links): m.node_tree.links.remove(l)
        d = B.raw_mesh('dudak', [tuple(p) for p in G_.reshape(-1, 3)], [(ring(i, j), ring(i, j + 1), ring(i + 1, j + 1), ring(i + 1, j)) for i in range(nr - 1) for j in range(96)], m); z = d.modifiers.new('s', 'SUBSURF'); z.render_levels = 2; log('dudak', np.round(m0, 2), 'yarıçap', round(float(boy), 3)); yield d

FILM = {   # ham ad: (teslim adı, ışıma eşiği, ışıma, doygunluk, karşıtlık, kenar kararması, kanal çarpanı)
    'f1': ('film_1_ada', .78, .20, 1.05, .12, .12, (1.01, 1.0, .98)), 'f2': ('film_2_firtina', .62, .34, .98, .14, .14, (1.02, 1.02, 1.)),
    'f3': ('film_3_sis', .80, .16, 1.05, .12, .10, (1., 1., 1.01)), 'f4': ('film_4_misafir', .80, .20, 1.05, .12, .10, (1., 1., 1.))}

def teslim(src, dst, key, q=96, w=1376, h=768, enc=430):
    import numpy as np, bitir
    from PIL import Image, ImageFilter
    ad, th, am, sat, con, vig, kan = FILM[key]; a = bitir.load(src); H, W = a.shape[:2]; k = W / 1376
    l = a @ np.array([.3, .55, .15], np.float32); m = np.clip((l - th) / (1 - th), 0, 1)[..., None]; br = a * m; g = .5 * bitir.blur(br, 6 * k) + .35 * bitir.blur(br, 20 * k) + .15 * bitir.blur(br, 60 * k); a = 1 - (1 - a) * (1 - np.clip(g * am * 2.2, 0, 1))
    l = (a @ np.array([.3, .59, .11], np.float32))[..., None]; a = np.clip(l + (a - l) * sat, 0, 1); a = a + con * (a * a * (3 - 2 * a) - a); a = a * np.array(kan, np.float32)
    y, x = np.mgrid[0:H, 0:W]; r = np.hypot((x / W - .5) * 1.05, y / H - .5) / .72; a = a * (1 - vig * np.clip(r - .45, 0, 1) ** 1.5 * 1.6)[..., None]
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).resize((w, h), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1.0, 45, 2))
    while True:
        b = io.BytesIO(); im.save(b, 'JPEG', quality=q, optimize=True, progressive=True, subsampling='4:2:0')
        if b.tell() < enc * 1024 or q < 60: break
        q -= 1
    open(dst, 'wb').write(b.getvalue()); print(os.path.basename(dst), im.size, b.tell() // 1024, 'KB, kalite', q)

if __name__ == '__main__':
    src, out = sys.argv[1:3]
    for k in sys.argv[3:] or list(FILM):
        if os.path.exists('%s/%s.png' % (src, k)): teslim('%s/%s.png' % (src, k), '%s/%s.jpg' % (out, FILM[k][0]), k)
