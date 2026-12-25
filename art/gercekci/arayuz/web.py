"""Tanıtım sayfasının pano ve düğmeleri, oyunun yeni malzemeleriyle (kenarları 9 dilimle esner; köşeler dilimin içinde kalır).
bl.sh arayuz/web.py <çıktı> d_yesil d_mavi d_turuncu kagit tahta levha   → tanitim-site .../gorsel/<ad>.webp"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import parca; from parca import *
def dgm(ton, koyu):                                                                 # pirinç çerçeveli deniz camı; tuval 2 x 1,098
    P, lo = izg(1.0, .2, .56, .009); D = np.minimum(np.maximum(np.hypot(np.maximum(np.abs(P[..., 0]) - .635, 0), np.maximum(np.abs(P[..., 2]) - .175, 0)) - .27 + .09, np.abs(P[..., 1]) - .03), 0) + np.hypot(np.maximum(np.hypot(np.maximum(np.abs(P[..., 0]) - .635, 0), np.maximum(np.abs(P[..., 2]) - .175, 0)) - .27 + .09, 0), np.maximum(np.abs(P[..., 1]) - .03, 0)) - .09
    ver(seramik(ton, koyu, .12, .5), duzel(sdf_ag(D, .009, lo), 3)); a = np.linspace(0, np.pi / 2, 40); r = .285; K = []
    for sx, sz, f in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3)): t = a + f * np.pi / 2; K.append(np.c_[sx * .635 + r * np.cos(t), np.full(40, -.01), sz * .175 + r * np.sin(t)])
    p = np.vstack(K + [K[0][:1]]); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; u = np.linspace(0, s[-1], 520, endpoint=False); p = np.stack([np.interp(u, s, p[:, k]) for k in range(3)], -1); boru(p, .046, pirinc('cf9f4e', '4a2c10', .25), True, 32)
def d_yesil(): dgm('3d9a3a', '2f8233')
def d_mavi(): dgm('2a84c0', '1f6ea6')
def d_turuncu(): dgm('e07a20', 'c9641a')
def kagit_pano():                                                                   # sürüklenmiş dal çerçeve, köşeleri halat sargılı
    W, H = 1.84, .84; kagit(W, H, (0, .02, 0), 'f6e2b8', 'dfc08a', 3); A = ahsap('9a7a56', '4a3322', 'X', .12, 2.2); B = ahsap('9a7a56', '4a3322', 'Z', .12, 2.2); hl = halat()
    for i, (sz, x) in enumerate(((1, .985), (-1, .985))): t = np.linspace(-x, x, 160); boru(np.c_[t, np.full(160, -.045), sz * H / 2 + .004 * np.sin(t * 9 + i)], .034 + .003 * np.sin(t * 23 + i * 2) * np.sin(t * 7), A, n=24)
    for i, sx in enumerate((1, -1)): t = np.linspace(-.485, .485, 120); boru(np.c_[sx * W / 2 + .004 * np.sin(t * 11 + i), np.full(120, -.02), t], .033 + .003 * np.sin(t * 25 + i), B, n=24)
    for sx in (-1, 1):
        for sz in (-1, 1):
            c = np.array([sx * W / 2, -.035, sz * H / 2]); q = np.linspace(0, 2 * np.pi, 60, endpoint=False)
            for k in (-1.5, -.5, .5, 1.5):
                for e in (1, -1): d = np.array([1, 0, e]) / 2 ** .5; n = np.array([1, 0, -e]) / 2 ** .5; halatb(c + n * k * .019 + (np.cos(q)[:, None] * d) * .062 + np.c_[0 * q, -np.sin(q) * .062 - .004 * e, 0 * q], .0115, hl, kapali=True)
def tahta_pano(): m = ahsap('c39a66', '7a5230', 'X', .10, 1.1); tahta(1.90, .76, .07, m, (0, 0, 0), h=.006, toh=4, r=.02); [civi(sx * .84, sz * .29, -.045, .022) for sx in (-1, 1) for sz in (-1, 1)]
def levha_pano(): tahta(1.90, .50, .08, deri('5a3018', '33180b'), (0, 0, 0), h=.006, toh=7, r=.038); K = [(.89, .19), (-.89, .19), (-.89, -.19), (.89, -.19)]; p = np.vstack([np.linspace(a, b, 120, endpoint=False) for a, b in zip(K, K[1:] + K[:1])]); boru(np.c_[p[:, 0], np.full(len(p), -.040), p[:, 1]], .011, pirinc('cf9f4e', '4a2c10', .2), True, 16); [civi(sx * .89, sz * .19, -.045, .026) for sx in (-1, 1) for sz in (-1, 1)]
EN = dict(d_yesil=(1024, 562, 2.), d_mavi=(1024, 562, 2.), d_turuncu=(1024, 562, 2.), kagit_pano=(1024, 512, 2.04), tahta_pano=(1024, 434, 2.), levha_pano=(1024, 307, 2.))
if __name__ == '__main__':
    for ad in ARG[1:]:
        temiz(); parca.CV = pirinc('b98a45', '3f260c'); globals()[ad](); W, H, g = EN[ad]; isik(.85); foto(os.path.join(ARG[0], ad + '.png'), W, H, g, int(os.environ.get('ORN', 96)), .02, 200, poz=.42 if ad == 'kagit_pano' else .1); say(ad)
