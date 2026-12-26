# Uzak ada resmi: serbest kamerayla denizden çekilmiş kare (düz mavi gök) → saydam gökli, deniz çizgisinde biten şerit.
# kullanım: uzakada.py <kare.png> <çıktı.png> [en boy]
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
kare, cikti = sys.argv[1:3]; en, boy = (int(sys.argv[3]), int(sys.argv[4])) if len(sys.argv) > 4 else (2048, 512)
C = np.asarray(Image.open(kare).convert('RGB')).astype(np.float32) / 255; H, W = C.shape[:2]; Y, X = np.mgrid[0:H, 0:W] / float(W)
gok = C[..., 2] - C[..., 0] > .42; gok &= C[..., 2] > .8; T = lambda x, y: np.stack([np.ones_like(x), x, y, x * x, y * y, x * y], -1)
q = nd.binary_erosion(gok, iterations=6); B = np.stack([T(X, Y) @ np.linalg.lstsq(T(X, Y)[q][::301], C[q][::301][:, c], rcond=None)[0] for c in range(3)], -1)
fark = np.abs(C - B).max(-1); alfa = np.clip((fark - .05) / .30, 0, 1)
kum = (C[..., 0] > C[..., 2] + .10) & (C[..., 0] > .55); tas = (np.abs(C[..., 0] - C[..., 2]) < .16) & (C[..., 0] > C[..., 2] - .01) & (C.max(-1) < .75); kara = nd.binary_opening(kum | tas, iterations=3)
et, n = nd.label(nd.binary_closing(kara, iterations=5)); boylar = nd.sum(np.ones_like(et), et, range(1, n + 1)); kara = np.isin(et, 1 + np.flatnonzero(boylar > 1500))
dip = np.where(kara.any(0), H - 1 - np.argmax(kara[::-1], 0), 0); var = np.flatnonzero(dip > H * .5); dip = np.interp(np.arange(W), var, dip[var]); dip = nd.uniform_filter1d(nd.minimum_filter1d(dip, 9), 15)
alfa *= np.clip((dip[None] + 1 - np.arange(H)[:, None]) / 5, 0, 1); alfa[:, :var[0]] = 0; alfa[:, var[-1] + 1:] = 0
et, n = nd.label(alfa > .3); b = nd.sum(np.ones_like(et), et, range(1, n + 1)); tut = nd.binary_dilation(np.isin(et, 1 + np.flatnonzero(b > 4000)), iterations=4); alfa *= tut
R = np.where(alfa[..., None] > .02, np.clip((C - B * (1 - alfa[..., None])) / np.maximum(alfa[..., None], .02), 0, 1), 0)      # kenarda gökün mavisi kalmaz
ic = alfa > .85; _, (iy, ix) = nd.distance_transform_edt(~ic, return_indices=True); R = np.where((alfa > .85)[..., None], R, R * .35 + R[iy, ix] * .65)
yer = np.nonzero(alfa > .05)[0]; tepe = np.where((alfa > .3).any(0), np.argmax(alfa > .3, 0), H); alfa[:, tepe > yer.min() + (yer.max() - yer.min()) * .74] = 0      # iki uçta yalnız deniz kalan sütunlar
ys, xs = np.nonzero(alfa > .05); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; print('kutu', x0, x1, y0, y1, 'en/boy', round((x1 - x0) / (y1 - y0), 3))
im = Image.fromarray((np.dstack([R, alfa])[y0:y1, x0:x1] * 255 + .5).astype(np.uint8)); pay = 6      # kenarda boş pay: süzülürken kesik çizgi olmasın
o = Image.new('RGBA', (en, boy)); k = np.asarray(im.resize((en - 2 * pay, boy - pay), Image.LANCZOS)); o.paste(Image.fromarray(k), (pay, pay)); a = np.asarray(o).copy(); bos = a[..., 3] < 8; _, (iy, ix) = nd.distance_transform_edt(bos, return_indices=True); a[..., :3] = np.where(bos[..., None], a[iy, ix][..., :3], a[..., :3]); Image.fromarray(a).save(cikti, optimize=True)
