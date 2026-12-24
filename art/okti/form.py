"""Okti'nin iki modeli: kısa (yavru iskeleti) ve uzun (genc iskeleti). Yalnız biçim; deri ve doku deri.py'de."""
import numpy as np
from sdf import Field, spline, frames

M = np.array([-1, 1, 1.])


class Limb:
    """Kol, bacak ya da baş kolu: orta çizgi, yarıçap, vantuz yüzü."""
    def __init__(s, name, pts, ventral, k=0.05, n=40, flat=None):
        c = spline(pts, n); s.name = name; s.c = c[:, :3]; s.r = c[:, 3]; s.k = k
        s.t, s.v = frames(s.c, ventral); s.b = np.cross(s.t, s.v); s.flat = flat

    def mirror(s):
        m = object.__new__(Limb); m.name = s.name.replace('L', 'R', 1); m.c = s.c * M; m.r = s.r; m.k = s.k
        m.t = s.t * M; m.v = s.v * M; m.b = s.b * M; m.flat = s.flat; return m


SPEC = {       # ölçüler Astra 6.3 tasarım tarifinden (çözümleme notu (yerel)), eklem yerleri bugünkü iskeletten
 'kisa': dict(
    stage='yavru', top=1.70, renk=dict(tepe='4F6FE6', ust='3E93EE', orta='35C3DE', alt='6ADBD8', karin='A2EBDD', uc='6F63D6', dudak='F48779', dudak2='D95B5F', iris='D9983F', iris2='F6CB6A'),
    dome=[((0, .085, 1.300), (.435, .420, .380), .05, 0), ((0, .300, 1.300), (.335, .345, .318), .16, -.30)],
    face=((0, -.030, 1.075), (.372, .360, .235), .16),
    neck=((0, .02, .86), (.20, .185, .12), .07),
    torso=[((0, .015, .575), (.262, .235, .245), .05), ((0, .02, .745), (.205, .175, .15), .10), ((0, .03, .47), (.245, .215, .16), .08)],
    eye=dict(c=(.160, -.327, 1.160), r=.095, bump=.108, bebek=1.42, kapak=45, iris=.768, egim=-2),
    lip=dict(c=(0, -.40, .978), w=.096, h=.0435, r=.0205, cik=.025, gul=.60),
    siphon=[(-.150, .315, 1.000, .058), (-.185, .385, .955, .042), (-.196, .408, .905, .036)],
    web=(.310, .440, 1.085, .900),
    arm=[(.15, .03, .755, .090), (.30, .02, .705, .093), (.445, .02, .610, .086), (.565, .015, .520, .084), (.655, .005, .458, .086), (.722, -.005, .405, .074), (.765, -.015, .345, .054), (.755, -.028, .290, .038), (.708, -.036, .272, .027)],
    thumb=[(.625, -.020, .480, .058), (.655, -.085, .458, .046), (.680, -.128, .420, .035), (.690, -.135, .378, .026)],
    leg=[(.118, .03, .44, .130), (.158, .028, .30, .126), (.172, .035, .17, .114), (.178, .005, .092, .094), (.186, -.080, .074, .080), (.194, -.150, .072, .066), (.200, -.200, .086, .046)],
    foot=((.184, -.062, .058), (.088, .150, .062)), toe=dict(c=(.192, -.125, .051), r=.0215, n=5),
    headarm=[(62, .300, 1.130, .560, 268, .104), (128, .300, 1.060, .640, 194, .110)],
    say=dict(arm=6, thumb=2, leg=4, head=6), cap=(.0310, .0110),
    lo=(-1.0, -.60, -.03), hi=(1.0, .80, 1.80)),
 'uzun': dict(
    stage='genc', top=1.70, renk=dict(tepe='4364D2', ust='3685E2', orta='2BB6D2', alt='5ED0D0', karin='8FE3D6', uc='6256C6', dudak='E97E72', dudak2='C9505A', iris='B77A38', iris2='EDBC58'),
    dome=[((0, .075, 1.392), (.326, .320, .292), .05, 0), ((0, .258, 1.392), (.256, .268, .246), .14, -.30)],
    face=((0, -.020, 1.215), (.274, .272, .180), .13),
    neck=((0, .008, 1.03), (.110, .106, .12), .06),
    torso=[((0, .005, .800), (.164, .142, .185), .05), ((0, .005, .940), (.156, .125, .11), .08), ((0, .008, .690), (.162, .142, .12), .07)],
    eye=dict(c=(.115, -.244, 1.280), r=.0635, bump=.073, bebek=1.62, kapak=41, iris=.715, egim=-2),
    lip=dict(c=(0, -.30, 1.140), w=.072, h=.0305, r=.0146, cik=.019, gul=.62),
    siphon=[(-.112, .240, 1.165, .042), (-.140, .292, 1.130, .031), (-.148, .308, 1.092, .027)],
    web=(.228, .335, 1.225, 1.072),
    arm=[(.09, .005, .955, .062), (.200, .005, .925, .062), (.335, .010, .795, .054), (.455, .010, .680, .055), (.535, .005, .600, .063), (.602, -.005, .528, .055), (.648, -.012, .462, .041), (.642, -.024, .405, .029), (.598, -.032, .384, .020)],
    thumb=[(.508, -.014, .622, .044), (.532, -.066, .600, .035), (.553, -.100, .565, .027), (.560, -.106, .528, .020)],
    leg=[(.078, .010, .640, .090), (.108, .004, .480, .078), (.130, .002, .330, .069), (.142, .012, .180, .068), (.148, -.005, .088, .070), (.158, -.085, .062, .062), (.168, -.160, .058, .052), (.175, -.212, .070, .037)],
    foot=((.155, -.070, .046), (.070, .152, .050)), toe=dict(c=(.165, -.135, .050), r=.0165, n=5),
    headarm=[(62, .222, 1.258, .455, 262, .080), (128, .222, 1.200, .520, 192, .084)],
    say=dict(arm=8, thumb=2, leg=6, head=6), cap=(.0245, .0090),
    lo=(-.85, -.48, -.03), hi=(.85, .68, 1.80)),
}


