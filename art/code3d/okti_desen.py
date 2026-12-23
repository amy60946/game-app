"""
Okti'nin giysi desenleri (23 Aralık 2026). okti_sets.py kesimi ve dışa aktarmayı yapar (vücudun kendi ağı: her evreye birebir oturur), burada
kumaşın boyası ve kabartması var: renk + yükseklik birlikte çizilir, yükseklikten _normal.png çıkar (dikiş, cep, örgü ilmeği, fitil ışıkta görünür).
"""
import math, random
from PIL import Image, ImageChops, ImageDraw, ImageFilter

SS, T = 2, 1024


class Bez:
    """Ön/arka üst (0) ve alt (1) giysi: ölçüler petin boyuna (H) göre metre; x=0 gövde ortası, h: 0 etek, 1 yaka."""

    def __init__(s, frames, z, SQ, PAD):
        s.F, s.z, s.SQ, s.PAD, s.H, s.cx = frames, z, SQ, PAD, z["H"], z["cx"]; s.h = z["neck"] - z["hem"]
        s.im = Image.new("RGB", (T * SS, T * SS), "#888"); s.hm = Image.new("L", (T * SS, T * SS), 128); s.d, s.e = ImageDraw.Draw(s.im), ImageDraw.Draw(s.hm); s.r = random.Random(11)

    def at(s, row, b, x, zz):
        ox, oz, D = s.F[row]; return ((s.PAD + (s.cx + x * s.H - ox) / D * s.SQ + 512 * b) * SS, (s.PAD + (1 - (zz - oz) / D) * s.SQ + row * 496) * SS)

    def ln(s, row, m): return m * s.H / s.F[row][2] * s.SQ * SS
    def zz(s, row, t): return s.z["hem"] + s.h * t if row == 0 else s.z["leg"] + (s.z["hem"] - s.z["leg"]) * t

    def cell(s, row, b, c, up=128):
        q = (b * 512 * SS, row * 496 * SS, (b + 1) * 512 * SS, (row + 1) * 496 * SS); s.d.rectangle(q, fill=c); s.e.rectangle(q, fill=up)

    def both(s, row, c, up=128): s.cell(row, 0, c, up); s.cell(row, 1, c, up)

    def poly(s, row, b, pts, c, up=None, soft=0):
        q = [s.at(row, b, x, s.zz(row, t)) for x, t in pts]
        if c: s.d.polygon(q, fill=c)
        if up is not None: s.e.polygon(q, fill=up)

    def rect(s, row, b, x0, t0, x1, t1, c, up=None, rad=0.0):
        a, e = s.at(row, b, x0, s.zz(row, t1)), s.at(row, b, x1, s.zz(row, t0)); q = (min(a[0], e[0]), min(a[1], e[1]), max(a[0], e[0]), max(a[1], e[1])); r = s.ln(row, rad)
        if c: s.d.rounded_rectangle(q, r, fill=c)
        if up is not None: s.e.rounded_rectangle(q, r, fill=up)

    def dot(s, row, b, x, t, r, c, up=None):
        p = s.at(row, b, x, s.zz(row, t)); r = s.ln(row, r); q = (p[0] - r, p[1] - r, p[0] + r, p[1] + r)
        if c: s.d.ellipse(q, fill=c)
        if up is not None: s.e.ellipse(q, fill=up)

    def line(s, row, b, pts, c, w, up=None, dash=None):
        q = [s.at(row, b, x, s.zz(row, t)) for x, t in pts]; w = max(1, round(s.ln(row, w))); segs = []
        if dash:
            L = s.ln(row, dash)
            for (x0, y0), (x1, y1) in zip(q, q[1:]):
                n = math.hypot(x1 - x0, y1 - y0); k = 0.0
                while k < n: e = min(n, k + L * .6); segs.append(((x0 + (x1 - x0) * k / n, y0 + (y1 - y0) * k / n), (x0 + (x1 - x0) * e / n, y0 + (y1 - y0) * e / n))); k += L
        else: segs = [q]
        for g in segs:
            if c: s.d.line(g, fill=c, width=w, joint="curve")
            if up is not None: s.e.line(g, fill=up, width=w, joint="curve")

    def stitch(s, row, b, pts, c="#FFF6DF"): s.line(row, b, pts, c, .0045, 150, .016)

    def pocket(s, row, b, x, t, w, th, c, flap=None, rad=.012):
        """Kabarık cep: gölgesi, gövdesi, dikişi, istenirse kapağı ve düğmesi."""
        dk = shade(c, .72); s.rect(row, b, x - w / 2 - .005, t - .012, x + w / 2 + .005, t + th, dk, 118, rad); s.rect(row, b, x - w / 2, t, x + w / 2, t + th, c, 160, rad)
        s.stitch(row, b, [(x - w / 2 + .008, t + th - .02), (x - w / 2 + .008, t + .025), (x + w / 2 - .008, t + .025), (x + w / 2 - .008, t + th - .02)])
        if flap: s.rect(row, b, x - w / 2 - .006, t + th * .66, x + w / 2 + .006, t + th * 1.06, dk, 130, rad); s.rect(row, b, x - w / 2 - .006, t + th * .70, x + w / 2 + .006, t + th * 1.08, flap, 185, rad); s.dot(row, b, x, t + th * .80, .009, "#FFE2A0", 230)

    def rib(s, row, t0, t1, c, step=.014):
        for b in (0, 1):
            s.rect(row, b, -1, t0, 1, t1, c, 150); x = -.6
            while x < .6: s.line(row, b, [(x, t0), (x, t1)], shade(c, .80), .004, 96); x += step

    def scatter(s, row, step, fn, b_all=(0, 1)):
        for b in b_all:
            st = s.ln(row, step); n = int(512 * SS / st) + 2
            for j in range(n):
                for i in range(n):
                    x = b * 512 * SS + (i + (.5 if j % 2 else 0)) * st + s.r.uniform(-.13, .13) * st; y = row * 496 * SS + j * st + s.r.uniform(-.13, .13) * st
                    if y < (row * 496 + 492) * SS and b * 512 * SS + st * .55 < x < (b + 1) * 512 * SS - st * .55: fn(x, y, i * 7 + j * 3, st)

    def knit(s, row, step=.022):
        """İlmek kabartması: V V V, sıra sıra."""
        for b in (0, 1):
            t = -.5; dz = step * .8 * s.H / (s.h if row == 0 else s.z["hem"] - s.z["leg"])
            while t < 1.6:
                x = -.62
                while x < .62:
                    s.line(row, b, [(x, t + dz), (x + step * .5, t)], None, step * .36, 205); s.line(row, b, [(x + step, t + dz), (x + step * .5, t)], None, step * .36, 190); x += step
                t += dz

    def grid(s, row, rows, t0, colors, step=.022):
        """Kareli örgü motifi: her satır bir ilmek sırası, harf = renk ('.' boş), yatayda tekrarlar."""
        dz = step * .8 * s.H / s.h; w = max(len(r) for r in rows)
        for b in (0, 1):
            for j, r in enumerate(reversed(rows)):
                for i in range(-30, 30):
                    c = colors.get(r[(i + w * 10) % w] if (i + w * 10) % w < len(r) else ".")
                    if c: s.rect(row, b, (i) * step, t0 + j * dz, (i + 1) * step, t0 + (j + 1) * dz * 1.02, c)

    def save(s, path, strip, out=512, noise=22, bump=2.2):
        n = Image.effect_noise((T // 8, T // 8), noise).resize(s.im.size, Image.BICUBIC).filter(ImageFilter.GaussianBlur(6)).convert("RGB"); im = ImageChops.multiply(s.im, n.point(lambda v: 236 + (v - 128) // 6))
        # kabartmanın çukuru renge de işlenir: dikiş dipleri ve cep kenarları koyulaşır
        occ = ImageChops.subtract(s.hm.filter(ImageFilter.GaussianBlur(10)), s.hm.filter(ImageFilter.GaussianBlur(2))).point(lambda v: 255 - min(90, v * 2)); im = ImageChops.multiply(im, Image.merge("RGB", (occ, occ, occ)))
        d = ImageDraw.Draw(im); e = ImageDraw.Draw(s.hm); e.rectangle((0, (T - 30) * SS, T * SS, T * SS), fill=128)
        for i, c in enumerate(strip): d.rectangle((i * 64 * SS, (T - 28) * SS, (i + 1) * 64 * SS, T * SS), fill=c)
        im.resize((out, out), Image.LANCZOS).save(path)
        import numpy as np
        h = np.asarray(s.hm.filter(ImageFilter.GaussianBlur(2.2)).resize((out, out), Image.LANCZOS), dtype=np.float32) / 255.0; gx = np.gradient(h, axis=1) * bump * 4; gy = np.gradient(h, axis=0) * bump * 4
        nz = 1 / np.sqrt(gx * gx + gy * gy + 1); nm = np.stack([-gx * nz, gy * nz, nz], -1) * .5 + .5; Image.fromarray((nm * 255).astype("uint8")).save(path.replace("_basecolor", "_normal"))


def rgb(c): c = c.lstrip("#"); return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))
def shade(c, k): return "#%02X%02X%02X" % tuple(max(0, min(255, int(v * k))) for v in rgb(c))


