"""Oyun içi görevlerin "Git"i: her sayaç için okları açar, hedefin yanına götürür ve orada yapılacak iş var mı bakar (düğme "hud.jump" kalırsa yok demektir).

Kullanım: CIHAZ=... KLASOR=... python3 gorevler.py [sayaç…]. Yerleri kendisi açar (seviye + "showall 1"). Resimler KLASOR/gorev_<cihaz>/.
"""
import json, os, re, sys, time
import cihaz as c
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Pofi")
beklemede = set()      # GameHold: yeri "Yakında" olan sayaçlar
okti = {"pet_fed", "pet_washed", "pet_played"}        # hedef arkadaşın kendisi: el gösterir, ok yok
gezi = {"leaves_danced": [(19, 31), (23.4, 32.6), (28.2, 30), (33, 32.4), (37.4, 31)]}   # düğmesiz görev: yaprak öbeklerinin içinden yürünür
hepsi = [q["counter"] for q in json.load(open(os.path.join(KOK, "Resources", "Data", "daily_quests.json"), encoding="utf-8"))["quests"]]
out = os.path.join(c.K, "gorev_" + c.C); os.makedirs(out, exist_ok=True); kotu = 0
c.yolla(["open Home", "showall 1", "xp 14000"]); time.sleep(5); c.yolla(["dismiss", "tap Harika!", "dismiss"]); time.sleep(3); c.yolla(["tap Harika!"]); time.sleep(2)      # kilitli yerin görevi zaten verilmez: önce hepsi açılır
for s in sys.argv[1:] or [x for x in dict.fromkeys(hepsi) if x not in beklemede]:
    pos = c.boy(); c.yolla(["dismiss", "flow", "story", "open Map"]); time.sleep(1.5); c.yolla(["story", "questgo " + s]); time.sleep(2.5); c.resim(s + "_1", out)
    if s not in okti: c.yolla(["questgo var"]); time.sleep(2.8)
    for x, z in gezi.get(s, []): c.yolla(["walk %s %s" % (x, z)]); time.sleep(4)
    c.yolla(["questgo"]); time.sleep(0.6); c.resim(s + "_2", out); y = c.bekle(r"(?s)(ok questgo.*){%d}" % (2 if s in okti else 3), pos, 25)[0]
    d = [l for l in y.splitlines() if l.startswith("[PofiDebug] questgo ")]; son = d[-1][20:] if d else "yanıt yok"
    tamam = bool(d) and (re.search(r"sayaç [1-9]", son) or s in okti and "ipucu -" not in son or s not in okti and "yol yok" not in y and d and "hedef -" not in d[0] and not re.search(r"düğme (hud\.jump|-|)( |$)", son)); kotu += not tamam
    print("✓" if tamam else "✗", s, son[:200], c.hatalar(y)[:1] or "", flush=True)
print("sorunlu:", kotu)