def _sakal(ad, **y):                                           # taslak: baş çevresinde daha çok kol (öneri "kol sakal")
    import copy
    q = copy.deepcopy(SPEC[ad]); q.update(y); SPEC[ad + '_sakal'] = q


def _kollar(b, h):                                             # b: ölçek (kısa 1), h: çene altı yüksekliği
    sk = lambda say, k, **y: dict(dict(gec=3.0, duz=.03, bas=-90, yuz=18, k=k * b, say=say), **y)
    return [(66, .300 * b, h + .195 * b, .560 * b, 262, .096 * b, dict(say=5)), (136, .300 * b, h + .150 * b, .650 * b, 204, .094 * b, dict(say=5)),
            (13, .285 * b, h + .010 * b, .205 * b, 215, .044 * b, sk(4, .026, yan=82)), (31, .295 * b, h + .025 * b, .355 * b, 250, .054 * b, sk(4, .030, yan=72)), (49, .300 * b, h + .055 * b, .430 * b, 232, .062 * b, sk(4, .036, yan=60)),
            (101, .300 * b, h + .165 * b, .600 * b, 232, .096 * b, dict(say=5)), (166, .290 * b, h + .120 * b, .480 * b, 172, .080 * b, dict(say=5))]


_sakal('kisa', dalga=1.7, headarm=_kollar(1, .900))
_sakal('uzun', dalga=1.7, headarm=_kollar(.76, 1.076))
SPEC['uzun_sakal']['eye'].update(r=.0710, bump=.0805); SPEC['uzun_sakal']['lip'].update(w=.080, h=.0305, cik=.023)      # Astra: uzunda göz ve ağız kola göre küçük kalıyordu


