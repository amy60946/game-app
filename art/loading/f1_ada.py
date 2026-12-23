# Açılış filmi 1. kare: altın saatte Işık Adası — fener yanık, pencereler ılık, bacalar tüter, kumsalda adalılar, koyda yunuslar (film_1_ada.jpg).
#   önce arazi: <python> art/code3d/v6/terrain_v6.py <YUK_ONBELLEK>/ada/ada.npz · bulut levhaları: hepsi.sh (a1–a4)
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from f_ortak import *

def semsiye(p, h, r, egim, renk=('#e8503a', '#fff3dc')):
    """Kumsal şemsiyesi: sekiz dilimli, kenarı fistolu, dilim dilim iki renk; altında örtü."""
    m, g = new_mat('semsiye'); q = xyz(g); a = g.math('ARCTAN2', q[1], q[0]); k = g.math('GREATER_THAN', g.math('SINE', g.math('MULTIPLY', a, 5.)), 0.); g.out(g.mix(k, renk[0], renk[1]), .7); md, g = new_mat('direk'); g.out('#c99355', .6); mo, g = new_mat('ortu'); x = xyz(g)[0]; g.out(g.mix(g.math('GREATER_THAN', g.math('SINE', g.math('MULTIPLY', x, 7.)), .1), renk[1], renk[0]), .85)
    pr = [(r * math.sin(t * 1.25) / math.sin(1.25), h - r * .62 * (1 - math.cos(t * 1.25)) / (1 - math.cos(1.25)) * .75) for t in np.linspace(.01, 1, 16)]
    def fisto(a, u): return 1 - .06 * u ** 2 * np.abs(np.sin(a * 5))
    L = [B.lathe_mesh('sem', pr, 120, m, fisto), B.tube('dr', [(0, 0, -.6, .07), (0, 0, h * .5, .07), (0, 0, h + .3, .06)], md, n=20, na=10)]; gr = group('semsiye', L); gr.location = p; gr.rotation_euler = (math.radians(egim[0]), math.radians(egim[1]), 0)
    bpy.ops.mesh.primitive_cube_add(size=1, location=(p[0] + 1.2, p[1] - 1.6, p[2] + .08)); o = bpy.context.object; o.scale = (3.4, 2.2, .08); o.rotation_euler = (0, 0, .2); o.data.materials.append(mo)

def kale(p, s):
    """Kumdan kale: mazgallı dört köşe kulesi, sivri çatılı orta kule, alçak sur, bayrak."""
    m, g = new_mat('kale'); n = g.noise(g.obj(), 9., 5, .7); g.out(g.ramp(n, [(.3, '#c08c4e'), (.7, '#edc98e')]), .95, g.bump(g.noise(g.obj(), 40., 3), .5, .05)); mb, g = new_mat('bayrak'); g.out('#e8503a', .7); g.b.inputs['Emission Color'].default_value = C('#e8503a'); g.b.inputs['Emission Strength'].default_value = .25; L = []
    for x, y, r, h in ((-1.25, -1.1, .42, 1.5), (1.25, -1.1, .42, 1.5), (1.25, 1.1, .42, 1.6), (-1.25, 1.1, .42, 1.6), (0, .1, .66, 2.3)):
        o = B.lathe_mesh('kule', [(r * 1.12, 0), (r * .92, h * .72), (r * 1.18, h * .76), (r * 1.18, h), (r * .8, h), (r * .78, h * .92), (.01, h * .92)], 48, m, lambda a, u: 1 - (.30 * (np.sin(a * 5) > .2) if .55 < u < .7 else 0)); o.location = (x, y, 0); L.append(o)
    L.append(B.lathe_mesh('cati', [(.80, 2.2), (.02, 3.7)], 32, m))
    for x, y, w, d in ((0, -1.1, 2.3, .28), (0, 1.1, 2.3, .28), (-1.25, 0, .28, 2.), (1.25, 0, .28, 2.)): bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, .32)); o = bpy.context.object; o.scale = (w, d, .7); o.data.materials.append(m); L.append(o)
    L += [B.raw_mesh('byr', [(0, .1, 4.3), (1.1, .1, 4.65), (0, .1, 5.0)], [(0, 1, 2)], mb), B.tube('byd', [(0, .1, 3.5, .04), (0, .1, 4.3, .04), (0, .1, 5.05, .04)], m, n=10, na=8)]; gr = group('kale', L); gr.location = p; gr.scale = (s, s, s); gr.rotation_euler = (0, 0, .35)

