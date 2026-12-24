"""Beş arkadaş için ses talebi (24 Aralık 2026): python3 -I art/voice/talep_arkadas.py art/voice/talep/ek_arkadaslar_24aralik.json
1) kendini tanıtma cümleleri, 2) içinde arkadaşın adı geçen ipucu/haber cümlelerinin dört yeni adla eşleri (oyunda Localization.Named),
3) arkadaşın kendi ağzından söylediği bakım sözleri (bugün hepsinde Okti'nin sesi). Hikâye satırları yoktur: kahraman Okti'dir."""
import json, os, re, sys, types
K = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, K)
if "trnorm" not in sys.modules:
    try: import trnorm   # noqa: F401
    except ImportError: sys.modules["trnorm"] = types.SimpleNamespace(normalize=lambda t: t)
import talep_yardim as Y
import build_voice as B
AD = {"cit": "Çıt", "seki": "Seki", "tini": "Tını", "komur": "Kömür"}
rows, metin = Y.ham(B); out = []; gor = set()

def ekle(t, r, kim, tur, src):
    k = B.key(t)
    if k in gor: return
    gor.add(k); out.append({"key": k, "role": r["role"], "who": kim, "kalip": "ipucu", "tur": tur, "src": src, "text": t})

for r in rows:
    t = metin[r["key"]]
    if r["src"].startswith("pets:") and r["who"] in AD: ekle(t, r, r["who"], "tanitma", r["src"])
for r in rows:
    if r["src"].startswith(("story:", "pets:")): continue
    t = metin[r["key"]]
    if Y.OKTI.search(t):
        for a, ad in AD.items(): ekle(Y.adla(t, ad), r, a if r["who"] == "okti" else r["who"], "ad", r["src"] + ":" + a)
kendi = [r for r in rows if r["who"] == "okti" and not r["src"].startswith(("story:", "pets:")) and not Y.OKTI.search(metin[r["key"]])]
json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(out), "satır:", {t: sum(o["tur"] == t for o in out) for t in ("tanitma", "ad")}, sum(len(o["text"]) for o in out), "harf; arkadaşın kendi sözü olup adı geçmeyen", len(kendi), "satır (× 4 ses, oyunda bugün Okti'nin sesiyle)")
