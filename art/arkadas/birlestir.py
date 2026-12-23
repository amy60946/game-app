"""Kare klasörlerinden mp4: python birlestir.py <çıktı.mp4> <en> <boy> <fps> <liste.txt>   (liste: her satır bir png yolu | yazı | alt yazı)"""
import sys, bpy, numpy as np, os, tempfile; from PIL import Image, ImageDraw, ImageFont
out, W, H, fps, li = sys.argv[1], *map(int, sys.argv[2:5]), sys.argv[5]; L = [q.rstrip('\n').split('|') for q in open(li)]; T = tempfile.mkdtemp(); f1 = ImageFont.truetype('/System/Library/Fonts/SFNSRounded.ttf', int(H * .055)) if os.path.exists('/System/Library/Fonts/SFNSRounded.ttf') else ImageFont.truetype('/System/Library/Fonts/Helvetica.ttc', int(H * .055))
try: f1.set_variation_by_axes([700])
except Exception: pass
f2 = f1.font_variant(size=int(H * .034)); K = {}
for i, (p, a, b) in enumerate(L):
    m = Image.open(p).convert('RGB'); m = m if m.size == (W, H) else m.resize((W, H), Image.LANCZOS); d = ImageDraw.Draw(m); d.text((W * .035, H * .045), a, font=f1, fill=(28, 58, 92)); d.text((W * .036, H * .115), b, font=f2, fill=(58, 92, 122)); m.save(f'{T}/{i:05d}.png', compress_level=1)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; se = sc.sequence_editor_create(); s = se.sequences.new_image('f', f'{T}/00000.png', 1, 1); [s.elements.append(f'{i:05d}.png') for i in range(1, len(L))]; s.frame_final_duration = len(L)
r = sc.render; r.resolution_x, r.resolution_y, r.fps = W, H, fps; sc.frame_end = len(L); sc.view_settings.view_transform = 'Standard'; r.image_settings.file_format = 'FFMPEG'; r.ffmpeg.format = 'MPEG4'; r.ffmpeg.codec = 'H264'; r.ffmpeg.constant_rate_factor = 'HIGH'; r.ffmpeg.gopsize = 15; r.filepath = out; bpy.ops.render.render(animation=True)
