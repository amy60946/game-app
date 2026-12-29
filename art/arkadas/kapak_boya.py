"""Göz kapaklarını yeniden boyar: python kapak_boya.py [ad ...]   (bpy, numpy, PIL)

Kapağın yüzleri açık gözde katlanıp küçülür, dokuda da minik adacıklara bölünür; göz kapanınca o adacıklar gerilir ve
pişmiş desen tuğla gibi görünür. Burada her piksel, KAPALI gözdeki yerinden (3B gürültü) ve kenara uzaklığından boyanır:
renk düz kalır, kirpik çizgisi kesintisizdir. Tüylülerde kapağın tüyü kısaltılır (PofiFur kısa tüyde deseni yumuşatır).
Pişmiş dokuya bir kez çalışır (ikinci çalıştırma Okti'nin kapak rengini yeniden açar).
Kapak ızgarası art/arkadas/ekler.py kapak(): 17 sütun x 12 sıra; 0-2. sıra kenarın kalınlığı, 2. sıradan sonrası yüzü."""
import os, sys, bpy, numpy as np
from PIL import Image
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/_Pofi/Resources/Pets'); NU, NV = 17, 12; TUY = int(os.environ.get('TUY', 26))
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def rast(z, s=0):
    r = np.random.RandomState(s).rand(64 * 64 * 64).reshape(64, 64, 64); i = np.floor(z).astype(int); f = z - i; f = f * f * (3 - 2 * f); o = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): o = o + r[(i[..., 0] + a) % 64, (i[..., 1] + b) % 64, (i[..., 2] + c) % 64] * np.abs(1 - a - f[..., 0]) * np.abs(1 - b - f[..., 1]) * np.abs(1 - c - f[..., 2])
    return o


def benek(z, s=0):
    """en yakın hücre merkezine uzaklık ve o hücrenin rastgele boyu"""
    rs = np.random.RandomState(s); C = rs.rand(32, 32, 32, 4); i = np.floor(z).astype(int); en = np.full(z.shape[:-1], 9.); boy = np.zeros(z.shape[:-1])
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            for c in (-1, 0, 1):
                k = i + [a, b, c]; q = C[k[..., 0] % 32, k[..., 1] % 32, k[..., 2] % 32]; d = np.linalg.norm(k + q[..., :3] - z, axis=-1); m = d < en; en = np.where(m, d, en); boy = np.where(m, q[..., 3], boy)
    return en, boy


def oku(ad):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{R}/{ad}/{ad}.fbx'); me = next(o.data for o in bpy.data.objects if o.type == 'MESH' and o.data.shape_keys)
    F = np.array([list(p.vertices) for p in me.polygons]); uv = np.zeros(len(me.loops) * 2); me.uv_layers[0].data.foreach_get('uv', uv); K = me.shape_keys.key_blocks; n = len(me.vertices)
    al = lambda k: (lambda a: (K[k].data.foreach_get('co', a), a.reshape(-1, 3))[1])(np.zeros(n * 3)); lab = np.arange(n)
    while True:
        q = lab.copy(); mn = lab[F].min(1); [np.minimum.at(q, F[:, i], mn) for i in range(3)]
        if (q == lab).all(): return F, uv.reshape(-1, 3, 2) * [1, -1] + [0, 1], al(0), al('kL0'), al('kR0'), lab
        lab = q


