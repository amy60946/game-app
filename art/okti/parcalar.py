"""Göz ve dudak: ağ + renk (köşede). Oyun ağında da aynı işlevler az parçayla çağrılır."""
import numpy as np
from deri import C, hexc, smooth, mix


def grid(nu, nv, closed_u=True):
    f = []
    for j in range(nv - 1):
        for i in range(nu if closed_u else nu - 1):
            a, b = j * nu + i, j * nu + (i + 1) % nu; f += [(a, b, b + nu), (a, b + nu, a + nu)]
    return np.array(f)


def eye(sp, side, nu=96, nv=64):
    """Yatay göz bebekli (gerçek ahtapot gibi), iri ve sıcak bakışlı göz. uv = önden düz izdüşüm."""
    e = sp['eye']; c = np.array(e['c']) * [side, 1, 1]; r = e['r']
    fw = np.array([side * .11, -1, .02]); fw /= np.linalg.norm(fw); rt = np.cross(fw, [0, 0, 1.]); rt /= np.linalg.norm(rt); up = np.cross(rt, fw)
    th = np.linspace(0, 2 * np.pi, nu, endpoint=False); ph = np.linspace(.0005, 1.75, nv); P, T = np.meshgrid(ph, th, indexing='ij')
    a = np.sin(P) * np.cos(T); b = np.sin(P) * np.sin(T); d = np.cos(P)
    v = c + r * (a[..., None] * rt + b[..., None] * up * 1.04 + d[..., None] * fw * .92)
    k = P / 1.75 * .5; uv = np.stack([.5 + k * np.cos(T) * .96, .5 + k * np.sin(T) * .96], -1)
    return v.reshape(-1, 3), uv.reshape(-1, 2), grid(nu, nv)[:, ::1], np.stack([a, b, d], -1).reshape(-1, 3), dict(c=c, fw=fw, rt=rt, up=up)


def eye_color(q, side, asp=1.25, iris=.768):
    """q: göz yerel birim yönü (sağ, yukarı, ön). Boyama: ak, altın iris, yatay bebek, iki parıltı."""
    a, b, d = q.T; rr = np.hypot(a, b) + (d < 0) * 2; o = iris / .768
    col = mix(hexc('FFFDF7'), hexc('CFE6F2'), smooth(.55, 1.0, rr)); col = mix(col, hexc('B9CFE8'), .55 * smooth(.25, .95, b))
    ir = smooth(iris + .017, iris - .018, rr); ic = mix(C['iris'], C['iris2'], smooth(.25, -.55, b)); ang = np.arctan2(b, a)
    ic = mix(ic, hexc('A9581F'), .26 * (0.5 + .5 * np.sin(ang * 34)) * smooth(.30, .55, rr)); ic = mix(ic, hexc('7A3A1E'), smooth(.62 * o, .76 * o, rr) * .85)
    col = mix(col, ic, ir)
    pu = (np.abs(a) / (.57 * o)) ** 2.2 + (np.abs(b + .01) / (.57 * o / asp)) ** 2.2; col = mix(col, hexc('17243B'), smooth(1.10, .92, pu) * ir)
    for x, y, s in ((-.20, .25, .155), (.20, -.17, .065)): col = mix(col, np.ones(3), smooth(s * 1.12, s * .88, np.hypot(a - x, b - y)) * (d > 0))
    return col


def lid(sp, side, nu=40, nv=22, alt=False):
    """Üst göz kapağı: gözün çevresinde dönen kabuk (kemiği göz merkezinde; aşağı dönünce göz kırpar)."""
    v, uv, f, q, e = eye(sp, side, 4, 3); r = sp['eye']['r']; edge = sp['eye']['kapak']; R = r * 1.085; fi = np.radians(np.linspace(edge, 165, nv - 3)); fi = np.r_[[fi[0] + .10, fi[0] + .015, fi[0] - .012], fi]
    rad = np.r_[[r * .97, r * 1.02, r * 1.065], np.full(nv - 3, R)] if not alt else np.r_[[r * .97, r * 1.012, r * 1.035], np.full(nv - 3, r * 1.045)]; la = np.radians(np.linspace(-89, 89, nu)); tilt = np.radians(sp['eye'].get('egim', -9)) * np.linspace(-1, 1, nu) * side
    V = [e['c'] + rad[i] * (np.cos(la)[:, None] * (np.cos(fi[i] - tilt)[:, None] * e['fw'] * .95 + np.sin(fi[i] - tilt)[:, None] * e['up'] * 1.03) + np.sin(la)[:, None] * e['rt']) for i in range(nv)]
    if alt:                                                   # alt kapak: yanağın ittiği ince hilal, gözü gülümsetir (kemiksiz, başa bağlı)
        fi = np.radians(-np.linspace(53, 120, nv - 3)); fi = np.r_[[fi[0] - .10, fi[0] - .015, fi[0] + .012], fi]; yay = .10 * np.cos(la) ** 2
        V = [e['c'] + rad[i] * (np.cos(la)[:, None] * (np.cos(fi[i] + yay)[:, None] * e['fw'] * .95 + np.sin(fi[i] + yay)[:, None] * e['up'] * 1.03) + np.sin(la)[:, None] * e['rt']) for i in range(nv)]
    c = mix(mix(C['orta'], C['ust'], .35), mix(C['orta'], C['ust'], .15), np.repeat(np.linspace(0, 1, nv), nu)); return np.vstack(V), None, grid(nu, nv, False), c