# ---- sürüm 3 (Astra 6.3, çözümleme notu (yerel)): kollar başın alt çevresinden kesintisiz doğar, yeni göz ve ağız
KOK = [(13, .99, .36, .062), (32, 1.00, .44, .068), (52, 1.01, .52, .073), (75, 1.02, .58, .078), (105, 1.03, .60, .082), (136, 1.02, .55, .080), (166, 1.00, .46, .074)]      # açı, kök z, uzunluk, kök yarıçapı (kısa)
DURUS = dict(d1=[(-58, 106), (-56, 124), (-50, 138), (-46, 155), (-45, 165), (-48, 145), (-55, 125)],          # ilk eğim, toplam dönüş: yukarı kıvrık
             d2=[(-82, 60), (-74, 66), (-68, 66), (-68, 62), (-70, 66), (-72, 62), (-80, 58)],          # aşağı dökülen
             d3=[(-56, 44), (-58, 48), (-50, 38), (-46, 44), (-44, 70), (-48, 57), (-55, 48)])                 # yana açılıp yarım inen


def _uc(ad, d):
    import copy
    q = copy.deepcopy(SPEC[ad]); k = ad == 'kisa'; b = 1 if k else .75; Z = lambda z: z if k else 1.39 + .75 * (z - 1.30)
    q['kol3'] = [(th, Z(z), (L - (.04 if d == 'd2' and th in (32, 52) else 0)) * b, r_ * b, a, dd, of + (10 if d == 'd2' and th in (32, 52) else 0)) for (th, z, L, r_), (a, dd), of in zip(KOK, DURUS[d], (18, 16, 12, 8, 0, -6, -9))]; q['headarm'] = []; q['b'] = b
    q['dome'] = [((0, .080 * (1 if k else .9), 1.300 if k else 1.390), (.440, .420, .400) if k else (.330, .315, .310), .05, 0), ((0, .270 if k else .235, 1.315 if k else 1.405), (.345, .345, .325) if k else (.262, .268, .252), .16, -.25)]
    q['face'] = ((0, -.030 if k else -.020, 1.100 if k else 1.240), (.430, .390, .230) if k else (.3225, .292, .1725), .14 if k else .11)
    q['web'] = (.300 * b, .385 * b, Z(1.05), Z(.955)); q['eye'].update(c=(.165, 0, 1.180) if k else (.124, 0, 1.300), r=.113 if k else .086, bump=.124 if k else .094, one=.056 * b)
    q['lip'].update(c=(0, 0, 1.030 if k else 1.1875), w=.110 * b, h=.052 * b); q['yanak'] = ((.210 * b, Z(1.080) if not k else 1.080), (.115 * b, .024 * b, .070 * b))
    q['renk'].update(vantuz='D8CFF0', vantuz2='B9AEDF', cukur='9A8FCB', uc='5F74D2' if k else '566AC4'); q['alt_u'] = (.34, .52); q['vantuz_bas'] = (.50, .93); q['benek'] = .5; q['uc_u'] = (.45, 1.15); SPEC[f'{ad}3{d}'] = q


for _a in ('kisa', 'uzun'):
    for _d in DURUS: _uc(_a, _d)


# ---- sürüm 4 (Oguz'un seçimi, 23 Aralık): kol sakallı taslağın kıvrımları ve vantuzları + kafanın içinden doğan kökler + sürüm 3'ün yüzü
KOK4 = [(14, .985, .345, .054), (32, .995, .490, .062), (51, 1.01, .560, .070), (72, 1.05, .640, .094), (103, 1.06, .660, .096), (136, 1.05, .670, .094), (166, 1.03, .520, .082)]
DUR4 = [(-90, 188, 74), (-88, 226, 56), (-84, 214, 40), (-52, 248, 4), (-50, 226, 0), (-54, 206, -4), (-58, 178, -6)]      # ilk eğim, toplam dönüş, yana sapma
VAN4 = [3, 4, 4.5, 6, 6, 6, 5]
for _a in ('kisa', 'uzun'):
    import copy as _c
    _q = _c.deepcopy(SPEC[_a + '3d1']); _b = _q['b']; _q['kol3'] = [(th, z if _a == 'kisa' else 1.39 + .75 * (z - 1.30), L * _b, r_ * _b, a, dd, of) for (th, z, L, r_), (a, dd, of) in zip(KOK4, DUR4)]
    _q.update(kol4=VAN4, alt_u=(.20, .36), vantuz_bas=(.24, .965), uc_u=(.40, 1.05), benek=.8); _q['renk'].update(vantuz='D9C6EC', vantuz2='BCA3DA', cukur='8F78BE', uc='5A58D0' if _a == 'kisa' else '5250C2'); SPEC[_a + '4'] = _q


