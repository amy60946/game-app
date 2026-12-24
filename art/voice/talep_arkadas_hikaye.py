"""Hikâyede arkadaşa göre değişen cümlelerin ses talebi (24 Aralık 2026):
python3 -I art/voice/talep_arkadas_hikaye.py art/voice/talep/ek_arkadas_hikaye_24aralik.json
Kahraman artık seçilen arkadaş: adı geçen ve StoryHero.Swaps ile değişen satırlar kayıtlı sesle eşleşmez, sessiz kalır.
Kahramanın sözleri Okti'nin sesiyle istenir: sahnenin adsız cümleleri de bugün o sesle okunuyor, sahne ortasında ses değişmesin.
Giriş filmi yoktur (resimlerinde Okti var)."""
import json, os, re, sys, types
K = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, K)
if "trnorm" not in sys.modules:
    try: import trnorm   # noqa: F401
    except ImportError: sys.modules["trnorm"] = types.SimpleNamespace(normalize=lambda t: t)
import talep_yardim as Y
import build_voice as B
AD = {"cit": "Çıt", "seki": "Seki", "tini": "Tını", "komur": "Kömür"}
KOD = open(os.path.join(K, "../../Assets/_Pofi/Scripts/Logic/Story/StoryHero.cs"), encoding="utf-8").read()
SWAP = re.findall(r'\("([^"]+)", "([^"]+)"\)', KOD[KOD.index("Swaps ="):KOD.index("};")])
SES = os.path.join(K, "../../Assets/_Pofi/Resources/Voice")
rows, metin = Y.ham(B); out = []; gor = set()
for r in rows:
    if not r["src"].startswith("story:") or "intro" in r["src"]: continue
    t = metin[r["key"]]
    for a, ad in AD.items():
        y = t
        for f, g in SWAP: y = y.replace(f, g)
        y = Y.adla(y, ad); k = B.key(y)
        if y == t or k in gor or os.path.exists(os.path.join(SES, "v_" + k + ".bytes")): continue
        gor.add(k); out.append({"key": k, "role": r["role"], "who": r["who"], "kalip": "hikaye", "tur": "ad" if ad in y else "soz", "src": r["src"] + ":" + a, "text": y})
json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(out), "satır", len(SWAP), "söz değişimi", sum(len(o["text"]) for o in out), "harf")
