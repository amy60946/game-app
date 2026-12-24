"""Gövdeden ayrı parçalar: göz, göz kapağı, burun, boynuz, diş, dil, yaprak. Her biri (köşe, yüz, renk, malzeme)."""
import numpy as np
from model import hexc, smooth, mix, rot, spline


def izgara(nu, nv, kapali=True):
    i, j = np.meshgrid(np.arange(nu if kapali else nu - 1), np.arange(nv - 1)); a = (j * nu + i).ravel(); b = (j * nu + (i + 1) % nu).ravel(); return np.vstack([np.c_[a, b, b + nu], np.c_[a, b + nu, a + nu]])


def kure(c, r, aci=(0, 0, 0), renk='FFFFFF', mal='parlak', nu=72, nv=48, bicim=None):
    t = np.linspace(0, 2 * np.pi, nu, endpoint=False); p = np.linspace(.0005, np.pi - .0005, nv); P, T = np.meshgrid(p, t, indexing='ij'); q = np.stack([np.sin(P) * np.cos(T), np.sin(P) * np.sin(T), np.cos(P)], -1).reshape(-1, 3)
    v = q * np.array(r); v = bicim(v, q) if bicim else v; v = v @ rot(*aci).T + np.array(c); col = renk(q) if callable(renk) else np.broadcast_to(hexc(renk), v.shape); return v, izgara(nu, nv)[:, ::-1], col, mal


