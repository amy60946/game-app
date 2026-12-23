"""Marketing teslimini EKLEMELİ alır (15 Aralık 2026): ustalar (scratchpad voice_game) olmayan kapta build_voice.py --write-only
eldeki bütün onaylı kayıtları siler; bu betik yalnız teslimdeki satırları yazar, ötekilere dokunmaz, katalogda artık olmayanı siler.
Kullanım: python3 -I art/voice/import_add.py <teslim_klasörü> [--dry]   (trnorm gerekmez; sonra manifest tts alanını denetle)"""
# Katalogda artık olmayan eski kayıtlar (metni değişmiş) build_voice.py'deki gibi silinir.
import json, os, subprocess, sys, tempfile
GA = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); sys.path.insert(0, GA + "/art/voice")
src = sys.argv[1]; dry = "--dry" in sys.argv
sys.argv = [sys.argv[0], tempfile.mkdtemp()]
import build_voice as B
cat = {l["key"]: l for l in B.catalog()}
man = json.load(open(B.MANIFEST, encoding="utf-8"))
old = {l["key"]: l for l in man["lines"] if "sec" in l}
got = json.load(open(os.path.join(src, "teslim.json"), encoding="utf-8"))
print("teslim", len(got), "| katalog", len(cat), "| eldeki kayıt", len(old))
stale = [k for k in old if k not in cat]; print("katalogda olmayan eski kayıt:", [(k, old[k]["text"][:40]) for k in stale])
new = {}
for g in got:
    k = g["key"]; l = cat.get(k)
    if l is None: print("KATALOGDA YOK", k); continue
    if k in old: print("ZATEN VAR (üzerine yazılır)", k)
    if g.get("role") and g["role"] != l["role"]: print("ROL FARKLI", k, g["role"], l["role"])
    new[k] = g
if dry: sys.exit()
g_ses = lambda g: g.get("ses") or "marketing"   # hangi teslimden geldi (film: 23 Aralık 2026 VoxCPM2)
tmp = tempfile.mkdtemp()
lines = []
for k, l in cat.items():
    if k in new:
        m = os.path.join(tmp, k + ".mp3")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", os.path.join(src, new[k]["file"]), "-ac", "1", "-ar", "44100", "-b:a", "128k", m], check=True)
        l["sec"] = round(B.encode(m, os.path.join(B.DST, f"v_{k}.bytes"), l.get("who")), 2)
        l.update(seed=g_ses(new[k]), cer=float(new[k].get("cer") or 0.0))
        l.setdefault("tts", new[k].get("tts") or l["text"])
    elif k in old:
        l = old[k]   # onaylı kayıt aynen (tts dahil)
    lines.append(l)
keep = {f"v_{l['key']}.bytes" for l in lines if "sec" in l}
for f in os.listdir(B.DST):
    if f.startswith("v_") and f.endswith(".bytes") and f not in keep:
        os.remove(os.path.join(B.DST, f)); print("silindi", f)
missing = [f for f in keep if not os.path.exists(os.path.join(B.DST, f))]
assert not missing, missing
with open(os.path.join(B.DST, "index.txt"), "w", encoding="utf-8") as f:
    for l in lines:
        if "sec" in l: f.write(f"{l['key']}\t{l['role']}\t{l['text']}\n")
man["lines"] = lines
json.dump(man, open(B.MANIFEST, "w"), ensure_ascii=False, indent=1)
print(f"bitti: {len(keep)}/{len(lines)} satır, {sum(l.get('sec',0) for l in lines)/60:.1f} dk")
