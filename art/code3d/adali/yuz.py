"""Yüz parçaları: göz, göz kapağı, kaş, ağız. Hepsi parametrik yüzey: yüksek ve oyun ağı aynı işlevden çıkar.
Her işlev (v, f, uvf, c) verir; uvf yüz köşesi başına uv."""
import numpy as np
from alan import *


def flip(f, uvf, yes): return (f[:, ::-1].copy(), uvf[:, ::-1].copy()) if yes else (f, uvf)


def vol(v, f, uvf):
    """Kapalı ağ: yüzler dışa baksın."""
    a, b, c = (v[f[:, k]] - v.mean(0) for k in range(3)); return flip(f, uvf, np.einsum('ij,ij->', a, np.cross(b, c)) < 0)


def facing(v, f, uvf, d=(0, -1, 0)):
    return flip(f, uvf, (np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]) @ A(d, float)).sum() < 0)


def around(v, f, uvf, c):
    """c noktasından dışa baksın."""
    return flip(f, uvf, np.einsum('ij,ij->', np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), v[f].mean(1) - A(c)) < 0)


def eye_frame(c, out=.11, up=.02):
    s = np.sign(c[0]) or 1; fw = A([s * out, -1, up], float); fw /= np.linalg.norm(fw); lf = np.cross([0, 0, 1.], fw); lf /= np.linalg.norm(lf); return fw, lf, np.cross(fw, lf)      # ön, karakterin solu, yukarı


def eye(c, r, nu, nv, iris='C98A2B', iris2='F0C060', bebek='17243B', out=.11, up=.02, size=.72, pupil=.60, rim='7A4A1E'):
    """İri göz: ak, ışınlı iris, yuvarlak bebek, iki parıltı (dokuda)."""
    fw, lf, u = eye_frame(c, out, up); P, T = np.meshgrid(np.linspace(.0005, 1.9, nv), np.linspace(0, 2 * np.pi, nu, endpoint=False), indexing='ij')
    a, b, d = np.sin(P) * np.cos(T), np.sin(P) * np.sin(T), np.cos(P); v = A(c) + r * (a[..., None] * lf + b[..., None] * u * 1.03 + d[..., None] * fw * .94)
    k = P / 1.9 * .5; uv = np.stack([.5 + k * np.cos(T), .5 + k * np.sin(T)], -1).reshape(-1, 2); a, b, d = a.ravel(), b.ravel(), d.ravel(); rr = np.hypot(a, b) + (d < 0) * 2; ang = np.arctan2(b, a)
    col = mix(hexc('FFFDF7'), hexc('CBDDEA'), smooth(.6, 1.05, rr)); col = mix(col, hexc('A9BBD2'), .55 * smooth(.35, .95, b))
    ic = mix(hexc(iris), hexc(iris2), smooth(.30, -.55, b)); ic = mix(ic, hexc(rim), .28 * (.5 + .5 * np.sin(ang * 30)) * smooth(.3, .6, rr / size)); ic = mix(ic, hexc(rim), smooth(.80, .98, rr / size) * .9)
    col = mix(col, ic, smooth(size + .02, size - .02, rr)); col = mix(col, hexc(bebek), smooth(size * pupil + .025, size * pupil - .025, rr))
    for x, y, s in ((-.20, .27, .165), (.21, -.19, .07)): col = mix(col, np.ones(3), smooth(s * 1.13, s * .87, np.hypot(a - x, b - y)) * (d > 0))
    v = v.reshape(-1, 3); f = grid(nu, nv); f, uvf = around(v, f, uv[f], c); return v, f, uvf, col


