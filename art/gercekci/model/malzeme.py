# Yapı ve eşya yüzeylerinin gerçek dokusu (25 Aralık 2026): keten kumaş, hasır örgü, halat, taş/sıva. Hepsi döşenir.
# R, G: yüzeyin eğimi (0,5 = düz) · B: koyuluk (0,5 = rengin kendisi) · A: çukurların gölgesi. Renk modelden gelir (PofiMalzeme.hlsl).
#   <bpy python> -I art/gercekci/model/malzeme.py <çıktı klasörü>
import sys, os
import numpy as np
from PIL import Image
OUT = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); os.makedirs(OUT, exist_ok=True)
src = open(os.path.join(HERE, 'kabuk.py'), encoding='utf-8').read(); src = src[src.index('def yum('):src.index('# ----')]
N = 1024
exec(src)


def yaz(ad, h, deger, golge, guc, boy):
    """h: yükseklik 0..1, guc: karo boyuna oranla yükseklik; deger: 0..1 (ortalaması 0,5'e çekilir)."""
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * N * guc; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5 * N * guc; b = np.sqrt(1 + gx * gx + gy * gy)
    d = np.clip(deger - deger.mean() + .5, 0, 1); im = np.stack([.5 - .5 * gx / b, .5 - .5 * gy / b, d, np.clip(golge, 0, 1)], -1)[::-1]
    Image.fromarray((np.clip(im, 0, 1) * 255 + .5).astype('uint8'), 'RGBA').resize((boy, boy), Image.LANCZOS).save(f'{OUT}/{ad}.png', optimize=True); print('DOKU', ad, boy, round(float(np.hypot(gx, gy).mean()), 3))


u, v = np.meshgrid((np.arange(N) + .5) / N, (np.arange(N) + .5) / N)


def dokuma(nu, nv, en, tohum, kabarik):
    """nu × nv şerit: bir üstten bir alttan. en: şeridin hücredeki payı. Döner: yükseklik, lif, şerit numarasından rastgele ton."""
    r = np.random.RandomState(tohum); w1 = (gur(tohum + 1, 5, 5) - .5) * .22; w2 = (gur(tohum + 2, 5, 5) - .5) * .22
    a, b = u * nu + w1, v * nv + w2; ia, ib = np.floor(a).astype(int), np.floor(b).astype(int); fa, fb = a - ia - .5, b - ib - .5
    ust = ((ia + ib) % 2 == 0); ka = en * (.90 + .16 * r.rand(nu))[ia % nu]; kb = en * (.90 + .16 * r.rand(nv))[ib % nv]
    yay = lambda f, k: np.sqrt(np.clip(1 - (f / (k * .5)) ** 2, 0, 1))
    dik = yay(fa, ka) * .55 + np.cos(np.pi * fb) * kabarik * np.where(ust, 1, -1) * (yay(fa, ka) > 0); yat = yay(fb, kb) * .55 + np.cos(np.pi * fa) * kabarik * np.where(ust, -1, 1) * (yay(fb, kb) > 0)
    dik = np.where(yay(fa, ka) > 0, dik, -1); yat = np.where(yay(fb, kb) > 0, yat, -1); one = dik >= yat; h = np.maximum(np.maximum(dik, yat), -.45)
    ton = np.where(one, r.rand(nu)[ia % nu], r.rand(nv)[ib % nv]); return h, one, ton, (fa / ka, fb / kb)


# ---------------------------------------------------------------- keten kumaş: 40 × 40 iplik, kalınlığı değişen, tüylü
h, one, ton, _ = dokuma(40, 40, .96, 11, .34); lifx, lify = gur(21, 26, 240), gur(22, 240, 26); lif = np.where(one, lify, lifx); h = h + (lif - .5) * .22; h = (h - h.min()) / (h.max() - h.min()); g = yum(.10, .62, h)
yaz('kumas', h, .5 + (ton - .5) * .16 + (lif - .5) * .16 + (g - .5) * .34, g, .0075, 512)

# ---------------------------------------------------------------- hasır örgü: 8 × 12 yassı kamış
h, one, ton, (fa, fb) = dokuma(8, 12, .95, 31, .30); lifx, lify = gur(41, 7, 110), gur(42, 110, 7); lif = np.where(one, lify, lifx); damar = np.where(one, np.sin(fa * 26), np.sin(fb * 26)); yas = gur(43, 9, 9)
h = h + (lif - .5) * .10 + damar * .018; h = (h - h.min()) / (h.max() - h.min()); g = yum(.12, .70, h)
yaz('orgu', h, .5 + (ton - .5) * .30 + (lif - .5) * .26 + (g - .5) * .42 - yum(.62, .86, yas) * .10, g, .055, 1024)

# ---------------------------------------------------------------- halat: üç kollu burgu, karonun eni çevre, boyu üç burgu (u: çevre, v: boy)
s = (u * 3 + v * 9) % 1 - .5; kol = np.sqrt(np.clip(1 - (s / .5) ** 2 * .96, 0, 1)); tel = np.sin((u * 3 * 6 - v * 9 * 3) * 2 * np.pi) * .5 + .5; tuy = gur(51, 120, 60); kolno = np.floor(u * 3 + v * 9).astype(int) % 3
h = kol * .78 + tel * .12 * kol + (tuy - .5) * .14; h = (h - h.min()) / (h.max() - h.min()); g = yum(.15, .72, h)
yaz('halat', h, .5 + (tel - .5) * .14 + (tuy - .5) * .24 + (g - .5) * .50 + (np.array([.0, .06, -.05])[kolno]), g, .045, 512)

# ---------------------------------------------------------------- taş / sıva: yontma izleri, gözenek, kılcal çatlak
iri, orta, tane, ince = gur(61, 5, 5), gur(62, 17, 17), gur(63, 70, 70), gur(64, 210, 210); e = ((gur(65, 5, 5) - .5) * .10 + (gur(66, 20, 20) - .5) * .03, (gur(67, 5, 5) - .5) * .10 + (gur(68, 20, 20) - .5) * .03)
k, d = plaka(69, 4, 4, e, 1.); cat = 1 - yum(.0, .030, k); cat = cat * yum(.42, .60, gur(70, 3, 3)); k2, d2 = plaka(71, 60, 60, (e[0] * .4, e[1] * .4), 1.); goz = yum(.80, .97, d2) * yum(.10, .42, k2)
h = iri * .30 + orta * .26 + tane * .22 + ince * .12 - goz * .30 - cat * .34; h = (h - h.min()) / (h.max() - h.min()); g = 1 - np.clip(goz * .55 + cat * .8, 0, 1)
yaz('tas', h, .5 + (iri - .5) * .22 + (orta - .5) * .16 + (tane - .5) * .20 + (ince - .5) * .14 - goz * .16 - cat * .30, g, .020, 1024)
