"""Oyunları otomatik oyuncuyla baştan sona oynatır: python3 tur.py <senaryo.txt> [ad …]   (CIHAZ, KLASOR: cihaz.py)
Senaryo satırı: ad | komut ; komut … | bekleme(sn) | bitiş ifadesi (düzenli ifade) | en uzun(sn). ✗: bitmedi ya da günlükte hata var."""
import os, re, sys, time
import cihaz as c
out = os.path.join(c.K, "tur_" + c.C); os.makedirs(out, exist_ok=True); c.hazirla()
if c.ekran() in ("Login", "PetSelect", "?"): sys.exit("✗ oyun giriş ekranında, tur yapılmadı")
pos = c.boy()
for satir in open(sys.argv[1], encoding="utf-8"):
    if not satir.strip() or satir.startswith("#"): continue
    ad, cmd, bek, bitis, uzun = [x.strip() for x in satir.split("|")]
    if len(sys.argv) > 2 and ad not in sys.argv[2:]: continue
    t0 = time.time(); hepsi = ""; son = ""; bitti = False; orta = False
    for k in cmd.split(";"):
        k = k.strip(); m = re.match(r"wait ([\d.]+)", k); g = re.match(r"shot (\S+)", k)
        if m: time.sleep(float(m[1]))
        elif g: c.resim(ad + "_" + g[1], out)
        elif not c.yolla(k): print("  !! OYUN YANIT VERMİYOR", ad, flush=True); break
        else: time.sleep(0.25)
    while time.time() - t0 < float(uzun):
        time.sleep(float(bek))
        if bitis and not c.yolla("game state" if "run state" not in cmd else "run state"): break
        time.sleep(0.5); y, pos = c.oku(pos); hepsi += y
        for l in y.splitlines():
            if re.match(r"\[PofiDebug\] (game|run|\[run|koşu)", l) or l.startswith("[run]"): son = l
        if not orta: orta = True; c.resim(ad + "_orta", out)
        if not bitis or re.search(bitis, son): bitti = True; break
    time.sleep(3.0); c.resim(ad + "_son", out); y, pos = c.oku(pos); hepsi += y; hata = c.hatalar(hepsi)
    print(f"{'✓' if bitti and not hata else '✗'} {ad:10s} {time.time()-t0:5.0f} sn | {son[:150]}", flush=True)
    for h in hata[:4]: print("     HATA", h[:240], flush=True)
