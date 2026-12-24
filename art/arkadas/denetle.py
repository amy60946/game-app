"""Sayısal hareket denetimi: yere girme, basan ayağın kayması, ağ esnemesi (yırtık), döngü birleşimi.  python denetle.py ad …"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, karakterler as K, klipler as C; from iskelet import Iskelet
for ad in sys.argv[1:]:
    m = getattr(K, ad)(); s = Iskelet(ad, m); f = m.f; e = np.vstack([f[:, :2], f[:, 1:]]); e = e[::max(1, len(e) // 200000)]; L0 = np.linalg.norm(m.v[e[:, 0]] - m.v[e[:, 1]], axis=1)
    for k in ('idle', 'walk', 'run', 'jump', 'happy', 'wave', 'sleep', 'o1', 'o2'):
        P = C.klip(ad, k); E = s.zincir_coz(P, C.FPS, k in C.DONGU, C.K[C.kim(ad)]['yay']); al = 1; es = 0; kay = 0; T = []; ES = 0
        for i in range(0, len(P), max(1, len(P) // 8) if k not in ('walk', 'run') else 2):
            v = s.uygula(s.coz(P[i], E[i]), m.v, s.wi, s.ww); al = min(al, v[:, 2].min()); d = np.linalg.norm(v[e[:, 0]] - v[e[:, 1]], axis=1) - L0; j = d.argmax()
            if d[j] > es: es = d[j]; yer = (i, np.round(m.v[e[j, 0]], 2).tolist())
        if k in ('walk', 'run'):                        # basan ayak: geri hız sabit mi
            G = [s.coz(p, q) for p, q in zip(P, E)]; kk = C.K[C.kim(ad)][k]; V = 2 * kk[1] / len(P)
            for sd in 'LR':
                q = np.array([g['ayak' + sd][0] @ (s.B['ayak' + sd]['p'] * [1, 1, 0]) + g['ayak' + sd][1] for g in G]); d = np.diff(q[:, 1]) - V; b = [i for i in range(len(P) - 1) if P[i][f'a{sd}z'] < .003 and P[i + 1][f'a{sd}z'] < .003]; kay = max(kay, np.abs(d[b]).max() if b else 0)
        print(f'{ad:11s}{k:6s} kare {len(P):3d}  en alçak {al * 100:6.1f} cm  kare başı kayma {kay * 100:4.1f} cm  en çok esneme {es * 100:4.1f} cm {yer if es > .02 else ""}', flush=True)
