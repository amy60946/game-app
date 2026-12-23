"""Pıtır (neşeli, açık yeşil) ve Hışır (utangaç, koyu yeşil): konuşan iki palmiye."""
from alan import *
from yuz import *
from kur import Model
from pus_mavi import face


def frond(root, az, L, up, droop, W, cols, N=11, seed=0):
    """Palmiye dalı: kalın orta damar, iki yana sarkan yaprakçıklar; kapalı ince yüzey."""
    a = np.radians(az); d = A([np.sin(a), -np.cos(a), 0]); sd = A([np.cos(a), np.sin(a), 0]); root = A(root, float)
    def fn(nu, nv):
        t = np.linspace(0, 1, nv); el = np.radians(up) - np.radians(up + droop) * t ** 1.15; ds = L / (nv - 1); h = np.r_[0, np.cumsum(np.cos(el[:-1]) * ds)]; z = np.r_[0, np.cumsum(np.sin(el[:-1]) * ds)]; c = root + h[:, None] * d + z[:, None] * [0, 0, 1.]; T = np.cos(el)[:, None] * d + np.sin(el)[:, None] * [0, 0, 1.]; U = np.cross(sd, T); U *= np.sign(U[:, 2:3] + 1e-6 + (np.abs(U[:, 2:3]) < .02) * U[:, :2].sum(1, keepdims=True) * 0) if False else 1; U = np.where((np.cos(el) > 0)[:, None], 1, 1) * U; U = U * np.sign((U @ [0, 0, 1.])[0] or 1)
        prof = np.clip(np.sin(np.pi * np.clip(t * .90 + .10, 0, 1)) ** .75, 0, 1) * smooth(.04, .16, t); fr = (t * N) % 1; saw = np.where(t > .985, .1, .50 + .50 * (1 - fr) ** .7 * smooth(0, .06, fr) + .0); w = W * prof * saw + .006
        half = nu // 2; s = np.r_[np.linspace(-1, 1, half), np.linspace(1, -1, nu - half)]; lay = np.r_[np.ones(half), -np.ones(nu - half)]; V, C = [], []
        for i in range(nv):
            x = s * w[i]; back = np.abs(s) * w[i] * .55; th = (.010 + .006 * (1 - t[i])) * (1 - np.abs(s)) ** .5 + .0025; dr = -.42 * np.abs(x) ** 1.35 / W ** .35; p = c[i] + x[:, None] * sd + (dr + lay * th)[:, None] * U[i] + back[:, None] * T[i]; V.append(p)
            q = mix(np.tile(hexc(cols[0]), (nu, 1)), hexc(cols[1]), np.clip(t[i] * .75 + .35 * np.abs(s), 0, 1)); q = mix(q, hexc(cols[2]), .60 * np.exp(-(np.minimum(fr[i], 1 - fr[i]) / .10) ** 2) * smooth(.1, .4, np.abs(s))); q = mix(q, hexc(cols[2]), .22 * (np.sin(fr[i] * 12.5) > .55) * smooth(.15, .3, np.abs(s))); q = mix(q, hexc(cols[3]), smooth(.13, .07, np.abs(x) / W)); C.append(mix(q, q * [.62, .72, .70], (lay < 0) * .9))
        V = np.vstack(V); f = grid(nu, nv); f, u = vol(V, f, grid_uv(nu, nv)); return V, f, u, np.vstack(C)
    return fn


