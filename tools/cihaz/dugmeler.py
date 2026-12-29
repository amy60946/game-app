"""Her sayfadaki her düğmeye en az bir kez basar, açılan pencerelerdeki düğmelere de iner; her basıştan sonra ne değiştiğini okur (sayfa, yeni düğmeler, kayıt) ve hatayı yazar.

CIHAZ=<udid | emulator-5570> KLASOR=<çıktı> python3 dugmeler.py <kod> [sayfa…]   kod: deneme kodu (B2B2B2)
Çıktı KLASOR/dugme_<cihaz>.jsonl: {sayfa, yol[], dugme, yazi, etki[], hata[]}. Etkisi boş kalan düğme "tepkisiz"dir: elle bakılır. Aynı yolun ızgara kardeşlerinden ilk ikisi denenir.
"""
import json, os, re, subprocess, sys, time, zlib
import cihaz as c

KOD = sys.argv[1] if len(sys.argv) > 1 else "B2B2B2"
SAYFA = ["Map", "Map+tap:avatar", "Map+maptoggle", "Home", "Tasks", "Shop", "Wardrobe", "Garden", "Album", "Settings", "Decorate", "Mail", "Friend", "Festival"]
DERIN = int(os.environ.get("DERIN", "3")); OUT = os.path.join(c.K, "dugme_" + c.C + ".jsonl")
GURULTU = re.compile(r"Ticks|Day$|Today|LastSeen|Stats\.|\.At$|Sparkles|QueuedAt|Utc")      # kendiliğinden akan alanlar: etki sayılmaz
CIKIS = re.compile(r"çık|Çık|bağlantı(yı)? k|sil|Sil", re.I)

def dinle(k, ifade, sure=8):
    pos = c.boy()
    if not c.yolla(k): return None
    return c.bekle(ifade, pos, sure)[0]

def dugmeler():
    y = dinle(["buttons"], r"\[düğme\] toplam \d+"); time.sleep(0.15)
    r = []
    for l in (y or "").splitlines():
        p = l.split(" | ")
        if l.startswith("[düğme] ") and len(p) >= 5: r.append({"no": int(p[0].split()[1]), "tur": p[1], "yol": p[2], "yazi": p[3]})
    return r

def kayit():
    y = dinle(["save"], r"\[kayit\] \w+ \S+"); m = re.findall(r"\[kayit\] (\S+) (\S+\.json)", y or "")
    if not m: return "?", {}
    s, f = m[-1]
    d = c.adb("shell", "cat", f).stdout if c.ANDROID else open(f, "rb").read()
    try: d = json.loads(d.decode("utf-8", "replace"))
    except ValueError: return s, {}
    o = {}
    def ac(x, k):
        if isinstance(x, dict): [ac(v, k + "." + str(a)) for a, v in x.items()]
        elif isinstance(x, list): j = json.dumps(x, ensure_ascii=False); o[k + "#"] = f"{len(x)} {zlib.crc32(j.encode()):08x} {j[:6000]}"
        else: o[k] = x
    ac(d, ""); return s, {k[1:]: v for k, v in o.items() if not GURULTU.search(k)}

def kur(sayfa):
    """Sayfayı temiz açar; giriş ekranına düştüyse yeniden girer."""
    ad, *ek = sayfa.split("+")
    s, _ = kayit()
    if s in ("Login", "?", "-"): c.yolla(["login " + KOD]); time.sleep(4)
    c.yolla(["dismiss", "story", "open Home" if ad == "Map" else "open Map"]); time.sleep(0.8); c.yolla(["open " + ad]); time.sleep(3.2 if ad == "Map" else 1.8); c.yolla(["dismiss", "story"]); time.sleep(0.4)
    for e in ek: c.yolla([e]) if ":" not in e else bas_yazi(e.split(":")[1]); time.sleep(0.9)

def bas_yazi(ad):
    for b in dugmeler():
        if ad.lower() in b["yol"].lower(): c.yolla([f"press {b['no']}"]); time.sleep(0.6); return True
    return False

def kimlik(b): return re.sub(r"\d+", "#", b["yol"]) + "|" + (re.sub(r"\d+", "#", b["yazi"]) if b["yazi"].startswith('"') else "")

