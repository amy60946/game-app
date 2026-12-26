"""Zorlama: python3 firtina.py <sn> <tohum>. Sayfalar arasında çok hızlı geçiş, yarım bırakılan oyunlar; her 25 sn'de bellek, kare hızı ve pembe parça sayımı."""
import random, re, sys, time
import cihaz as c
R = random.Random(int(sys.argv[2])); sure = float(sys.argv[1]); t0 = time.time(); pos = c.boy(); say = 0; olcu = 0
sayfa = [["open " + p] for p in "Home Map Tasks Shop Wardrobe Garden Album Settings Decorate Festival Lighthouse Mail Friend Map Map Home Shop".split()] \
    + [["minigame " + g] for g in "coconut swim dive dive_lake cave runner hike ski surf fishing sand".split()]
ara = [[x] for x in ("game start|game auto 1|game finish|maptoggle|moment chest|moment level|moment oyster|toy ball|toy bubble|toy hide|toy close|gather near|voyage card|pettap|"
       "dismiss|story|run start|run auto 1|wind 1|news|approve|gift|routine|garden sow|garden water|surprise 2|mood react|moment badge|moment place").split("|")]
while time.time() - t0 < sure:
    if not c.yolla(R.choice(sayfa) if R.random() < 0.6 else R.choice(ara)): print("!! OYUN YANIT VERMİYOR", round(time.time() - t0)); break
    say += 1; time.sleep(R.choice([0.05, 0.2, 0.5, 1.0, 2.0]))
    if time.time() - t0 > olcu: olcu += 25; c.yolla(["mem", "pink", "fps"])
c.yolla(["dismiss", "story", "open Map"]); time.sleep(6); c.yolla(["mem", "pink", "fps"]); time.sleep(2); y = c.oku(pos)[0]; ls = y.splitlines()
print("komut", say)
for l in ls:
    if "] mem doku" in l or "PofiSim] fps" in l or re.search(r"pembe|pink", l) and "> pink" not in l and "ok pink" not in l: print(l[:170])
for h in c.hatalar(y): print("HATA ×%d %s\n   önce: %s" % (ls.count(h), h[:200], [x for x in ls[max(0, ls.index(h) - 400):ls.index(h)] if x.startswith("[PofiSim] >")][-3:]))