def star(d, x, y, r, c, rot=0.0, n=5, k=.5): d.polygon([(x + math.sin(rot + i * math.pi / n) * (r if i % 2 == 0 else r * k), y - math.cos(rot + i * math.pi / n) * (r if i % 2 == 0 else r * k)) for i in range(2 * n)], fill=c)


def anchor(s, row, b, x, t, r, c):
    k = r * s.H / s.h; s.line(row, b, [(x, t - k), (x, t + k * .7)], c, r * .24, 190); s.line(row, b, [(x - r * .5, t + k * .38), (x + r * .5, t + k * .38)], c, r * .22, 190); s.dot(row, b, x, t + k * .92, r * .30, c, 190)
    s.line(row, b, [(x + math.sin(a) * r * .95, t - k * .05 - math.cos(a) * k * .95) for a in [(-1.25 + i * .25) for i in range(11)]], c, r * .24, 190)


def flower(d, x, y, r, c, core, rot):
    for i in range(5):
        a = rot + i * 1.2566; px, py = x + math.cos(a) * r * .62, y + math.sin(a) * r * .62; d.ellipse((px - r * .52, py - r * .52, px + r * .52, py + r * .52), fill=c); d.line((x, y, x + math.cos(a) * r * .95, y + math.sin(a) * r * .95), fill=shade(c, .80), width=max(1, int(r * .09)))
    d.ellipse((x - r * .24, y - r * .24, x + r * .24, y + r * .24), fill=core)


