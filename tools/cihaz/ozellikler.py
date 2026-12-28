"""Oyunun özellik listesi: her satır bir kez çalıştırılır, sonucu kayıttan ya da günlükten okunur, OK / OLMADI yazılır.

CIHAZ=<udid | emulator-5570> KLASOR=<çıktı> python3 ozellikler.py <kod> [grup…]      Çıktı: KLASOR/ozellik_<cihaz>.jsonl + ekran resmi KLASOR/ozellik_<cihaz>/<no>.jpg
Beklenen: "+anahtar" kayıtta artar · "~anahtar" kayıtta değişir (yolun başı yeter) · "/ifade/" günlükte görünür · "@Sayfa" o sayfa açılır · "=eşya" giyili ya da evde. Hepsi tutmalı, günlükte hata olmamalı.
"""
import json, os, re, sys, time
import cihaz as c, dugmeler as d

KOD = sys.argv[1] if len(sys.argv) > 1 else "B2B2B2"
ADA = ["tap Harika", "dismiss", "story", "open Home", 1, "open Map", 3.5, "dismiss", "story"]
S = lambda ad: "Counters.Totals." + ad

VERI = lambda ad: json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Pofi", "Resources", "Data", ad), encoding="utf-8"))

def satirlar():
    r = []
    def e(grup, ad, komut, *bekle): r.append((grup, ad, komut, bekle))
    # --- bakım ve oyun
    e("bakim", "Okti'ye dokun: tepki", ADA + ["pettap", 1.5], "/pettap \\S+/")
    e("bakim", "Top oyunu", ADA + ["toy ball", 5] + ["toy act", 2.2] * 16 + [4], "+" + S("pet_played"))
    e("bakim", "Baloncuk oyunu", ADA + ["toy bubble", 3] + ["toy act", 1.6] * 10 + [4], "/toy /")
    e("bakim", "Saklambaç", ADA + ["toy hide", 4] + ["toy act", 3] * 5 + [4], "/toy /")
    e("bakim", "Evi topla", ["dismiss", "open Home", 2, "tidy", 2] + ["tidy step", 1.4] * 10 + [3], "+" + S("home_tidied"))
    # --- sahne emniyeti: bilerek kırılan sahne adayı kilitlemez (hemen, kurulurken, konuşma başladıktan sonra)
    for n in (1, 25, 90): e("emniyet", f"Film {n}. adımda kırılır", ADA + [f"break {n}", "story film ch3_sheep", 6, "story", 1.5, "break state"], "/kilit sahne False düğmeler True film False perde 0/")
    e("emniyet", "Büyüme sahnesi kırılır", ADA + ["break 20", "grow genc", 4, "break state"], "/kilit sahne False düğmeler True film False perde 0/")
    # --- ada işleri
    for ad, m in (("Kütük, çalı ya da taş topla", "gathered"),): e("ada", ad, ["guide hut", 2] + ADA + (["gather near", 13] + ["gather", 1.6] * 7) * 3, "+" + S(m))
    e("ada", "Hindistan cevizi al", ADA + ["gather nut", 1.2, "gather near", 4, "gather", 2], "+" + S("coconut_picked"))
    e("ada", "Kulübe yap", ["guide hut", 5, "dismiss", "story", "gather give", 0.5, "gather site", 20, "gather", 8], "~Gather.HutBuilt")
    e("ada", "Posta kutusu", ADA + ["mailbox tap", 5], "@Mail")
    for i in range(11): e("ada", f"Sürpriz {i + 1}", ADA + [f"surprise {i}", 2.5, "gather", 3], "/surprise \\S+/")
    for h in ("sand", "leaves 0", "bell ring", "rain"): e("ada", "Harika: " + h, ADA + ["wonder " + h, 5], "/wonder (?!yürüyen)\\S+/")
    for h in ("dolphin", "whale", "turtle", "fish"): e("ada", "Deniz dostu: " + h, ADA + ["sealife " + h, 5], "/sealife \\S+/")
    for h in ("tortoise", "gull"): e("ada", "Hayvan: " + h, ADA + ["fauna " + h, 4], "/fauna \\S+/")
    e("ada", "Rüzgârda süzülme", ADA + ["wind 0", 4, "wind state"], "/wind \\S+/")
    e("ada", "Keşif teknesi: kart", ADA + ["voyage tp", 1.5, "voyage card", 2], "/voyage .*yer=/")
    # --- anlar
    for m in ("chest", "oyster", "path 1", "level", "place", "badge", "grow"): e("an", "Kutlama: " + m, ADA + ["moment " + m, 6], "/ok moment/")
    for g in ("genc", "yetiskin"): e("an", "Büyüme: " + g, ADA + ["grow " + g, 8], "/ok grow/")
    # --- ebeveynle eşitleme
    e("esitleme", "Rutin gelir", ["open Tasks", 2, "routine", 3], "~Tasks")
    e("esitleme", "Hediye gelir", ADA + ["gift", 4], "/ok gift/")
    e("esitleme", "İnci eşitlenir", ADA + ["coins 30", 3], "~Wallet")
    e("esitleme", "Güneş Taşı eşitlenir", ADA + ["stones 2", 3], "~SunStones")
    e("esitleme", "Mavi yeni macera haberi", ADA + ["news", 6], "/ok news/")
    # --- bahçe
    e("bahce", "Tohum ek", ["xp 2500", 3, "tap Harika", "dismiss", "open Garden", 2.5, "garden seeds", 0.6, "garden sow", 2], "~Garden")
    e("bahce", "Sula", ["garden water", 3], "~Garden")
    e("bahce", "Büyür", ["garden grow", 2], "~Garden")
    e("bahce", "Yağmur", ["garden rain", 4], "/garden \\S+/")
    # --- arkadaş
    for p in ("pet_14", "pet_15", "pet_16", "pet_17"): e("arkadas", "Karşılama " + p, ADA + ["friend arrive " + p, 9], "/FRIEND approved/")
    e("arkadas", "Maceralarla gelir", ADA + ["friend add 3", 6, "friend state"], "~Friends")
    # --- ses
    e("ses", "Müzik ve ses motoru", ADA + ["audio", 0.5], "/audio \\S+/")
    e("ses", "Arama gelince kesilir, sonra döner", ["audio cut", 2, "audio rebuild", 2, "audio"], "/audio \\S+/")
    e("ses", "Sesli okuma kapat / aç", ["voice off", 0.5, "voice on", 0.5], "/voice .*hoparlör/")
    # --- mevsimler
    for m in ("autumn", "winter", "spring", "summer", "holiday", "auto"): e("gorunum", "Mevsim: " + m, ["season " + m] + ADA + [1], "@Map")
    for m in (0, 1, 2): e("gorunum", f"Görüntü kademesi {m}", ADA + [f"nature level {m}", 2], f"/kademe {m}/")
    # --- sesli okuma, yazı boyu, az hareket (erişilebilirlik) düğme turunda Ayarlar'da; burada veriden gelen uzun listeler
    esya = VERI("items.json")["items"]; bolge = VERI("regions.json")["regions"]; hikaye = VERI("story.json")
    for i in esya:
        if i["category"] in ("clothes", "accessory"): e("esya", "Giy: " + i["id"], ["wear " + i["id"], 1.3, "dismiss"], "=" + i["id"])
        if i["category"] in ("home", "decor"): e("esya", "Eve koy: " + i["id"], ["place " + i["id"], 1.2, "dismiss"], "=" + i["id"])
    for b in bolge: e("bolge", b["id"], ADA + ["region " + b["id"], 4.5], "/ok region/")
    for h in hikaye["scenes"]: e("hikaye", h["id"], ADA[-3:] + ["story scene " + h["id"], 5], "/ok story/")
    return r

