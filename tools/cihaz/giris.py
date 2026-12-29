"""Giriş akışı gerçek ekranda: yanlış kod, bozuk/yabancı bağlantı, doğru bağlantı + "Adaya gir", çıkış, yeniden giriş (ilerleme durur mu), uygulama kapanıp açılınca oturum.
CIHAZ=<udid | emulator-…> KLASOR=<çıktı> python3 giris.py   Çıktı: satır satır OLDU / OLMADI ve kare (giris_<cihaz>/)."""
import os, re, subprocess, sys, time
sys.argv = [sys.argv[0]]
import cihaz as c, dugmeler as d
O = os.path.join(c.K, "giris_" + c.C); os.makedirs(O, exist_ok=True); KOD = "B2B2B2"; n = [0, 0]

def ekran():      # kayıt yalnız girişten sonra okunur: çıkışta ekranın adı da sayfanın adı da eski kalıyordu
    e = c.ekran(); return (e, {}) if e in ("?", "Login") else (e, d.kayit()[1])
def link(u):
    if c.ANDROID: c.adb("shell", f"am start -a android.intent.action.VIEW -d '{u}'")
    elif os.environ.get("BAGLANTI"): subprocess.run(["xcrun", "simctl", "openurl", c.C, u], capture_output=True)      # iPhone "Open in …?" diye sorar: elle dokunmak gerekir, pencere kalırsa sonraki kareleri örter
    else: return False
    time.sleep(2.5); return True
def bas(yazi):
    for x in d.dugmeler():
        if yazi in x["yazi"] or yazi in x["yol"]: c.yolla([f"press {x['no']}"]); time.sleep(2.5); return True
    return False
def satir(ad, ok, ek=""):
    n[0 if ok else 1] += 1; c.resim(f"{n[0] + n[1]:02d}", O); print(("OLDU   " if ok else "OLMADI ") + ad + (" · " + str(ek) if ek else ""), flush=True)
def cik():
    c.yolla(["dismiss", "story", "open Settings"]); time.sleep(3); son = False
    for _ in range(12):
        y = [x["yazi"] for x in d.dugmeler()]
        if ekran()[0] in ("?", "Login", "LoginScreen"): return True
        if bas("Evet") or bas("Çıkış"): continue      # "çık" değil: "Açık" düğmesi de onu içerir
        if son: break
        son = d.kaydir() is None      # listenin sonuna inildi: orada görünen düğmelere bir kez daha bakılır
    return ekran()[0] in ("?", "Login", "LoginScreen")

bas0 = c.boy(); s0, k0 = ekran(); print("başlangıç", s0, "XP", k0.get("Xp.TotalXp"))
if s0 in ("?", "Login", "LoginScreen"): c.yolla(["login " + KOD]); time.sleep(6); s0, k0 = ekran()
if s0 == "PetSelect": c.yolla(["pick pet_15"]); time.sleep(9); s0, k0 = ekran()      # yeni kurulum: önce arkadaş seçilir (Ayarlar'a, oradan çıkışa ancak sonra gidilir)
def gir(kod):
    bas(kod[:3] + " ") or c.yolla(["login " + kod]); time.sleep(6); e = ekran()
    if e[0] == "PetSelect": c.yolla(["pick pet_15"]); time.sleep(9); e = ekran()      # o çocuğun ilk girişi: arkadaş seçilmeden Ayarlar'a gidilmez
    return e
if k0.get("ChildId") not in (None, "child_b"): cik(); s0, k0 = gir(KOD); print("önceki denemede başka çocuk açıktı; şimdi", k0.get("ChildId"), k0.get("Xp.TotalXp"))      # yoksa iki ayrı çocuğun ilerlemesi karşılaştırılır
xp = k0.get("Xp.TotalXp"); satir("çıkış yapılınca giriş ekranı gelir", cik(), ekran()[0])
if link("pofiadasi://baglan?kod=ZZZZZZ"): bas("Adaya gir"); satir("yanlış kod kabul edilmez", ekran()[0] in ("?", "Login", "LoginScreen"), ekran()[0])
for u in ("pofiadasi://baglan?kod=", "pofiadasi://baglan?kod=%00%ff" + "A" * 400, "pofiadasi://baska?x=1", "pofiadasi://baglan?kod=<b>1</b>"):
    if link(u): satir("bozuk bağlantı oyunu bozmaz " + u[12:40], ekran()[0] in ("?", "Login", "LoginScreen") and len(d.dugmeler()) > 0)
if link("pofiadasi://baglan?kod=" + KOD): satir("doğru bağlantı kodu yalnız kutuya yazar", ekran()[0] in ("?", "Login", "LoginScreen")); bas("Adaya gir")
else: bas(KOD[:3] + " ") or c.yolla(["login " + KOD])
time.sleep(5); s, k = ekran()
satir("doğru kodla girilir", s not in ("?", "Login", "LoginScreen"), s); satir("çıkıp girince ilerleme durur", k.get("Xp.TotalXp") == xp, f"{xp} → {k.get('Xp.TotalXp')}")
if link("pofiadasi://baglan?kod=ZZZZZZ"): satir("oyundayken gelen bağlantı oturumu bozmaz", ekran()[0] not in ("?", "Login", "LoginScreen"), ekran()[0])
cik(); a = gir("A1A1A1")[1]; cik(); s, k = gir(KOD)      # aynı cihazda iki çocuk: biri çıkıp öteki girince ilerlemeler karışmaz
satir("iki çocuğun ilerlemesi karışmaz", a.get("ChildId") == "child_a" and k.get("ChildId") == "child_b" and k.get("Xp.TotalXp") == xp, f"A1 {a.get('Xp.TotalXp')} · B2 {k.get('Xp.TotalXp')}")
h1 = c.hatalar(c.oku(bas0)[0]); ok = c.ac(); time.sleep(6); s, k = ekran(); satir("kapatıp açınca oturum ve ilerleme durur", ok and s not in ("?", "Login", "LoginScreen") and k.get("Xp.TotalXp") == xp, f"{s} {k.get('Xp.TotalXp')}")
if c.ANDROID:      # telefonun kamerasıyla ilk giriş: oyun yeni açılmışken gelen kodun harfleri boş kalıyordu (28 Aralık 2026); bağlantıyla SOĞUK açılış da denenir. Resimlere bakılır: altı kutuda Z ve "Kod hazır!" okunmalı
    cik()
    for ad in ("sicak", "soguk"):
        c.adb("shell", "am", "force-stop", "com.gameapp.oyun")
        if ad == "sicak": c.ac(); time.sleep(6)
        c.adb("shell", "am start -a android.intent.action.VIEW -d 'pofiadasi://baglan?kod=ZZZZZZ'"); time.sleep(6 if ad == "sicak" else 25); c.resim("kod_" + ad, O); print("resme bak: kod_" + ad)
    c.ac(); time.sleep(6); gir(KOD)
h = h1 + c.hatalar(c.oku(0)[0]); print(f"TOPLAM oldu {n[0]} olmadı {n[1]} hata {len(h)}"); [print("   HATA", x[:200]) for x in h[:8]]
