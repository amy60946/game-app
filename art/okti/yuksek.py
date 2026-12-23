"""Yüksek ayrıntılı model: gövde (SDF → ağ → deri), vantuz, göz, dudak. Önbelleğe .npz yazar.  python yuksek.py kisa|uzun <klasör> [h]"""
import sys, time, copy, numpy as np
from form import build
from sdf import subdivide, normals
from deri import skin, suckers, sucker_mesh, place, C, mix, smooth, hexc
from parcalar import eye, eye_color, lips


def relax(v, f, it=3):
    e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); d = np.bincount(e[:, 0], minlength=len(v))[:, None]
    for _ in range(it): a = np.stack([np.bincount(e[:, 0], v[e[:, 1], k], len(v)) for k in range(3)], 1); v = v + .6 * (a / np.maximum(d, 1) - v)
    return v


def surface(F, v, it=2):
    for _ in range(it):
        d = F.sample(v); e = F.h * .7
        g = np.stack([F.sample(v + o * e) - F.sample(v - o * e) for o in np.eye(3)], 1); g /= np.linalg.norm(g, axis=1)[:, None] + 1e-9
        v = v - g * d[:, None]
    return v


def lip_y(F, sp):
    y = np.linspace(sp['lo'][1], 0, 400); f = F.sample(np.c_[np.zeros(400), y, np.full(400, sp['lip']['c'][2])]); return y[np.argmax(f < 0)]


def main(name, out, h=.0062, sub=1):
    t = time.time(); rng = np.random.default_rng(13); F, L, sp = build(name, h); Pf = copy.copy(F); Pf.d = F.part; v, f = F.mesh()
    for _ in range(sub): v, f = subdivide(v, f)
    v = surface(F, relax(v, f)); n = normals(v, f); part = Pf.sample(v); c, hgt, info = skin(v, n, L, sp, rng, part); sk = suckers(L, F, sp)
    from scipy.spatial import cKDTree                               # vantuz dibine yumuşak gölge
    if sk:
        P = np.array([s[0] for s in sk]); r = np.array([s[2] for s in sk]); d, j = cKDTree(P).query(v); c = mix(c, C['cukur'], .50 * smooth(1.55, .95, d / r[j]))
    np.savez(f'{out}/{name}.npz', v=v + n * hgt[:, None], f=f, c=c, base=v)
    import pickle; pickle.dump(dict(F=F, L=L, sp=sp, sk=sk, ly=lip_y(F, sp)), open(f'{out}/{name}.pkl', 'wb'))
    print(name, 'köşe', len(v), 'vantuz', len(sk), 'sn', round(time.time() - t, 1), flush=True)


if __name__ == '__main__': main(sys.argv[1], sys.argv[2], float(sys.argv[3]) if len(sys.argv) > 3 else .0062)