def palm(name, H, trunk, head, cols, fronds, eyes, wood, mood, arm):
    m = Model(name, H); zt, r0, r1 = trunk; hz, hr = head; w1, w2, w3 = map(hexc, wood); m.bone('body', (0, 0, .02)); m.bone('bend', (0, 0, zt * .45)); m.bone('head', (0, 0, zt * .96), 'bend')
    rings = lambda z: ((z - .10) / .112)
    G = Field((-.42, -.42, -.03), (.42, .42, zt + .12), .0085); G.tube([(0, 0, -.02, r0 * 1.25), (0, 0, .10, r0), (0, 0, zt * .6, r1), (0, 0, zt + .06, r1 * 1.08)], 14, .0)
    for i in range(7): a = i / 7 * 2 * np.pi + .22; G.tube([(np.sin(a) * r0 * .7, -np.cos(a) * r0 * .7, .10, .06), (np.sin(a) * r0 * 1.35, -np.cos(a) * r0 * 1.35, .035, .045), (np.sin(a) * r0 * 1.9, -np.cos(a) * r0 * 1.9, .0, .016)], 8, .05)
    lip = lambda v: (rings(v[:, 2] + .012 * np.sin(np.arctan2(v[:, 0], v[:, 1]) * 5)) % 1); on = lambda v: smooth(.13, .19, v[:, 2])
    fib = lambda v: fbm(np.stack([np.arctan2(v[:, 0], v[:, 1]) * .35, np.zeros(len(v)), v[:, 2] * .16], 1), .016, 6)
    def tcol(v, n): q = mix(w1, w2, .75 * smooth(.35, .7, fib(v))); q = mix(q, w3, on(v) * (.85 * smooth(.16, .02, lip(v)) + .25 * smooth(.5, .1, lip(v)))); q = mix(q, w3, .55 * smooth(.14, .02, v[:, 2])); return mix(q, hexc('8DB95A'), .5 * smooth(.56, .75, fbm(v, .10, 12)) * smooth(.6, .2, v[:, 2]))
    wt = lambda v: {'body': 1 - smooth(.0, zt * .55, v[:, 2]) + 1e-4, 'bend': smooth(.0, zt * .55, v[:, 2]) * (1 - smooth(zt * .55, zt, v[:, 2])), 'head': smooth(zt * .55, zt, v[:, 2])}
    m.sdf('govde', 'bend', G, tcol, 1100, lambda v, n: on(v) * .022 * (lip(v) ** 1.6 - .5) + .004 * (fib(v) - .5), w=.7, weights=wt)
    F = Field((-.44, -.44, hz - .42), (.44, .44, hz + .44), .0075); F.ell((0, 0, hz), (hr, hr * .95, hr * 1.12), .05); F.ell((0, -.03, hz - hr * .55), (hr * .80, hr * .78, hr * .62), .10); S = front(F)
    ex, ez, er, my, mw = eyes
    def hcol(v, n):
        q = mix(hexc('FFD6A0'), hexc('EFA868'), smooth(.15, -.9, n[:, 2]) * .9); q = mix(q, hexc('D9A25F'), .35 * smooth(.45, .75, fbm(v * [1, 1, .22], .024, 5))); 
        for s in (1, -1):
            d = np.hypot(v[:, 0] - s * ex * 1.42, (v[:, 2] - (hz + ez - er * 1.55)) * 1.25); q = mix(q, hexc('FF8F86'), (.75 if mood == 'utangac' else .55) * smooth(.062, .015, d) * (v[:, 1] < 0)); fk = v[:, [0, 2]] - A([s * ex * 1.42, hz + ez - er * 1.5]); q = mix(q, hexc('B9743F'), .8 * (v[:, 1] < 0) * smooth(.0075, .005, np.min([np.hypot(fk[:, 0] - a, fk[:, 1] - b) for a, b in ((-.02, .012), (.004, -.006), (.026, .013))], axis=0)))
        return q
    m.sdf('bas', 'head', F, hcol, 900, lambda v, n: .004 * (fbm(v * [1, 1, .22], .024, 5) - .5), w=1.15)
    face(m, S, x=ex, z=hz + ez, r=er, mz=hz + my, mw=mw, lid_c='F3CF93', lid_e='A8723C', brow_c='7A4B2A', iris=(('5B8C2A', 'B6D65A', '2E4D16') if mood != 'utangac' else ('2F8068', '86CFA8', '174436')), by=er * 1.62, lip=('9A5330', 'D99A66'), rm=.010, parent='head', sink=.36, out=.12, tilt=3 if mood != 'utangac' else 12, open0=54 if mood != 'utangac' else 36, gul=.30, ac=.62 if mood == 'nese' else 0, arch=.42 if mood == 'utangac' else -.05, bw=.95)
    # lif saç + tepe + hindistan cevizleri
    top = hz + hr * 1.02; Q = Field((-.40, -.40, top - .24), (.40, .40, top + .20), .0075); Q.ell((0, 0, top - .015), (hr * .72, hr * .70, .085), .03); Q.tube([(0, 0, top, .10), (0, 0, top + .10, .075)], 4, .03)
    for i in range(18): a = i / 18 * 2 * np.pi; k = .10 + .05 * np.sin(i * 2.4); Q.tube([(np.sin(a) * hr * .50, -np.cos(a) * hr * .48, top + .035, .036), (np.sin(a) * hr * .76, -np.cos(a) * hr * .73, top - .045, .030), (np.sin(a) * hr * .93, -np.cos(a) * hr * .89, top - .06 - k, .006)], 7, .010)
    m.sdf('sac', 'head', Q, lambda v, n: mix(mix(hexc('8A5A33'), hexc('5E3A20'), smooth(.4, .7, fbm(np.stack([np.arctan2(v[:, 0], v[:, 1]) * .3, v[:, 2] * .1, v[:, 2] * 0], 1), .012, 9))), hexc('B98549'), .5 * smooth(.3, 1, n[:, 2])), 700, w=.8)
    m.bone('nuts', (.0, -.0, top + .02), 'head'); X = Field((-.36, -.34, top - .10), (.36, .30, top + .22), .0065)
    for x, y, r in ((.205, -.095, .072), (.125, -.185, .064)): X.ell((x, y, top + .035), (r, r, r * 1.08), .004)
    nc = A([(.205, -.095, top + .035), (.125, -.185, top + .035)]); m.sdf('ceviz', 'nuts', X, lambda v, n: mix(mix(hexc('7A4A2A'), hexc('A8713F'), .7 * fbm(v * [1, 1, .3], .012, 4)), hexc('3E2415'), smooth(.012, .009, np.min([np.hypot(v[:, 0] - x - .02 * a, v[:, 2] - z - .012 * b) + 9 * (v[:, 1] > y) for x, y, z in nc for a, b in ((-.7, 1), (.7, 1), (0, -.8))], axis=0))), 260, w=.7)
    for i, (az, L, up, dr, W, mir) in enumerate(fronds):
        b = f'dal{i}_l' if mir else f'dal{i}'; r = A([np.sin(np.radians(az)) * .05, -np.cos(np.radians(az)) * .05, top + .09]); m.bone(b, r, 'head'); m.surf(b[:4], b, frond(r, az, L, up, dr, W, cols, seed=i), (28, 150), (8, 34), w=.62, mirror=mir, shade=.25)
    # yaprak kollar
    az, L, up, dr, W = arm; r = A([r1 * .85, -.05, zt * .80]); m.bone('arm_l', r, 'bend'); m.surf('kol', 'arm_l', frond(r, az, L, up, dr, W, cols, N=7), (28, 110), (8, 23), w=.75, mirror=True, shade=.2)
    return m, zt, r1


