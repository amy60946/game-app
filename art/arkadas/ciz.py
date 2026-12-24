"""Arkadaşları çizer.  python ciz.py <çıktı.png> <en> <boy> <bak z,genişlik> [örnek] ad[:dönüş[:x]] ..."""
import sys, os, time, numpy as np, bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import karakterler as K, ekler as E

out, W, H, cam = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), [float(q) for q in sys.argv[4].split(',')]; args = sys.argv[5:]; SMP = 40
if args[0].isdigit(): SMP = int(args.pop(0))
from sahne import *
from mathutils import Matrix
t0 = time.time(); N = len(args); HZ = {}
for i, a in enumerate(args):
    q_ = a.split(':'); ad, don, dx = q_ + ['0', ''][len(q_) - 1:]; don = float(don or 0); X = (i - (N - 1) / 2) * cam[1] / N if dx == '' else float(dx); yer = Matrix.Translation((X, 0, 0)) @ Matrix.Rotation(np.radians(don), 4, 'Z')
    if ad not in HZ: m = getattr(K, ad)(); HZ[ad] = (m, m.tuyler(**m.tel) if m.tel is not None else None)
    m, T = HZ[ad]; ag(ad, m.v, m.f, m.c, M[getattr(m, 'mal', 'deri')], yer)
    for p in m.ek: ag(ad + 'ek', p[0], p[1], p[2], M[p[3]], yer)
    if T: tuy(ad + 'tuy', T[0], T[1], getattr(m, 'kalin', .0011), yer)
    print(ad, 'köşe', len(m.v), 'sn', round(time.time() - t0, 1), flush=True)
kur(cam, W, H, SMP); sc.render.filepath = out; bpy.ops.render.render(write_still=True); print('bitti', round(time.time() - t0, 1), flush=True)
