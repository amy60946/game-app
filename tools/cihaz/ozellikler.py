"""Oyunun özellik listesi: her satır bir kez çalıştırılır, sonucu kayıttan ya da günlükten okunur, OK / OLMADI yazılır.

CIHAZ=<udid | emulator-5570> KLASOR=<çıktı> python3 ozellikler.py <kod> [grup…]      Çıktı: KLASOR/ozellik_<cihaz>.jsonl + ekran resmi KLASOR/ozellik_<cihaz>/<no>.jpg
Beklenen: "+anahtar" kayıtta artar · "~anahtar" kayıtta değişir (yolun başı yeter) · "!anahtar" sonunda doğru olur · "/ifade/" günlükte görünür · "^" komuttan sonra ekranda başka bir şey var ("acik" satırları) · "@Sayfa" o sayfa açılır · "=eşya" giyili ya da evde. Hepsi tutmalı, günlükte hata olmamalı.
Temiz kurulumla çalıştır: eski kayıtta kulübe, sürprizler ve arkadaşlar zaten tamamdır. Komutun kabul edilmesi ("ok …") kanıt sayılmaz: 28 Aralık 2026'da başlamayan baloncuk ve saklambaç bu yüzden geçti sayılmıştı.
"""
import json, os, re, sys, time
import cihaz as c, dugmeler as d

KOD = sys.argv[1] if len(sys.argv) > 1 else "B2B2B2"
ADA = ["tap Harika!", "dismiss", "story", "open Home", 1, "open Map", 3.5, "dismiss", "story"]
S = lambda ad: "Counters.Totals." + ad
GOR = lambda k, sn=1.5, son=4: ["acik", k, sn, "acik", son]                         # önce / sonra: ekranda ne açıldı
ILERI = lambda sn: f"parmak 0.25 0.35 0.25 0.65 {sn}"                               # yürütme yerinden ileri it
SAHNE = r"/kilit sahne True[\s\S]*kilit sahne False/"                                # sahne başladı ve adayı geri verdi
# "Oyna": iki sayılan oyun arasında 20 sn soluklanma var; oyun bitene kadar oynanır ("başlamadı" = oturum kapandı)
OYUN = lambda ad, sn, en: ADA + ["tp 0 -19 180", 21, "toy " + ad, 4, "acik", ("kadar", "toy act", sn, en, "toy başlamadı"), 3]

VERI = lambda ad: json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Pofi", "Resources", "Data", ad), encoding="utf-8"))

