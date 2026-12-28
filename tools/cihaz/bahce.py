"""Bahçe: eker, her büyüme basamağında resim çeker, sonunda hatalara ve kare hızına bakar. CIHAZ=<…> KLASOR=<çıktı> python3 bahce.py"""
import os, re, time
import cihaz as c
O = os.path.join(c.K, "bahce_" + c.C); os.makedirs(O, exist_ok=True); p0 = c.boy()
c.hazirla(); c.yolla(["dismiss", "story", "open Garden", "wait 3", "dismiss", "garden sow", "wait 1"]); time.sleep(8); c.resim("0_ekili", O)
for i, k in enumerate(("water", "half", "grow"), 1): c.yolla(["garden " + k, "wait 1"]); time.sleep(4); c.resim(f"{i}_{k}", O)
c.yolla(["garden state", "fps", "wait 6", "fps"]); time.sleep(9); y = c.oku(p0)[0]
print("\n".join(l[:200] for l in y.splitlines() if "garden" in l or "fps" in l.lower())[-900:]); print("hata:", c.hatalar(y)[:3])
c.yolla(["open Map"]); time.sleep(3); c.yolla(["open Settings"]); time.sleep(3)