def lips(sp, surf_y, nu=168, nv=44):
    """Ağız: küçük, yumuşak, yatay; köşeleri yukarı kıvrılan sakin bir gülümseme (insan dudağı değil, dolgun deri halkası)."""
    l = sp['lip']; r = l['r']; A, B = l['w'] - r, l['h'] - r; c = np.array([0, surf_y, l['c'][2]])
    th = np.linspace(0, 2 * np.pi, nu, endpoint=False); ph = np.linspace(0, 2 * np.pi, nv); P, T = np.meshgrid(ph, th, indexing='ij'); s, k = np.sin(T), np.cos(T)
    nx, nz = k * B, s * A; m = np.hypot(nx, nz); nx, nz = nx / m, nz / m; inner = smooth(.3, -1, np.cos(P)); rm = r * (.90 - .24 * s)                    # üst dudak alttakinin ~%60'ı
    ax, az = A * k, B * s; smile = l.get('gul', .30) * l['h'] * (np.abs(ax) / A) ** 2.2
    x = ax + rm * np.cos(P) * nx; z = az + rm * np.cos(P) * nz + smile; y = -rm * (l['cik'] / r) * np.sin(P) + ax ** 2 * (1.35 if sp['stage'] == 'yavru' else 1.9)
    v = np.stack([x, y, z], -1).reshape(-1, 3) + c
    col = mix(C['dudak'], C['dudak2'], (inner * .9).ravel()); col = mix(col, hexc('FFB3A4'), (.40 * np.exp(-((np.cos(P) - .3) / .5) ** 2) * smooth(.1, 1, np.sin(P)) * (.5 + .5 * s)).ravel())
    col = mix(col, C['alt'], (.62 * smooth(.62, 1.0, np.cos(P)) * smooth(.75, -.1, np.sin(P))).ravel())      # dış kenar deriye karışır: ruj değil, derinin kendisi
    uv = np.stack([T / (2 * np.pi), P / (2 * np.pi)], -1).reshape(-1, 2)
    m = 24; t = np.linspace(0, 2 * np.pi, m, endpoint=False); bx = A * np.cos(t); bz = B * np.sin(t) + l.get('gul', .30) * l['h'] * np.abs(np.cos(t)) ** 2.2
    bv = np.vstack([np.c_[bx, np.full(m, -l['cik'] * .32) + bx ** 2 * 1.5, bz], [[0, 0, 0]]]) + c; bf = np.array([((i + 1) % m, i, m) for i in range(m)])
    return (v, uv, grid(nu, nv), col), (bv, bf, C['agiz'])


def siphon(sp, nu=48):
    """Sifon (huni): ahtapotun su püskürttüğü yumuşak boru; ağzı hafif açılır, içi koyulaşır."""
    from sdf import spline, frames
    s = spline(sp['siphon'], 9); c, r = s[1:, :3], s[1:, 3]; t, v = frames(c, (0, 0, 1)); b = np.cross(t, v); e, q, u = c[-1], r[-1], t[-1]
    ring = [(c[i], r[i] * (1 + .06 * np.sin(i * 2.2)), t[i], v[i], b[i], 0) for i in range(len(c))] + [(e + u * q * .22, q * 1.12, u, v[-1], b[-1], .25), (e + u * q * .34, q * 1.02, u, v[-1], b[-1], .55), (e + u * q * .28, q * .80, u, v[-1], b[-1], .8), (e - u * q * .3, q * .55, u, v[-1], b[-1], 1), (e - u * q * .5, q * .02, u, v[-1], b[-1], 1)]
    th = np.linspace(0, 2 * np.pi, nu, endpoint=False); V = np.vstack([o + R * (np.cos(th)[:, None] * vv + np.sin(th)[:, None] * bb) for o, R, _, vv, bb, _ in ring]); k = np.repeat([x[-1] for x in ring], nu); w = np.repeat(np.linspace(0, 1, len(ring)), nu)
    col = mix(C['orta'], C['alt'], smooth(0, .6, w)); col = mix(col, mix(C['orta'], C['acik'], .5), smooth(.05, .5, k)); col = mix(col, C['ust'] * .62, smooth(.6, 1, k))      # kenarı deri renginde: uzaktan göz sanılmasın
    return V, np.stack([np.tile(th / (2 * np.pi), len(ring)), w], -1), grid(nu, len(ring)), col
