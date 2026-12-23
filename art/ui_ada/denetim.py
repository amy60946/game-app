# Ada Atölyesi — gözle denetim sayfaları (9 dilim uzatma + simge okunurluğu). Kullanım: denetim.py parca|simge [kaynak klasör] [çıktı.jpg]
import sys, os, glob
import numpy as np
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__)); RES = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', '_Pofi', 'Resources'))
TMP = os.environ.get('UI_TMP') or os.path.join(__import__('tempfile').gettempdir(), 'ui_ada')
ZEMIN = {'cimen': (104, 158, 62), 'kum': (236, 212, 160), 'gece': (22, 32, 74)}

def dokuz(im, w, h, pay):
    """Unity Image.Type.Sliced: pay (sol, alt, sağ, üst) doku pikseli; doku yüksekliği = öğe yüksekliği (Skin.Apply)."""
    W, H = im.size; k = h / H if pay[4:] == () else pay[4]; l, b, r, t = [p * k for p in pay[:4]]
    if l + r > w: q = w / (l + r); l *= q; r *= q
    if t + b > h: q = h / (t + b); t *= q; b *= q
    a = np.asarray(im, np.float32); a = a.copy(); a[..., :3] *= a[..., 3:] / 255; src = Image.fromarray(a.astype(np.uint8), 'RGBA'); S = Image.new('RGBA', (w, h)); xs = [0, pay[0], W - pay[2], W]; ys = [0, pay[3], H - pay[1], H]; xd = [0, round(l), round(w - r), w]; yd = [0, round(t), round(h - b), h]
    for i in range(3):
        for j in range(3):
            if xs[i + 1] - xs[i] < 1 or ys[j + 1] - ys[j] < 1 or xd[i + 1] <= xd[i] or yd[j + 1] <= yd[j]: continue
            S.paste(src.resize((xd[i + 1] - xd[i], yd[j + 1] - yd[j]), Image.BICUBIC, box=(xs[i], ys[j], xs[i + 1], ys[j + 1])), (xd[i], yd[j]))
    a = np.asarray(S, np.float32).copy(); al = np.maximum(a[..., 3:], 1) / 255; a[..., :3] = np.clip(a[..., :3] / al, 0, 255); return Image.fromarray(a.astype(np.uint8), 'RGBA')

def kap(im): h = im.height; return (h * .48, h * .42, h * .48, h * .42)
def kart(im): b = min(im.size) * .2; return (b, b, b, b)
def yan(p): return lambda im: (p, 0, p, 0)
def dort(p): return lambda im: (p, p, p, p)
UZA = [('btn_green', kap, [(170, 92), (300, 92), (560, 92)]), ('btn_blue', kap, [(140, 110), (330, 110), (520, 80)]), ('btn_orange', kap, [(200, 70), (380, 92), (420, 120)]), ('btn_pink', kap, [(120, 60), (300, 92), (560, 92)]),
       ('track_dark', kap, [(180, 36), (300, 36), (560, 92)]), ('fill_orange', kap, [(60, 28), (290, 28), (540, 76)]), ('fill_blue', kap, [(60, 28), (290, 28), (540, 76)]), ('plank', kap, [(200, 92), (330, 92), (560, 110)]),
       ('ribbon', lambda im: (im.width * .27, 0, im.width * .27, 0), [(330, 120), (460, 120), (760, 120)]), ('gk_capsule', yan(94), [(120, 60), (300, 60), (560, 84)]), ('gk_ribbon', yan(52), [(110, 40), (230, 44), (460, 60)]), ('gk_nameplate', yan(48), [(150, 56), (280, 62), (520, 70)]),
       ('card', kart, [(330, 96), (420, 300), (760, 340)]), ('gk_parchment', dort(64), [(300, 150), (560, 170), (860, 240)])]
TEK = ['round', 'close', 'star_big', 'gk_disc', 'gk_gem', 'act_base', 'leaf_corner']