def leaf(d, x, y, r, c, rot):
    p = [(math.cos(rot) * u - math.sin(rot) * v, math.sin(rot) * u + math.cos(rot) * v) for u, v in [(-1, 0), (-.5, -.36), (.1, -.40), (.65, -.2), (1, 0), (.65, .2), (.1, .40), (-.5, .36)]]; d.polygon([(x + a * r, y + b * r) for a, b in p], fill=c); d.line((x - math.cos(rot) * r, y - math.sin(rot) * r, x + math.cos(rot) * r * .9, y + math.sin(rot) * r * .9), fill=shade(c, .74), width=max(1, int(r * .08)))


# kol boyu (0,5 kısa · 1,75 uzun), paça (None şort · 1 bilek), yalnız üst mü, şerit: biye üst, biye alt, düğme, vurgu · düğmeler: (x, h, yarıçap)
GIYSI = {
    "shirt_stripes": ("0.62", None, True, ["#D8453B", "#D8453B", "#FFE9BF", "#FFFFFF"], []),
    "shirt_hawaii": ("0.66", None, True, ["#5BA23A", "#5BA23A", "#FFF1CC", "#FFFFFF"], [(0, .22, .010), (0, .46, .010), (0, .70, .010)]),
    "hoodie_soft": ("1.7", None, True, ["#A88AD0", "#A88AD0", "#FFF3DA", "#FFFFFF"], [(-.045, .60, .010), (.045, .56, .010)]),
    "raincoat": ("1.7", None, True, ["#E7A417", "#E7A417", "#2E8E9E", "#FFFFFF"], [(.035, .20, .013), (.035, .46, .013), (.035, .72, .013)]),
    "vest_explorer": ("0.6", None, True, ["#FFF2D2", "#FFF2D2", "#D9A648", "#FFFFFF"], []),
    "apron_sailor": ("0.55", None, True, ["#FFFFFF", "#24508A", "#FFC93C", "#FFFFFF"], [(-.075, .74, .013), (.075, .74, .013)]),
    "set_captain": ("1.7", "0.8", False, ["#FFC93C", "#FFFFFF", "#FFC93C", "#FFFFFF"], [(-.05, .18, .012), (.05, .18, .012), (-.05, .42, .012), (.05, .42, .012), (-.055, .66, .012), (.055, .66, .012)]),
    "outfit_kite": ("1.7", "0.8", False, ["#FFD15C", "#1F3F66", "#FFFFFF", "#FFFFFF"], [(0, .84, .010)]),
    "outfit_knit": ("1.7", "0.75", False, ["#E4573D", "#7A5536", "#FFF1CC", "#FFFFFF"], []),
    "outfit_maestro": ("1.7", "0.9", False, ["#FFFFFF", "#26303F", "#FFC93C", "#E4573D"], [(-.05, .30, .011), (.05, .30, .011), (0, .56, .008)]),
    "outfit_bee": ("1.7", "0.9", False, ["#F2A72C", "#F2A72C", "#F2A72C", "#FFFFFF"], [(0, .24, .011), (0, .48, .011), (0, .72, .011)]),
}


