"""Android'e özgü davranış: geri tuşu her sayfada (AppFlow.BackTarget), açık pencerede ve filmde; ana ekrana çıkıp dönme; öldürülüp açılma; ağsız açılma; tablet ve katlanır telefon ekranı.
CIHAZ=<emulator-…> KLASOR=<çıktı> python3 android.py   Yalnız kendi açtığın öykünücüde çalıştır: ekran boyunu ve uçak kipini değiştirir, sonunda geri alır."""
import os, re, sys, time
sys.argv = [sys.argv[0]]
import cihaz as c, dugmeler as d
O = os.path.join(c.K, "android_" + c.C); os.makedirs(O, exist_ok=True); n = [0, 0]
SAYFA = ["Home", "Tasks", "Shop", "Wardrobe", "Garden", "Album", "Settings", "Decorate", "Mail", "Friend", "Festival", "Lighthouse"]; EVIN = {"Tasks", "Album", "Settings", "Decorate"}
def sayfa():
    p = c.boy(); c.yolla(["mem"]); y, _ = c.bekle(r"screen=\w+ page=\w+ level", p, 12); m = re.findall(r"screen=\w+ page=(\w+)", y or ""); return m[-1] if m else "?"
def tus(k): c.adb("shell", "input", "keyevent", str(k)); time.sleep(2.5)
def onde(): return "com.gameapp.oyun" in c.adb("shell", "dumpsys activity activities | grep -m1 -E 'topResumedActivity|mResumedActivity'").stdout.decode()
def ondeki(): c.adb("shell", "monkey", "-p", "com.gameapp.oyun", "-c", "android.intent.category.LAUNCHER", "1"); time.sleep(6)
def satir(ad, ok, ek=""):
    n[0 if ok else 1] += 1; c.resim(f"{n[0] + n[1]:02d}", O); print(("OLDU   " if ok else "OLMADI ") + ad + (" · " + str(ek) if ek else ""), flush=True)

c.hazirla()      # yeni kurulumda önce giriş ve arkadaş seçimi
bas0 = c.boy()
for s in SAYFA:
    c.yolla(["dismiss", "story", "open Map"]); time.sleep(3)
    if s in EVIN: c.yolla(["open Home"]); time.sleep(3)
    c.yolla(["open " + s]); time.sleep(4); a = sayfa(); tus(4); b = sayfa(); once = b == s
    if once: tus(4); b = sayfa()      # açık pencere varsa ilk geri onu kapatır, ikincisi sayfadan çıkar
    satir(f"{s}: geri tuşu bir önceki yere döner", a == s and b in ("Map", "Home") and b != s, f"{a} → {b}" + (" (önce açık pencere)" if once else ""))
c.yolla(["dismiss", "story", "open Map"]); time.sleep(3); c.yolla(["story film ch2_board"]); time.sleep(4); tus(4); satir("filmde geri tuşu oyunu kapatmaz", onde() and sayfa() == "Map", sayfa())
c.yolla(["story", "dismiss", "open Map"]); time.sleep(3); tus(4); satir("adada geri tuşu oyunu arka plana alır", not onde()); ondeki(); satir("geri gelince ada yerinde", onde() and sayfa() == "Map", sayfa())
for i in range(5): tus(3); ondeki()
satir("beş kez ana ekrana çıkıp dönünce oyun sürer", onde() and sayfa() == "Map", sayfa())
x0 = d.kayit()[1].get("Xp.TotalXp"); c.adb("shell", "am", "force-stop", "com.gameapp.oyun"); ok = c.ac(); time.sleep(6); satir("zorla kapatılıp açılınca ilerleme durur", ok and d.kayit()[1].get("Xp.TotalXp") == x0, x0)
for tur, bek in (("task_reminder", "Tasks"), ("eski_haber", "Map"), ("", "Map")):      # bildirime dokunulmuş gibi açılır: tanınan tür Maceralar'a gider, eski ya da boş tür oyunu bozmaz
    c.adb("shell", "am", "force-stop", "com.gameapp.oyun"); time.sleep(1); k = c.adb("shell", "cmd package resolve-activity --brief com.gameapp.oyun | tail -1").stdout.decode().strip()
    c.adb("shell", f"am start -n {k} --es google.message_id deneme --es kind '{tur}'"); ok = c.bekle(r"\[PofiSim\]|\[PofiDebug\]", c.boy(), 40); time.sleep(14); b = sayfa(); satir(f"bildirimden açılış: {tur or 'boş tür'}", onde() and b == bek, b)
c.adb("shell", "cmd", "connectivity", "airplane-mode", "enable"); time.sleep(2); ok = c.ac(); time.sleep(6); satir("uçak kipinde açılır", ok and sayfa() != "?", sayfa()); c.adb("shell", "cmd", "connectivity", "airplane-mode", "disable")
try:
    for ad, boy, yog in (("tablet 16:10", "1600x2560", "320"), ("katlanır açık", "1840x2208", "420"), ("dar uzun telefon", "1080x2520", "420"), ("küçük telefon 16:9", "720x1280", "320")):
        c.adb("shell", "wm", "size", boy); c.adb("shell", "wm", "density", yog); time.sleep(3); ok = c.ac(); time.sleep(6); kotu = []
        for s in ["Map"] + SAYFA:
            p = c.boy(); c.yolla(["dismiss", "story", "open " + s]); time.sleep(4); c.resim(f"{boy}_{s}", O); c.yolla(["layout"]); time.sleep(1.2); y = c.oku(p)[0]
            kotu += [s + " " + l[10:170] for l in y.splitlines() if l.startswith("[yerleşim]") and re.search("dışında|örtülü|kesik|taşıyor|üst üste", l) and not re.search(r'OktiPeek|"×\d+" ile|ui_hand/Step|Settings +"(Açık|Kapalı)"', s + " " + l[10:])]      # bilerek: gizlice bakan arkadaş, taşın üstündeki sayı, ipucu eli, kayan liste
        satir(f"{ad} ({boy})", ok and not kotu, len(kotu)); [print("     " + k) for k in kotu[:14]]
finally: c.adb("shell", "wm", "size", "reset"); c.adb("shell", "wm", "density", "reset"); c.adb("shell", "cmd", "connectivity", "airplane-mode", "disable")
h = c.hatalar(c.oku(0)[0]); print(f"TOPLAM oldu {n[0]} olmadı {n[1]} hata {len(h)}"); [print("   HATA", x[:200]) for x in h[:8]]