def ucgen(t, pay, W):
    """üçgenin (piksel) pay kadar genişletilmiş kutusu: satır, sütun, ağırlıklar; dışarıda kalan pay en yakın kenara kırpılır"""
    x0, y0 = np.maximum(0, np.floor(t.min(0) - pay)).astype(int); x1, y1 = np.minimum(W - 1, np.ceil(t.max(0) + pay)).astype(int); gy, gx = np.mgrid[y0:y1 + 1, x0:x1 + 1]; p = np.stack([gx + .5, gy + .5], -1); a, b, c = t
    D = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
    if abs(D) < 1e-6: return None
    w1 = ((p[..., 0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (p[..., 1] - a[1])) / D; w2 = ((b[0] - a[0]) * (p[..., 1] - a[1]) - (p[..., 0] - a[0]) * (b[1] - a[1])) / D; w = np.stack([1 - w1 - w2, w1, w2], -1)
    h = np.abs(D) / np.maximum([np.linalg.norm(c - b), np.linalg.norm(c - a), np.linalg.norm(b - a)], 1e-6); d = (w * h).min(-1); m = d > -pay; w = np.clip(w, 0, None); return gy[m], gx[m], (w / w.sum(-1, keepdims=True))[m], d[m]


def boya(ad):
    F, uv, B, L, Rk, lab = oku(ad); ilk = lab[F[:, 0]]; say = np.bincount(ilk, minlength=len(B)); kap = [l for l in np.unique(ilk) if say[l] == 352 and (lab == l).sum() == NU * NV]; assert len(kap) == 4, (ad, kap)
    yol = f'{R}/{ad}/{ad}_basecolor.png'; im = Image.open(yol).convert('RGBA'); A = np.asarray(im).astype(float).copy(); W = A.shape[0]; dolu = np.zeros((W, W), bool); okti = ad.startswith('pet_13')
    for i in np.where(~np.isin(ilk, kap))[0]:
        q = ucgen(uv[i] * W, 0., W)
        if q: dolu[q[0], q[1]] = True
    ky = f'{R}/{ad}/{ad}_kurk.png'; kv = os.path.exists(ky)
    ny = f'{R}/{ad}/{ad}_normal.png'; NM = np.asarray(Image.open(ny).convert('RGB')).copy() if okti else None; nw = NM.shape[0] if okti else 0
    if kv: KM = np.asarray(Image.open(ky)).copy(); kw = KM.shape[0]; ks = np.zeros((kw, kw), bool)
    for l in kap:
        kapali = L if B[lab == l][:, 0].mean() > 0 else Rk; fs = np.where(ilk == l)[0]; ust = B[lab == l][:, 2].mean() > np.mean([B[lab == o][:, 2].mean() for o in kap]); en_iyi = np.full((W, W), -9.)
        ic = np.array([A[min(W - 1, int(c[1])), min(W - 1, int(c[0])), :3] for c in uv[fs].mean(1) * W]); renk = np.median(ic, 0); renk = np.median(ic[np.abs(ic - renk).sum(1) < 90], 0)
        if okti: renk = renk * .5 + np.array([88, 166, 192]) * .5                                                      # göz çevresindeki derinin tonuna yaklaşır
        for i in fs:
            q = ucgen(uv[i] * W, 2.5, W)
            if not q: continue
            y, x, w, d = q; m = ~dolu[y, x] & (np.minimum(d, 0.) > en_iyi[y, x]); y, x, w, d = y[m], x[m], w[m], d[m]
            if not len(y): continue
            en_iyi[y, x] = np.minimum(d, 0.); p = w @ kapali[F[i]]; r = w @ ((F[i] - l) // NU).astype(float); s = w @ ((F[i] - l) % NU).astype(float)
            n = .6 * rast(p * 26 + 40) + .4 * rast(p * 70 + 90, 1); c = renk * (.92 + .16 * n)[:, None]
            if okti: e, bo = benek(p * 34 + 50, 3); c = c * (1 - .42 * (1 - smooth(.08 + .14 * bo, .22 + .20 * bo, e)))[:, None]; c = c + (np.array([70, 176, 190]) - c) * (.45 * smooth(.45, .75, rast(p * 9 + 20, 5)))[:, None]
            kat = 1 - .22 * np.exp(-((r - 3.0) / .42) ** 2) - .16 * smooth(9., 11., r); c = c * kat[:, None]                                    # kenarın üstünde ince kıvrım, gözyuvasına girerken gölge
            uc = smooth(0., 1.6, np.minimum(s, NU - 1 - s)); cz = (1 - smooth(2.08, 2.26, r)) * (.35 + .65 * uc); hedef = np.array([24., 18, 22]) if ust else renk * .42; c = c + (hedef - c) * cz[:, None]          # kirpik çizgisi; alt kapakta kendi renginin koyusu
            A[y, x, :3] = np.clip(c, 0, 255); A[y, x, 3] = np.where(cz > .5, 60, (138 + 24 * n) if okti else 24)
            if okti:                                                                    # ıslak derinin pürtüğü: kapakta da parıltı kırılır, düz gri aynaya dönmez
                P3, T2 = kapali[F[i]], uv[i] * [1, -1]; e1, e2 = P3[1] - P3[0], P3[2] - P3[0]; (a1, b1), (a2, b2) = T2[1] - T2[0], T2[2] - T2[0]; D = a1 * b2 - a2 * b1
                if abs(D) > 1e-12:
                    tg = (e1 * b2 - e2 * b1) / D; bt = (e2 * a1 - e1 * a2) / D; tg /= np.linalg.norm(tg) + 1e-12; bt /= np.linalg.norm(bt) + 1e-12; H = lambda q: .0062 * rast(q * 60 + 30, 7) + .0022 * rast(q * 150 + 60, 8); E = .0015; h0 = H(p); N = np.stack([-(H(p + tg * E) - h0) / E, -(H(p + bt * E) - h0) / E, np.ones(len(p))], -1); N /= np.linalg.norm(N, axis=1, keepdims=True); NM[(y * nw) // W, (x * nw) // W] = np.clip((N * .5 + .5) * 255, 0, 255).round()
            if kv: ks[(y * kw) // W, (x * kw) // W] = True
    im = Image.fromarray(A.round().astype(np.uint8), 'RGBA'); im.save(yol, optimize=True)
    if okti: Image.fromarray(NM).save(ny, optimize=True)
    if kv: KM[..., 2] = np.where(ks, np.minimum(KM[..., 2], TUY), KM[..., 2]); Image.fromarray(KM).save(ky, optimize=True)
    print(ad, 'kapaklar boyandı')


if __name__ == '__main__':
    for a in sys.argv[1:] or ['pet_14', 'pet_16', 'pet_17', 'pet_13_yavru', 'pet_13_genc']: boya(a)
