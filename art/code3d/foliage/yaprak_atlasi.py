"""Dal ve yaprak kartları (23 Aralık 2026, kullanıcı: "dalların tek tek görülmesi, dallar arası aralıklar, yaprak tonları").

Her kart, iğnesi/yaprağı tek tek kurulmuş gerçek bir dalın Blender'da tepeden çekilmiş saydam resmidir; oyunda World/TreeMeshes dalları bu
kartlardan örer (Pofi/Leaf). Hazır görsel yok, hepsi burada üretilir.

  python -I art/code3d/foliage/yaprak_atlasi.py <çıktı klasörü> [pine|broad]
Çıktı: leaf_pine.png, leaf_broad.png (1024², 2 x 2 kart). Kartın altı (v = 0) dalın gövdeye bağlandığı yer.
  pine : sol alt uzun dal · sağ alt seyrek dal · sol üst tepe sürgünü · sağ üst kuru dal
  broad: sol alt yuvarlak yaprak · sağ alt huş yaprağı · sol üst çalı · sağ üst çiçekli dal
"""
import math, random, sys
import bpy

OUT = sys.argv[1]; WHICH = sys.argv[2:] or ["pine", "broad"]
SRGB = lambda h: tuple(((int(h[i:i+2], 16) / 255) / 12.92 if int(h[i:i+2], 16) / 255 <= 0.04045 else ((int(h[i:i+2], 16) / 255 + 0.055) / 1.055) ** 2.4) for i in (1, 3, 5))
def mix(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))


class Card:
    def __init__(self, seed): self.v, self.f, self.c, self.r = [], [], [], random.Random(seed)

    def quad(self, p, q, w0, w1, z0, z1, col, col1=None, roll=0.0):
        """p'den q'ya incelen şerit; roll = düzlemden dönme (iğneler farklı ışık alsın)."""
        if min(p[0], q[0], p[1] + 0.02, q[1] + 0.02) < 0.012 or max(p[0], q[0], p[1], q[1]) > 0.988: return      # komşu karta taşmasın
        dx, dy = q[0] - p[0], q[1] - p[1]; n = math.hypot(dx, dy) or 1e-6; nx, ny = -dy / n, dx / n
        b = len(self.v); c, s = math.cos(roll), math.sin(roll)
        for (x, y), w, z in ((p, w0, z0), (q, w1, z1)):
            self.v += [(x - nx * w * c, y - ny * w * c, z - w * s), (x + nx * w * c, y + ny * w * c, z + w * s)]
        self.f.append((b, b + 1, b + 3, b + 2)); self.c += [col, col, col1 or col, col1 or col]

    def leaf(self, x, y, z, ang, size, wide, col, tilt, tip=0.0):
        """Yaprak: altı köşeli, orta damarı hafif kırık."""
        ca, sa = math.cos(ang), math.sin(ang); b = len(self.v)
        pts = [(0, 0), (0.30, wide * 0.85), (0.62, wide), (1.0, 0), (0.62, -wide), (0.30, -wide * 0.85), (0.5, 0)]
        for i, (u, w) in enumerate(pts):
            u *= size; w *= size
            self.v.append((x + ca * u - sa * w, y + sa * u + ca * w, z + (0 if i in (0, 3, 6) else 0.06 * size) + tilt * u + (tilt * 0.7) * w))
            k = 0.82 if i == 6 else 1.0 + tip * (u / size - 0.4)
            self.c.append(tuple(min(1, a * k) for a in col))
        self.f += [(b, b + 1, b + 6), (b + 1, b + 2, b + 6), (b + 2, b + 3, b + 6), (b + 3, b + 4, b + 6), (b + 4, b + 5, b + 6), (b + 5, b, b + 6)]


BARK, BARK2 = SRGB("#5A3B28"), SRGB("#7A5638")
DARK, MID, TIP = SRGB("#1C4A34"), SRGB("#38703F"), SRGB("#8FA64E")


