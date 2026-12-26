"""Bütün sayfaları açar, her birinde yerleşimi ölçer (PofiDebug layout: örtülen, küçük, taşan düğme; kesilen yazı), pembe parçaya bakar ve resim çeker."""
import os, sys, time
import cihaz as c
out = os.path.join(c.K, "sayfa_" + c.C); os.makedirs(out, exist_ok=True)
SAYFA = ["Map", "Home", "Tasks", "Shop", "Wardrobe", "Garden", "Album", "Settings", "Decorate", "Mail", "Friend", "Cards", "Festival", "Lighthouse"]
for p in sys.argv[1:] or SAYFA:
    pos = c.boy(); c.yolla(["dismiss", "story", "open " + p]); time.sleep(5); c.resim(p, out); c.yolla(["layout", "pink"]); time.sleep(1.2)
    y = c.oku(pos)[0]; print("\n".join(l[:230] for l in y.splitlines() if l.startswith("[yerleşim]") or "pembe" in l and " 0" not in l), flush=True)
    for h in c.hatalar(y): print("   HATA", h[:220], flush=True)
