"""Hikâyenin 25 ana sahnesini sırayla oynatır: python3 filmler.py [sahne …]. Her sahneden iki üç resim, bitişi ve hataları."""
import os, re, sys, time
import cihaz as c
out = os.path.join(c.K, "film_" + c.C); os.makedirs(out, exist_ok=True); kok = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../..")
sahneler = sys.argv[1:] or re.findall(r"^# (ch\d_\w+)", open(kok + "/Assets/_Pofi/Resources/Data/film.txt", encoding="utf-8").read(), re.M)
for s in sahneler:
    c.yolla(["dismiss", "story", "tap Daha sonra"]); time.sleep(2.5); pos = c.boy(); t0 = time.time(); c.yolla("story film " + s); y = ""; n = 0
    while time.time() - t0 < 110:
        time.sleep(0.7); y = c.oku(pos)[0]
        if n < 3 and time.time() - t0 > (6, 13, 20)[n]: c.resim(f"{s}_{n}", out); n += 1
        if "film bitti " + s in y or "film kurulamadı" in y: break
    h = c.hatalar(y); print("✓" if "film bitti " + s in y and not h else "✗", s, round(time.time() - t0), "sn", "KURULAMADI" if "kurulamadı" in y else "", h[:2], flush=True); time.sleep(1.5)
