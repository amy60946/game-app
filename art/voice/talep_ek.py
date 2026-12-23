"""Kaydı olmayan bütün okunacak satırları talep dosyasına yazar (ses üretmez; ses ortamı ve trnorm gerekmez).
Kullanım (depo kökünden): python3 -I art/voice/talep_ek.py art/voice/talep/ek_<konu>_<gün>.json
Biçim öteki ek_*.json ile aynı; hikâye satırlarında ayrıca `sahne` (sahnenin özeti: okuyan duyguyu bilsin) ve `yas` (herkes | kucuk | 13)."""
import json, os, re, sys, types
K = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, K)
if "trnorm" not in sys.modules:
    try: import trnorm   # noqa: F401
    except ImportError: sys.modules["trnorm"] = types.SimpleNamespace(normalize=lambda t: t)
import build_voice as B

def ham():
    """anahtar -> ekrandaki metin (katalogdaki metin seslendirme yazımına çevrilmiş olabilir)"""
    m = {}; eski = B.key
    def key(t):
        k = eski(t); m[k] = t; return k
    B.key = key
    try: return B.catalog(), m
    finally: B.key = eski

rows, metin = ham()
hik = {s["id"]: s for s in json.load(open(os.path.join(B.DATA, "story.json"), encoding="utf-8"))["scenes"]}
var = {f[2:-6] for f in os.listdir(os.path.join(K, "../../Assets/_Pofi/Resources/Voice")) if f.startswith("v_") and f.endswith(".bytes")}
out = []
for r in rows:
    if r["key"] in var: continue
    d = {"key": r["key"], "role": r["role"], "who": r["who"], "kalip": "hikaye" if r["src"].startswith("story:") else "ipucu", "src": r["src"], "text": metin.get(r["key"], r["text"]), "tts": r["text"], "kaydi_var": False}
    if r["src"].startswith("story:"):
        _, sid, _, f = r["src"].split(":"); d["sahne"] = hik[sid]["summary"]; d["yas"] = {"text": "herkes", "a": "kucuk", "c": "13"}[f]
    out.append(d)
json.dump(out, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
from collections import Counter
print(len(rows), "satır,", len(out), "kayıtsız;", dict(Counter(d["who"] for d in out)), sum(len(d["text"]) for d in out), "harf")
