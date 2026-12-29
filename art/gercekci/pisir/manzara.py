"""Ev ve dükkân pencerelerinden görünen manzara (26 Aralık 2026): oyunun kendi adasından çekilen kare + oyunun kendi gökyüzü resmi.
Kare, tools/preview/canli.cjs'in serbest kamerasıyla alınır (KAMERA=; o kamerada gök çizilmez, düz mavi kalır). Burada düz mavinin yerine
sky_day.png aynı bakış yönüyle konur (Pofi/Daylight ile aynı hesap: PofiSkyColor + PofiTon).
Kullanım: python manzara.py <kare.png> <çıktı.jpg> x y z hx hy hz görüş° [en boy]"""
import sys, os, numpy as np
from PIL import Image
from scipy import ndimage as nd
kare, cikti = sys.argv[1:3]; k = [float(v) for v in sys.argv[3:10]]; en, boy = (int(sys.argv[10]), int(sys.argv[11])) if len(sys.argv) > 11 else (1024, 640)
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/_Pofi/Resources/Nature')
dog = lambda s: np.where(s <= .04045, s / 12.92, ((s + .055) / 1.055) ** 2.4)
srgb = lambda l: np.where(l <= .0031308, l * 12.92, 1.055 * np.clip(l, 0, None) ** (1 / 2.4) - .055)
C = np.asarray(Image.open(kare).convert('RGB'), np.float32) / 255; H, W = C.shape[:2]
sky = dog(np.asarray(Image.open(os.path.join(KOK, 'sky_day.png')).convert('RGB'), np.float32) / 255); sh, sw = sky.shape[:2]
n = lambda v: v / np.linalg.norm(v)
e, f = np.array(k[:3]), n(np.array(k[3:6]) - np.array(k[:3])); r = n(np.cross([0, 1, 0], f)); u = np.cross(f, r); t = np.tan(np.radians(k[6]) / 2)
X, Y = np.meshgrid((np.arange(W) + .5) / W * 2 - 1, 1 - (np.arange(H) + .5) / H * 2); d = f + X[..., None] * t * W / H * r + Y[..., None] * t * u; d /= np.linalg.norm(d, axis=-1, keepdims=True)
kk = np.arcsin(np.clip(d[..., 1], 0, 1)) / (np.pi / 2); U = (np.arctan2(d[..., 0], d[..., 2]) / (2 * np.pi) - .204) % 1; V = np.clip((-.45 + np.sqrt(.2025 + 2.2 * kk)) / 1.1, .010, .998)
G = np.stack([nd.map_coordinates(sky[..., c], [(1 - V) * sh - .5, U * sw - .5], order=1, mode='grid-wrap') for c in range(3)], -1) * 2
lum = lambda c: (c @ np.array([.2126, .7152, .0722]))[..., None]
G = np.maximum(lum(G) + (G - lum(G)) * 1.22, 0)
def ton(c):
    a = c @ np.array([[.59719, .35458, .04823], [.07600, .90834, .01566], [.02840, .13383, .83777]]).T; a = (a * (a + .0245786) - .000090537) / (a * (.983729 * a + .4329510) + .238081)
    c = np.clip(a @ np.array([[1.60475, -.53108, -.07367], [-.10208, 1.10813, -.00605], [-.00327, -.07276, 1.07602]]).T, 0, 1); c = np.maximum(lum(c) + (c - lum(c)) * 1.22, 0); g = np.sqrt(c); g += (g * g * (3 - 2 * g) - g) * .20; return g * g
G = np.clip(srgb(ton(G)), 0, 1)
ust = d[..., 1] > -.0035; q = ust & (np.abs(C - np.median(C[:H // 5, W // 2:].reshape(-1, 3), 0)).max(-1) < .10)      # düz mavi: kenar kararması ikinci derece yüzeyle
A = np.stack([np.ones_like(X), X, Y, X * X, Y * Y, X * Y], -1); B = np.stack([A @ np.linalg.lstsq(A[q][::97], C[q][::97][:, c], rcond=None)[0] for c in range(3)], -1)
alfa = np.clip((np.abs(C - B).max(-1) - .025) / .30, 0, 1); alfa = np.where(ust, alfa, 1.0); alfa = np.where(nd.uniform_filter(alfa, 41) < .02, 0, alfa)[..., None]      # gökte tek tek kalan parlak noktalar silinir
O = np.clip(C + (1 - alfa) * (G - B), 0, 1)
im = Image.fromarray((O * 255 + .5).astype(np.uint8)); h = int(W * boy / en)
im.crop((0, (H - h) // 2, W, (H - h) // 2 + h)).resize((en, boy), Image.LANCZOS).save(cikti, quality=93, subsampling=0); print(cikti, im.size, 'gök payı', round(float((alfa < .5).mean()), 3))