def _kollar3(sp):
    out = []
    for i, (th, z, L, r0, a0, da, of) in enumerate(sp['kol3']):
        for sd, s in (('L', 1), ('R', -1)):
            n = 60; dL = L * (1 + (.035, -.03, .04, -.03, .03, -.04, .03)[i] * s); u = np.linspace(0, 1, n); a = np.radians(a0 + (da * sp.get('kivrim', 1) + s * (3, -4, 3, -5, 5, -4, 4)[i]) * (np.clip((u - .40) / .60, 0, 1) ** 2 * (3 - 2 * np.clip((u - .40) / .60, 0, 1)) if 'kol4' not in sp else .10 * u + .90 * u ** (3.4 if i < 3 else 1.7)))
            be = np.radians(th + of); T = np.stack([s * np.sin(be) * np.cos(a), -np.cos(be) * np.cos(a), np.sin(a)], 1); w = np.radians(th); R = .32 * sp['b']; P = np.array([s * R * np.sin(w), -R * np.cos(w) + .02, z]) + np.vstack([[0, 0, 0], np.cumsum(T[1:] * dL / (n - 1), 0)])
            r = r0 * (.30 + .70 * (1 - u) ** .92); ic = np.array([s * R * .55 * np.sin(w), -R * .55 * np.cos(w) + .02, z + .075 * sp['b']]); G = np.linspace(0, 1, 6, endpoint=False)[:, None]            # kök başın içinden başlar: ek yeri yok
            p = np.vstack([np.c_[ic * (1 - G) + P[0] * G, np.full(6, r0 * 1.12)], np.c_[P, r]]); ref = (0, 0, -1)
            if 'kol4' in sp and i < 3: d_ = np.array([s * np.sin(be), -np.cos(be), 0]); ref = -d_ * .80 + np.array([s * np.sin(w), -np.cos(w), 0]) * .62
            l = Limb(f'head{i}{sd}', p[::2], ref, (.055, .055, .060, .062, .065, .062, .060)[i] * sp['b'], 52); l.bas = (.46, .955) if 'kol4' in sp and i < 3 else None; l.say = sp['kol4'][i] if 'kol4' in sp else 1.5 if i < 3 else 2.5; out.append(l)
    return out


