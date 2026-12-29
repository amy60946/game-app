"""Çizilen arayüz görsellerini oyuna yerleştirir (25 Aralık 2026). Kullanım: python kur.py <oyun.py çıktısı> <simge.py çıktısı> | python kur.py --pencere <pencere.py çıktısı>
Saydam kenar kırpılır, eski simgenin kapladığı boya oturtulur, ad değişmez. Boşluğu olan simgelerin delik maskesi yenilenir (art/scripts/icon_holes.py)."""
import os, sys
import numpy as np
from PIL import Image
K = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')); R = os.path.join(K, 'Assets/_Pofi/Resources'); PENCERE = sys.argv[1] == '--pencere'; TEK = sys.argv[1] == '--simge'; OYUN, SIMGE = sys.argv[2:3] * 2 if PENCERE or TEK else sys.argv[1:3]
def ac(y): return Image.open(y).convert('RGBA')
def kutu(im, e=10): return im.getchannel('A').point(lambda v: 255 if v > e else 0).getbbox()
def olcekle(im, w, h):                                                             # saydam kenar kararmasın: önce saydamlıkla çarp
    a = np.asarray(im, np.float32) / 255.; a[..., :3] = a[..., :3] ** 2.2 * a[..., 3:]; k = [np.asarray(Image.fromarray(a[..., i], 'F').resize((w, h), Image.LANCZOS)) for i in range(4)]; b = np.stack(k, -1); al = np.clip(b[..., 3:], 0, 1); b = np.where(al > 1e-3, np.clip(b[..., :3] / np.maximum(al, 1e-3), 0, 1) ** (1 / 2.2), 0); return Image.fromarray((np.concatenate([b, al], -1) * 255 + .5).astype(np.uint8), 'RGBA')
def simge(kaynak, hedef, boy=512, pay=.97):
    im = ac(kaynak); im = im.crop(kutu(im)); s = boy * pay / max(im.size); w, h = max(1, round(im.width * s)), max(1, round(im.height * s)); t = Image.new('RGBA', (boy, boy)); t.paste(olcekle(im, w, h), ((boy - w) // 2, (boy - h) // 2)); t.save(os.path.join(R, 'Icons', hedef + '.png'), optimize=True)
def parca(ad, kaynak=None, wh=None, kirp=False):
    im = ac(kaynak or os.path.join(OYUN, ad + '.png')); im = im.crop(kutu(im)) if kirp else im; im = olcekle(im, *wh) if wh else im; im.save(os.path.join(R, 'UI', ad + '.png'), optimize=True)
if __name__ == '__main__':
    if TEK:                                                                        # --simge <klasör> [ad…]: klasördeki her çizim aynı adlı simgenin yerine (oyunda olmayan ad atlanır)
        for y in sorted(os.listdir(OYUN)):
            if y.endswith('.png') and os.path.exists(os.path.join(R, 'Icons', y)) and (not sys.argv[3:] or y[:-4] in sys.argv[3:]): simge(os.path.join(OYUN, y), y[:-4])
        sys.exit()
    if PENCERE:                                                                    # eski parçanın boyu aynen kalır (9 dilim payları ona göre)
        for y in sorted(os.listdir(OYUN)):
            if y.endswith('.png'): parca(y[:-4], wh=Image.open(os.path.join(R, 'UI', y)).size, kirp=True)
        sys.exit()
    for a, b in dict(yildiz='ui_star', harita='ui_map', zarf='ui_mail', canta='ui_bag', gunestasi='ui_sunstone', inci='ui_coin', kalp='ui_heart', elma='food_apple', sabun='clean_soap', supurge_iri='ui_broom').items(): simge(os.path.join(SIMGE, a + '.png'), b)
    for a in 'act_jump act_dive act_surface act_swim act_play act_enter act_glide act_talk act_walk act_bell'.split(): simge(os.path.join(OYUN, a + '.png'), a)
    for a in 'act_base gk_disc gk_gem gk_face gk_capsule gk_glass gk_parchment'.split(): parca(a)
    parca('gk_stick', wh=(512, 512)); parca('gk_pebble', os.path.join(SIMGE, 'cakil.png'), (256, 256), True)
    for a in ('gk_bar', 'gk_bar_fill'): parca(a, kirp=True)
    parca('star_big', os.path.join(SIMGE, 'yildiz.png'), (512, 491), True)
    parca('gk_sign', os.path.join(OYUN, 'tabela_ad.png'), kirp=True); print('tamam')
