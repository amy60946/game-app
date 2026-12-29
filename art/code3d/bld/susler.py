# Küçük ahşap süsler (çit, fener direği, tabela, kasalar): tasarım assets_town'daki, yapım hattı yapılarınki (25 Aralık 2026):
# tam ayrıntıdan pişer, ikinci UV'de malzeme bilgisi taşır (bld_kit.yuzey_uv), dipteki iri çiçekler yok.
# Çağrı (export_game.py): python susler.py -- <çıktı> <c_fence|c_lantern|c_sign|c_crates|c_site|c_coconut|campfire|driftwood>
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
for p in (HERE, os.path.join(HERE, '..'), os.path.join(HERE, '../v6')): sys.path.insert(0, p)
import bpy, kit, bld_kit as BK
import assets_town as T

if __name__ == '__main__':
    out, ad = sys.argv[sys.argv.index('--') + 1:][:2]
    kit.reset()
    if ad == 'campfire':      # v6 kamp ateşi: alevler oyunda canlı (World/Campfire), modelde yalnız odun, taş ve kor
        import kit2_v6 as K2
        K2.campfire_v2('cf', col=bpy.context.scene.collection, seed=4, scale=1.0)
        for o in list(bpy.context.scene.objects):
            if o.type == 'LIGHT' or any(m and m.name.endswith('_fire') for m in getattr(o.data, 'materials', [])): bpy.data.objects.remove(o)
    elif ad == 'driftwood':
        import kit2_v6 as K2
        K2.driftwood('dw', 5.8, 0.62, 5, col=bpy.context.scene.collection)
    else: getattr(T, ad)()
    BK.bake(out, ad, BK.prepare(), decim=[(r'^(nail|bolt|knob)', 0.4), (r'^(fray|ropefray)', 0.3)], tex=512, budget=int(os.environ.get('POFI_TARGET', '0') or 0) or 3000, ds_low=True, cage=0.02, ray=0.08)