def twig(c, x, y, ang, L, z, needle, dens, tone, depth=0):
    """İğneli sürgün: hafif kıvrık eksen, iki yandan öne yatık iğneler; ucu açık yeşil (yeni sürgün)."""
    r = c.r; n = max(3, int(L / 0.02)); bend = r.uniform(-0.35, 0.35); px, py = x, y
    for i in range(n):
        t = i / n; a = ang + bend * t; qx, qy = px + math.cos(a) * L / n, py + math.sin(a) * L / n
        w = 0.0042 * (1 - 0.6 * t) * (1.5 if depth == 0 else 1)
        c.quad((px, py), (qx, qy), w, w * 0.9, z, z, mix(BARK, BARK2, r.random()))
        m = max(1, int(L / n * dens))
        for k in range(m):
            for s in (-1, 1):
                if r.random() < 0.10: continue
                u = (k + r.random()) / m; sx, sy = px + (qx - px) * u, py + (qy - py) * u
                aa = a + s * r.uniform(0.55, 1.05) * (1 - 0.35 * t); l = needle * r.uniform(0.75, 1.2) * (1 - 0.25 * t)
                g = min(1, max(0, t * 0.75 + tone + r.uniform(-0.22, 0.22))); col = mix(DARK, MID, min(1, g * 1.7)) if g < 0.6 else mix(MID, TIP, (g - 0.6) / 0.4)
                zz = z + r.uniform(-0.012, 0.022)
                c.quad((sx, sy), (sx + math.cos(aa) * l, sy + math.sin(aa) * l), 0.0032, 0.0012, zz, zz + r.uniform(-0.01, 0.012), col, mix(col, TIP, 0.25), r.uniform(-0.9, 0.9))
        px, py = qx, qy
    for k in range(5):      # uç püskülü
        aa = ang + bend + r.uniform(-0.6, 0.6); c.quad((px, py), (px + math.cos(aa) * needle, py + math.sin(aa) * needle), 0.003, 0.001, z + 0.01, z + 0.012, mix(MID, TIP, r.uniform(0.4, 1)))


def pine_branch(seed, skip, width, dens):
    c = Card(seed); r = c.r; pts = []; x = 0.5; ph = r.uniform(0, 6)
    for i in range(41): pts.append((0.5 + 0.022 * math.sin(i / 40 * 4.5 + ph) * (i / 40), i / 40 * 0.93))
    for i in range(40):
        w = 0.0125 * (1 - i / 40 * 0.8); c.quad(pts[i], pts[i + 1], w, w * 0.98, -0.02, -0.02, mix(BARK, BARK2, r.random()))
    y = 0.055; side = 1
    while y < 0.90:
        t = y / 0.93; i = min(39, int(t * 40)); bx, by = pts[i]
        prof = width * (math.sin(min(1, t / 0.42) * math.pi / 2) ** 0.7 if t < 0.42 else (1 - (t - 0.42) / 0.62) ** 0.85)
        for s in (side, -side):
            if r.random() < skip: continue
            L = prof * r.uniform(0.62, 1.14); a = math.pi / 2 - s * r.uniform(0.70, 1.02) * (1 - 0.35 * t)
            z = r.uniform(-0.03, 0.05); tone = r.uniform(-0.05, 0.30)
            twig(c, bx, by, a, L, z, 0.034, dens, tone)
            m = int(L / 0.075)
            for k in range(1, m + 1):     # yan sürgünler
                u = k / (m + 1); tx, ty = bx + math.cos(a) * L * u, by + math.sin(a) * L * u
                for q in (-1, 1):
                    if r.random() < 0.38: continue
                    twig(c, tx, ty, a + q * r.uniform(0.55, 0.9), L * 0.24 * (1 - u * 0.55) * r.uniform(0.6, 1.3), z + 0.012, 0.030, dens * 0.95, tone + 0.12, 1)
        y += r.uniform(0.066, 0.105); side = -side
    twig(c, pts[36][0], pts[36][1], math.pi / 2, 0.12, 0.02, 0.042, dens, 0.4)
    return c