def lid(c, r, nu, nv, col, edge_col, ang0=38, ang1=165, out=.11, up=.02, tilt=-8, lower=False, thick=.085):
    """Göz kapağı: göz merkezinde dönen kalın kabuk. ang0: açıkken kenarın yükseliş açısı."""
    s = np.sign(c[0]) or 1; fw, lf, u = eye_frame(c, out, up); m = nv - 3; fi = np.radians(np.linspace(ang0, ang1, m)); fi = np.r_[[fi[0] + .12, fi[0] + .02, fi[0] - .015], fi]; R = 1 + thick * (.75 if lower else 1)
    rad = r * np.r_[[.97, 1.02, R * .985], np.full(m, R)]; la = np.radians(np.linspace(-90, 90, nu)); ti = np.radians(tilt) * np.linspace(-1, 1, nu) * s; sg = -1 if lower else 1; bow = .10 * np.cos(la) ** 2 * (1 if lower else 0)
    V = [A(c) + rad[i] * (np.cos(la)[:, None] * (np.cos(fi[i] - ti * sg - bow)[:, None] * fw * .95 + sg * np.sin(fi[i] - ti * sg - bow)[:, None] * u * 1.03) + np.sin(la)[:, None] * lf) for i in range(nv)]
    w = np.repeat(np.linspace(0, 1, nv), nu); c_ = mix(hexc(col) if isinstance(col, str) else col, hexc(edge_col) if isinstance(edge_col, str) else edge_col, smooth(3.4 / nv, 1.2 / nv, w)); f = grid(nu, nv, False); v = np.vstack(V); f, uvf = around(v, f, grid_uv(nu, nv, False), c); return v, f, uvf, c_


def brow(pts, r, surf, nu, nv, col, col2=None, lift=.6, flat=.55):
    """Kaş: yüze yapışık, uçları incelen yumuşak çubuk. pts: (x, z) eğrisi."""
    p = spline([(x, 0, z) for x, z in pts], nv); x, z = p[:, 0], p[:, 2]; y = surf(x, z) - r * lift; c = np.stack([x, y, z], 1); t = np.gradient(c, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]
    fw = A([0, -1., 0]); b = np.cross(t, fw); b /= np.linalg.norm(b, axis=1)[:, None]; n = np.cross(b, t); w = np.linspace(0, 1, nv); q = r * np.sqrt(np.clip(1 - (2 * w - 1) ** 6, 0, 1)) * (1.0 - .35 * w); q[[0, -1]] = 1e-5
    th = np.linspace(0, 2 * np.pi, nu, endpoint=False); V = c[:, None] + q[:, None, None] * (np.cos(th)[None, :, None] * b[:, None] + flat * np.sin(th)[None, :, None] * n[:, None]); f = grid(nu, nv); C = mix(hexc(col), hexc(col2 or col), np.repeat(w, nu))
    v = V.reshape(-1, 3); f, uvf = vol(v, f, grid_uv(nu, nv)); return v, f, uvf, C


MOODS = {'': dict(), 'sevinc': dict(gul=1.9, ac=.55, en=1.18), 'uzgun': dict(gul=-1.35, ac=0, en=.86), 'saskin': dict(gul=0, ac=1.25, en=.50), 'ac': dict(ac=.95, en=.92, gul=.8)}


