"""Oyun modellerini Resources/Pets altına kurar: python3 -I art/arkadas/kur.py <oyun.py çıktı kökü>. Eski dosyalar (giysi kabuğu _wear dışında) silinir."""
import glob, os, shutil, sys
KIMLIK = {'pet_13_yavru': 'kisa', 'pet_13_genc': 'uzun', 'pet_14': 'cit', 'pet_15': 'seki', 'pet_16': 'tini', 'pet_17': 'komur'}
kok = sys.argv[1]; P = 'Assets/_Pofi/Resources/Pets'
for ad, k in KIMLIK.items():
    d = f'{P}/{ad}'; os.makedirs(d, exist_ok=True)
    for f in glob.glob(f'{d}/*'):
        if not f.endswith(('_wear.fbx',)): os.remove(f)
    n = 0
    for f in glob.glob(f'{kok}/{k}/{k}*'): shutil.copyfile(f, f'{d}/{ad}{os.path.basename(f)[len(k):]}'); n += 1
    print(ad, n, 'dosya', round(sum(os.path.getsize(f) for f in glob.glob(f'{d}/*')) / 1e6, 1), 'MB')
shutil.rmtree(f'{P}/pet_13_yetiskin', ignore_errors=True)      # yetişkin Okti uzun modeli kullanır (RealAssets.StageModel)