def boru(pts, renk='FFFFFF', mal='mat', nu=28, n=40, bicim=None, uc=True):
    """eğri boyunca boru (boynuz, tırnak, sap). renk: hex ya da f(u, açı)"""
    s = spline(pts, n); c, r = s[:, :3], s[:, 3]; t = np.gradient(c, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; a = np.array([1., 0, 0]) if abs(t[0][0]) < .8 else np.array([0, 1., 0]); V = []; U = []
    for i in range(n):
        a = a - t[i] * a.dot(t[i]); a /= np.linalg.norm(a); b = np.cross(t[i], a); th = np.linspace(0, 2 * np.pi, nu, endpoint=False); rr = r[i] * (bicim(i / (n - 1), th) if bicim else 1)
        V.append(c[i] + (np.cos(th) * rr)[:, None] * a + (np.sin(th) * rr)[:, None] * b); U.append(np.c_[np.full(nu, i / (n - 1)), th])
    V += [c[-1] + t[-1] * r[-1] * .6 + (V[-1] - c[-1]) * .55, np.repeat((c[-1] + t[-1] * r[-1] * .85)[None], nu, 0)]; U += [U[-1], U[-1]]; V = np.vstack(V); U = np.vstack(U)
    return V, izgara(nu, n + 2), renk(U[:, 0], U[:, 1]) if callable(renk) else np.broadcast_to(hexc(renk), V.shape), mal


def ayna(p): v, f, c, m = p; return v * [-1, 1, 1], f[:, ::-1], c, m


def goz(g, sd, nu=176, nv=132):
    """g: c, r, iris (hex, hex), irisr (yarıçapa oran), bebek (en, boy) irise oran, ak, dis (dışa dönüş), yukari; parıltılar iki gözde aynı yönde durur."""
    c = np.array(g['c']) * [sd, 1, 1]; r = g['r']; b_ = g.get('bak', (0, 0)); fw = np.array([sd * g.get('dis', .16) + b_[0], -1, g.get('yukari', .03) + b_[1]]); fw /= np.linalg.norm(fw); rt = np.cross(fw, [0, 0, 1.]); rt /= np.linalg.norm(rt); up = np.cross(rt, fw)
    t = np.linspace(0, 2 * np.pi, nu, endpoint=False); p = np.linspace(.0005, 2.2, nv); P, T = np.meshgrid(p, t, indexing='ij'); a, b, d = (np.sin(P) * np.cos(T)).ravel(), (np.sin(P) * np.sin(T)).ravel(), np.cos(P).ravel()
    en, boy, de = g.get('oran', (1, 1.06, .92)); v = c + r * (a[:, None] * rt * en + b[:, None] * up * boy + d[:, None] * fw * de); on = d > 0; q = np.hypot(a, b) + (~on) * 2; an = np.arctan2(b, a)
    R = g.get('irisr', .74); i1, i2 = map(hexc, g['iris']); ak = hexc(g.get('ak', 'FFFDF8')); col = mix(ak, ak * hexc('EEF1F6'), smooth(.70, 1.0, q)); col = mix(col, ak * hexc('CBD6E8'), .55 * smooth(.30, .95, b))
    ic = mix(i1, i2, smooth(.30, -.62, b / R)); ic = mix(ic, i1 * .55, .22 * (.5 + .5 * np.sin(an * 40 + 3 * np.sin(an * 7))) * smooth(.4, .7, q / R)); ic = mix(ic, i1 * .32, smooth(.80, 1.0, q / R) * .9)
    be, bb = g.get('bebek', (.62, .62)); ku = g.get('us', 2.); pu = (np.abs(a) / (be * R)) ** ku + (np.abs(b) / (bb * R)) ** ku; ic = mix(ic, hexc(g.get('siyah', '120F1E')), smooth(1.10, .92, pu)); ic = mix(ic, np.minimum(i2 * 1.25, 1), .55 * np.exp(-((q / R - .80) / .13) ** 2) * smooth(-.25, -.85, np.sin(an)))       # altta ışık hilali
    col = mix(col, ic, smooth(R + .022, R - .022, q))
    for x, y, s, k in g.get('pir', ((-.24, .30, .21, 1), (.27, -.27, .095, .9))): col = mix(col, np.ones(3), k * smooth(s * 1.10, s * .90, np.hypot(a - x, (b - y) * .92)) * on)
    return v, izgara(nu, nv)[:, ::-1], col, 'goz'


def kapak(g, sd, renk, ust=52, alt=None, egim=0, kalin=1.075, nu=64, nv=26, kav=0.):
    """üst (ve istenirse alt) göz kapağı: gözün üstünde ince kabuk; ust = kenarın yükseklik açısı (büyük = açık göz), egim + = dış köşe aşağı (yumuşak bakış)"""
    c = np.array(g['c']) * [sd, 1, 1]; r = g['r']; fw = np.array([sd * g.get('dis', .16), -1, g.get('yukari', .03)]); fw /= np.linalg.norm(fw); rt = np.cross(fw, [0, 0, 1.]); rt /= np.linalg.norm(rt); up = np.cross(rt, fw); en, boy, de = g.get('oran', (1, 1.06, .92)); out = []
    for yon, a0 in ((1, ust), (-1, alt)):
        if a0 is None: continue
        fi = np.radians(np.linspace(a0, 172, nv - 3)); fi = np.r_[fi[0] + .10, fi[0] + .012, fi[0] - .014, fi]; K = 1 + (kalin - 1) * (1 if yon > 0 else .6); rad = np.r_[r * .98, r * (1 + (K - 1) * .45), r * (1 + (K - 1) * .85), np.full(nv - 3, r * K)]
        la = np.radians(np.linspace(-90, 90, nu)); eg = -np.radians(egim) * np.linspace(-1, 1, nu) * sd * yon + (.10 * np.cos(la) ** 2 if yon < 0 else 0) + yon * kav * np.cos(la) ** 2; V = []
        for i in range(nv): V.append(c + rad[i] * (np.cos(la)[:, None] * (np.cos(fi[i] + eg)[:, None] * fw * de + yon * np.sin(fi[i] + eg)[:, None] * up * boy) + np.sin(la)[:, None] * rt * en))
        k = hexc(renk) if isinstance(renk, str) else renk; w = np.repeat(np.linspace(0, 1, nv), nu); f = izgara(nu, nv, False); out.append((np.vstack(V), f if yon > 0 else f[:, ::-1], mix(k * .80, k, smooth(0, .22, w)), 'deri'))
    return out


def kirpik(g, sd, ust=52, n=3, boy=.30, renk='2A2036', egim=0):
    """yalnız dış köşede birkaç kısa, yumuşak kirpik"""
    c = np.array(g['c']) * [sd, 1, 1]; r = g['r'] * 1.05; fw = np.array([sd * g.get('dis', .16), -1, .03]); fw /= np.linalg.norm(fw); rt = np.cross(fw, [0, 0, 1.]); rt /= np.linalg.norm(rt); up = np.cross(rt, fw); o = []
    for i in range(n):
        la = np.radians(38 + 17 * i) * sd; fi = np.radians(ust - egim * abs(la) / 1.57); p = lambda R, d=0: c + R * (np.cos(la) * (np.cos(fi + d) * fw * .92 + np.sin(fi + d) * up * 1.06) + np.sin(la) * rt)
        o.append(boru([(*p(r), r * .055), (*(p(r * (1 + boy * .5)) + up * r * .05), r * .042), (*(p(r * (1 + boy)) + up * r * boy * .45), r * .012)], renk, 'mat', 10, 12))
    return o