def pitir():
    m, zt, r = palm('res_pitir', 2.55, (1.14, .185, .135), (1.42, .285), ('4FAE3F', 'B4DC57', '2F7D33', 'E9F2A0'), ((0, .82, 74, 100, .20, False), (52, .98, 50, 112, .21, True), (104, 1.02, 40, 100, .22, True), (150, .92, 56, 105, .20, True), (180, .60, 84, 50, .17, False)), (.112, .045, .080, -.125, .088), ('D9A468', 'B57A45', '7E4E2B'), 'nese', (62, .46, 28, 60, .125))
    return m


def hisir():
    m, zt, r = palm('res_hisir', 2.10, (.92, .175, .130), (1.17, .265), ('2B8A55', '58B878', '17603F', 'BFE3B0'), ((14, .62, 48, 128, .20, False), (58, .86, 38, 128, .22, True), (110, .92, 32, 118, .23, True), (156, .80, 46, 118, .21, True), (182, .46, 80, 70, .17, False)), (.104, .020, .076, -.120, .046), ('C98F5E', 'A06B42', '6E4329'), 'utangac', (48, .42, 5, 78, .125))
    # sarmaşık + çiçek
    t = np.linspace(0, 1, 60); a = t * 2 * np.pi * 2.1 + .6; R = .178 - .022 * t; V = Field((-.26, -.26, .10), (.26, .26, .92), .0062); V.tube(np.stack([R * np.sin(a), -R * np.cos(a), .20 + t * .56, .014 - .004 * t], 1), 0, .0); L = []
    for i in range(3, 57, 6): p = A([R[i] * np.sin(a[i]), -R[i] * np.cos(a[i]), .20 + t[i] * .56]); o = A([np.sin(a[i]), -np.cos(a[i]), 0]); s = (-1) ** i; q = p + o * .022 + [0, 0, .028 * s]; V.ell(q, (.034, .034, .034), .004) if False else V.tube([(*p, .008), (*q, .026), (*(q + [0, 0, .040 * s]), .005)], 6, .003, flat=(o, .42))
    m.sdf('sarmasik', 'bend', V, lambda v, n: mix(mix(hexc('3FA05F'), hexc('1F6E46'), smooth(.2, -.8, n[:, 2])), hexc('A6DE8E'), .4 * smooth(.3, 1, n[:, 2])), 900, w=.55, weights=lambda v: {'body': 1 - smooth(.0, .5, v[:, 2]) + 1e-4, 'bend': smooth(.0, .5, v[:, 2]) * (1 - smooth(.5, .92, v[:, 2])) + 1e-4, 'head': smooth(.5, .92, v[:, 2])})
    m.bone('cicek', (-.205, -.13, 1.43), 'head'); C = Field((-.34, -.30, 1.32), (-.08, -.02, 1.54), .0045); c = A([-.205, -.165, 1.43]); fw = A([-.45, -.88, .15]); fw /= np.linalg.norm(fw); e1 = np.cross([0, 0, 1.], fw); e1 /= np.linalg.norm(e1); e2 = np.cross(fw, e1)
    for i in range(5): q = i / 5 * 2 * np.pi; d = np.cos(q) * e1 + np.sin(q) * e2; C.tube([(*(c + d * .012), .016), (*(c + d * .045 + fw * .010), .030), (*(c + d * .074 + fw * .006), .012)], 6, .004, flat=(fw, .40))
    C.ell(c + fw * .020, .019, .004); m.sdf('cicek', 'cicek', C, lambda v, n: (lambda r: mix(mix(hexc('F7709B'), hexc('FFC2D3'), smooth(.02, .075, r)), hexc('FFD24F'), smooth(.024, .019, r)))(np.linalg.norm((v - c) - ((v - c) @ fw)[:, None] * fw, axis=1)), 320, w=.9, shade=.2)
    return m
