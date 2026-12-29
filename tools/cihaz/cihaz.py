"""Mac'teki iPhone / iPad benzetimi ya da Android emülatöründeki deneme derlemesine (POFI_SIM) komut yollar, günlüğünü okur, resim çeker.

Cihaz CIHAZ ortam değişkeniyle seçilir: iOS için simctl UDID'si, Android için adb adı (emulator-5570). Günlük KLASOR/<cihaz>.log.
Elle: python3 cihaz.py ac ["-force-vulkan"] | yolla "open Shop;wait 3;shot dukkan" | resim <ad>
"""
import os, re, subprocess, sys, time

C = os.environ.get("CIHAZ", ""); K = os.environ.get("KLASOR", os.path.join(os.getcwd(), "cihaz_cikti")); LOG = os.path.join(K, C + ".log")
ANDROID = not re.fullmatch(r"[0-9A-F]{8}(-[0-9A-F]{4}){3}-[0-9A-F]{12}", C); IOS_ID, AND_ID = "com.gameapp.ios", "com.gameapp.oyun"
ADB = os.path.expanduser(os.environ.get("ADB", "~/Library/Android/sdk/platform-tools/adb"))
HATA = re.compile(r"Exception|rror:|Not allowed|^Error|ERROR|Fatal|signal \d+ \(SIG")
ZARARSIZ = re.compile(r"RenderPass|ASTC|Attachment \d")
os.makedirs(K, exist_ok=True)

def adb(*a, **k): return subprocess.run([ADB, "-s", C, *a], capture_output=True, **k)
def ios_yol(): return subprocess.check_output(["xcrun", "simctl", "get_app_container", C, IOS_ID, "data"], text=True).strip() + "/Documents/pofi_cmd.txt"
_yol = None
def yol():
    global _yol
    if _yol is None:
        if not ANDROID: _yol = ios_yol()
        else:
            m = re.findall(r"\[PofiSim\] hazır (\S+pofi_cmd\.txt)", open(LOG, encoding="utf-8", errors="replace").read()) if os.path.exists(LOG) else []
            _yol = m[-1] if m else f"/storage/emulated/0/Android/data/{AND_ID}/files/pofi_cmd.txt"
    return _yol

def gunluk():
    """Boş günlük, sona ekleyerek yazılır: kapanan eski oyunun son satırı dosyanın ortasına boşluk açmasın."""
    open(LOG, "wb").close(); return open(LOG, "ab")

def ac(ek=""):
    """Oyunu baştan açar; günlük sıfırdan yazılır. ek: Unity komut satırı (Android: -force-vulkan | -force-gles30)."""
    if ANDROID:
        adb("shell", "am", "force-stop", AND_ID); adb("logcat", "-c"); f = gunluk()
        adb("shell", "settings", "put", "secure", "immersive_mode_confirmations", "confirmed")      # yeni benzeticide Android'in "tam ekran" uyarısı oyunun önünde duruyordu
        # yeni Android'de yalnız oyunun satırları (benzeticinin kendi servisi çöküp duruyor: "signal 6" oyununki sanılıyordu)
        uid = re.search(r"uid:(\d+)", adb("shell", "pm", "list", "packages", "-U", AND_ID).stdout.decode()); sdk = int(adb("shell", "getprop", "ro.build.version.sdk").stdout.strip() or 0)
        yalniz = ["--uid=" + uid.group(1)] if uid and sdk >= 31 else []
        pid = LOG + ".pid"      # önceki günlük okuyucumuz kapanır: iki okuyucu aynı dosyaya yazmasın
        if os.path.exists(pid) and b"logcat" in subprocess.run(["ps", "-o", "command=", "-p", open(pid).read()], capture_output=True).stdout: os.kill(int(open(pid).read()), 15)
        lc = subprocess.Popen([ADB, "-s", C, "logcat"] + yalniz + ["-v", "raw", "-s", "Unity:V", "CRASH:V", "DEBUG:V", "AndroidRuntime:E"], stdout=f, stderr=f, start_new_session=True); open(pid, "w").write(str(lc.pid))
        p = adb("shell", "cmd", "package", "resolve-activity", "--brief", "-c", "android.intent.category.LAUNCHER", AND_ID).stdout.decode().split()
        if not p: return False      # Android'in kendisi düşmüş (benzetici): oyunun suçu değil, çağıran durur
        p = p[-1]
        adb("shell", f"am start -n {p}" + (f" -e unity '{ek}'" if ek else ""))
    else:
        f = gunluk(); subprocess.Popen(["xcrun", "simctl", "launch", "--console-pty", "--terminate-running-process", C, IOS_ID], stdout=f, stderr=f, start_new_session=True)
    t = time.time(); n = 0
    while time.time() - t < 180:
        y = oku(0)[0]
        if "[PofiSim] hazır" in y: return True
        if not ANDROID and "failed to launch" in y and n < 5:      # Mac yüklüyken yeni açılan benzetim ilk istekleri geri çevirir: oyunun suçu değil, yeniden denenir
            n += 1; time.sleep(12); f = gunluk(); subprocess.Popen(["xcrun", "simctl", "launch", "--console-pty", "--terminate-running-process", C, IOS_ID], stdout=f, stderr=f, start_new_session=True)
        time.sleep(1)
    return False

