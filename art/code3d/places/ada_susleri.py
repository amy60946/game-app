# Adalıların eşyaları (22 Aralık 2026): Pıtır'ın gölgesindeki hamak, Mavi'nin tüneği. Kodla; kalıp yerler.py ile aynı.
#   python -I ada_susleri.py -- <ad> [--draft png] [--preview png]
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import yerler as Y
from yerler import A, AT, EK, model, blob, tube, cyl
import kit


def _wrap(c, r, z0, z1, turns, m, thick=0.018, seed=0):
    """Az çokgenli halat sarımı (tek boru; doku halat dokusu)."""
    n = int(turns * 9); P = [(c[0] + math.cos(i / 9 * math.tau + seed) * r, c[1] + math.sin(i / 9 * math.tau + seed) * r, z0 + (z1 - z0) * i / n) for i in range(n + 1)]
    return tube('rope%d' % seed, P, [thick] * len(P), m, res=5)


def _post(name, x, lean, h, r, W, y=0.0):
    pts = [(x, y, -0.12), (x + lean * 0.35, y + 0.015, h * 0.35), (x + lean * 0.7, y - 0.015, h * 0.7), (x + lean, y, h)]
    return [tube(name, pts, [r * 1.15, r * 1.02, r * 0.95, r * 0.86], W, res=10),
            cyl(name + 'cap', (x + lean, y, h), r * 0.84, 0.03, A.m_wood('#e0b884', 'endgrain'), verts=12)]


@model(3000, decim=[(r'^post', 90), (r'^rope|^cord', 1.0), (r'^cloth', 1.0), (r'^pillow', 130), (r'^stone', 60)],
       weights=[(r'cloth', 1.6)])
def ad_hammock():
    """İki sahil kütüğü arasında çizgili hamak, bir yastık. Boyu X, 2,9 m."""
    W = A.m_wood('#cfae86', 'drift', age=1.0); R = AT.m_rope(); hi = []
    for s in (-1, 1):
        hi += _post('post%d' % (s + 1), s * 1.36, s * 0.12, 1.5, 0.075, W)
        hi.append(_wrap((s * 1.455, 0, 0), 0.083, 1.12, 1.24, 3.0, R, thick=0.018, seed=s + 2))
        for k in range(3):
            a = math.radians(120 * k + 20); hi.append(blob('stone%d%d' % (s, k), (s * 1.36 + math.cos(a) * 0.17, math.sin(a) * 0.17, 0.03), (0.1, 0.085, 0.05), A.m_flat('#c3bba9', 0.35, 9, 'pebble'), seg=10))
    nx, ny = 26, 10; L, wid = 0.98, 0.46; vs, fs = [], []
    def surf(u, v):                                       # u: −1..1 boy, v: −1..1 en
        w = wid * (0.45 + 0.55 * math.cos(u * math.pi / 2) ** 0.6)
        return (u * L, v * w, 0.5 + 0.42 * u * u + 0.17 * abs(v) ** 2.2 * (1 - 0.6 * u * u) + 0.008 * math.sin(v * 9 + u * 5))
    for lay in (0.0, -0.022):
        for i in range(nx + 1):
            for j in range(ny + 1):
                x, y, z = surf(-1 + 2 * i / nx, -1 + 2 * j / ny); vs.append((x, y, z + lay))
    n = (nx + 1) * (ny + 1); at = lambda i, j, l: l * n + i * (ny + 1) + j
    for i in range(nx):
        for j in range(ny):
            fs.append((at(i, j, 0), at(i + 1, j, 0), at(i + 1, j + 1, 0), at(i, j + 1, 0)))
            fs.append((at(i, j, 1), at(i, j + 1, 1), at(i + 1, j + 1, 1), at(i + 1, j, 1)))
        fs.append((at(i, 0, 1), at(i + 1, 0, 1), at(i + 1, 0, 0), at(i, 0, 0)))
        fs.append((at(i, ny, 0), at(i + 1, ny, 0), at(i + 1, ny, 1), at(i, ny, 1)))
    for j in range(ny):
        fs.append((at(0, j, 0), at(0, j + 1, 0), at(0, j + 1, 1), at(0, j, 1)))
        fs.append((at(nx, j, 1), at(nx, j + 1, 1), at(nx, j + 1, 0), at(nx, j, 0)))
    cl = EK.mesh_obj('cloth', vs, fs, [A.m_flat('#fbeccb', 0.1, 24, 'hamA'), A.m_flat('#ef7a55', 0.14, 24, 'hamB')]); hi.append(cl)
    for p in cl.data.polygons: p.material_index = int((p.center.x + L) / (2 * L) * 13 * 0.999) % 2     # enine çizgiler
    for s in (-1, 1):
        for j in range(5):
            x, y, z = surf(s, -1 + j * 0.5)
            hi.append(tube('cord%d%d' % (s, j), [(x, y, z), (s * 1.2, y * 0.35, 1.08), (s * 1.38, 0, 1.18)], [0.011] * 3, R, res=4))
    hi.append(blob('pillow', (-0.62, 0, 0.75), (0.15, 0.24, 0.075), A.m_flat('#3fb7b0', 0.2, 20, 'pillow'), rot=(0, 28, 0), seg=18))
    return hi


@model(1100, decim=[(r'^post', 90), (r'^bar', 80), (r'^rope', 1.0), (r'^stone', 60), (r'^shell', 60)], weights=[(r'shell', 1.5)])
def ad_perch():
    """Mavi'nin tüneği: sahil kütüğü, halatla bağlı çapraz dal, dibinde taşlar ve deniz kabuğu. Tünek üstü 1,05 m."""
    W = A.m_wood('#cfae86', 'drift', age=1.0); R = AT.m_rope(); hi = _post('post', 0.0, 0.0, 1.0, 0.07, W)
    hi.append(tube('bar', [(-0.42, 0.0, 0.99), (-0.15, 0.01, 1.01), (0.15, -0.01, 1.0), (0.42, 0.0, 1.02)], [0.036, 0.046, 0.046, 0.032], A.m_wood('#dcbf98', 'driftb', age=0.9), res=10))
    hi.append(_wrap((0, 0, 0), 0.082, 0.86, 0.96, 3.0, R, thick=0.017, seed=1))
    for k in range(5):
        a = math.radians(72 * k + 10); r = 0.1 + 0.02 * (k % 2); hi.append(blob('stone%d' % k, (math.cos(a) * 0.17, math.sin(a) * 0.17, 0.035), (r, r * 0.85, r * 0.5), A.m_flat('#c3bba9', 0.35, 9, 'pebble'), seg=10))
    hi.append(blob('shell', (0.2, 0.24, 0.03), (0.075, 0.06, 0.035), A.m_flat('#f6b7a5', 0.2, 30, 'shell'), seg=14))
    return hi


if __name__ == '__main__': Y.main()