def parca(src, out, gen=1800):
    S = Image.new('RGB', (gen, 6000), ZEMIN['cimen']); d = ImageDraw.Draw(S); d.rectangle((gen // 2, 0, gen, 6000), fill=(150, 176, 160)); x = y = 14; sat = 0
    def koy(im):
        nonlocal x, y, sat
        if x + im.width > gen - 10: x = 14; y += sat + 14; sat = 0
        S.paste(im, (x, y), im); x += im.width + 18; sat = max(sat, im.height)
    for ad, pay, ol in UZA:
        p = os.path.join(src, ad + '.png')
        if not os.path.exists(p): continue
        im = Image.open(p).convert('RGBA')
        for w, h in ol: koy(dokuz(im, w, h, tuple(pay(im)) + ((0.6,) if ad == 'gk_parchment' else (0.42,) if ad == 'card' and h > 200 else ())))
    x = 14; y += sat + 14; sat = 0
    for ad in TEK:
        p = os.path.join(src, ad + '.png')
        if os.path.exists(p): im = Image.open(p).convert('RGBA'); im.thumbnail((300, 300), Image.LANCZOS); koy(im); k = im.copy(); k.thumbnail((92, 92), Image.LANCZOS); koy(k)
    # oyundaki gibi: yazı ve simge üstünde
    x = 14; y += sat + 20; sat = 0; F = os.path.join(RES, 'Fonts'); fp = [f for f in os.listdir(F) if f.lower().endswith(('.ttf', '.otf'))]
    from PIL import ImageFont
    yz = lambda n: ImageFont.truetype(os.path.join(F, fp[0]), n); ac = lambda a: Image.open(os.path.join(src, a + '.png')).convert('RGBA'); ic = lambda a, n: Image.open(os.path.join(src, '..', 'Icons', a + '.png')).convert('RGBA').resize((n, n), Image.LANCZOS)
    def yazi(im, t, n, renk, kontur=None, m=(0.5, 0.5)): ImageDraw.Draw(im).text((im.width * m[0], im.height * m[1]), t, font=yz(n), fill=renk, anchor='mm', stroke_width=3 if kontur else 0, stroke_fill=kontur); return im
    try:
        for ad, t, k in (('btn_green', 'Harika!', (20, 70, 30)), ('btn_blue', 'Tamam', (16, 50, 100)), ('btn_orange', 'Al  20', (100, 45, 8)), ('btn_pink', 'Vazgeç', (100, 16, 48))): im = ac(ad); koy(yazi(dokuz(im, 270, 100, tuple(kap(im))), t, 42, 'white', k))
        im = ac('ribbon'); koy(yazi(dokuz(im, 520, 120, (im.width * .27, 0, im.width * .27, 0)), 'Maceralar', 46, 'white', (15, 56, 120), (.5, .4))); im = ac('gk_parchment'); p = dokuz(im, 700, 190, (64, 64, 64, 64, .8)); yazi(p, 'Bu koyda bir şey parlıyor.', 34, (74, 42, 16), None, (.5, .40)); yazi(p, 'Birlikte bakalım mı?', 34, (74, 42, 16), None, (.5, .62)); koy(p)
        im = ac('gk_nameplate'); koy(yazi(dokuz(im, 230, 64, (48, 0, 48, 0)), 'Kıskaç', 32, 'white')); im = ac('card'); p = dokuz(im, 420, 300, tuple(kart(im)) + (.42,)); yazi(p, 'Günün yolu', 36, (92, 52, 18), None, (.5, .2)); yazi(p, 'Üç adımı tamamla', 26, (92, 52, 18), None, (.5, .5)); koy(p)
        for a, i in (('act_base', 'act_jump'), ('act_base', 'act_dive'), ('act_base', 'act_talk'), ('round', 'ui_bag'), ('round', 'ui_map'), ('round', 'ui_settings')): p = ac(a); p.thumbnail((190, 190), Image.LANCZOS); q = ic(i, int(p.height * .62)); p.alpha_composite(q, ((p.width - q.width) // 2, (p.height - q.height) // 2)); koy(p)
        p = Image.new('RGBA', (170, 170), (0, 0, 0, 0)); ImageDraw.Draw(p).ellipse((5, 5, 165, 165), fill=(214, 44, 48)); q = ac('close'); q.thumbnail((100, 100), Image.LANCZOS); p.alpha_composite(q, ((170 - q.width) // 2, (170 - q.height) // 2)); koy(p)
        g = np.asarray(dokuz(ac('gk_ribbon'), 200, 50, (52, 0, 52, 0)), np.float32)
        for c, t in (((74, 134, 255), 'Harita'), ((255, 100, 100), 'Çanta'), ((110, 205, 95), 'Zıpla')): q = g.copy(); q[..., :3] *= np.array(c) / 255; koy(yazi(Image.fromarray(q.astype(np.uint8), 'RGBA'), t, 28, 'white'))
        z = ac('gk_gem'); z.thumbnail((90, 90), Image.LANCZOS); koy(yazi(z, '3', 36, 'white'))
    except FileNotFoundError as e: print('eksik', e)
    S.crop((0, 0, gen, y + sat + 14)).save(out, quality=90)

def simge(src, out, adlar=None, gen=1800):
    fs = sorted(glob.glob(os.path.join(src, '*.png'))); fs = [f for f in fs if not adlar or os.path.basename(f)[:-4] in adlar]; hw, hh = 450, 150; kol = gen // hw; S = Image.new('RGB', (gen, (len(fs) + kol - 1) // kol * hh)); d = ImageDraw.Draw(S)
    for i, f in enumerate(fs):
        x0, y0 = (i % kol) * hw, (i // kol) * hh; im = Image.open(f).convert('RGBA')
        for j, (z, c) in enumerate(ZEMIN.items()): d.rectangle((x0 + [0, 140, 295][j], y0, x0 + hw, y0 + hh), fill=c)
        b = im.resize((128, 128), Image.LANCZOS); k = im.resize((48, 48), Image.LANCZOS)
        S.paste(b, (x0 + 6, y0 + 4), b); S.paste(b, (x0 + 148, y0 + 4), b); S.paste(b, (x0 + 300, y0 + 4), b)
        for xx in (x0 + 100, x0 + 246, x0 + 400): S.paste(k, (xx, y0 + 101), k)
        d.text((x0 + 4, y0 + 136), os.path.basename(f)[:-4], fill=(255, 255, 255))
    S.save(out, quality=90)

if __name__ == '__main__':
    k = sys.argv[1]; src = sys.argv[2] if len(sys.argv) > 2 else os.path.join(TMP, 'cikti', 'UI' if k == 'parca' else 'Icons'); out = sys.argv[3] if len(sys.argv) > 3 else os.path.join(TMP, k + '_denetim.jpg'); (parca if k == 'parca' else simge)(src, out, *([sys.argv[4].split(',')] if len(sys.argv) > 4 else [])); print(out)