def pine_top(seed):
    """Tepe sürgünü yandan: dik eksen, yukarı kalkık kısa dallar."""
    c = Card(seed); r = c.r
    for i in range(30): c.quad((0.5, i / 30 * 0.9), (0.5, (i + 1) / 30 * 0.9), 0.011 * (1 - i / 34), 0.011 * (1 - (i + 1) / 34), -0.02, -0.02, mix(BARK, BARK2, r.random()))
    y = 0.02
    while y < 0.86:
        t = y / 0.86; L = 0.44 * (1 - t) ** 0.8 + 0.05
        for s in (-1, 1):
            if r.random() < 0.12: continue
            a = math.pi / 2 - s * (1.28 - 0.62 * t + r.uniform(-0.15, 0.15)); l = L * r.uniform(0.7, 1.08); z = r.uniform(-0.03, 0.04); tone = r.uniform(0, 0.3)
            twig(c, 0.5, y, a, l, z, 0.040, 175, tone)
            for u in (0.35, 0.6, 0.8):
                for q in (-1, 1):
                    if r.random() < 0.3: continue
                    twig(c, 0.5 + math.cos(a) * l * u, y + math.sin(a) * l * u, a + q * 0.7, l * 0.3 * (1.1 - u), z + 0.01, 0.034, 170, tone + 0.12, 1)
        y += r.uniform(0.035, 0.06)
    twig(c, 0.5, 0.82, math.pi / 2, 0.15, 0.03, 0.040, 175, 0.5)
    return c


def dead(seed):
    """Alt gövdede kuru dal: çıplak çubuklar, birkaç yosun tutamı ve seyrek iğne."""
    c = Card(seed); r = c.r; moss = SRGB("#6E8240")
    def go(x, y, a, L, w, d):
        n = 9
        for i in range(n):
            a += r.uniform(-0.11, 0.11); qx, qy = x + math.cos(a) * L / n, y + math.sin(a) * L / n
            c.quad((x, y), (qx, qy), w * (1 - i / n * 0.7), w * (1 - (i + 1) / n * 0.7), 0, 0, mix(SRGB("#5C4A3A"), SRGB("#8A7560"), r.random()))
            if d < 2 and i > 1 and r.random() < (0.8 if d == 0 else 0.55): go(qx, qy, a + r.choice((-1, 1)) * r.uniform(0.5, 1.0), L * r.uniform(0.3, 0.5), w * 0.55, d + 1)
            if r.random() < 0.35:
                for _ in range(14):
                    aa = -math.pi / 2 + r.uniform(-0.5, 0.5); l = r.uniform(0.02, 0.06); c.quad((qx, qy), (qx + math.cos(aa) * l * 0.4 + r.uniform(-.02, .02), qy + math.sin(aa) * l), 0.0035, 0.001, 0.02 + r.uniform(0, .02), 0.02 + r.uniform(0, .02), mix(moss, SRGB("#46602F"), r.random()))
            elif d and r.random() < 0.5: twig(c, qx, qy, a + r.uniform(-.8, .8), 0.09, 0.02, 0.032, 150, 0.1, 1)
            x, y = qx, qy
    go(0.5, 0.0, math.pi / 2, 0.92, 0.013, 0); return c


def cluster(seed, size, wide, cols, n, spread, bloom=None, stem=BARK2):
    """Yapraklı dal ucu: birkaç ince çubuk ve üst üste binen yapraklar; kenar yaprakları tek tek seçilir."""
    c = Card(seed); r = c.r; tips = []
    for k in range(9):
        a = math.pi / 2 + (k - 4) / 4 * 1.05 + r.uniform(-.1, .1); L = r.uniform(0.40, 0.78) * (1 - abs(k - 4) * 0.06) * spread; x, y = 0.5, 0.04
        for i in range(8):
            a += r.uniform(-.12, .12); qx, qy = x + math.cos(a) * L / 8, y + math.sin(a) * L / 8
            c.quad((x, y), (qx, qy), 0.008 * (1 - i / 10), 0.008 * (1 - (i + 1) / 10), -0.05, -0.05, stem); x, y = qx, qy
            if i > 0: tips.append((x, y, a, i / 8))
    for k in range(n):
        x, y, a, t = r.choice(tips); x += r.gauss(0, 0.045); y += r.gauss(0, 0.045); d = math.hypot(x - 0.5, (y - 0.5) * 0.95)
        if d > 0.45: continue
        aa = math.atan2(y - 0.18, x - 0.5) + r.uniform(-0.9, 0.9); z = r.uniform(-0.04, 0.09); s = size * r.uniform(0.7, 1.15)
        if x + math.cos(aa) * s < 0.01 or x + math.cos(aa) * s > 0.99 or y + math.sin(aa) * s > 0.99 or y + math.sin(aa) * s < 0.005: continue
        g = min(1, max(0, 0.25 + d * 0.9 + (z + 0.04) * 3 + r.uniform(-0.3, 0.3))); col = mix(cols[0], cols[1], min(1, g * 2)) if g < 0.5 else mix(cols[1], cols[2], (g - 0.5) * 2)
        if bloom and r.random() < bloom[1]:
            fc = r.choice(bloom[0]); z += 0.07
            for q in range(5): c.leaf(x, y, z + q * 0.001, aa + q * 1.2566, s * 0.52, 0.42, mix(fc, (1, 1, 1), r.uniform(0, 0.25)), r.uniform(-.2, .2), 0.2)
            for q in range(5): c.leaf(x, y, z + 0.02, aa + q * 1.2566 + 0.6, s * 0.13, 0.6, SRGB("#F2C14E"), 0.0)
        else: c.leaf(x, y, z, aa, s, wide, col, r.uniform(-0.5, 0.5), 0.35)
    return c