KAT = float(os.environ.get("KAT", 1)); YALNIZ = {int(x) for x in os.environ.get("YALNIZ", "").split(",") if x}   # KAT: bekleme çarpanı (aygıt yavaşsa) · YALNIZ: satır numaraları

def calistir(komut):
    for k in komut:
        if isinstance(k, (int, float)): time.sleep(k * KAT)
        elif not c.yolla([k]): return False
        else: time.sleep(0.15)
    return True

def uyar(b, k0, k1, sayfa, y):
    if b[0] == "=": return any(b[1:] in str(v) for k, v in k1.items() if k.startswith(("Inventory.Equipped", "Home")))
    if b[0] == "@": return sayfa == b[1:]
    if b[0] == "/": return re.search(b[1:-1], y) is not None
    if b[0] == "+": return (k1.get(b[1:]) or 0) > (k0.get(b[1:]) or 0)
    return any(k0.get(k) != k1.get(k) for k in set(k0) | set(k1) if k.startswith(b[1:]))

if __name__ == "__main__":
    out = os.path.join(c.K, "ozellik_" + c.C); os.makedirs(out, exist_ok=True); iyi = kotu = 0
    with open(out + ".jsonl", "a", encoding="utf-8") as f:
        for no, (grup, ad, komut, bekle) in enumerate(satirlar()):
            if len(sys.argv) > 2 and grup not in sys.argv[2:]: continue
            if YALNIZ and no not in YALNIZ: continue
            s, k0 = d.kayit()
            if s in ("?", "Login"): c.yolla(["login " + KOD]); time.sleep(5); s, k0 = d.kayit()
            pos = c.boy(); canli = calistir(komut); c.resim(f"{no:03d}", out); s1, k1 = d.kayit(); y = c.oku(pos)[0]; h = [x for x in c.hatalar(y) if "bilerek" not in x and not re.search(r"Safe(Film|Scene)>b__", x)]; eksik = [b for b in bekle if not uyar(b, k0, k1, s1, y)]
            ok = canli and not eksik and not h; iyi += ok; kotu += not ok
            f.write(json.dumps({"no": no, "grup": grup, "ad": ad, "ok": ok, "eksik": eksik, "hata": h[:3], "sayfa": s1, "not": [l[12:150] for l in y.splitlines() if l.startswith("[PofiDebug]") and " ok " not in l][-2:]}, ensure_ascii=False) + "\n"); f.flush()
            if not ok: print(f"OLMADI {no} {grup} · {ad} · eksik {eksik} · hata {h[:2]}", flush=True)
            if not canli: print("OYUN YANIT VERMİYOR, yeniden açılıyor", flush=True); acildi = c.ac(); time.sleep(4)
            if not canli and not acildi: print(f"CİHAZ YANIT VERMİYOR: {no}. satırda durdu (cihazı yeniden aç, YALNIZ={no},… ile sürdür)", flush=True); break
    print("OK", iyi, "OLMADI", kotu)
