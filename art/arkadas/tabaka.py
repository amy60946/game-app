"""kareleri tek tabakaya dizer: python tabaka.py çıktı.jpg sütun klasör [klasör …]"""
import sys, glob; from PIL import Image
q = [p for k in sys.argv[3:] for p in sorted(glob.glob(k + '/*.png'))]; I = [Image.open(p).convert('RGB') for p in q]; w, h = I[0].size; s = int(sys.argv[2]); o = Image.new('RGB', (w * s, h * -(-len(I) // s)))
for i, m in enumerate(I): o.paste(m.resize((w, h)), (i % s * w, i // s * h))
o.save(sys.argv[1], quality=88)