def satirlar():
    r = []
    def e(grup, ad, komut, *bekle): r.append((grup, ad, komut, bekle))
    # --- bakım ve oyun
    e("bakim", "Okti'ye dokun: tepki", ADA + ["pettap", 1.5], "/pettap \\S+/")
    e("bakim", "Top oyunu", OYUN("ball", 2.4, 45), "/oyun=Ball/", "+" + S("pet_played"))
    e("bakim", "Baloncuk oyunu", OYUN("bubble", 2.6, 24), "/oyun=Bubble/", "+" + S("pet_played"))
    e("bakim", "Saklambaç", OYUN("hide", 3.2, 14), "/oyun=Hide/", "+" + S("pet_played"))
    e("bakim", "Evi topla", ["dismiss", "open Home", 2, "tidy", 2] + ["tidy step", 1.4] * 10 + [3], "+" + S("home_tidied"))
    # --- sahne emniyeti: bilerek kırılan sahne adayı kilitlemez (hemen, kurulurken, konuşma başladıktan sonra)
    for n in (1, 25, 90): e("emniyet", f"Film {n}. adımda kırılır", ADA + [f"break {n}", "story film ch3_sheep", 6, "story", 1.5, "break state"], "/kilit sahne False düğmeler True film False perde 0/")
    e("emniyet", "Büyüme sahnesi kırılır", ADA + ["break 20", "grow genc", 4, "break state"], "/kilit sahne False düğmeler True film False perde 0/")
    # --- ada işleri
    # rehber: yerden toplanan ikinci ceviz ve son malzeme adımı ÖDÜLLÜ bitirir (29 Aralık 2026: toplama kaydı adımı ödülsüz geçiyordu)
    e("ada", "Rehber: ikinci cevizle adım ödüllü biter", ["guide coconut", 5] + ADA + ["gather nut", 1.2, "gather near", 4, "gather", 3] * 3, "+" + S("coconuts_ready"), "+Xp.TotalXp", "+" + S("coconut_picked"))
    e("ada", "Rehber: son malzemeyle adım ödüllü biter", ["guide gather", 5] + ADA + ["gather eksik", 1, "gather near", 8] + ["gather", 1.6] * 7 + [3], "+" + S("hut_ready"), "+Xp.TotalXp", "+" + S("gathered"))
    for ad, m in (("Kütük, çalı ya da taş topla", "gathered"),): e("ada", ad, ["guide hut", 2] + ADA + (["gather near", 13] + ["gather", 1.6] * 7) * 3, "+" + S(m))
    e("ada", "Hindistan cevizi al", ADA + ["gather nut", 1.2, "gather near", 4, "gather", 2], "+" + S("coconut_picked"))
    e("ada", "Kulübe yap", ["guide hut", 5, "dismiss", "story", "gather give", 0.5, "gather site", 20, "gather", 8], "!Gather.HutBuilt")
    e("ada", "Posta kutusu", ADA + ["mailbox tap", 5], "@Mail")
    # bugün adada olmayan sürpriz oyuncunun yakınına konur: her satır aynı açık yerden başlar (yoksa göle ya da kayanın üstüne düşer)
    for i in range(11): e("ada", f"Sürpriz {i + 1}", ADA + ["tp 0 -19 180", 1, f"surprise {i}", 2, ILERI(0.9), 1.6, "gather", 3, "gather", 3], "+" + S("surprise_found"), "/parmak. bitti ada/")
    for h in ("sand", "leaves 0", "bell ring", "rain"): e("ada", "Harika: " + h, ADA + ["wonder " + h, 5], "/wonder (?!yürüyen)\\S+/")
    for h in ("dolphin", "whale", "turtle", "fish"): e("ada", "Deniz dostu: " + h, ADA + ["voyage tp", 2, "sealife " + h, 5], "/sealife tamam/")
    for h in ("tortoise", "gull"): e("ada", "Hayvan: " + h, ADA + ["fauna " + h, 4], "/fauna \\S+/")
    e("ada", "Rüzgârda süzülme", ADA + ["wind 0", 2, ILERI(4)] + [0.5, "wind state"] * 9, "/süzülme=True/")
    e("ada", "Keşif teknesi: kart", ADA + ["voyage tp", 2] + GOR("voyage card"), "/pencere=.*Tekne/")
    # --- anlar
    for m, ne in (("chest", "ChestMoment"), ("oyster", "OysterMoment"), ("path 1", "DayPath"), ("level", "LevelUp"), ("place", r"kutlama=\["), ("badge", r"kutlama=\["), ("grow", "GrowUp")): e("an", "Kutlama: " + m, ADA + GOR("moment " + m, 1.2, 6), "/" + ne + "/")
    for g in ("genc", "yetiskin"): e("an", "Büyüme: " + g, ADA + ["grow " + g, 1.5, "break state", 9, "acik", "tap Harika!", 3, "break state"], SAHNE, "/GrowUp/")
    # --- ebeveynle eşitleme
    e("esitleme", "Rutin gelir", ["open Tasks", 2, "routine", 3], "~Tasks")
    e("esitleme", "Hediye gelir", ADA + ["gift", 4, "mailbox tap", 4], "~Gifts", "@Mail")
    e("esitleme", "İnci eşitlenir", ADA + ["coins 30", 3], "~Wallet")
    e("esitleme", "Güneş Taşı eşitlenir", ADA + ["stones 2", 3], "~SunStones")
    e("esitleme", "Mavi yeni macera haberi", ADA + GOR("news", 2, 4), "/haber=.*macera/")
    # --- bahçe
    e("bahce", "Tohum ek", ["xp 2500", 3, "tap Harika!", "dismiss", "open Garden", 2.5, "garden seeds", 0.6, "garden sow", 2], "~Garden")
    e("bahce", "Sula", ["garden water", 3], "~Garden")
    e("bahce", "Büyür", ["garden grow", 2], "~Garden")
    e("bahce", "Yağmur", ["garden rain", 4], "/garden \\S+/")
    # --- arkadaş
    for p in ("pet_14", "pet_15", "pet_16", "pet_17"): e("arkadas", "Karşılama " + p, ADA + ["friend arrive " + p, 1.5, "break state", 10, "tap Daha sonra", 3, "break state"], SAHNE)
    e("arkadas", "Maceralarla gelir", ADA + ["friend reset", 1, "friend add 3", 6, "friend state"], r"/met=pet_\d+,pet_\d+ /")
    # --- ses
    e("ses", "Müzik ve ses motoru", ADA + ["audio", 0.5], "/çalıyor=True/")
    e("ses", "Arama gelince kesilir, sonra döner", ["audio cut", 2, "audio rebuild", 3, "audio"], "/ses motoru yeniden kuruldu/", r"/konum=[1-9][\s\S]*$/", "/çalıyor=True/")
    e("ses", "Sesli okuma kapat / aç", ["voice off", 0.5, "voice on", 0.5], "/voice .*hoparlör/")
    # --- mevsimler
    for m in ("autumn", "winter", "spring", "summer", "holiday", "auto"): e("gorunum", "Mevsim: " + m, ["season " + m] + ADA + ["acik", 1], {"autumn": r"/mevsim=(?!0\.00)/", "winter": r"/mevsim=0\.00.(?!0\.00)/", "holiday": "/ışık=True/", "auto": "/mevsim=/"}.get(m, r"/mevsim=0\.00.0\.00/"), "@Map")
    for m in (0, 1, 2): e("gorunum", f"Görüntü kademesi {m}", ADA + [f"nature level {m}", 2], f"/kademe {m}/")
    # --- sesli okuma, yazı boyu, az hareket (erişilebilirlik) düğme turunda Ayarlar'da; burada veriden gelen uzun listeler
    esya = VERI("items.json")["items"]; bolge = VERI("regions.json")["regions"]; hikaye = VERI("story.json")
    for i in esya:
        if i["category"] in ("clothes", "accessory"): e("esya", "Giy: " + i["id"], ["wear " + i["id"], 1.3, "dismiss"], "=" + i["id"])
        if i["category"] in ("home", "decor"): e("esya", "Eve koy: " + i["id"], ["place " + i["id"], 1.2, "dismiss"], "=" + i["id"])
    # --- sisli yerler: sıradaki yere taş konur, son taşta sis kalkar (sonra o bölgeye girilir)
    e("tas", "Taşlar hazır", ADA + ["stones 30", 3], "~SunStones")
    for s in VERI("sun_spots.json")["spots"]: e("tas", "Taşı koy: " + s["id"], ADA + ["gather stone", 2] + ["gather", 2.4] * s["cost"] + [9, "break state"], "/taş yeri spot_/", "~SunStones.Placed", "/kilit sahne False/")
    e("tas", "Bütün seviyeler", ["open Home", "xp 14000", 3, "open Map", 4] + ["tap Harika!", 3] * 4, "~Xp")
    for b in bolge: e("bolge", b["id"], ADA + GOR("region " + b["id"], 4.5, 0.5), "^")
    # ilkinde adaya dönülür: 29 Aralık 2026'da 62 sahne Fener Nöbeti kartının üstünde oynamıştı
    for n, h in enumerate(hikaye["scenes"]): e("hikaye", h["id"], (ADA if n == 0 else ADA[-3:]) + ["story scene " + h["id"], 2.5, "acik", 2.5], "/hikâye=True/")
    # --- 29 Aralık 2026: "tap" düğmeyi doğrudan çağırır, dokunuşu duymayan düğmeyi göstermez; bunlar olay sisteminden geçer
    e("arayuz", "Güneş Taşı sayacına dokun: ödüller", ADA + ["press Pill ui_sunstone", 3, "acik"], "@Shop")
    e("arayuz", "Giriş filmi Defter'den yeniden izlenir ve kapanır", ADA + ["open Album", 2, "tap Hikâye", 1.2, "tap intro/Oku", 5, "acik", "tap Atla »", 3, "acik"], r"/\[açık\] Album[^\n]*Film[\s\S]*\[açık\] Album(?![^\n]*Film)/")
    return r

