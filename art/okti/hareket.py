"""Kliplerin üstüne eklenen hareket: büyük kafaya çarpan kolun açılması, baş kollarının yaylanması, göz kapağı.
Oyundaki karşılığı aynı tabloyu kullanır; burada yalnız çizim ve denetim için uygulanır."""
import math
from mathutils import Matrix, Quaternion, Vector

# (evre, klip) -> [(kemik, eksen, derece)]: dinlenme duruşundaki dünya ekseninde, klibin açısının üstüne; ('kemik', 'az', oran) bükülmeyi o orana indirir
EK = {('yavru', 'wave'): [('RightForeArm', 'az', .5), ('RightArm', (0, 1, 0), -45), ('RightArm', (0, 0, 1), -25)],        # el başın yanında açılır, yüzü örtmez, avuçtaki vantuzlar görünür
      ('genc', 'wave'): [('RightForeArm', 'az', .5), ('RightArm', (0, 1, 0), -30), ('RightArm', (0, 0, 1), -25)]}
# baş kolları: (salınım derecesi, klip başına tur, geriye yatma, sarkma)
SALINIM = {'idle': (5, 1, 0, 0), 'walk': (8, 2, 5, 0), 'run': (11, 2, 14, 4), 'happy': (12, 3, 0, 6), 'wave': (6, 2, 0, 0), 'jump': (9, 1, 0, 12), 'sleep': (3, 1, 0, -12), 'dance': (12, 3, 0, 4), 'spin': (6, 1, 12, 8), 'strut': (9, 2, 4, 0)}
UYKU = {'sleep': 1.0}; KAPAN = -88


def dondur(arm, pb, eksen, derece):
    B = (arm.matrix_world.to_3x3() @ pb.bone.matrix_local.to_3x3()).normalized(); R = Matrix.Rotation(math.radians(derece), 3, Vector(eksen).normalized())
    if pb.rotation_mode != 'QUATERNION': pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = (B.inverted() @ R @ B).to_quaternion() @ pb.rotation_quaternion


def uygula(arm, evre, klip, t):
    P = arm.pose.bones
    for k, eks, d in EK.get((evre, klip), []):
        pb = P.get('mixamorig:' + k)
        if not pb: continue
        if eks == 'az': pb.rotation_quaternion = Quaternion().slerp(pb.rotation_quaternion, d)      # eklemin bükülmesini azalt
        else: dondur(arm, pb, eks, d)
    a, f, geri, sark = SALINIM.get(klip, (0, 1, 0, 0))
    for i, nm in enumerate([k + s for k in ('On', 'Arka', 'Sakal1', 'Sakal2', 'Sakal3', 'Sakal4', 'Sakal5') for s in 'LR']):
        yan = 1 if nm[-1] == 'L' else -1
        for j in range(1, 4):
            pb = P.get(f'OktiKol{nm}{j}')
            if not pb: continue
            w = a * (.6 if nm.startswith('Sakal1') or nm.startswith('Sakal2') else 1) * (.6 + .3 * j) * math.sin(2 * math.pi * (f * t - .13 * j) + i * 1.3)
            dondur(arm, pb, (0, 1, 0), -yan * (w + sark))          # yukarı aşağı
            dondur(arm, pb, (0, 0, 1), yan * (.5 * w + geri))      # öne arkaya
    if P.get('OktiKolSakal1L1'):                               # baş öne eğilince çene kolları göğse girmesin: kökten geri dönüp yerçekimiyle sarkar
        import bpy
        bpy.context.view_layer.update(); hb = P['mixamorig:Head']; ileri = (hb.matrix.to_3x3() @ hb.bone.matrix_local.to_3x3().inverted()); ileri = arm.matrix_world.to_3x3() @ ileri @ arm.matrix_world.to_3x3().inverted() @ Vector((0, -1, 0))
        egik = math.degrees(math.atan2(-ileri.z, max(.05, math.hypot(ileri.x, ileri.y))))
        for nm in ('Sakal1', 'Sakal2', 'Sakal3'):
            for sd in 'LR':
                if P.get(f'OktiKol{nm}{sd}1') and egik > 0: dondur(arm, P[f'OktiKol{nm}{sd}1'], (1, 0, 0), -min(egik, 60) * .9)
    kapa = UYKU.get(klip, 0)
    for s in 'LR':
        pb = P.get('OktiKapak' + s)
        if pb and kapa: pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = Quaternion((0, 1, 0), math.radians(KAPAN * kapa))      # kemik gözün yan ekseninde


def zemin(arm, dip):
    """Zıplama klibinin çömelmesinde ayaklar yere ~9 cm batıyor (klibin kendisi böyle): gövdeyi o kadar kaldıracak pay."""
    en = min((arm.matrix_world @ arm.pose.bones['mixamorig:' + n].head).z for n in ('LeftToeBase', 'RightToeBase', 'LeftFoot', 'RightFoot'))
    return max(0.0, dip - .015 - en)