def limbs(sp):
    a = Limb('armL', sp['arm'], (-.45, .12, -.85), .06, 60); t = Limb('thumbL', sp['thumb'], (-.5, 0, -.85), .03, 24)
    g = Limb('legL', sp['leg'], (-.80, .60, 0), .055, 60); out = [a, t, g]; out += [l.mirror() for l in out]
    if 'kol3' in sp: return out + _kollar3(sp)
    for i, q in enumerate(sp['headarm']):
        az, r0, z0, ln, turn, rr = q[:6]; o = q[6] if len(q) > 6 else {}; j = i % 5        # o: ek ayar (yan = kıvrım düzleminin yana dönüşü, bas = ilk eğim, gec = kıvrımın gecikmesi, yuz = vantuzun öne bakışı)
        for sd, s, dt, dl, sw in (('L', 1, (6, -10, 8, -12, 5)[j], (1.0, 1.05, .94, 1.08, 1.0)[j], (4, -8, 5, -4, 7)[j]), ('R', -1, (-8, 13, -10, 9, -14)[j], (1.06, .95, 1.07, .93, 1.05)[j], (-6, 6, -4, 6, -5)[j])):   # hiçbiri ötekinin aynısı değil
            n = 48; u = np.linspace(0, 1, n); th = np.radians(o.get('bas', -78) + (turn + dt) * (o.get('duz', .16) * u + (1 - o.get('duz', .16)) * u ** o.get('gec', 1.75))); st = ln * dl / (n - 1)
            R = r0 + np.r_[0, np.cumsum(np.cos(th[1:]) * st)]; Z = z0 + np.r_[0, np.cumsum(np.sin(th[1:]) * st)]; w = np.radians(az - 90 + sw * u ** 2 * 1.5)
            r = rr * (1 + .10 * np.sin(np.pi * np.clip(u / .5, 0, 1))) * (1 - .80 * u ** 1.05); p = np.c_[R * np.cos(w) * s, R * np.sin(w) + .02, Z, r]; ref = (0, 0, -1)
            if 'yan' in o:                                     # sakal kolu: çeneden iner, ucu yana kıvrılır; vantuzu kıvrımın dışına ve biraz öne bakar
                a0 = np.radians(az - 90); rd = np.array([np.cos(a0) * s, np.sin(a0), 0]); ta = np.array([-np.sin(a0) * s, np.cos(a0), 0]); y = np.radians(o['yan'] + sw); d = rd * np.cos(y) + ta * np.sin(y)
                p = np.c_[(rd * r0 + [0, .02, 0] + d * (R - r0)[:, None])[:, :2], Z, r]; p[:, :2] += rd[:2] * (o.get('one', .02) * np.sin(np.pi * np.clip(u, 0, 1)))[:, None]; m_ = np.cross(d, [0, 0, 1.]); m_ *= np.sign(m_.dot(rd)) or 1; ref = -d * np.cos(np.radians(o.get('yuz', 40))) + m_ * np.sin(np.radians(o.get('yuz', 40)))
            out.append(Limb(f'head{i}{sd}', p[::3], ref, o.get('k', .06), n)); out[-1].say = o.get('say')
    return out


