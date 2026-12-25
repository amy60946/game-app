"""Tüy telleri (26 Aralık 2026): karo doku. R = telin örttüğü en yüksek kat (0..1), G = telin tonu, BA = öbeğin ortasına giden yön (uçlar toplanır).
  python art/gercekci/model/tel.py Assets/_Pofi/Resources/Nature/tel.png"""
import sys, numpy as np; from PIL import Image; from scipy.spatial import cKDTree
N, A, K = 1024, 72, 9; r = np.random.default_rng(4)                       # doku, bir kenarda tel, bir kenarda öbek
g = np.stack(np.meshgrid(np.arange(A), np.arange(A)), -1).reshape(-1, 2) + .5; c = (g + r.uniform(-.42, .42, g.shape)) / A; H = np.clip(r.normal(.74, .20, len(c)), .25, 1.); H[r.random(len(c)) < .06] = 1.; ton = np.clip(r.normal(.5, .20, len(c)), 0, 1)
kc = (np.stack(np.meshgrid(np.arange(K), np.arange(K)), -1).reshape(-1, 2) + .5 + r.uniform(-.40, .40, (K * K, 2))) / K
def karo(p, *d): s = np.concatenate([p + [x, y] for x in (-1, 0, 1) for y in (-1, 0, 1)]); return s, [np.tile(q, 9) if q.ndim == 1 else np.tile(q, (9, 1)) for q in d]
C, (H9, t9) = karo(c, H, ton); X = (np.stack(np.meshgrid(np.arange(N), np.arange(N)), -1).reshape(-1, 2) + .5) / N
d, j = cKDTree(C).query(X, k=6); r0 = .80 / A; h = np.clip(H9[j] * (1 - np.clip(d / r0, 0, 1) ** 1.5), 0, 1); b = h.argmax(1); q = np.arange(len(X)); R, G = h[q, b], t9[j[q, b]]
KC, _ = karo(kc); kk = cKDTree(KC); tel = C[j[q, b]]; o = KC[kk.query(tel)[1]] - tel; o = np.clip(o * K * .9, -1, 1)
Image.fromarray((np.dstack([R.reshape(N, N), G.reshape(N, N), o[:, 0].reshape(N, N) * .5 + .5, o[:, 1].reshape(N, N) * .5 + .5])[::-1] * 255 + .5).astype(np.uint8)).save(sys.argv[1]); print('tel', R.mean().round(3))