def paint(sid, frames, z, path, SQ, PAD):
    s = Bez(frames, z, SQ, PAD); F, B = 0, 1
    if sid == "shirt_stripes":
        s.both(0, "#FFF7E8"); t = .06
        while t < 1.5:
            for b in (F, B): s.rect(0, b, -1, t, 1, t + .085, "#D8453B", 138)
            t += .185
        s.dot(0, F, .085, .70, .036, "#FFF7E8", 170); anchor(s, 0, F, .085, .70, .024, "#24508A")
    elif sid == "shirt_hawaii":
        s.both(0, "#79BE48"); cs = ["#FF9A3D", "#FFC94F", "#FFF4E3", "#FF7F3F"]
        def f(x, y, k, st):
            leaf(s.d, x + st * .30, y + st * .22, st * .40, "#2F8A3E", k * .9); leaf(s.d, x - st * .30, y + st * .10, st * .36, "#A8DB5E", k * 1.7 + 1); leaf(s.d, x + st * .05, y - st * .36, st * .30, "#3E9B46", k + 2.2)
            flower(s.d, x, y, st * (.34 if k % 2 else .28), cs[k % 4], "#FFE48A" if cs[k % 4] != "#FFC94F" else "#E4573D", k * .7)
        s.scatter(0, .135, f); s.line(0, F, [(0, -.3), (0, 1.0)], "#4E9636", .005, 90); s.poly(0, F, [(-.075, 1.15), (0, .80), (.075, 1.15)], "#3F8236", 100)
        for q in (-1, 1): s.poly(0, F, [(q * .012, .80), (q * .115, .86), (q * .13, 1.12), (q * .06, 1.15)], "#98D158", 185); s.stitch(0, F, [(q * .025, .835), (q * .105, .88)])
    elif sid == "hoodie_soft":
        s.both(0, "#B79CDE"); s.r.seed(3)
        for _ in range(5200): x, y = s.r.uniform(0, T * SS), s.r.uniform(0, 496 * SS); s.d.line((x, y, x + s.r.uniform(-9, 9), y + s.r.uniform(4, 14)), fill=s.r.choice(["#C6AEE8", "#A98CD2", "#D3C0EE"]), width=2)
        s.rib(0, -.2, .10, "#9C7FC8"); s.poly(0, F, [(-.145, .13), (-.145, .30), (-.095, .47), (.095, .47), (.145, .30), (.145, .13)], "#A98CD2", 165); s.stitch(0, F, [(-.138, .15), (-.138, .30), (-.09, .455), (.09, .455), (.138, .30), (.138, .15)], "#F3E9FF")
        for q in (-1, 1): s.line(0, F, [(q * .045, 1.02), (q * .05, .80), (q * .045, .60 if q < 0 else .56)], "#FFF3DA", .010, 210); s.line(0, B, [(q * .14, 1.1), (q * .10, .72), (0, .58)], "#9C7FC8", .02, 175)
        x, y = s.at(0, F, .0, s.zz(0, .66)); star(s.d, x, y, s.ln(0, .036), "#FFD45C", .15); s.poly(0, B, [(-.13, 1.1), (-.10, .72), (0, .60), (.10, .72), (.13, 1.1)], "#A98CD2", 165)
    elif sid == "raincoat":
        s.both(0, "#FFC21F"); s.line(0, F, [(0, -.3), (0, 1.1)], "#C98A0C", .008, 84); s.stitch(0, F, [(.070, -.2), (.070, 1.0)], "#FFF0B8")
        for b in (F, B): s.rect(0, b, -1, .055, 1, .115, "#EAF4F6", 150); s.rect(0, b, -1, .115, 1, .125, "#C98A0C", 100); s.stitch(0, b, [(-.5, .025), (.5, .025)], "#FFF0B8"); s.line(0, b, [(-.5, .80), (.5, .80)], "#E2A311", .006, 90); s.stitch(0, b, [(-.5, .825), (.5, .825)], "#FFF0B8")
        for q in (-1, 1): s.pocket(0, F, q * .105, .19, .085, .27, "#FFCB3D", "#FFD867")
        x, y = s.at(0, B, 0, s.zz(0, .50)); r = s.ln(0, .05); s.d.ellipse((x - r, y - r * .1, x + r, y + r), fill="#2E8E9E"); s.d.polygon([(x - r * .72, y + r * .1), (x, y - r * 1.25), (x + r * .72, y + r * .1)], fill="#2E8E9E"); s.d.ellipse((x - r * .5, y + r * .1, x - r * .05, y + r * .65), fill="#8FD7DE")
    elif sid == "vest_explorer":
        s.both(0, "#FFF2D2"); sh = .155
        for b in (F, B):
            s.poly(0, b, [(-sh, -.3), (-sh, .55), (-sh * .86, 1.2), (sh * .86, 1.2), (sh, .55), (sh, -.3)], "#B58A50", 150)
            for q in (-1, 1): s.stitch(0, b, [(q * (sh - .010), -.2), (q * (sh - .010), .55), (q * (sh * .86 - .010), 1.1)])
        s.poly(0, F, [(-.055, 1.2), (0, .62), (.055, 1.2)], "#FFF2D2", 118); s.line(0, F, [(0, -.3), (0, .62)], "#7C5A2E", .012, 90); s.line(0, F, [(0, -.3), (0, .62)], "#E8D9B0", .005, 170, .012)
        for q in (-1, 1): s.pocket(0, F, q * .083, .08, .095, .27, "#C79B5E", "#D6AD72"); s.pocket(0, F, q * .088, .50, .068, .17, "#C79B5E", "#D6AD72")
        s.line(0, B, [(-.15, .62), (.15, .62)], "#8E6A38", .008, 100); s.dot(0, B, 0, .40, .058, "#8E6A38", 150); s.dot(0, B, 0, .40, .050, "#FFF2D2", 170); x, y = s.at(0, B, 0, s.zz(0, .40)); star(s.d, x, y, s.ln(0, .044), "#E4573D", 0, 4, .32); s.dot(0, B, 0, .40, .010, "#24508A")
    elif sid == "apron_sailor":
        s.both(0, "#FFFFFF"); t = .02
        while t < 1.5:
            for b in (F, B): s.rect(0, b, -1, t, 1, t + .035, "#7FB2E5")
            t += .12
        s.poly(0, F, [(-.19, -.4), (-.19, .16), (-.10, .40), (-.095, .84), (.095, .84), (.10, .40), (.19, .16), (.19, -.4)], "#24508A", 175); s.stitch(0, F, [(-.18, -.3), (-.18, .16), (-.090, .39), (-.085, .81), (.085, .81), (.090, .39), (.18, .16), (.18, -.3)])
        for q in (-1, 1): s.line(0, F, [(q * .075, .76), (q * .085, 1.3)], "#1B3F70", .026, 175); s.line(0, B, [(q * .10, 1.3), (-q * .12, .12)], "#1B3F70", .026, 175)
        s.pocket(0, F, 0, .12, .125, .25, "#2F62A6"); anchor(s, 0, F, 0, .245, .030, "#FFC93C"); s.rect(0, B, -1, .06, 1, .16, "#24508A", 175)
        for q in (-1, 1): s.poly(0, B, [(0, .11), (q * .075, .26), (q * .085, .02)], "#2F62A6", 200)
        s.dot(0, B, 0, .115, .018, "#1B3F70", 220)
    elif sid == "set_captain":
        s.both(0, "#23406F"); s.both(1, "#FBF6EA"); s.poly(0, F, [(-.08, 1.2), (0, .70), (.08, 1.2)], "#FFFFFF", 110); s.poly(0, F, [(-.016, 1.0), (.016, 1.0), (.02, .76), (0, .70), (-.02, .76)], "#E4573D", 160); s.line(0, F, [(.0, -.3), (0, .70)], "#142A4D", .006, 90)
        for q in (-1, 1): s.poly(0, F, [(0, .70), (q * .055, .72), (q * .125, 1.2), (q * .075, 1.2)], "#1A335C", 180); s.stitch(0, F, [(q * .012, .72), (q * .05, .74), (q * .10, 1.05)], "#FFC93C"); s.pocket(0, F, q * .105, .10, .07, .13, "#2B4C82"); s.line(1, F, [(q * .07, 0), (q * .07, 1)], "#E3DAC4", .006, 100)
        for b in (F, B):
            s.rect(0, b, -1, -.3, 1, .05, "#1A335C", 160)
            for q in (-1, 1):
                for k in (0, 1, 2): a = q * (.30 + k * .022); s.poly(0, b, [(a - .006, -.4), (a + .006, -.4), (a + .006, 1.2), (a - .006, 1.2)], "#FFC93C", 180)
        anchor(s, 0, B, 0, .52, .055, "#FFC93C")
    elif sid == "outfit_kite":
        s.both(0, "#1FA8B5"); s.both(1, "#24466F")
        for b in (F, B):
            m = 1 if b == F else -1; s.poly(0, b, [(-.6 * m, .46), (.6 * m, .86), (.6 * m, 1.6), (-.6 * m, 1.6)], "#FFD15C", 128); s.poly(0, b, [(-.6 * m, .34), (.6 * m, .74), (.6 * m, .86), (-.6 * m, .46)], "#F2673F", 128); s.poly(0, b, [(-.6 * m, .295), (.6 * m, .695), (.6 * m, .74), (-.6 * m, .34)], "#FFFFFF", 128)
            for t in (.295, .46): s.stitch(0, b, [(-.6 * m, t), (.6 * m, t + .4)], "#FFFFFF")
            s.rib(0, -.3, .07, "#17808B")
            for q in (-1, 1): s.rect(1, b, q * .13 - .022, -1, q * .13 + .022, 1.2, "#FFD15C", 140)
        s.line(0, F, [(0, -.3), (0, 1.1)], "#12505A", .014, 90); s.line(0, F, [(0, -.3), (0, 1.1)], "#EAF6F7", .006, 180, .012)
        for q in (-1, 1): s.line(0, F, [(q * .07, .16), (q * .12, .36)], "#12505A", .010, 90); s.stitch(0, F, [(q * .085, .15), (q * .135, .36)], "#CFF2F4"); s.pocket(1, F, q * .075, .52, .055, .30, "#2F5C8F")
        c, w, k = .30, .062, s.H / s.h; s.poly(0, B, [(0, c - w * 1.25 * k), (-w, c + .02), (0, c + w * k), (w, c + .02)], "#FFFFFF", 175); s.poly(0, B, [(0, c - w * 1.05 * k), (-w * .84, c + .02), (0, c + .02)], "#F2673F", 185); s.poly(0, B, [(0, c + w * .84 * k), (w * .84, c + .02), (0, c + .02)], "#FFD15C", 185); s.poly(0, B, [(0, c - w * 1.05 * k), (w * .84, c + .02), (0, c + .02)], "#17808B", 185); s.poly(0, B, [(0, c + w * .84 * k), (-w * .84, c + .02), (0, c + .02)], "#8FD36A", 185)
    elif sid == "outfit_knit":
        s.both(0, "#2C5E93"); s.both(1, "#8A6240"); C = {"k": "#FFF3DA", "r": "#E4573D", "t": "#5CC6CF", "s": "#FFD15C"}
        s.grid(0, ["................", "k.......k.......", "kk.....kkk.....k", ".kk...kk.kk...kk", "..kkkkk...kkkkk."], .10, C)
        tall = s.h / s.H > .20; s.grid(0, ["r...", ".r.r"], .48 if not tall else .36, C)
        if tall: s.grid(0, ["....t.....", "..tttt..t.", ".tktttttt.", "..tttt..t.", "....t....."], .50, C); s.grid(0, ["k...", "...."], .84, C)
        else: s.grid(0, ["k.......", "........", "....k..."], .68, C)
        s.knit(0); s.rib(0, -.3, .06, "#E4573D", .018)
        for b in (F, B): s.stitch(1, b, [(-.5, .12), (.5, .12)])
        for q in (-1, 1): s.pocket(1, F, q * .075, .48, .06, .34, "#9B7049"); s.line(1, F, [(q * .125, -1), (q * .125, 1.2)], "#6B4A2C", .006, 90)
    elif sid == "outfit_maestro":
        s.both(0, "#145C66"); s.both(1, "#2D3A4C")
        for b in (F, B):
            x = -.6
            while x < .6: s.rect(1, b, x, -1, x + .006, 1.5, "#3E4E64"); x += .024
        s.poly(0, F, [(-.10, 1.3), (-.045, .16), (0, .08), (.045, .16), (.10, 1.3)], "#FFFDF6", 118)
        for k in range(4): s.line(0, F, [(-.05, .30 + k * .13), (.05, .30 + k * .13)], "#EDE6D6", .004, 100)
        for q in (-1, 1): s.poly(0, F, [(q * .045, .16), (q * .115, .52), (q * .145, .78), (q * .10, .80), (q * .14, 1.3), (q * .095, 1.3)], "#0E4750", 190); s.stitch(0, F, [(q * .056, .22), (q * .122, .54), (q * .146, .74)], "#F2C14E"); s.poly(0, F, [(0, .86), (q * .055, .95), (q * .058, .77)], "#E4573D", 215)
        s.dot(0, F, 0, .86, .013, "#B93E2A", 235); s.line(0, B, [(0, -.3), (0, .72)], "#0E4750", .007, 90); s.poly(0, B, [(-.045, -.3), (0, .10), (.045, -.3)], "#F2C14E", 120)
        for q in (-1, 1): s.dot(0, B, q * .05, .18, .012, "#F2C14E", 220); s.rect(0, F, q * .30 - .02, -.4, q * .30 + .02, 1.3, "#0E4750", 165); s.rect(0, B, q * .30 - .02, -.4, q * .30 + .02, 1.3, "#0E4750", 165)
        s.dot(0, F, -.118, .66, .013, "#F2C14E", 215); s.line(0, F, [(-.107, .66), (-.107, .80), (-.090, .77)], "#F2C14E", .006, 215)
    elif sid == "outfit_bee":
        s.both(0, "#FFF4DC"); s.both(1, "#FFF4DC"); k = s.H / s.h
        for b in (F, B):
            r = .034
            for j in range(4):
                for i in range(-14, 15):
                    if j == 3 and (i * 7 + b) % 3: continue
                    x = i * r * 1.75 + (r * .875 if j % 2 else 0); t = -.02 + j * r * 1.52 * k; s.poly(0, b, [(x + math.sin(a) * r, t + math.cos(a) * r * k) for a in [n * math.pi / 3 for n in range(6)]], "#D98A14", 120); s.poly(0, b, [(x + math.sin(a) * r * .84, t + math.cos(a) * r * .84 * k) for a in [n * math.pi / 3 for n in range(6)]], ["#FFC23A", "#FFB01F", "#FFD267"][(i * 5 + j) % 3], 190)
            s.stitch(1, b, [(-.5, .10), (.5, .10)], "#F2A72C")
            for q in (-1, 1): s.line(1, b, [(q * .13, -1), (q * .13, 1.2)], "#EAD9B4", .006, 90)
        s.line(0, F, [(0, .36), (0, 1.1)], "#E2CFA6", .006, 90); s.pocket(1, F, .075, .42, .06, .36, "#FFE9BD"); s.pocket(1, F, -.075, .42, .06, .36, "#FFE9BD")
        def bee(b, x, t, r):
            for q in (-1, 1): s.dot(0, b, x + q * r * .55, t + r * .95 * k, r * .52, "#CFEAF2", 170)
            a, e = s.at(0, b, x - r * 1.15, s.zz(0, t + r * .72 * k)), s.at(0, b, x + r * 1.15, s.zz(0, t - r * .72 * k)); s.d.ellipse((*a, *e), fill="#FFC23A"); s.e.ellipse((*a, *e), fill=205)
            for q in (-.30, .30): s.line(0, b, [(x + q * r, t - r * .60 * k), (x + q * r, t + r * .60 * k)], "#5A3A1C", r * .28)
            s.dot(0, b, x + r * .86, t + r * .12 * k, r * .12, "#3A2412")
        bee(F, -.085, .74, .034); bee(B, 0, .66, .075)
        for i in range(9): s.dot(0, B, -.09 - i * .012, .60 - .05 * math.sin(i * .7), .004, "#D98A14")
    s.save(path, GIYSI[sid][3])
