# Uygulama simgesinin oyun görseli (1024 × 1024): gün batımında kumsalda oturan Seki, elinde inci; palmiye, deniz feneri, deniz kabuğu ve
# deniz yıldızı. Ana fikir 23 Kasım 2026 simgesiyle aynı, karakter Seki (kullanıcı, 24 Aralık 2026). Kumsal ve deniz s1_kumsal'dan.
#   <bpy python> -I art/loading/simge.py -- art/icons/moyo_oyun/src_seki.png ornek=400 olcek=1
#   sonra python3 -I art/scripts/app_icon_moyo.py  (rozet) → Assets/_Pofi/Art/AppIcon.png
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from f_ortak import *
import kit2_v6 as K2
S1 = modul('s1_kumsal'); sd, sand_h, ripples, wave, sand_mat, sea_mat = S1.sd, S1.sand_h, S1.ripples, S1.wave, S1.sand_mat, S1.sea_mat

def inci(r):
    """Pembe sedefli inci: iki tonlu parlama + yumuşak yüzey altı."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=96, ring_count=48, radius=r); o = bpy.context.object; bpy.ops.object.shade_smooth()
    m, g = new_mat('inci'); lw = g.n.new('ShaderNodeLayerWeight'); lw.inputs[0].default_value = .42
    g.out(g.ramp(lw.outputs['Facing'], [(0., '#fff4ee'), (.30, '#ffdcd6'), (.55, '#eeaec4'), (.80, '#c79bdc'), (1., '#a9a6ec')]), .16, coat=.9)
    b = g.b; b.inputs['Subsurface Weight'].default_value = .25; b.inputs['Subsurface Radius'].default_value = (1, .7, .6); b.inputs['Subsurface Scale'].default_value = r * .4; b.inputs['Coat Roughness'].default_value = .04
    o.data.materials.clear(); o.data.materials.append(m); return o

def zemin(x, y): return float(sand_h(np.array([x], dtype=np.float32), np.array([y], dtype=np.float32))[0])

def simge():
    sc = scene(1024, 1024, view='Khronos PBR Neutral', look='None', exposure=0.0); cam = V((0, -2.75, .84)); tz = opt('tz', .60); S1.CAM = cam
    camera(cam, (0, 0, tz), opt('mm', 56.), focus=(0, -.2, .75), fstop=opt('f', 5.))
    # kum + deniz: s1_kumsal'ın biçimi, bu kameraya göre
    D, U = np.meshgrid(np.geomspace(.7, 14, 1500), np.linspace(-.5, .5, 1500), indexing='ij'); X = (cam.x + U * D).astype(np.float32); Y = (cam.y + D).astype(np.float32)
    d = sd(X, Y); r, rw = ripples(X, Y, d); Z = sand_h(X, Y) + .008 * r * rw; rr = np.hypot(X, Y + .1); Z += .014 * np.exp(-((rr - .42) / .08) ** 2) - .012 * np.exp(-(rr / .4) ** 4)
    mk = sand_mat(); nt = mk.node_tree; bg = nt.nodes['Principled BSDF'].inputs['Base Color']; hs = nt.nodes.new('ShaderNodeHueSaturation')      # gün batımında kum açık krem kalsın: Seki ondan ayrılır
    nt.links.new(bg.links[0].from_socket, hs.inputs['Color']); nt.links.new(hs.outputs['Color'], bg); hs.inputs['Saturation'].default_value = opt('kd', .62); hs.inputs['Value'].default_value = opt('kv', 1.12)
    grid('kum', X, Y, Z, mk, {'sd': d, 'rip': r * rw + (1 - rw) * .6, 'fp': np.zeros_like(X)})
    D, U = np.meshgrid(np.geomspace(2.6, 1500., 1300), np.linspace(-.6, .6, 1200), indexing='ij'); X = (cam.x + U * D).astype(np.float32); Y = (cam.y + D).astype(np.float32)
    d = sd(X, Y); h, cr, fo = wave(X, Y, d); h = h * ss(400, 60, d); grid('deniz', X, Y, h + np.where(d < -.12, -.3, .004), sea_mat(), {'sd': d, 'crest': cr, 'foam': fo})
    # Seki: kumda oturur, sol eli (resimde sağ) inciyi tutar, sağ eli selam verir
    ps = dict(LeftUpLeg=(-80, 0, 20), RightUpLeg=(-80, 0, -20), LeftLeg=(26, 0, 0), RightLeg=(26, 0, 0), LeftArm=(opt('la', -20.), opt('lb', -34.), 0), LeftForeArm=(0, opt('lf', -48.), 0), LeftHand=(0, opt('lh', -50.), 0),
              RightArm=(opt('ra', -10.), opt('rb', 80.), 0), Head=(opt('hx', 2.), 0, opt('hz', 5.)))
    ps.update({'ek_kuyruk%d' % i: (x * opt('kx', .7), y * opt('ky', -1.5), z * opt('kz', 1.35)) for i, (x, y, z) in enumerate(((34, 0, 40), (8, 0, 28), (0, 16, 0), (0, 30, 0), (0, 38, 0)))})      # kuyruk soldan yana çıkar, ucu yukarı kıvrılır
    kok, arm = okti('idle', 1, opt('boy', 1.42), (opt('x', -.05), 0, zemin(0, 0) - opt('bat', .06)), yaw=opt('yaw', 4.), pose=ps, yuz={'gulA': opt('gul', .35), 'awG': opt('ag', .45), 'bakR': opt('bak', .0)})
    r_ = opt('inci', .125); el = bone_pos(arm, 'LeftHand'); p = inci(r_); p.location = el + V((opt('ix', .11), opt('iy', -.05), opt('iz', .13)))
    log('el', tuple(round(float(q), 2) for q in el))
    # ön plan
    def koy(o, u, v, sink=0., rot=0., tilt=(0, 0)):
        q = frame_ground(u, v, .05); o.location = (q.x, q.y, zemin(q.x, q.y) + .006 - sink); o.rotation_euler = (tilt[0], tilt[1], rot); return o
    koy(CS.scallop('k1', .17, '#f4776a', 1), .125, .075, .006, .35, (.30, 0)); koy(K2.starfish('yildiz', .085, 3), .44, .085, -.004, .4, (.12, 0))
    koy(CS.conch('k2', .07, '#f3d3b4', 2), .605, .075, .0, 1.1); koy(CS.scallop('k3', .06, '#f9d9c8', 4), .95, .355, .0, -.6, (.2, 0))
    for i, (u, v, s, c) in enumerate(((.06, .30, .035, '#8f949c'), (.33, .07, .018, '#e8e1d6'), (.07, .05, .02, '#d8b9a0'), (.90, .33, .02, '#b9aaa0'), (.55, .15, .012, '#e8e1d6'))): koy(CS.pebble('t%d' % i, s, c, i), u, v, s * .2, i)
    # arka plan: soldan girip üst köşeyi dolduran palmiye, sağda adacık + fener
    model('palm', (opt('px', -1.72), opt('py', 2.7), .0), h=opt('ph', 2.75), yaw=opt('pr', 40.), rough=.55)
    o_, yon = frame_ray(opt('fu', .885), opt('fv', .615)); q = o_ + yon * 40; rk = rock_soft('ada', moss=('#4f8f2c', '#a4d04a'))
    for i, (dx, w) in enumerate(((0, 4.0), (-2.4, 2.8), (2.5, 3.0))): o = K.boulder('ad%d' % i, (w, w * .8, w * .5), 50 + i, cuts=8, mat=rk, bevel=.2, top_flat=.4); o.location = (q.x + dx, q.y, .1)
    model('b_lighthouse', (q.x + .9, q.y, .75), h=opt('fh', 6.4), yaw=20, rough=.5)
    model('b_hut', (q.x - 1.7, q.y - .6, .62), h=2.3, yaw=205, rough=.6)                                       # ada yaşamı: kulübe, palmiyeler, yelkenli
    for i, (dx, dy, h_) in enumerate(((-3.0, .3, 2.9), (2.7, -.3, 2.6), (-.4, 1.2, 3.3))): CS.toy_palm('pa%d' % i, (q.x + dx, q.y + dy, .4), h_, 60 + i, 70 * i, lean=.25, nfr=9)
    o_, yon = frame_ray(opt('yu', .16), .615); q2 = o_ + yon * 34; model('fn_boat_a', (q2.x, q2.y, -.15), h=3.4, yaw=62, rough=.5)
    # gün batımı: güneş başın sağ arkasında; yüz önden yumuşak dolguyla aydınlanır
    az = opt('az', 9.); gd = V((math.sin(math.radians(az)), math.cos(math.radians(az)), .055)); sun(13, az + 38, opt('gunes', 4.2), 2., opt('gr_', '#fff2e0'))
    light('AREA', (-1.7, -3.1, 2.7), opt('yuz', 80.), '#fff0e0', 1.8, target=(0, 0, .8)); light('AREA', (1.9, -2.6, 1.6), opt('yuz2', 26.), '#ffd9c8', 1.6, target=(0, 0, .8))
    light('AREA', (1.6, 2.4, 2.3), opt('kenar', 120.), '#ffc890', 1.2, target=(0, 0, .8), visible=False)     # arkadan sıcak kenar ışığı
    sky([(0., '#ffd98c'), (.035, '#ffb27a'), (.09, '#fb8590'), (.18, '#d768a8'), (.32, '#9558b8'), (.55, '#6a4fb4'), (1., '#4a46a8')], 1., amb='#e6dcf0', amb_strength=opt('dolgu', .85), sun_dir=gd, glow='#fff6c8', glow_amt=1.1, glow_pow=60, wisps=.35, wisp_col='#ffd9a8')
    q = cam + gd.normalized() * 1200; bpy.ops.mesh.primitive_circle_add(vertices=96, radius=opt('gr', 62.), fill_type='NGON', location=q); gu = bpy.context.object; gu.rotation_euler = (math.radians(90), 0, -math.radians(az))
    m, g = new_mat('gunes'); g.b.inputs['Emission Color'].default_value = C('#fff3b8'); g.b.inputs['Emission Strength'].default_value = 2.2; g.b.inputs['Base Color'].default_value = (0, 0, 0, 1); gu.data.materials.append(m); gu.visible_shadow = False
    render()
if __name__ == '__main__': simge()