def kaydir(n=1):
    """En üstteki listeyi n ekran boyu kaydırır; daha yer yoksa None, varsa listenin yolu."""
    y = None
    for _ in range(n):
        m = re.search(r"\[kaydır\] (.+?)(?: \| (devam|son))?$", dinle(["scroll"], r"\[kaydır\] .*", 4) or "", re.M); time.sleep(0.5)
        if not m or m.group(2) != "devam": return None
        y = m.group(1)
    return y

def asagi(yol, gorulen, haric=None):
    """Listenin ekran altında kalan düğmeleri: ["~2", düğme] gibi yollar (~2: iki ekran boyu kaydır). 27 Aralık 2026: Ayarlar'ın alt satırları tur dışında kalmıştı."""
    r = []; ad = None
    for n in range(1, 16):
        ad = kaydir()
        if ad is None or ad == haric: return r, None
        for b in dugmeler():
            k = kimlik(b)
            if k not in gorulen: gorulen[k] = 1; r.append(yol + [f"~{n}", k])
    return r, ad

def bas(k):
    """Kimliği k olan ilk düğmeye basar; "~n": listeyi n ekran boyu kaydırır."""
    if k.startswith("~"): return kaydir(int(k[1:]))
    for b in dugmeler():
        if kimlik(b) == k: return dinle([f"press {b['no']}"], r"\[düğme\] bas .*", 4) or ""
    return None

def tur(sayfa, f):
    kur(sayfa); ilk = dugmeler(); gorulen = {}; sira = []
    for b in ilk:
        k = kimlik(b); gorulen[k] = gorulen.get(k, 0) + 1
        if gorulen[k] == 1: sira.append([k])
    ust = len(sira); alt, _ = asagi([], gorulen); sira += alt
    print(f"{sayfa}: {len(ilk)} düğme, {ust} çeşit + kaydırınca {len(alt)}", flush=True); n = 0; tepkisiz = []; hatali = []
    while sira:
        yol = sira.pop(0); kur(sayfa); tamam = True
        for k in yol[:-1]:
            if bas(k) is None: tamam = False; break
            time.sleep(0.9)
        if not tamam: f.write(json.dumps({"sayfa": sayfa, "yol": yol, "etki": ["ulaşılamadı"], "hata": []}, ensure_ascii=False) + "\n"); continue
        once = {kimlik(b) for b in dugmeler()}; s0, k0 = kayit(); pos = c.boy(); y = bas(yol[-1])
        if y is None: f.write(json.dumps({"sayfa": sayfa, "yol": yol, "etki": ["düğme yok"], "hata": []}, ensure_ascii=False) + "\n"); continue
        time.sleep(1.6); s1, k1 = kayit(); yeni = dugmeler(); h = c.hatalar(c.oku(pos)[0]); etki = []
        if s1 != s0: etki.append(f"sayfa {s0} → {s1}")
        fark = [k for k in set(k0) | set(k1) if k0.get(k) != k1.get(k)]
        if fark: etki.append("kayıt " + ", ".join(f"{k}: {str(k0.get(k))[:24]}→{str(k1.get(k))[:24]}" for k in sorted(fark)[:5]))
        ek = [b for b in yeni if kimlik(b) not in once]; gitti = once - {kimlik(b) for b in yeni}
        if ek: etki.append("açılan " + ", ".join(b["yazi"] for b in ek[:5]))
        elif gitti: etki.append(f"kapanan {len(gitti)}")
        if not etki: tepkisiz.append(yol[-1])
        if h: hatali.append((yol[-1], h[:2]))
        n += 1; f.write(json.dumps({"sayfa": sayfa, "yol": yol, "etki": etki, "hata": h}, ensure_ascii=False) + "\n"); f.flush()
        if len([x for x in yol if not x.startswith('~')]) < DERIN and s1 == s0 and not CIKIS.search(yol[-1]):
            for b in ek:
                k = kimlik(b)
                if k not in gorulen: gorulen[k] = 1; sira.append(yol + [k])
            if ek and not any(x.startswith("~") for x in yol): sira += asagi(yol, gorulen)[0]      # açılan pencerenin kendi listesi
    print(f"  basılan {n}, tepkisiz {len(tepkisiz)}, hatalı {len(hatali)}", flush=True)
    for t in tepkisiz: print("   tepkisiz", t, flush=True)
    for k, h in hatali: print("   HATA", k, h, flush=True)

if __name__ == "__main__":
    with open(OUT, "a", encoding="utf-8") as f:
        for s in sys.argv[2:] or SAYFA: tur(s, f)
