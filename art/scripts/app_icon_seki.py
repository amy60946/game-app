# Moyo Oyun uygulama simgesi: cama yapışan Seki, hafif ada fonu, sol üstte Moyo etiketi (kullanıcı seçimi, 24 Aralık 2026).
#
#   python3 -I art/scripts/app_icon_seki.py        (Pillow, numpy, scipy; birkaç saniye)
#
# Girdiler art/icons/moyo_oyun/: seki_kes.png (kesilmiş karakter), seki_isik.png (cam halkasının parlaklığı),
#   ada_fonu.jpg (fon), moyo_ebeveyn_1024.png (Moyo işareti buradan alınır; Moyo'nun simgesi değişirse yalnız bu dosya yenilenir).
# Çıktılar:
#   Assets/_Pofi/Art/AppIcon.png                 iPhone, iPad (köşeleri iOS keser)
#   Assets/_Pofi/Art/AppIconAndroid_*.png        Android uyarlanır simge (arka + ön; telefon daire ya da kare keser)
#   store/simge/                                 App Store 1024, Google Play 512, web sekmesi ve ana ekran boyları
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import distance_transform_edt, gaussian_filter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "art", "icons", "moyo_oyun"); ART = os.path.join(ROOT, "Assets", "_Pofi", "Art"); MAGAZA = os.path.join(ROOT, "store", "simge")
N = 1024
YY, XX = np.mgrid[0:N, 0:N] / N
MOR = ((104, 113, 238), (74, 84, 214))   # etiketin üst ve alt rengi


def ac(ad, mod): return Image.open(os.path.join(SRC, ad)).convert(mod)
def bulanik(a, s): return gaussian_filter(a, s, mode="nearest")
def dizi(im): return np.asarray(im).astype(float) / 255
def resim(a): return Image.fromarray((np.clip(a, 0, 1) * 255).round().astype("uint8"))


def fon():
    """Hafif ada fonu: gök iki yanda dengeli, bütünü bulanık (odak karakterde kalsın)."""
    z = dizi(ac("ada_fonu.jpg", "RGB").resize((N, N)))
    lo = np.stack([bulanik(z[..., i], 90) for i in range(3)], -1); w = np.clip((.6 - YY) / .25, 0, 1)[..., None] * .45
    z = np.clip(z + w * ((lo + lo[:, ::-1]) / 2 - lo) + w * .05, 0, 1)
    return np.stack([bulanik(z[..., i], 7) for i in range(3)], -1)


def seki(z):
    """Karakteri fona yerleştirir; cam halkasının içinden fon görünür."""
    K = dizi(ac("seki_kes.png", "RGBA")); I = np.asarray(ac("seki_isik.png", "L")).astype(float) / 128; A = K[..., 3:]
    z = z * (1 - .16 * bulanik(A[..., 0], 26)[..., None])
    return resim(z * np.clip(I, .7, 1.5)[..., None] * (1 - A) + K[..., :3] * A)


def isaret():
    """Moyo işaretinin saydam maskesi, Moyo'nun güncel simgesinden."""
    r = np.asarray(ac("moyo_ebeveyn_1024.png", "RGB").resize((N, N))).astype(float)[..., 0]
    a = np.clip((r - 125) / 80, 0, 1) * ((XX > .166) & (XX < .83) & (YY > .195) & (YY < .81))
    m = Image.fromarray((a * 255).astype("uint8")); return m.crop(m.getbbox())


def etiket(im, kutu, r, merkez, w):
    """Kenara bitişik mor etiket: kutu görselin dışına taşar, yalnız içerideki köşesi yuvarlaktır."""
    n = im.size[0]; q = Image.new("L", (n * 2, n * 2), 0); ImageDraw.Draw(q).rounded_rectangle([int(v * 2) for v in kutu], int(r * 2), fill=255); q = q.resize((n, n), Image.LANCZOS)
    im.paste((10, 30, 80), (0, 5), q.filter(ImageFilter.GaussianBlur(16)).point(lambda v: int(v * .38)))
    y0, y1 = max(0, kutu[1]), kutu[3]; t = np.clip((np.arange(n) - y0) / (y1 - y0), 0, 1)[:, None, None]
    im.paste(resim((np.array(MOR[0]) * (1 - t) + np.array(MOR[1]) * t).repeat(n, 1) / 255), (0, 0), q)
    m = isaret(); m = m.resize((int(w), int(w * m.height / m.width)), Image.LANCZOS)
    im.paste((255, 255, 255), (int(merkez[0] - m.width / 2), int(merkez[1] - m.height / 2)), m); return im