KAT = float(os.environ.get("KAT", 1)); YALNIZ = {int(x) for x in os.environ.get("YALNIZ", "").split(",") if x}   # KAT: bekleme çarpanı (aygıt yavaşsa) · YALNIZ: satır numaraları

KART = {"GrowUp", "LevelUp", "ChestMoment", "DayPath", "StoneReveal", "TidySession"}

def calistir(komut):
    for k in komut:
        if isinstance(k, (int, float)): time.sleep(k * KAT)
        elif isinstance(k, tuple):                                   # ("kadar", komut, bekleme, en çok, ifade): günlükte ifade görünene kadar yinele
            for _ in range(k[3]):
                p = c.boy()
                if not c.yolla([k[1]]): return False
                time.sleep(k[2] * KAT)
                if k[4] in c.oku(p)[0]: break
        elif not c.yolla([k]): return False
        else: time.sleep(0.15)
    return True

def uyar(b, k0, k1, sayfa, y):
    if b[0] == "=": return any(b[1:] in str(v) for k, v in k1.items() if k.startswith(("Inventory.Equipped", "Home")))
    if b[0] == "@": return sayfa == b[1:]
    if b[0] == "!": return bool(k1.get(b[1:]))
    if b[0] == "^": g = re.findall(r"\[açık\] (.*)", y); return len(g) > 1 and g[0] != g[1]
    if b[0] == "/": return re.search(b[1:-1], y) is not None
    if b[0] == "+": return (k1.get(b[1:]) or 0) > (k0.get(b[1:]) or 0)
    return any(k0.get(k) != k1.get(k) for k in set(k0) | set(k1) if k.startswith(b[1:]))

