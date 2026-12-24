"""Okti'nin gövdesi için işaretli uzaklık alanı (SDF) araçları: numpy, Unity ve Blender gerekmez.

Gövde yumuşak birleşen parçalardan (elipsoit + eğri boyunca incelen kol) kurulur; marching cubes ile ağa çevrilir.
Birim metre, eksen Blender'ınki: x yan, −y ön, z yukarı."""
import numpy as np
from skimage.measure import marching_cubes


def spline(pts, n):
    """Catmull-Rom: denetim noktalarından n nokta (uç noktalar dahil, uzunluğa göre eşit aralıklı)."""
    p = np.asarray(pts, float)
    q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for i in range(1, len(q) - 2):
        t = np.linspace(0, 1, 24, endpoint=False)[:, None]
        a, b, c, d = q[i - 1], q[i], q[i + 1], q[i + 2]
        out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    out = np.vstack(out + [p[-1:]])
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(out[:, :3], axis=0), axis=1))]
    u = np.linspace(0, s[-1], n)
    return np.stack([np.interp(u, s, out[:, k]) for k in range(out.shape[1])], 1)


def frames(c, ventral):
    """Eğri boyunca teğet + vantuz yüzü (paralel taşıma): kıvrılan uçta vantuzlar doğal olarak dışa döner."""
    t = np.gradient(c, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]
    v = np.asarray(ventral, float); out = []
    for k in t:
        v = v - k * v.dot(k); v /= np.linalg.norm(v); out.append(v)
    return t, np.array(out)


class Field:
    def __init__(self, lo, hi, h):
        self.lo = np.asarray(lo, float); self.h = h
        self.n = np.ceil((np.asarray(hi) - lo) / h).astype(int) + 1
        self.d = np.full(self.n, 9.0, np.float32)

    def _box(self, lo, hi):
        a = np.clip(np.floor((lo - self.lo) / self.h).astype(int), 0, self.n)
        b = np.clip(np.ceil((hi - self.lo) / self.h).astype(int) + 1, 0, self.n)
        s = tuple(slice(i, j) for i, j in zip(a, b))
        g = [(self.lo[k] + np.arange(a[k], b[k]) * self.h).astype(np.float32) for k in range(3)]
        return s, np.meshgrid(*g, indexing='ij', sparse=True)

    def join(self, s, d, k):
        a = self.d[s]
        if k <= 0: self.d[s] = np.minimum(a, d); return
        m = np.maximum(k - np.abs(a - d), 0) / k
        self.d[s] = np.minimum(a, d) - m * m * m * k / 6

    def ellipsoid(self, c, r, k=0.05, rx=0.0, cut=False):
        c = np.asarray(c, float); r = np.asarray(r, float); R = r.max() + k + 0.03
        s, (x, y, z) = self._box(c - R, c + R)
        x = x - c[0]; y = y - c[1]; z = z - c[2]
        if rx: y, z = y * np.cos(rx) + z * np.sin(rx), -y * np.sin(rx) + z * np.cos(rx)
        k0 = np.sqrt((x / r[0]) ** 2 + (y / r[1]) ** 2 + (z / r[2]) ** 2)
        k1 = np.sqrt((x / r[0] ** 2) ** 2 + (y / r[1] ** 2) ** 2 + (z / r[2] ** 2) ** 2) + 1e-6
        d = (k0 * (k0 - 1) / k1).astype(np.float32)
        if cut:
            a = self.d[s]; m = np.maximum(k - np.abs(a + d), 0) / k
            self.d[s] = np.maximum(a, -d) + m * m * m * k / 6
        else: self.join(s, d, k)

    def tube(self, c, r, k=0.04, flat=None):
        """Eğri boyunca incelen kol. flat=(yön dizisi, oran): kesit o yönde basılır (taban, perde)."""
        c = np.asarray(c, float); r = np.asarray(r, float); pad = r.max() * 1.05 + k + 0.03
        s, (x, y, z) = self._box(c.min(0) - pad, c.max(0) + pad)
        best = None
        for i in range(len(c) - 1):
            a, b = c[i], c[i + 1]; ab = b - a; L = ab.dot(ab) + 1e-9
            px, py, pz = x - a[0], y - a[1], z - a[2]
            t = np.clip((px * ab[0] + py * ab[1] + pz * ab[2]) / L, 0, 1)
            qx, qy, qz = px - t * ab[0], py - t * ab[1], pz - t * ab[2]
            if flat is not None:
                f = flat[0][i]; g = (1 / flat[1] - 1) * (qx * f[0] + qy * f[1] + qz * f[2])
                qx, qy, qz = qx + g * f[0], qy + g * f[1], qz + g * f[2]
            d = np.sqrt(qx * qx + qy * qy + qz * qz) - (r[i] + (r[i + 1] - r[i]) * t)
            best = d if best is None else np.minimum(best, d)
        self.join(s, best.astype(np.float32), k)

    def sample(self, p):
        from scipy.ndimage import map_coordinates
        return map_coordinates(self.d, ((np.asarray(p) - self.lo) / self.h).T, order=1, mode='nearest')

    def mesh(self):
        v, f, n, _ = marching_cubes(self.d, 0.0, spacing=(self.h,) * 3)
        return v + self.lo, f


def subdivide(v, f):
    e = np.sort(np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1)
    u, inv = np.unique(e, axis=0, return_inverse=True); inv = inv.reshape(3, -1) + len(v)
    a, b, c = f.T; ab, bc, ca = inv
    return np.vstack([v, v[u].mean(1)]), np.vstack([np.c_[a, ab, ca], np.c_[ab, b, bc], np.c_[ca, bc, c], np.c_[ab, bc, ca]])


def normals(v, f):
    n = np.zeros_like(v); fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(3): np.add.at(n, f[:, k], fn)
    return n / (np.linalg.norm(n, axis=1)[:, None] + 1e-12)