def mouth(c, w, surf, nu, r=.010, gul=.22, ac=.0, lip='B4533F', lip2='E98B78', ic='5A1722', dil='F0808A', h=.42, mood=''):
    """Ağız: dudak halkası + içi (koyu boşluk, dil). Ruh hâlleri aynı ağın başka ölçüsü: oyunda biçim anahtarı (blend shape).
    gul: köşelerin kalkması (w payı) · ac: açıklık (w payı) · en: genişlik çarpanı."""
    m = MOODS[mood]; W = w * m.get('en', 1); G = gul * w * m.get('gul', 1); O = max(ac, m.get('ac', ac)) * w * h * 2
    th = np.linspace(0, 2 * np.pi, nu, endpoint=False); k, s = np.cos(th), np.sin(th); x = W * np.sign(k) * np.abs(k) ** .85; base = G * ((np.abs(x) / W) ** 2 - .35)
    gap = np.abs(s) ** .8; z = np.where(s > 0, base + O * .38 * gap, base - O * .62 * gap); nr = 8; ph = np.linspace(0, 2 * np.pi, nr, endpoint=False)
    nx, nz = k * .6, np.where(np.abs(s) < 1e-9, 0, np.sign(s)); q = np.hypot(nx, nz) + 1e-9; nx, nz = nx / q, nz / q; rr = r * (.72 + .28 * np.abs(s)) * (1 + .12 * (s < 0)); V, C = [], []
    for a in ph:
        X, Z = c[0] + x + rr * np.cos(a) * nx, c[1] + z + rr * np.cos(a) * nz; V.append(np.stack([X, surf(X, Z) - rr * (.35 + np.sin(a) * .9), Z], 1)); C.append(mix(np.tile(hexc(lip), (nu, 1)), hexc(lip2), .8 * np.clip(np.sin(a), 0, 1) * (.5 + .5 * np.cos(a)) * np.ones(nu)))
    f = []; uvf = []
    for i in range(nr):
        for j in range(nu):
            a, b, i2, j2 = i, (i + 1) % nr, j, (j + 1) % nu; f += [(a * nu + i2, b * nu + i2, b * nu + j2), (a * nu + i2, b * nu + j2, a * nu + j2)]; u0, u1, v0, v1 = j / nu, (j + 1) / nu, i / nr * .3, (i + 1) / nr * .3; uvf += [((u0, v0), (u0, v1), (u1, v1)), ((u0, v0), (u1, v1), (u1, v0))]
    O = max(O, r * .9); z = np.where(s > 0, base + O * .38 * gap, base - O * .62 * gap)      # kapalı ağızda da iç yüz ezilmez (dudağın arkasında aralık durur): ezik üçgen ters dönüyor, açılınca kırık ayna gibi görünüyordu
    n0 = nr * nu; rings = [1., .8, .55, .28, 0.] if nu < 100 else list(np.linspace(1, 0, 40))
    for q_ in rings:
        X, Z = c[0] + x * q_, c[1] + base * q_ ** 2 - G * .35 * (1 - q_ ** 2) - O * .12 * (1 - q_) + (z - base) * q_; V.append(np.stack([X, surf(X, Z) - r * .30, Z], 1)); t = (z - base) * q_ / (O + 1e-6) if O > 1e-4 else s * q_ * .5
        yy = s * q_; col = mix(np.tile(hexc(ic), (nu, 1)), hexc('2E0A14'), smooth(.1, .8, yy)); C.append(mix(col, hexc(dil), smooth(-.12, -.30, yy + .22 * (k * q_) ** 2)))
    for i in range(len(rings) - 1):
        for j in range(nu):
            a, b, j2 = n0 + i * nu, n0 + (i + 1) * nu, (j + 1) % nu; f += [(a + j, a + j2, b + j2), (a + j, b + j2, b + j)]; pt = lambda q_, jj: (.5 + .5 * q_ * np.cos(th[jj]), .66 + .33 * q_ * np.sin(th[jj])); uvf += [(pt(rings[i], j), pt(rings[i], j2), pt(rings[i + 1], j2)), (pt(rings[i], j), pt(rings[i + 1], j2), pt(rings[i + 1], j))]
    v, f, uvf, C = np.vstack(V), A(f), A(uvf, float), np.vstack(C); nl = nr * nu * 2
    ok = np.ones(len(f), bool); ok[-2 * nu + 1::2] = False; f, uvf = f[ok], uvf[ok]      # tam ortadaki halka tek noktadır: alanı sıfır olan üçgenler atılır
    f[:nl], uvf[:nl] = vol(v, f[:nl], uvf[:nl]); f[nl:], uvf[nl:] = facing(v, f[nl:], uvf[nl:]); return v, f, uvf, C


def front(F, y0=-2., lo=None):
    """Yüzeyin önü: (x, z) → y. Alanın ön yüzü sütun sütun aranır."""
    d = F.d; ins = d < 0; j = np.where(ins.any(1), ins.argmax(1), -1); X, Z = np.meshgrid(np.arange(d.shape[0]), np.arange(d.shape[2]), indexing='ij'); jm = np.maximum(j, 1); a, b = d[X, jm - 1, Z], d[X, jm, Z]; y = F.lo[1] + (jm - 1 + a / (a - b + 1e-9)) * F.h
    from scipy.ndimage import distance_transform_edt, gaussian_filter
    ix = distance_transform_edt(j < 1, return_distances=False, return_indices=True); y = gaussian_filter(y[ix[0], ix[1]], 1.2)

    def at(x, z):
        x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float)); r = map_coordinates(y, [((x - F.lo[0]) / F.h).ravel(), ((z - F.lo[2]) / F.h).ravel()], order=1, mode='nearest').reshape(x.shape); return float(r) if r.ndim == 0 else r
    return at