def kuyruk(p, boy, yaw):
    """Suya dalan balinanın kuyruğu: incelen gövde + iki yana kıvrılan yassı yüzgeç, voksel ile tek parça."""
    m, g = new_mat('balina'); g.out(g.mix(g.rng(g.noise(g.obj(), .35, 4), .35, .7), '#3f63b4', '#6d95da'), .32, g.bump(g.noise(g.obj(), 1.6, 3), .25, .05), coat=.6)
    L = []
    def b(x, y, z, r): L.append(B.ball('bk', (x, y, z), r, m, seg=20))
    for t in np.linspace(-.25, 1, 26): r = boy * (.34 * (1 - max(t, 0)) ** 1.25 + .055); b(0, -boy * .10 * t * t, boy * .92 * t, (r, r * .82, boy * .09))
    for s_ in (-1, 1):
        for t in np.linspace(0, 1, 30):
            x = s_ * boy * .86 * t; z_ = boy * (.93 + .40 * math.sin(t * 1.9) - .13 * t * t); w = boy * (.25 * math.sin(math.pi * min(1, .28 + .70 * t)) ** .9 + .015); b(x, -boy * (.10 + .10 * t * t), z_, (boy * .06, boy * (.060 - .035 * t), w))
    bpy.context.view_layer.update(); V_, F_ = [], []
    for o in L:
        n = len(V_); V_ += [tuple(o.matrix_world @ v.co) for v in o.data.vertices]; F_ += [tuple(n + i for i in f.vertices) for f in o.data.polygons]; bpy.data.objects.remove(o)
    k = B.raw_mesh('kuyruk', V_, F_, m); r = k.modifiers.new('v', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = boy * .014; r.use_smooth_shade = True; y = k.modifiers.new('s', 'SMOOTH'); y.factor = .5; y.iterations = 14; k.location = p; k.rotation_euler = (math.radians(-6), math.radians(5), yaw); return k

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=opt('poz', 0.), bounces=6); sc.cycles.transparent_max_bounces = 20
    CAM = V([float(q) for q in opt('kam', '16,-140,48').split(',')]); TGT = V([float(q) for q in opt('bak', '12,-10,8').split(',')])
    camera(CAM, TGT, opt('lens', 28.), focus=opt('odak', 95.), fstop=.35); sc.camera.data.clip_end = 90000; S5 = modul('s5_ada'); S5.HEAD = math.atan2(-(TGT - CAM).x, (TGT - CAM).y); HD = math.degrees(S5.HEAD)
    # ------------------------------------------------- ada: evlerin önü açılır, köye iki ev daha
    L, P, lamba = ada_kur(dict(BUYUK, region_lighthouse=2.75), guc=14000., sil=((3, 17, -46, -33), (-31, -8, -41, -28), (-47, -31, -47, -27), (32, 50, -47, -30), (-12, 14, -56, -43), (16, 33, -87, -71), (22, 30, -52, -46)))
    H = lambda x, y: float(L.height(x, y)); S5.sea_look(bpy.data.materials['sea_m'])
    evler = [yapi('b_home', (-38.5, -33.5, H(-38.5, -33.5) - .1), 14.5, 24, cati=.0), yapi('b_home', (40.5, -36, H(40.5, -36) - .1), 14, -20, cati=.60), yapi('b_hut', (16.5, -36.5, H(16.5, -36.5) - .1), 11.5, -12)]
    # bacalar: ince, rüzgârla sağa yatan duman (model uzayında baca tepesi: .75, 1.2, 4.0)
    bpy.context.view_layer.update(); ev = [o for o in bpy.data.objects if o.name.startswith('b_home') and o.type == 'EMPTY']
    for i, o in enumerate(ev): duman(o.matrix_world @ V((.76, 1.18, 3.95)), 13 + i, .42, 1.7, (.9, .3), yog=.42, tohum=i)
    for x, y, z, e, c in ((-22, -29, 5, 260, '#ffb45a'), (-15, -21, 4, 240, '#ffae52'), (0, -39.5, 3.4, 150, '#ffc070'), (75, -17, 4, 200, '#ffb45a'), (-11, 42, 4, 260, '#ffc070'), (16.5, -43, 2.8, 110, '#ffc070')): light('POINT', (x, y, H(x, y) + z), e, c, .5)
    log('yapılar')
    # ------------------------------------------------- kumsalda adalılar: ateş başı şenliği
    s = opt('boy', 4.7)
    model('res_kiskac', (5.6, -56.0, H(5.6, -56.0) - .05), h=1.16 * s, yaw=22, rough=.42, coat=.3); model('res_tosbi', (16.4, -56.2, H(16.4, -56.2) - .05), h=1.30 * s, yaw=-30, rough=.55)
    pt = (-2.2, -51.6); hs = (24.0, -52.2); model('res_pitir', (*pt, H(*pt) - .2), h=2.75 * s, yaw=14, rough=.6); model('res_hisir', (*hs, H(*hs) - .2), h=2.45 * s, yaw=-14, rough=.6)
    mv = model('res_mavi', frame_at(.365, .775, 118.), h=1.25 * s, yaw=36, tilt=(22, -14), rough=.6); kanat_ac(mv, 80); model('res_pus', (24, -44, 20.5), h=1.15 * s, yaw=-10, rough=.85)
    at = bpy.data.collections.new('ates'); K.srgb; import kit2_v6 as K2; K2.campfire_v2('ates', col=at, seed=6, scale=2.3); inst(at, (11, -57.2, H(11, -57.2) - .05)); light('POINT', (11, -58.2, H(11, -57) + 2.6), 420, '#ff9a4a', .8)
    isik_dizisi((-2.0, -52.4, H(*pt) + 8.6), (24, -53, H(*hs) + 7.6), 2.9, 17, .36)
    model('p_crates', (1.2, -58.0, H(1.2, -58) - .05), w=3.4, yaw=20); model('p_crates', (20.8, -57.6, H(20.8, -57.6) - .05), w=3.0, yaw=-60); model('p_boat', (-17, -56.5, H(-17, -56.5) - .1), w=9, yaw=60); model('p_coconut', (3.6, -60, H(3.6, -60)), w=1.0); model('p_coconut', (18.6, -59.4, H(18.6, -59.4)), w=.9)
    for i, (x, y, a) in enumerate(((-6, -57.4, 30), (-24.5, -57, -20), (28.5, -56.8, 60))): c = model('p_crab', (x, y, H(x, y)), w=2.0, yaw=a)
    semsiye((-9.5, -53.6, H(-9.5, -53.6)), 5.2, 3.6, (12, -8)); semsiye((31, -53.5, H(31, -53.5)), 4.6, 3.1, (8, 12), ('#2fa8b8', '#fff3dc')); kale((-13.2, -58.6, H(-13.2, -58.6) - .05), 1.5)
    log('adalılar')
    # ------------------------------------------------- tekneler, yunuslar, balina kuyruğu
    for m_, x, y, h, a in (('fn_boat_a', 29.5, -70.5, 13., 62), ('fn_boat_b', 53.5, -69, 10.5, -28), ('fn_boat_c', 60, -56, 9., 35), ('fn_boat_a', 88, -44, 11., 110)): model(m_, (x, y, -.7), h=h, yaw=a, rough=.5)
    for i, (u, v, sz, pi, ya) in enumerate(((.225, .045, 9.5, -30, 96), (.128, .075, 8.5, 26, 96))):
        p = frame_ground(u, v, 0.); d = model('sf_dolphin', p + V((0, 0, 1.0)), w=sz, rough=.35, coat=.3); d.rotation_euler = (math.radians(pi), 0, math.radians(ya)); serpinti(p + V((3.4 if i == 0 else -3.2, 0, -.2)), 1.5, 3600, 4.2, (0, 0, 0), 3 + i, '#f4fbff', .05, 1.6)
    pw = frame_ground(.872, .60, 0.); kuyruk(pw, 9.5, math.radians(12)); serpinti(pw, 5.5, 9000, 9., (0, 0, 0), 5, '#f4fbff', .05, 3.6); log('deniz')
    # ------------------------------------------------- fener huzmesi
    f = (TGT - CAM).normalized(); rt = V((f.y, -f.x, 0)).normalized(); S5.beam(lamba, -rt * 1. - f * .34 + V((0, 0, .02)), 150, 1.1, 15, opt('hz', .85)); S5.beam(lamba, rt * 1. + f * .30 + V((0, 0, .05)), 110, 1.1, 12, opt('hz', .85))
    # ------------------------------------------------- ön plan: bulanık palmiye yaprakları (sol alt, sağ üst)
    on_yaprak('onp', frame_at(-.07, -.12, 5.), 3., 41); on_yaprak('onp2', frame_at(1.10, 1.13, 6.5), 3., 44)
    ix, iy = 24., -79.                                                   # kum adacığı: kaya, çalı
    for i, (dx, dy, k) in enumerate(((-3.2, 1.0, 1.9), (-1.6, 2.4, 1.2), (3.4, .6, 1.6), (.4, 1.6, 2.4), (2.0, 2.8, 1.0))): inst(P['boulder'][i], (ix + dx, iy + dy, H(ix + dx, iy + dy) - k * .25), k, (0, 0, i * 1.7))
    for dx, dy, k in ((-.9, .8, 1.3), (2.2, .4, 1.0), (4.6, 1.6, .9)): inst(P['bush'][0], (ix + dx, iy + dy, H(ix + dx, iy + dy) - .2), k)
    for dx, dy, k in ((-1.5, 3.5, .42), (2.6, 3.2, .34)): inst(P['palm2'][0], (ix + dx, iy + dy, H(ix + dx, iy + dy) - .2), k, (0, 0, dx))
    # ------------------------------------------------- ışık + gök
    gaz = opt('gaz', -62.); sun(opt('gy', 17.), gaz, opt('gunes', 6.2), 1.2, '#ffb465'); fl, _ = sun(35, 160, opt('dolgu2', 1.1), 25, '#ffdcc0'); fl.data.cycles.cast_shadow = False; fl.visible_glossy = False
    gd = V((math.sin(math.radians(-22)) * math.cos(math.radians(3)), math.cos(math.radians(-22)) * math.cos(math.radians(3)), math.sin(math.radians(3))))
    sky([(0.0, '#ffe2a0'), (.05, '#ffcf86'), (.13, '#ffb878'), (.26, '#f2a08c'), (.5, '#8f9ad8'), (1., '#4a6ec4')], 1., amb='#b3b0e2', amb_strength=opt('dolgu', .8), sun_dir=gd, glow='#fff3c0', glow_amt=1., glow_pow=40, wisps=.5, wisp_col='#fff0cc')
    parilti(gd, opt('yakamoz', 5.), 60.); hz = '#ffd9a0'
    for n, u, v, w_, hk, fp in (('a3', .10, .93, .50, .55, 0), ('a3', .52, .925, .46, .60, 1), ('a3', .88, .93, .46, .55, 0), ('a1', .30, .95, .34, .40, 1), ('a2', .74, .97, .36, .34, 0), ('a1', 1.0, .985, .36, .30, 1)): plate('bl%s%d' % (n, int(u * 100)), bulut(n), u, v, 21000 - 9000 * (1 - hk), w_, 1.04, haze=(hz, hk), flip=bool(fp), lift=.22, lift_col='#ffc890', soft=.12)
    volume_box((10, 10, 22), (420, 330, 48), opt('pus', .0007), '#ffcf96', .45)
    if opt('kaydet', ''): bpy.ops.wm.save_as_mainfile(filepath=opt('kaydet', ''))
    render()
main()