def build(name, h):
    sp = SPEC[name]; F = Field(sp['lo'], sp['hi'], h); L = limbs(sp)
    # gövde + bacak + kol
    for c, r, k in sp['torso']: F.ellipsoid(c, r, k)
    for l in L:
        if l.name.startswith(('leg', 'arm')): F.tube(l.c, l.r, l.k)
    for l in L:
        if l.name.startswith('thumb'): F.tube(l.c, l.r, l.k)
    for s in (1, -1): F.ellipsoid(np.array(sp['foot'][0]) * [s, 1, 1], sp['foot'][1], .05)   # geniş taban
    zz = (F.lo[2] + np.arange(F.n[2]) * F.h).astype(np.float32); F.d = -_smin(-F.d, np.broadcast_to(zz - .004, F.d.shape), .02)   # düz basan taban
    F.ellipsoid(sp['neck'][0], sp['neck'][1], sp['neck'][2])
    # baş ayrı alanda kurulur, omuzla dar bir payla birleşir (etek omza yapışmasın)
    H = Field(sp['lo'], sp['hi'], h)
    for c, r, k, rx in sp['dome']: H.ellipsoid(c, r, k, rx)
    c, r, k = sp['face']; H.ellipsoid(c, r, k)
    r0, r1, z0, z1 = sp['web']                                 # kollar arası perde: yüzden aşağı inen ince, dalgalı örtü
    az = np.linspace(0, 2 * np.pi, 97); ha = np.radians([q[0] for q in sp.get('kol3', sp['headarm']) if 'kol3' in sp or len(q) < 7 or 'yan' not in q[6]]); q = r1 / .455; v3 = 'kol3' in sp; P = []
    for w in az:
        side = np.arccos(np.clip(np.cos(w), -1, 1)); near = min(abs(side - x) for x in ha) * sp.get('dalga', 1)
        front = np.exp(-(side / .62) ** 4)                      # ağzın altında perde yok: çene görünür
        pull = np.cos(min(near / .60, 1) * np.pi / 2) ** 2      # kolların üstünde perde uzar, aralarında yukarı çekilir
        rr = r1 - .035 * q + .05 * q * pull - .10 * q * front; zz = z1 + .035 * q - .055 * q * pull + .11 * q * front
        if v3: pull = np.cos(min(near / .16, 1) * np.pi / 2) ** 2; rr = r1 + .012 * q * pull; zz = z1 + .030 * q * (1 - pull) + .030 * q * front
        d = np.array([np.sin(w), -np.cos(w), 0]); o = np.array([0, .02, 0])
        P.append([d * r0 + o + [0, 0, z0], d * (r0 + (rr - r0) * .45) + o + [0, 0, z0 - (z0 - zz) * .5], d * rr + o + [0, 0, zz]])
    P = np.array(P)
    for j, (r, k) in enumerate(((.085, .10), (.062, .08), (.030, .05))):
        H.tube(P[:, j], np.full(len(az), r * q), k)
    for j in range(2):                                         # halkalar arasını doldur
        for u in (.33, .66): H.tube(P[:, j] * (1 - u) + P[:, j + 1] * u, np.full(len(az), ((.085, .062, .030)[j] * (1 - u) + (.085, .062, .030)[j + 1] * u) * q), .06)
    H0 = H.d.copy() if len(sp['headarm']) > 2 else None
    for l in L:
        if l.name.startswith('head'): H.tube(l.c, l.r, l.k)
    if H0 is not None:                                         # ağız çevresi sakal köklerinden etkilenmesin: gülümseme açık ve yerinde kalır
        g = [(H.lo[i] + np.arange(H.n[i]) * H.h).astype(np.float32) for i in range(3)]; b = sp['lip']; c = b['c']
        q_ = np.sqrt((g[0][:, None] / (b['w'] * 1.15)) ** 2 + ((g[2][None] - c[2] - .012) / (b['h'] * 1.35)) ** 2); m = np.clip((1.5 - q_) / .6, 0, 1); m = (m * m * (3 - 2 * m)).astype(np.float32)[:, None, :] * (g[1] < -.1)[None, :, None]
        H.d = H.d * (1 - m) + H0 * m
    e = sp['eye']
    if v3: _yuz3(H, sp)
    for s in (1, -1): H.ellipsoid(np.array(e['c']) * [s, 1, 1] + [0, .045, .006], (e['bump'], e['bump'] * .95, e['bump']), .06)
    s = spline(sp['siphon'], 16)[:6]; H.tube(s[:, :3], s[:, 3], .07)          # sifonun kökü; borusu ayrı parça (parcalar.siphon)
    F.part = np.clip((H.d - F.d) / .05 + .5, 0, 1).astype(np.float32); F.d = _smin(F.d, H.d, .028)
    return F, L, sp


def _yuzey_y(H, x, z, y0=-.75):
    y = np.linspace(y0, 0, 900); return y[np.argmax(H.sample(np.c_[np.full(900, x), y, np.full(900, z)]) < 0)]


def _yuz3(H, sp):
    """yanak, göz yeri ve oyulmuş, açık gülümseme"""
    import os, sys
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'arkadas')); from model import Parca
    (x, z), r = sp['yanak']; e = sp['eye']; y = _yuzey_y(H, x, z)
    for s in (1, -1): H.ellipsoid((s * x, y + .031 * sp['b'], z), r, .12 * sp['b'])
    e['c'] = (e['c'][0], _yuzey_y(H, e['c'][0], e['c'][2]) - e['one'] + e['r'] * .92, e['c'][2]); b = sp['lip']; y = _yuzey_y(H, 0, b['c'][2]); b['c'] = (0, y, b['c'][2])
    p = sp['agiz3'] = Parca('m', '', .008, 0, 'agiz', False, c=np.array([0, y, b['c'][2]]), w=b['w'], h=b['h'] * .92, gul=.034 * sp['b'], derin=.075 * sp['b'], ince=.006 * sp['b'], oy=True)
    g = np.meshgrid(*[(H.lo[i] + np.arange(H.n[i]) * H.h).astype(np.float32) for i in range(3)], indexing='ij', sparse=True); d = p.d(*g)[0]; k = p.k; m = np.maximum(k - np.abs(H.d + d), 0) / k; H.d = np.maximum(H.d, -d) + m ** 3 * k / 6


def _smin(a, b, k):
    m = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - m * m * m * k / 6
