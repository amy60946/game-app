"""Göz kapağının ışığını düzeltir: python kapak_normal.py [ad ...]   (bpy, numpy)

Unity biçimlerin (kL0, kR0 …) yalnız konum farkını alır (PofiArtImporter: normaller saklanırsa arkadaş başına 9 MB). Kapak açık gözde
katlı durduğu için normalleri yana bakar; göz kapanınca o normaller kalır ve kapak gri bir ayna gibi parlar. Burada FBX içindeki kapak
normalleri kapalı gözün yüzeyinden yazılır. Dosyanın geri kalanı (iskelet, biçim, UV) aynen kalır."""
import array, os, sys, bpy, numpy as np
sys.path.insert(0, os.path.join(bpy.utils.system_resource('SCRIPTS'), 'addons_core'))
from io_scene_fbx import parse_fbx, encode_bin
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/_Pofi/Resources/Pets')
T = {66: 'add_bool', 67: 'add_char', 90: 'add_int8', 89: 'add_int16', 73: 'add_int32', 76: 'add_int64', 70: 'add_float32', 68: 'add_float64', 82: 'add_bytes', 83: 'add_string',
     105: 'add_int32_array', 108: 'add_int64_array', 102: 'add_float32_array', 100: 'add_float64_array', 98: 'add_bool_array', 99: 'add_byte_array'}
bul = lambda e, ad: next((c for c in e.elems if c is not None and c.id == ad), None)


def cevir(e, yeni):
    o = encode_bin.FBXElem(e.id)
    for v, t in zip(e.props, e.props_type): getattr(o, T[t])(yeni.get(id(v), v))
    for c in e.elems:
        if c is not None: o.elems.append(cevir(c, yeni))
    return o


def ice(V, kap, govde, hedef=.82):
    """Okti: göz yuvasında kapağın hemen altında kalan gövde derisi, göz kısılınca köşede damla gibi görünüyordu; kapağın içine çekilir"""
    A = np.c_[kap ** 2, kap[:, [0]] * kap[:, [1]], kap[:, [0]] * kap[:, [2]], kap[:, [1]] * kap[:, [2]], kap]; o = np.linalg.lstsq(A / np.abs(A).max(0), np.ones(len(kap)), rcond=None)[0] / np.abs(A).max(0)
    M = np.array([[o[0], o[3] / 2, o[4] / 2], [o[3] / 2, o[1], o[5] / 2], [o[4] / 2, o[5] / 2, o[2]]]); m = -.5 * np.linalg.solve(M, o[6:]); M /= 1 + m @ M @ m; q = V - m; r = np.sqrt(np.einsum('ij,jk,ik->i', q, M, q))
    yon = kap.mean(0) - m; yon /= np.linalg.norm(yon); on = np.clip((q @ yon / (np.linalg.norm(q, axis=1) + 1e-12) - .15) / .2, 0, 1); al = govde & (r < 1) & (r > hedef) & (on > 0); V = V.copy(); V[al] = m + q[al] * (1 + (hedef / r[al] - 1) * on[al])[:, None]; return V


def duz(ad, karis=.8):
    yol = f'{R}/{ad}/{ad}.fbx'; kok, sur = parse_fbx.parse(yol); G = [g for g in bul(kok, b'Objects').elems if g.id == b'Geometry']; yeni = {}
    for g in [g for g in G if g.props[2] == b'Mesh']:
        V = np.array(bul(g, b'Vertices').props[0]).reshape(-1, 3); pi = np.array(bul(g, b'PolygonVertexIndex').props[0]); F = np.where(pi < 0, ~pi, pi); assert len(F) % 3 == 0; F = F.reshape(-1, 3)
        ln = bul(g, b'LayerElementNormal'); assert bul(ln, b'MappingInformationType').props[0] == b'ByVertice', ad; N = bul(ln, b'Normals'); ni = bul(ln, b'NormalsIndex'); n0 = np.array(N.props[0]).reshape(-1, 3)[np.array(ni.props[0])]; n = n0.copy(); assert len(n) == len(V)
        say = 0; Y = V.copy(); lab = np.arange(len(V))
        while True:
            q = lab.copy(); mn = lab[F].min(1); [np.minimum.at(q, F[:, i], mn) for i in range(3)]
            if (q == lab).all(): break
            lab = q
        for s in [s for s in G if s.props[2] == b'Shape' and s.props[1].split(b'\x00')[0] in (b'kL0', b'kR0')]:
            i = np.array(bul(s, b'Indexes').props[0]); K = V.copy(); K[i] += np.array(bul(s, b'Vertices').props[0]).reshape(-1, 3); d = np.linalg.norm(K - V, axis=1); oy = d > d.max() * .02; yuz = []
            for l in np.unique(lab[oy]):
                p = lab == l
                if oy[p].mean() < .72 or p.sum() > 600: continue                               # kapak: neredeyse bütünü oynayan küçük parça (göz küresi ve gövde değil)
                f = np.where(p[F[:, 0]])[0]
                def nor(X): a = np.cross(X[F[f, 1]] - X[F[f, 0]], X[F[f, 2]] - X[F[f, 0]]); o = np.zeros_like(X); [np.add.at(o, F[f, k], a) for k in range(3)]; return o / (np.linalg.norm(o, axis=1, keepdims=True) + 1e-12)
                m = karis * nor(K) + (1 - karis) * nor(V); m /= np.linalg.norm(m, axis=1, keepdims=True) + 1e-12
                n[p] = m[p]; say += 1; yuz.append(K[np.where(p)[0][34:]])
            if ad.startswith('pet_13'): Y = ice(Y, np.vstack(yuz), lab == np.argmax(np.bincount(lab)))
        print(ad, 'kapak parçası', say, 'değişen köşe', int((np.abs(n - n0).max(1) > 1e-3).sum()), 'ortalama dönüş', round(float(np.degrees(np.arccos(np.clip((n * n0).sum(1)[np.abs(n - n0).max(1) > 1e-3], -1, 1))).mean())), '°, içeri alınan deri', int((np.abs(Y - V).max(1) > 1e-6).sum()))
        yeni[id(bul(g, b'Vertices').props[0])] = array.array('d', Y.ravel()); yeni[id(N.props[0])] = array.array('d', n.ravel()); yeni[id(ni.props[0])] = array.array('i', range(len(n)))
    encode_bin.write(yol, cevir(kok, yeni), sur)


if __name__ == '__main__':
    for a in sys.argv[1:] or ['pet_13_yavru', 'pet_13_genc', 'pet_14', 'pet_15', 'pet_16', 'pet_17']: duz(a)
