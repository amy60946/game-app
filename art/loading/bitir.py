# Son işlem ve teslim: 16 bit PNG → ışıma (bloom), hafif kenar kararması, S eğrisi, keskinlik → 1376x768 JPG (< 260 KB) + yan yana özet.
#   <bpy python> art/loading/bitir.py <ham klasörü> <çıktı klasörü> [ad ...]      ham: s1.png … s5.png
import sys, os, io
import numpy as np
from PIL import Image, ImageFilter
A = {   # ham ad: (teslim adı, ışıma eşiği, ışıma miktarı, doygunluk, karşıtlık, kenar kararması, sıcaklık)
    's1': ('load_beach', .80, .16, 1.05, .10, .10, 0.0), 's2': ('load_palms', .70, .26, 1.12, .24, .18, .0), 's3': ('load_okti', .60, .42, 1.06, .10, .18, 0.0),
    's4': ('load_residents', .82, .14, 1.04, .10, .10, 0.0), 's5': ('load_lighthouse', .74, .28, 1.06, .12, .14, .01)}
RENK = {'s2': (.985, 1.0, 1.03)}      # kanal çarpanı (orman: sarı-kahve pusu yeşile çeker)
W, H = 1376, 768

def load(p):
    """16 bit RGB PNG'yi bpy ile okur (PIL 16 bit renkliyi 8 bite indirir)."""
    import bpy
    im = bpy.data.images.load(p); im.colorspace_settings.name = 'Non-Color'; w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(h, w, 4)[::-1, :, :3].copy()

def blur(a, r):
    out = np.empty_like(a); s = max(1, int(r / 4)); h, w = a.shape[:2]
    for c in range(3): im = Image.fromarray(a[..., c]); im = im.resize((max(1, w // s), max(1, h // s)), Image.BILINEAR); b = np.asarray(im); k = r / s; n = int(k * 3) | 1; x = np.arange(-n, n + 1); g = np.exp(-(x / k) ** 2 / 2); g /= g.sum(); p = np.pad(b, n, 'edge'); p = np.apply_along_axis(lambda v: np.convolve(v, g, 'valid'), 1, p); p = np.apply_along_axis(lambda v: np.convolve(v, g, 'valid'), 0, p); out[..., c] = np.asarray(Image.fromarray(p.astype(np.float32)).resize((w, h), Image.BICUBIC))
    return out

def finish(src, dst, key, q=90):
    name, th, am, sat, con, vig, warm = A[key]; a = load(src); h, w = a.shape[:2]; k = w / 1376
    l = a @ np.array([.3, .55, .15], np.float32); m = np.clip((l - th) / (1 - th), 0, 1)[..., None]; br = a * m; g = .45 * blur(br, 7 * k) + .35 * blur(br, 24 * k) + .2 * blur(br, 70 * k); a = 1 - (1 - a) * (1 - np.clip(g * am * 2.2, 0, 1))
    l = (a @ np.array([.3, .59, .11], np.float32))[..., None]; a = l + (a - l) * sat; a = np.clip(a, 0, 1); a = a + con * (a * a * (3 - 2 * a) - a); a = a * np.array(RENK.get(key, (1, 1, 1)), np.float32); a[..., 0] += warm; a[..., 2] -= warm
    y, x = np.mgrid[0:h, 0:w]; r = np.hypot((x / w - .5) * 1.05, (y / h - .5)) / .72; a = a * (1 - vig * np.clip(r - .45, 0, 1) ** 1.5 * 1.6)[..., None]
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).resize((W, H), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1.0, 45, 2))
    while True:
        b = io.BytesIO(); im.save(b, 'JPEG', quality=q, optimize=True, progressive=True, subsampling='4:2:0')
        if b.tell() < 258 * 1024 or q < 60: break
        q -= 2
    open(dst, 'wb').write(b.getvalue()); print(os.path.basename(dst), im.size, b.tell() // 1024, 'KB, kalite', q)

if __name__ == '__main__':
    src, out = sys.argv[1:3]; keys = sys.argv[3:] or list(A)
    for k in keys:
        if os.path.exists('%s/%s.png' % (src, k)): finish('%s/%s.png' % (src, k), '%s/%s.jpg' % (out, A[k][0]), k)
    pics = [Image.open('%s/%s.jpg' % (out, A[k][0])) for k in A if os.path.exists('%s/%s.jpg' % (out, A[k][0]))]; w = 590; hh = round(w * H / W); s = Image.new('RGB', (1800, 2 * hh + 30), '#101418')
    for i, p in enumerate(pics): row = i // 3; n = min(3, len(pics) - 3 * row); x0 = (1800 - n * w - (n - 1) * 10) // 2; s.paste(p.resize((w, hh), Image.LANCZOS), (x0 + (i % 3) * (w + 10), 10 + row * (hh + 10)))
    s.save(out + '/ozet.jpg', quality=90); print('özet', s.size)
