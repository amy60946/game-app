"""Simgesi oyundaki modelin kendisi olanlar: ev eşyası, süs, giysi, deniz canlısı (26 Aralık 2026). bl.sh arayuz/modeller.py <çıktı> [ad…]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim2 import *
from menu import modelden, KOK
R = f'{KOK}/Assets/_Pofi/Resources'
DENIZ = dict(sea_dolphin=('sf_dolphin', 38, .22), sea_fish=('sf_fish', 70, .10), sea_fish_b=('sf_fish_b', 70, .10), sea_jelly=('sf_jelly', 20, .05), sea_ray=('sf_ray', 30, .75), sea_seahorse=('sf_seahorse', 70, .05), sea_turtle=('sf_turtle', 35, .45), sea_whale=('sf_whale', 34, .20))
AYAR = dict(home_rug=(0, .9), home_bed=(30, .40), decor_sandcastle=(20, .40))
EN = {k: (lambda v=v: modelden(v[0], v[1], v[2])) for k, v in DENIZ.items()}
for i in sorted(os.listdir(f'{R}/Items')):
    if os.path.exists(f'{R}/Items/{i}/{i}.fbx') and os.path.exists(f'{R}/Icons/{i}.png'): EN[i] = (lambda i=i, a=AYAR.get(i, (25, .20)): modelden(i, a[0], a[1], 'Items'))
if __name__ == '__main__': cal(EN)
