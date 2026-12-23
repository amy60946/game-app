"""Okti sürüm 3'ü (yuksek.py çıktısı) arkadaşlarla aynı sahnede çizmek için sarar."""
import os, sys, pickle, numpy as np
B = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(B, '..', 'okti'))
from ekler import goz, kapak, kure
from model import hexc, mix, smooth
KL = os.environ.get('OKTI_ONBELLEK', '/tmp')


class O: pass


def okti(ad):
    import form, deri
    z = np.load(f'{KL}/{ad}.npz'); p = pickle.load(open(f'{KL}/{ad}.pkl', 'rb')); sp = p['sp']; C = deri.palet(sp); m = O(); m.v, m.f, m.c = z['v'], z['f'], z['c']; m.tel = None; m.ek = []; m.mal = 'deri'
    sm = deri.sucker_mesh(32); v, uv, f, own = deri.place(sm, p['sk']); rr = np.tile(np.hypot(*(sm[1] - .5).T) * 2, len(p['sk'])); c = mix(C['vantuz'], C['vantuz2'], smooth(.75, .45, rr)); c = mix(c, C['cukur'], .8 * smooth(.46, .25, rr)); m.ek.append((v, f, c, 'mat'))
    e = sp['eye']; k = sp['b']; g = dict(c=e['c'], r=e['r'], dis=.12, yukari=.03, iris=('9A5320', 'FFC45A'), irisr=.80, bebek=(.74, .70), us=2.35, siyah='1D1729', ak='FFF7E6', pir=((-.25, .27, .150, 1), (.29, -.21, .062, .9)))
    m.yuz = (g, mix(C['orta'], C['ust'], .36), 66, 47, 9, 1.07); m.yuz0 = len(m.ek); m.donus = lambda v: np.asarray(v, float); m.v0 = m.v; m.L = p['L']; m.F = p['F']; m.sk_no = own; m.n = deri.normals(m.v, m.f) if hasattr(deri, 'normals') else None
    for s in (1, -1): m.ek.append(goz(g, s)); m.ek += kapak(g, s, *m.yuz[1:])
    a = sp['agiz3']; m.agz = a; m.ek.append(kure((0, a.c[1] + .046 * k, a.c[2] - a.h * .90), (a.w * .56, .050 * k, .026 * k), renk='F48C93', mal='parlak')); return m