def scene():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 96; s.cycles.use_denoising = False
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices()
    for d in p.devices: d.use = True
    s.cycles.device = 'GPU'; s.render.film_transparent = True; s.view_settings.view_transform = 'Standard'; s.render.resolution_x = s.render.resolution_y = 1024; s.cycles.max_bounces = 3
    s.cycles.pixel_filter_type = 'BLACKMAN_HARRIS'; s.cycles.filter_width = 1.1
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.82
    l = bpy.data.lights.new('s', 'SUN'); l.energy = 1.1; l.angle = 0.2; lo = bpy.data.objects.new('s', l); lo.rotation_euler = (0.5, 0.35, 0); s.collection.objects.link(lo)
    c = bpy.data.cameras.new('c'); c.type = 'ORTHO'; c.ortho_scale = 2.0; co = bpy.data.objects.new('c', c); co.location = (1, 1, 5); s.collection.objects.link(co); s.camera = co
    m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'c'; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.8; b.inputs['Specular IOR Level'].default_value = 0.1
    nt.links.new(a.outputs[0], b.inputs['Base Color']); return s, m


def put(s, m, card, ox, oy):
    me = bpy.data.meshes.new('k'); me.from_pydata(card.v, [], card.f); at = me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER')
    for lp in me.loops: at.data[lp.index].color = (*card.c[lp.vertex_index], 1)
    me.materials.append(m); o = bpy.data.objects.new('k', me); o.location = (ox, oy, 0); s.collection.objects.link(o); return len(card.f)


SETS = {
    "pine": lambda: [pine_branch(3, 0.06, 0.52, 190), pine_branch(11, 0.22, 0.48, 180), pine_top(5), dead(8)],
    "broad": lambda: [cluster(2, 0.10, 0.34, (SRGB("#2B5A2C"), SRGB("#4F8A3A"), SRGB("#9CBF55")), 560, 1.0),
                      cluster(4, 0.075, 0.42, (SRGB("#3F7038"), SRGB("#6FA048"), SRGB("#BCCB5C")), 620, 1.0, stem=SRGB("#6B5546")),
                      cluster(6, 0.085, 0.30, (SRGB("#1F5136"), SRGB("#3E7F45"), SRGB("#86AE52")), 760, 1.02),
                      cluster(9, 0.095, 0.34, (SRGB("#356B37"), SRGB("#5E9444"), SRGB("#A3BE5A")), 560, 1.0, ((SRGB("#F6B3C6"), SRGB("#FBE3EA"), SRGB("#E98FAE")), 0.42))],
}
for name in WHICH:
    s, m = scene(); n = sum(put(s, m, c, i % 2, i // 2) for i, c in enumerate(SETS[name]()))
    s.render.filepath = f"{OUT}/leaf_{name}.png"; s.render.image_settings.color_mode = 'RGBA'; bpy.ops.render.render(write_still=True); print(name, n, "yüz")