if __name__ == "__main__":
    out = os.path.join(c.K, "ozellik_" + c.C); os.makedirs(out, exist_ok=True); iyi = kotu = 0; onceki = set(); c.hazirla(KOD)      # yeni kurulumda giriş ve arkadaş seçimi
    with open(out + ".jsonl", "a", encoding="utf-8") as f:
        for no, (grup, ad, komut, bekle) in enumerate(satirlar()):
            if len(sys.argv) > 2 and grup not in sys.argv[2:]: continue
            if YALNIZ and no not in YALNIZ: continue
            s, k0 = d.kayit()
            if s in ("?", "Login"): c.yolla(["login " + KOD]); time.sleep(5); s, k0 = d.kayit()
            pos = c.boy(); canli = calistir(komut) and c.yolla(["acik"]); time.sleep(0.4); c.resim(f"{no:03d}", out); s1, k1 = d.kayit(); y = c.oku(pos)[0]; h = [x for x in c.hatalar(y) if "bilerek" not in x and not re.search(r"Safe(Film|Scene)>b__", x)]; eksik = [b for b in bekle if not uyar(b, k0, k1, s1, y)]
            ust = set((re.findall(r"üstte=(\S*)", y) or [""])[-1].split(",")) & KART; kalan = ust & onceki; onceki = ust      # iki satır boyunca duran kart arkasındaki her şeyi örter (Android, 28 Aralık 2026: 155 satır "büyüdü" kartının arkasında geçti)
            if kalan: eksik.append("kapanmayan kart: " + ",".join(sorted(kalan))); c.yolla(["tap Harika!"]); time.sleep(1)
            ok = canli and not eksik and not h; iyi += ok; kotu += not ok
            f.write(json.dumps({"no": no, "grup": grup, "ad": ad, "ok": ok, "eksik": eksik, "hata": h[:3], "sayfa": s1, "not": [l[12:150] for l in y.splitlines() if l.startswith("[PofiDebug]") and " ok " not in l][-2:]}, ensure_ascii=False) + "\n"); f.flush()
            if not ok: print(f"OLMADI {no} {grup} · {ad} · eksik {eksik} · hata {h[:2]}", flush=True)
            if not canli: print("OYUN YANIT VERMİYOR, yeniden açılıyor", flush=True); acildi = c.ac(); time.sleep(4)
            if not canli and not acildi: print(f"CİHAZ YANIT VERMİYOR: {no}. satırda durdu (cihazı yeniden aç, YALNIZ={no},… ile sürdür)", flush=True); break
    print("OK", iyi, "OLMADI", kotu)