def kose(im, oran, n):
    q = Image.new("L", (n * 4, n * 4), 0); ImageDraw.Draw(q).rounded_rectangle((0, 0, n * 4 - 1, n * 4 - 1), int(n * 4 * oran), fill=255)
    im = im.convert("RGB").resize((n, n), Image.LANCZOS); im.putalpha(q.resize((n, n), Image.LANCZOS)); return im


def android(z):
    """108 birimlik tuval, telefon ortadaki 72 birimi gösterir: karakter küçülür, etiket üst ortadan iner (daire köşeleri keser)."""
    T = N * 3 // 2; k = 256; o = .77; n = int(N * o); x0, y0 = (T - n) // 2, k + N - n - 58
    arka = resim(np.pad(z, ((k, k), (k, k), (0, 0)), mode="edge")).filter(ImageFilter.GaussianBlur(2))
    K = ac("seki_kes.png", "RGBA").resize((n, n), Image.LANCZOS); on = Image.new("RGBA", (T, T), (0, 0, 0, 0)); on.paste(K, (x0, y0))
    # gövde aşağı doğru sürer (telefon simgeyi kaydırınca altı açılmaz); son satır yanlara yumuşatılır ki dikey çizgi görünmesin
    k0 = dizi(K); sat = k0[n - 8:n - 2].mean(0); al = sat[:, 3:]; ren = gaussian_filter(sat[:, :3] * al, (16, 0)) / np.maximum(gaussian_filter(al, (16, 0)), 1e-3)
    boy = T - y0 - n + 60; g = np.clip(np.arange(boy) / 60, 0, 1)[:, None, None]; g = g * g * (3 - 2 * g); ust = np.concatenate([k0[n - 60:n - 1], np.repeat(np.concatenate([ren, al], -1)[None], boy - 59, 0)])
    gov = np.concatenate([ust[..., :3] * (1 - g) + ren[None] * g * (1 - .18 * np.clip(np.arange(boy) / boy, 0, 1))[:, None, None], ust[..., 3:]], -1); on.paste(resim(gov), (x0, y0 + n - 60))
    kutu = (T / 2 - 132, k - 400, T / 2 + 132, k + 222); renk = etiket(on.convert("RGB"), kutu, 80, (T / 2, k + 122), 142)
    q = Image.new("L", (T * 2, T * 2), 0); ImageDraw.Draw(q).rounded_rectangle([int(v * 2) for v in kutu], 160, fill=255); q = q.resize((T, T), Image.LANCZOS)
    on.paste(renk, (0, 0), q); on = on.resize((N, N), Image.LANCZOS)   # 1024: Unity ikinin kuvveti olmayan görseli kendisi yeniden boyutlar
    a = np.asarray(on).copy(); i = distance_transform_edt(a[..., 3] < 8, return_distances=False, return_indices=True)
    a[..., :3] = a[..., :3][i[0], i[1]]   # saydam yerin rengi kenarın rengi: küçültünce koyu çizgi çıkmaz
    return arka.resize((N, N), Image.LANCZOS), Image.fromarray(a, "RGBA")


def main():
    os.makedirs(MAGAZA, exist_ok=True); z = fon(); sade = seki(z)
    ios = etiket(sade.copy(), (-200, -200, 250, 250), 155, (137, 140), 140)
    play = etiket(sade.copy(), (-200, -200, 268, 262), 155, (156, 154), 138)   # Google Play köşeyi daha çok yuvarlar: işaret biraz içeride
    ios.save(os.path.join(ART, "AppIcon.png"), optimize=True); ios.save(os.path.join(MAGAZA, "appstore_1024.png"), optimize=True)
    play.resize((512, 512), Image.LANCZOS).save(os.path.join(MAGAZA, "googleplay_512.png"), optimize=True)
    arka, on = android(z)
    arka.save(os.path.join(ART, "AppIconAndroid_arka.png"), optimize=True); on.save(os.path.join(ART, "AppIconAndroid_on.png"), optimize=True)
    # web: sekmede yalnız yüz (16 pikselde etiket okunmaz), ana ekrana eklenince simgenin tamamı
    yuz = sade.crop((112, 172, 912, 972)); yuz = kose(yuz, .22, 512)
    yuz.resize((96, 96), Image.LANCZOS).save(os.path.join(MAGAZA, "sekme_96.png"), optimize=True)
    yuz.save(os.path.join(MAGAZA, "favicon.ico"), sizes=[(16, 16), (32, 32), (48, 48)])
    ios.resize((180, 180), Image.LANCZOS).save(os.path.join(MAGAZA, "apple_touch_180.png"), optimize=True)
    for n in (192, 512): kose(ios, .2237, n).save(os.path.join(MAGAZA, f"site_{n}.png"), optimize=True)


if __name__ == "__main__":
    main()