def yolla(komutlar, sure=30):
    """Komutları (liste ya da ';' ile ayrılmış) oyuna verir. false: oyun önceki komutu almadı (takıldı ya da kapandı)."""
    if isinstance(komutlar, str): komutlar = [c.strip() for c in komutlar.split(";") if c.strip()]
    y = yol(); metin = "\n".join(komutlar) + "\n"
    if ANDROID:
        r = adb("shell", f"n=0; while [ -e {y} ]; do sleep 0.1; n=$((n+1)); [ $n -gt {int(sure * 10)} ] && exit 7; done; cat > {y}.x && mv {y}.x {y}", input=metin.encode()); return r.returncode == 0
    t = time.time()
    while os.path.exists(y):
        if time.time() - t > sure: return False
        time.sleep(0.05)
    open(y + ".x", "w").write(metin); os.replace(y + ".x", y); return True

def resim(ad, klasor=None):
    p = os.path.join(klasor or K, ad + ".jpg")
    if ANDROID:
        open(p + ".png", "wb").write(adb("exec-out", "screencap", "-p").stdout); subprocess.run(["sips", "-s", "format", "jpeg", p + ".png", "--out", p], capture_output=True)
    else:
        subprocess.run(["xcrun", "simctl", "io", C, "screenshot", "--type=jpeg", p], capture_output=True)
        w = subprocess.run(["sips", "-g", "pixelWidth", "-g", "pixelHeight", p], capture_output=True, text=True).stdout; w, h = [int(x) for x in re.findall(r": (\d+)", w)] or (1, 0)
        if h > w: subprocess.run(["sips", "-r", "270", p], capture_output=True)      # iPad ekranı dik kaydeder
    return p

def boy(): return os.path.getsize(LOG) if os.path.exists(LOG) else 0
def oku(pos):
    if not os.path.exists(LOG): return "", pos
    with open(LOG, "rb") as f: f.seek(pos); d = f.read()
    return d.decode("utf-8", "replace").replace("\r", ""), pos + len(d)
def hatalar(metin): return list(dict.fromkeys(l for l in metin.splitlines() if HATA.search(l) and not ZARARSIZ.search(l)))
def bekle(ifade, pos, sure):
    """Günlükte ifade görünene kadar bekler; (metin, bulundu)."""
    t = time.time(); y = ""
    while time.time() - t < sure:
        y = oku(pos)[0]
        if re.search(ifade, y): return y, True
        time.sleep(0.4)
    return y, False

if __name__ == "__main__":
    if sys.argv[1] == "ac": print("açıldı" if ac(*sys.argv[2:]) else "AÇILMADI")
    elif sys.argv[1] == "resim": print(resim(sys.argv[2]))
    else:
        pos = boy()
        for c in sys.argv[2].split(";"):
            c = c.strip(); m = re.match(r"wait ([\d.]+)", c); g = re.match(r"shot (\S+)", c)
            if m: time.sleep(float(m[1]))
            elif g: resim(g[1])
            elif c and not yolla(c): print("OYUN YANIT VERMİYOR"); break
        time.sleep(0.5); print("\n".join(l[:300] for l in oku(pos)[0].splitlines() if re.match(r"\[(PofiDebug|yerleşim|push|run)", l) or HATA.search(l))[:6000])

def ekran():
    """Oyunun gerçekten gösterdiği ekran (Login, PetSelect, Map…). Sayfa adı çıkıştan sonra da eskisi kalır, ona bakılmaz."""
    p = boy(); yolla(["mem"]); y, _ = bekle(r"screen=\w+ page=\w+ level", p, 10); m = re.findall(r"screen=(\w+) page", y or ""); return m[-1] if m else "?"

def hazirla(kod="B2B2B2", arkadas="pet_15"):
    """Yeni kurulmuş oyunda giriş yapıp arkadaşı seçer, adaya iner; eski kayıtta yalnız adayı açar. Döner: ekranın adı."""
    e = ekran()
    if e == "Login": yolla(["login " + kod]); time.sleep(6); e = ekran()
    if e == "PetSelect": yolla(["pick " + arkadas]); time.sleep(8); e = ekran()
    yolla(["story", "showall 1", "open Map"]); time.sleep(4); return e
