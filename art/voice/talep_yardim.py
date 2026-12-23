"""talep betiklerinin ortak parçaları"""
import re
OKTI = re.compile(r"Okti(?:'(nin|ye|yi))?(?![A-Za-zçğıöşüÇĞİÖŞÜ'])")

def ham(B):
    """katalog + anahtar -> ekrandaki metin (katalogdaki metin seslendirme yazımına çevrilmiş olabilir)"""
    m = {}; eski = B.key
    def key(t):
        k = eski(t); m[k] = t; return k
    B.key = key
    try: return B.catalog(), m
    finally: B.key = eski

def adla(t, ad):
    """Logic/Core/TurkishSuffix ile aynı ekler"""
    son = [c for c in ad.lower().replace("i̇", "i") if c in "aeıioöuü"][-1]; unlu = ad[-1].lower() in "aeıioöuü"
    dar = {"a": "ı", "ı": "ı", "e": "i", "i": "i", "o": "u", "u": "u", "ö": "ü", "ü": "ü"}[son]; gen = "a" if son in "aıou" else "e"
    ek = {None: "", "nin": "'" + ("n" if unlu else "") + dar + "n", "ye": "'" + ("y" if unlu else "") + gen, "yi": "'" + ("y" if unlu else "") + dar}
    return OKTI.sub(lambda m: ad + ek[m.group(1)], t)
