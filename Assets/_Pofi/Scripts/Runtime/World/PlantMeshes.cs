using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Bitki kalıpları (22 Aralık 2026): her tür için iki biçim × iki ayrıntı düzeyi, kodla kurulur (indirilecek dosya yok).
    /// Renk yuvaları: 0 yaprak, 1 açık yaprak, 2 çiçek, 3 göbek/başak. Gerçek renk <see cref="Palette"/> ile yerleştirirken verilir.
    /// </summary>
    internal sealed class PlantMesh
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Vector4> U = new List<Vector4>();       // x: en, y: esneklik; z, w: bitki resmindeki yer (z = 1 + u; resimsiz yüzde 0, 1)
        public readonly List<Vector2> S = new List<Vector2>();       // x: renk yuvası, y: dip gölgesi (0 dip)
        public readonly List<int> T = new List<int>();

        public int Add(Vector3 p, Vector3 n, float across, float flex, int slot, float light)
        {
            V.Add(p); N.Add(n.normalized); U.Add(new Vector4(across, flex, 0f, 1f)); S.Add(new Vector2(slot, light));
            return V.Count - 1;
        }

        /// <summary>Bitki resminden (Env/leaf_flora) okunan köşe.</summary>
        public int Card(Vector3 p, Vector3 n, float across, float flex, int slot, float light, float u, float v)
        {
            V.Add(p); N.Add(n.normalized); U.Add(new Vector4(across, flex, 1f + u, v)); S.Add(new Vector2(slot, light));
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
    }

    internal static class PlantMeshes
    {
        public const int Variants = 2;
        private static readonly Dictionary<int, PlantMesh> Cache = new Dictionary<int, PlantMesh>();

        public static PlantMesh Get(PlantKind kind, int variant, bool low)
        {
            var key = (int)kind * 8 + variant * 2 + (low ? 1 : 0);
            if (Cache.TryGetValue(key, out var m)) return m;
            var rnd = new System.Random(101 + (int)kind * 17 + variant * 5);
            m = new PlantMesh();
            switch (kind)
            {
                case PlantKind.Fern: Fern(m, rnd, low, variant); break;
                case PlantKind.TallGrass: Tuft(m, rnd, low, variant == 0 ? 0.66f : 0.52f); break;
                case PlantKind.Lupin: Lupin(m, rnd, low, variant == 0 ? 3 : 2); break;
                case PlantKind.Daisy: Daisy(m, rnd, low, variant == 0 ? 7 : 5); break;
                case PlantKind.Poppy: Poppy(m, rnd, low, variant == 0 ? 5 : 3); break;
                case PlantKind.Broadleaf: Broadleaf(m, rnd, low, variant == 0 ? 10 : 8); break;
                case PlantKind.Reed: Reed(m, rnd, low, variant == 0 ? 3 : 1); break;
                case PlantKind.Shrub: Shrub(m, rnd, low, variant); break;
                case PlantKind.Clover: Clover(m, rnd, low); break;
                case PlantKind.Bluebell: Bluebell(m, rnd, variant); break;
                case PlantKind.Marigold: Marigold(m, rnd, variant); break;
                case PlantKind.Clod: Clods(m, rnd, low, variant); break;
                case PlantKind.SnowTuft: SnowTuft(m, rnd, low, variant); break;
                case PlantKind.SnowStone: SnowStones(m, rnd, low, variant); break;
                case PlantKind.SnowSprig: SnowSprig(m, rnd, low, variant); break;
                case PlantKind.SnowDrift: SnowDrift(m, rnd, low, variant); break;
            }
            return Cache[key] = m;
        }

        /// <summary>Yuvaların rengi (doğrusal uzay). <paramref name="tone"/> aynı türün açık/koyu ve çiçek rengi çeşidi.</summary>
        public static void Palette(PlantKind kind, float tone, Color[] slots)
        {
            Color Mix(float r0, float g0, float b0, float r1, float g1, float b1) => Color.Lerp(new Color(r0, g0, b0), new Color(r1, g1, b1), tone);
            switch (kind)
            {
                // resimli türler: yuva, resmin rengini çarpan ton (1 = resmin kendisi)
                case PlantKind.Fern: slots[0] = Mix(0.78f, 0.90f, 0.78f, 1.02f, 1.02f, 0.80f); break;
                case PlantKind.Broadleaf: slots[0] = Mix(0.76f, 0.86f, 0.86f, 1.00f, 1.00f, 0.86f); break;
                case PlantKind.TallGrass: slots[0] = Mix(0.70f, 0.86f, 0.66f, 0.90f, 0.98f, 0.74f); break;
                case PlantKind.Reed: slots[0] = Mix(0.70f, 0.86f, 0.74f, 0.88f, 0.96f, 0.80f); break;
                case PlantKind.Clover: slots[0] = Mix(0.84f, 0.90f, 0.84f, 1.08f, 1.04f, 0.90f); break;
                case PlantKind.Shrub: slots[0] = Mix(0.82f, 0.88f, 0.84f, 1.06f, 1.02f, 0.86f); break;
                case PlantKind.Bluebell: slots[0] = Mix(1.06f, 0.96f, 0.96f, 1.24f, 1.04f, 0.98f); break;
                case PlantKind.Clod: slots[0] = Mix(0.46f, 0.33f, 0.21f, 0.60f, 0.46f, 0.30f); break;
                case PlantKind.SnowTuft: slots[0] = Mix(0.62f, 0.45f, 0.24f, 0.80f, 0.64f, 0.36f); break;
                case PlantKind.SnowStone: slots[0] = Mix(0.38f, 0.38f, 0.43f, 0.58f, 0.52f, 0.50f); break;
                case PlantKind.SnowSprig: slots[0] = Mix(0.32f, 0.21f, 0.16f, 0.44f, 0.30f, 0.22f); break;
                default: slots[0] = Mix(0.84f, 0.92f, 0.84f, 1.06f, 1.02f, 0.90f); break;
            }
            slots[1] = slots[0] * 1.10f; slots[1].a = 1f;
            slots[2] = Color.white; slots[3] = Color.white;
            switch (kind)
            {
                case PlantKind.SnowTuft: slots[1] = Color.Lerp(slots[0], new Color(0.97f, 0.92f, 0.78f), 0.55f); slots[2] = Snow; slots[3] = new Color(0.90f, 0.95f, 1f); break;
                case PlantKind.SnowStone: slots[1] = Color.Lerp(slots[0], new Color(0.70f, 0.72f, 0.78f), 0.4f); slots[2] = Snow; slots[3] = new Color(0.62f, 0.84f, 0.96f); break;
                case PlantKind.SnowSprig: slots[1] = Mix(0.16f, 0.36f, 0.24f, 0.26f, 0.46f, 0.26f); slots[2] = Snow; slots[3] = tone < 0.7f ? new Color(0.86f, 0.17f, 0.15f) : new Color(0.95f, 0.50f, 0.16f); break;
                case PlantKind.SnowDrift: slots[0] = new Color(0.80f, 0.88f, 0.98f); slots[1] = Snow; slots[2] = Snow; slots[3] = new Color(0.70f, 0.88f, 0.98f); break;
                case PlantKind.Clod: slots[1] = Color.Lerp(slots[0], new Color(0.72f, 0.60f, 0.42f), 0.4f); slots[3] = Color.Lerp(new Color(0.50f, 0.49f, 0.47f), new Color(0.72f, 0.68f, 0.60f), tone); break;
                case PlantKind.Shrub: slots[2] = tone < 0.34f ? new Color(0.95f, 0.60f, 0.72f) : tone < 0.58f ? new Color(1.02f, 1.01f, 0.97f) : tone < 0.80f ? new Color(1.0f, 0.72f, 0.50f) : new Color(0.82f, 0.54f, 0.84f); break;
                case PlantKind.Lupin:
                    slots[2] = tone < 0.52f ? Color.Lerp(new Color(0.68f, 0.64f, 0.96f), new Color(0.84f, 0.72f, 0.98f), tone * 1.9f)
                        : tone < 0.82f ? new Color(0.98f, 0.68f, 0.82f) : new Color(1.02f, 0.98f, 1.0f); break;
                case PlantKind.Daisy: slots[2] = tone < 0.8f ? new Color(1.02f, 1.02f, 1.0f) : new Color(1.02f, 0.94f, 0.70f); break;
                case PlantKind.Poppy: slots[2] = tone < 0.65f ? new Color(0.92f, 0.24f, 0.15f) : new Color(0.99f, 0.55f, 0.20f); break;
                case PlantKind.Marigold: slots[2] = tone < 0.5f ? new Color(0.98f, 0.60f, 0.20f) : new Color(1.0f, 0.76f, 0.30f); break;
            }
            for (var i = 0; i < 4; i++) slots[i] = slots[i].linear;
        }

        private static readonly Color Snow = new Color(0.945f, 0.965f, 0.99f);

        private static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        private static Vector3 Dir(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

        // ------------------------------------------------------------------ yaprak ve sap

        /// <summary>Kökten uca kıvrılan yaprak: ortası çökük (damar), kenarı açık; <paramref name="seg"/> bölüm.</summary>
        private static void Leaf(PlantMesh m, Vector3 root, float ang, float len, float width, float rise0, float rise1, int seg, bool fold, float flex0, float peak)
        {
            var dir = Dir(ang); var side = new Vector3(-dir.z, 0f, dir.x);
            var p = root; var prev = new int[3];
            for (var i = 0; i <= seg; i++)
            {
                var s = i / (float)seg; var el = Mathf.Lerp(rise0, rise1, s) * Mathf.Deg2Rad;
                var tan = dir * Mathf.Cos(el) + Vector3.up * Mathf.Sin(el);
                var nor = Vector3.Cross(side, tan); if (nor.y < 0f) nor = -nor;
                var w = width * (s < peak ? Mathf.Sin(s / peak * Mathf.PI * 0.5f) * 0.88f + 0.12f : Mathf.Cos((s - peak) / (1f - peak) * Mathf.PI * 0.5f));
                var f = flex0 + (1f - flex0) * s; var lt = 0.12f + 0.88f * Mathf.Sqrt(s);
                int a, c, b;
                if (i == seg) { a = c = b = m.Add(p, nor, 0f, f, 1, 1f); }
                else
                {
                    a = m.Add(p - side * w + nor * (fold ? w * 0.28f : 0f), nor - side * 0.35f, -1f, f, 1, lt);
                    c = fold ? m.Add(p, nor, 0f, f, 0, lt * 0.85f) : a;
                    b = m.Add(p + side * w + nor * (fold ? w * 0.28f : 0f), nor + side * 0.35f, 1f, f, 0, lt);
                }
                if (i > 0)
                {
                    if (fold)
                    {
                        if (i == seg) { m.Tri(prev[0], a, prev[1]); m.Tri(prev[1], a, prev[2]); }
                        else { m.Tri(prev[0], a, prev[1]); m.Tri(prev[1], a, c); m.Tri(prev[1], c, prev[2]); m.Tri(prev[2], c, b); }
                    }
                    else if (i == seg) m.Tri(prev[0], a, prev[2]);
                    else { m.Tri(prev[0], a, prev[2]); m.Tri(prev[2], a, b); }
                }
                prev[0] = a; prev[1] = c; prev[2] = b;
                p += tan * (len / seg);
            }
        }

        private static Vector3 Stem(PlantMesh m, Vector3 root, Vector3 top, float w)
        {
            var face = Vector3.Cross(top - root, Vector3.forward).normalized; if (face.sqrMagnitude < 0.1f) face = Vector3.right;
            var side = face * w;
            var a = m.Add(root - side, Vector3.up, -1f, 0f, 0, 0.1f); var b = m.Add(root + side, Vector3.up, 1f, 0f, 0, 0.1f);
            var c = m.Add(top - side * 0.6f, Vector3.up, -1f, 0.9f, 0, 0.8f); var d = m.Add(top + side * 0.6f, Vector3.up, 1f, 0.9f, 0, 0.8f);
            m.Tri(a, c, b); m.Tri(b, c, d);
            return top;
        }

        // ------------------------------------------------------------------ türler

        /// <summary>Bir bitkiyi ortak ağa ekler (köşeler <paramref name="at"/> çevresinde döner ve ölçeklenir).</summary>
        public static void Append(PlantKind kind, int variant, bool low, Vector3 at, float yaw, float scale, float tone, Color[] slots, List<Vector3> v, List<Vector3> n, List<Vector4> u, List<Color> c, List<int> t)
        {
            var m = Get(kind, variant % Variants, low); Palette(kind, tone, slots); float cs = Mathf.Cos(yaw * Mathf.Deg2Rad), sn = Mathf.Sin(yaw * Mathf.Deg2Rad); var b = v.Count;
            for (var i = 0; i < m.V.Count; i++)
            {
                var q = m.V[i]; var nn = m.N[i]; var s = m.S[i]; var col = slots[(int)s.x];
                v.Add(at + new Vector3(q.x * cs + q.z * sn, q.y, -q.x * sn + q.z * cs) * scale); n.Add(new Vector3(nn.x * cs + nn.z * sn, nn.y, -nn.x * sn + nn.z * cs)); u.Add(m.U[i]); c.Add(new Color(col.r, col.g, col.b, s.y));
            }
            for (var i = 0; i < m.T.Count; i++) t.Add(b + m.T[i]);
        }

        // Bitki resmindeki hücreler: art/gercekci/model/bitki.py KUTU (birim: resmin yarısı)
        private static Rect C(float x, float y, float w, float h) => new Rect(x * 0.5f, y * 0.5f, w * 0.5f, h * 0.5f);
        private static readonly Rect[] Frond = { C(0f, 0f, 0.5f, 1f), C(1.5f, 1f, 0.5f, 1f) }, Wide = { C(1.5f, 0f, 0.25f, 0.5f), C(1.75f, 0f, 0.25f, 0.5f) }, Spike = { C(0.5f, 1f, 0.25f, 0.5f), C(0.75f, 1f, 0.25f, 0.5f) };
        private static readonly Rect[] Bell = { C(0.5f, 1.5f, 0.25f, 0.5f), C(0.75f, 1.5f, 0.25f, 0.5f) }, White = { C(1.25f, 1f, 0.25f, 0.25f), C(1.25f, 1.25f, 0.25f, 0.25f) }, Cup = { C(1f, 1.5f, 0.25f, 0.25f), C(1.25f, 1.5f, 0.25f, 0.25f) };
        private static readonly Rect[] Posy = { C(1f, 1.75f, 0.25f, 0.25f), C(1.25f, 1.75f, 0.25f, 0.25f) };
        private static readonly Rect Blades = C(0.5f, 0f, 1f, 1f), Palm = C(1.5f, 0.5f, 0.5f, 0.5f), Trefoil = C(0f, 1f, 0.5f, 0.5f), Twig = C(0f, 1.5f, 0.5f, 0.5f), Tail = C(1f, 1f, 0.125f, 0.5f), Green = C(1.655f, 0.16f, 0.02f, 0.15f);

        /// <summary>Kökten uca kıvrılan kart (yaprak, eğrelti dalı, sürgün): biçimi resmin kesimi verir; <paramref name="fold"/> ortadan katlanma.</summary>
        private static void Strip(PlantMesh m, Rect c, Vector3 root, float ang, float len, float half, float rise0, float rise1, int seg, float fold, float flex0, int slot, float dim = 0.25f)
        {
            var dir = Dir(ang); var side = new Vector3(-dir.z, 0f, dir.x); var p = root; int pa = 0, pb = 0, pc = 0;
            for (var i = 0; i <= seg; i++)
            {
                var s = i / (float)seg; var el = Mathf.Lerp(rise0, rise1, s) * Mathf.Deg2Rad; var tan = dir * Mathf.Cos(el) + Vector3.up * Mathf.Sin(el);
                var nor = Vector3.Cross(side, tan); if (nor.y < 0f) nor = -nor; nor = (nor + Vector3.up * 0.35f).normalized;
                float f = flex0 + (1f - flex0) * s, lt = dim + (1f - dim) * Mathf.Sqrt(s), v = c.yMin + c.height * s; var lift = Vector3.up * (half * fold);
                var a = m.Card(p - side * half + lift, nor - side * 0.4f, -1f, f, slot, lt, c.xMin, v); var b = m.Card(p, nor, 0f, f, slot, lt * 0.94f, c.center.x, v); var d = m.Card(p + side * half + lift, nor + side * 0.4f, 1f, f, slot, lt, c.xMax, v);
                if (i > 0) { m.Tri(pa, a, pb); m.Tri(pb, a, b); m.Tri(pb, b, pc); m.Tri(pc, b, d); }
                pa = a; pb = b; pc = d; p += tan * (len / seg);
            }
        }

        /// <summary>Dik duran kart (çimen tutamı, çiçek başağı, saz): <paramref name="lean"/> tepedeki yatıklık.</summary>
        private static void Upright(PlantMesh m, Rect c, Vector3 root, float ang, float h, float w, Vector3 lean, int seg, float flex0, float flex1, int slot, float dim)
        {
            var side = Dir(ang) * (w * 0.5f); var face = new Vector3(-side.z, 0f, side.x).normalized; int pa = 0, pb = 0;
            for (var i = 0; i <= seg; i++)
            {
                var s = i / (float)seg; var p = root + Vector3.up * (h * s) + lean * (s * s); var n = Vector3.up + face * 0.35f; float f = Mathf.Lerp(flex0, flex1, s), lt = dim + (1f - dim) * Mathf.Sqrt(s), v = c.yMin + c.height * s;
                var a = m.Card(p - side, n - side.normalized * 0.4f, -1f, f, slot, lt, c.xMin, v); var b = m.Card(p + side, n + side.normalized * 0.4f, 1f, f, slot, lt, c.xMax, v);
                if (i > 0) { m.Tri(pa, a, pb); m.Tri(pb, a, b); }
                pa = a; pb = b;
            }
        }

        /// <summary>Üstten görünen çiçek ya da yaprak halkası: ortadan kenara <paramref name="cup"/> kadar çanaklaşır (eksi: sarkar).</summary>
        private static void Head(PlantMesh m, Rect c, Vector3 at, Vector3 nor, float rad, float cup, int n, float spin, float flex, int slot, float light)
        {
            nor = nor.normalized; var x = Vector3.Cross(nor, Mathf.Abs(nor.x) > 0.8f ? Vector3.forward : Vector3.right).normalized; var z = Vector3.Cross(nor, x);
            var o = m.Card(at, nor, 0f, flex, slot, light * 0.9f, c.center.x, c.center.y); int first = 0, last = 0;
            for (var q = 0; q < n; q++)
            {
                float a = q * 6.2832f / n, b = a + spin; var d = x * Mathf.Cos(b) + z * Mathf.Sin(b);
                var id = m.Card(at + d * rad + nor * (rad * cup), nor - d * (cup * 0.7f), 1f, flex, slot, light, c.center.x + Mathf.Cos(a) * c.width * 0.515f, c.center.y + Mathf.Sin(a) * c.height * 0.515f);
                if (q == 0) first = id; else m.Tri(o, last, id);
                last = id;
            }
            m.Tri(o, last, first);
        }

        /// <summary>İnce sap: iki ucu arasında dik kart, yaprak yeşili.</summary>
        private static void Stalk(PlantMesh m, Vector3 root, Vector3 top, float w, float ang)
        {
            var side = Dir(ang) * w; var a = m.Card(root - side, Vector3.up - side.normalized * 0.5f, -1f, 0f, 0, 0.3f, Green.xMin, Green.yMin); var b = m.Card(root + side, Vector3.up + side.normalized * 0.5f, 1f, 0f, 0, 0.3f, Green.xMax, Green.yMin);
            var c = m.Card(top - side * 0.7f, Vector3.up - side.normalized * 0.5f, -1f, 0.95f, 0, 0.9f, Green.xMin, Green.yMax); var d = m.Card(top + side * 0.7f, Vector3.up + side.normalized * 0.5f, 1f, 0.95f, 0, 0.9f, Green.xMax, Green.yMax);
            m.Tri(a, c, b); m.Tri(b, c, d);
        }

        /// <summary>Eğrelti: yay gibi açılan dallar; içte dik gençler, dışta yere eğilenler.</summary>
        private static void Fern(PlantMesh m, System.Random r, bool low, int variant)
        {
            var fronds = low ? 6 : variant == 0 ? 11 : 9;
            for (var k = 0; k < fronds; k++)
            {
                var inner = k % 3 == 2; var ang = (k + R(r, -0.25f, 0.25f)) * 2.39996f; var len = R(r, 0.56f, 0.82f) * (inner ? 0.80f : 1f);
                Strip(m, Frond[(k + variant) % 2], Dir(ang) * 0.02f, ang, len, len * 0.27f, inner ? R(r, 78f, 86f) : R(r, 58f, 72f), inner ? R(r, 16f, 34f) : R(r, -42f, -14f), low ? 3 : 5, 0.22f, 0.08f, k % 2);
            }
        }

        /// <summary>Uzun çimen tutamı: göbekte birbirini kesen dik kartlar, çevrede dışa yatan kısa kartlar.</summary>
        private static void Tuft(PlantMesh m, System.Random r, bool low, float h)
        {
            var off = R(r, 0f, 3f); for (var k = 0; k < (low ? 2 : 3); k++) Upright(m, Blades, Dir(off + k * 2.1f) * 0.02f, off + k * 1.047f, h * R(r, 0.92f, 1.08f), h * 0.95f, Dir(off + k * 2.1f) * (h * R(r, 0.02f, 0.12f)), 2, 0f, 1f, k % 2, 0.25f);
            if (low) return;
            for (var k = 0; k < 4; k++) { var a = off + 0.5f + k * 1.571f + R(r, -0.3f, 0.3f); Upright(m, Blades, Dir(a) * 0.05f, a + 1.571f, h * R(r, 0.55f, 0.72f), h * 0.72f, Dir(a) * (h * R(r, 0.22f, 0.34f)), 2, 0f, 0.9f, k % 2, 0.22f); }
        }

        /// <summary>Geniş yapraklı öbek: dışta yayılan, içte dik duran damarlı yapraklar.</summary>
        private static void Broadleaf(PlantMesh m, System.Random r, bool low, int leaves)
        {
            for (var k = 0; k < leaves; k++)
            {
                var inner = k % 3 == 2; var a = (k + R(r, -0.3f, 0.3f)) * 2.4f; var len = R(r, 0.36f, 0.54f) * (inner ? 0.85f : 1f);
                Strip(m, Wide[k % 2], Dir(a) * 0.025f, a, len, len * 0.25f, inner ? 82f : R(r, 56f, 70f), inner ? 24f : R(r, -46f, -20f), low ? 2 : 5, 0.42f, 0.05f, k % 2, 0.32f);
            }
        }

        /// <summary>Acı bakla: el biçimli yaprak halkaları + dik çiçek başağı (üç kart birbirini keser: her yandan dolu görünür).</summary>
        private static void Lupin(PlantMesh m, System.Random r, bool low, int spikes)
        {
            var hubs = low ? 4 : 8;
            for (var k = 0; k < hubs; k++)
            {
                var a = (k + R(r, -0.2f, 0.2f)) * 2.4f; var hub = Dir(a) * R(r, 0.09f, 0.21f) + Vector3.up * R(r, 0.10f, 0.32f); if (!low) Stalk(m, Dir(a) * 0.02f, hub, 0.003f, a + 1.57f);
                Head(m, Palm, hub, Vector3.up + Dir(a) * R(r, 0.15f, 0.55f), R(r, 0.115f, 0.155f), 0.30f, low ? 5 : 7, R(r, 0f, 6f), 0.4f, k % 2, 0.55f + hub.y);
            }
            for (var k = 0; k < spikes; k++)
            {
                var a = R(r, 0f, 6.283f); var h = R(r, 0.34f, 0.46f) * (1f - k * 0.12f); var foot = R(r, 0.28f, 0.40f); var root = Dir(a) * (0.03f + k * 0.05f); var from = root + Dir(a) * R(r, 0.01f, 0.05f) + Vector3.up * foot;
                Stalk(m, root, from + Vector3.up * 0.02f, 0.006f, a); var lean = Dir(a) * R(r, 0.02f, 0.07f);
                for (var q = 0; q < (low ? 2 : 3); q++) Upright(m, Spike[k % 2], from, a + q * (low ? 1.571f : 1.047f), h, h * 0.5f, lean, 2, 0.45f, 1f, 2, 0.75f);
            }
        }

        private static void Flowers(PlantMesh m, System.Random r, Rect[] heads, int stems, float rad0, float rad1, float cup, float h0, float h1, int sides)
        {
            for (var k = 0; k < stems; k++)
            {
                var a = k * 2.4f + R(r, -0.4f, 0.4f); var root = Dir(a) * R(r, 0.01f, 0.09f); var top = root + Dir(a) * R(r, 0.02f, 0.12f) + Vector3.up * R(r, h0, h1); Stalk(m, root, top, 0.0036f, a + 0.8f);
                Head(m, heads[k % 2], top, Vector3.up + Dir(R(r, 0f, 6.28f)) * R(r, 0.15f, 0.65f), R(r, rad0, rad1), cup * R(r, 0.7f, 1.3f), sides, R(r, 0f, 6f), 1f, 2, 1f);
            }
        }

        private static void Daisy(PlantMesh m, System.Random r, bool low, int stems)
        {
            for (var k = 0; k < (low ? 2 : 6); k++) Strip(m, Wide[1], Vector3.zero, k * 2.4f + R(r, -0.3f, 0.3f), R(r, 0.13f, 0.21f), 0.030f, 62f, -6f, 2, 0.3f, 0f, k % 2, 0.35f);
            if (!low) Upright(m, Blades, Vector3.zero, R(r, 0f, 3f), 0.22f, 0.24f, Vector3.zero, 1, 0f, 0.8f, 0, 0.25f);
            Flowers(m, r, White, low ? Mathf.Max(3, stems - 2) : stems, 0.046f, 0.062f, -0.10f, 0.22f, 0.44f, low ? 5 : 8);
        }

        private static void Poppy(PlantMesh m, System.Random r, bool low, int stems)
        {
            for (var k = 0; k < (low ? 2 : 6); k++) { var len = R(r, 0.17f, 0.27f); Strip(m, Frond[k % 2], Vector3.zero, k * 2.4f + R(r, -0.3f, 0.3f), len, len * 0.24f, 66f, -8f, 2, 0.2f, 0f, k % 2, 0.35f); }
            Flowers(m, r, Cup, low ? Mathf.Max(2, stems - 1) : stems, 0.060f, 0.082f, 0.52f, 0.28f, 0.52f, low ? 5 : 8);
        }

        private static void Marigold(PlantMesh m, System.Random r, int variant)
        {
            Upright(m, Blades, Vector3.zero, R(r, 0f, 3f), 0.17f, 0.20f, Vector3.zero, 1, 0f, 0.8f, 0, 0.25f);
            Flowers(m, r, White, variant == 0 ? 4 : 3, 0.034f, 0.046f, 0.12f, 0.13f, 0.25f, 6);
        }

        /// <summary>Çan çiçeği: yay gibi eğilen sapta sarkan çanlar.</summary>
        private static void Bluebell(PlantMesh m, System.Random r, int variant)
        {
            var n = variant == 0 ? 5 : 4; var yon = R(r, 0f, 6.283f);      // yaban çan çiçeği hep aynı yana eğilir; iki yana açılınca "V" gibi görünüyordu
            for (var k = 0; k < n; k++) { var a = yon + (k - (n - 1) * 0.5f) * 0.48f + R(r, -0.12f, 0.12f); var h = R(r, 0.22f, 0.38f); Upright(m, Bell[k % 2], Dir(yon + k * 2.4f) * R(r, 0.03f, 0.11f), a, h, h * 0.5f, Dir(a) * R(r, 0.0f, 0.04f), 2, 0f, 1f, 0, 0.35f); }
            Upright(m, Blades, Vector3.zero, R(r, 0f, 3f), 0.20f, 0.24f, Vector3.zero, 1, 0f, 0.8f, 3, 0.25f);
        }

        /// <summary>Saz: suyun kıyısında uzun yapraklar ve kadife başaklar.</summary>
        private static void Reed(PlantMesh m, System.Random r, bool low, int tails)
        {
            var off = R(r, 0f, 3f); for (var k = 0; k < (low ? 2 : 4); k++) { var a = off + k * 0.785f; Upright(m, Blades, Dir(a * 2.7f) * 0.04f, a, R(r, 0.92f, 1.22f), R(r, 0.62f, 0.78f), Dir(a * 2.7f) * R(r, 0.02f, 0.12f), low ? 2 : 3, 0f, 1f, k % 2, 0.25f); }
            for (var k = 0; k < tails; k++)
            {
                var a = R(r, 0f, 6.283f); var root = Dir(a) * R(r, 0.03f, 0.10f); var h = R(r, 1.00f, 1.32f); const float head = 0.50f; var bend = Dir(a) * R(r, 0.01f, 0.06f); var from = root + bend + Vector3.up * (h - head);
                Stalk(m, root, from + Vector3.up * 0.02f, 0.0055f, a); for (var q = 0; q < 2; q++) Upright(m, Tail, from, a + q * 1.571f, head, head * 0.25f, bend, 1, 0.55f, 1f, 3, 0.85f);
            }
        }

        /// <summary>Çiçekli çalı: yelpaze gibi açılan yapraklı sürgünler, uçlarda çiçek kümeleri.</summary>
        private static void Shrub(PlantMesh m, System.Random r, bool low, int variant)
        {
            var n = low ? 6 : variant == 0 ? 12 : 10;
            for (var k = 0; k < n; k++)
            {
                var a = k * 2.39996f + R(r, -0.25f, 0.25f); var inner = k % 4 == 3; var len = R(r, 0.62f, 0.92f); var e0 = inner ? R(r, 80f, 88f) : R(r, 42f, 70f); var e1 = e0 - R(r, 18f, 46f);
                Strip(m, Twig, Dir(a) * 0.03f, a, len, len * 0.48f, e0, e1, low ? 2 : 3, 0.24f, 0.05f, k % 2, 0.30f);
                if (k % 2 == 0 || variant == 0) { var e = (e0 * 0.6f + e1 * 0.4f) * Mathf.Deg2Rad; var d = Dir(a) * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e); Head(m, Posy[k % 2], d * (len * R(r, 0.78f, 0.96f)) + Vector3.up * 0.03f, d + Vector3.up * 0.8f, R(r, 0.075f, 0.105f), -0.35f, low ? 5 : 7, R(r, 0f, 6f), 0.8f, 2, 1f); }
            }
        }

        /// <summary>Yonca halısı: üst üste binen yonca öbekleri, alçak ve koyu.</summary>
        private static void Clover(PlantMesh m, System.Random r, bool low)
        {
            var n = low ? 3 : 6;
            for (var k = 0; k < n; k++) { var a = k * 2.4f; var d = 0.36f * Mathf.Sqrt(k / (float)n); Head(m, Trefoil, Dir(a) * d + Vector3.up * R(r, 0.05f, 0.11f), Vector3.up + Dir(R(r, 0f, 6.28f)) * 0.12f, R(r, 0.21f, 0.29f), -0.16f, 7, R(r, 0f, 6f), 0.35f, k % 2, 0.62f + 0.05f * k); }
        }

        /// <summary>Patikadaki toprak kesekleri (köşeli, alçak) ve çakıllar.</summary>
        private static void Clods(PlantMesh m, System.Random r, bool low, int variant)
        {
            var n = low ? 3 : variant == 0 ? 7 : 5; for (var k = 0; k < n; k++)
            {
                var pebble = k % 3 == 2; var c = Dir(R(r, 0f, 6.283f)) * R(r, 0.02f, 0.34f); var rad = pebble ? R(r, 0.018f, 0.040f) : R(r, 0.022f, 0.062f); var h = rad * R(r, 0.7f, 1.1f); int side = low ? 4 : 5, slot = pebble ? 3 : k % 2; var off = R(r, 0f, 3f);
                var t = m.Add(c + new Vector3(R(r, -0.3f, 0.3f) * rad, h, R(r, -0.3f, 0.3f) * rad), Vector3.up, 0f, 0f, slot, 1f); var ring = new int[side]; var foot = new int[side];
                for (var q = 0; q < side; q++) { var d = Dir(off + q * 6.283f / side) * rad * R(r, 0.8f, 1.2f); ring[q] = m.Add(c + d * 0.86f + Vector3.up * h * R(r, 0.5f, 0.75f), d.normalized + Vector3.up * 0.7f, 0f, 0f, slot, 0.8f); foot[q] = m.Add(c + d * 1.06f - Vector3.up * 0.012f, d.normalized, 0f, 0f, slot, 0.25f); }
                for (var q = 0; q < side; q++) { var w = (q + 1) % side; m.Tri(t, ring[w], ring[q]); m.Tri(ring[q], ring[w], foot[q]); m.Tri(foot[q], ring[w], foot[w]); }
            }
        }

        // ------------------------------------------------------------------ karlı tepe

        /// <summary>Kar yastığı: kenarı zemine eriyen, üstü yuvarlak kabartı; <paramref name="lean"/> rüzgâr altına uzayan kuyruk.</summary>
        private static void Pillow(PlantMesh m, System.Random r, Vector3 c, float rx, float rz, float h, float lean, bool low, int slot, bool open)
        {
            int side = low ? 7 : 12, rows = low ? 2 : 4; var off = R(r, 0f, 6.283f); var ph = R(r, 0f, 6.283f); var i0 = m.V.Count;
            for (var j = 1; j <= rows; j++)
                for (var q = 0; q < side; q++)
                {
                    var a = off + q * 6.28319f / side; var s = j / (float)rows; var wob = 1f + 0.10f * Mathf.Sin(a * 3f + ph) + 0.06f * Mathf.Sin(a * 5f - ph); var d = Dir(a);
                    var tail = 1f + lean * Mathf.Max(0f, d.x) * s; var y = h * Mathf.Cos(s * 1.5708f) * (1f + 0.25f * lean * -d.x * s);
                    m.Add(c + new Vector3(d.x * rx * s * wob * tail, y - (j == rows ? open ? 0.03f : h * 0.18f : 0f), d.z * rz * s * wob), Vector3.up * (1.25f - s) + d * s * (open ? 0.55f : 1.1f), 0f, 0f, slot, open ? 1f : 1f - 0.45f * s * s);
                }
            var top = m.Add(c + Vector3.up * h, Vector3.up, 0f, 0f, slot, 1f);
            for (var q = 0; q < side; q++) { var w = (q + 1) % side; m.Tri(top, i0 + w, i0 + q); for (var j = 0; j < rows - 1; j++) { int x0 = i0 + j * side + q, x1 = i0 + j * side + w; m.Tri(x0, x1, x0 + side); m.Tri(x0 + side, x1, x1 + side); } }
        }

        /// <summary>Karın içinden çıkan kuru ot: saman rengi, uçları kırağılı, dibinde küçük kar yastığı.</summary>
        private static void SnowTuft(PlantMesh m, System.Random r, bool low, int variant)
        {
            Pillow(m, r, Vector3.zero, 0.24f, 0.21f, 0.075f, 0f, low, 2, true);
            var n = low ? 6 : variant == 0 ? 17 : 12;
            for (var k = 0; k < n; k++)
            {
                var a = R(r, 0f, 6.283f); var len = R(r, 0.24f, 0.50f); var root = Dir(a) * R(r, 0.01f, 0.08f) + Vector3.up * 0.03f; float e0 = R(r, 66f, 86f), e1 = R(r, -28f, 40f);
                Leaf(m, root, a + R(r, -0.4f, 0.4f), len, low ? 0.016f : 0.009f, e0, e1, low ? 2 : 4, false, 0f, 0.3f);
                if (low || k % 3 != 0) continue;
                // kırağı: yaprağın uca yakın üst yüzünde beyaz ince dilim
                var i = m.V.Count - 1; var tip = m.V[i]; var back = m.V[i - 2]; var d = (tip - back).normalized; var sd = Dir(a + 1.5708f) * 0.011f; var up = Vector3.up * 0.007f;
                var p0 = m.Add(back - d * 0.02f + up, Vector3.up, 0f, 0.7f, 3, 1f); var p1 = m.Add((back + tip) * 0.5f + sd + up, Vector3.up + sd * 20f, 1f, 0.85f, 2, 1f); var p2 = m.Add((back + tip) * 0.5f - sd + up, Vector3.up - sd * 20f, -1f, 0.85f, 2, 1f); var p3 = m.Add(tip + d * 0.012f, Vector3.up, 0f, 1f, 3, 1f);
                m.Tri(p0, p1, p2); m.Tri(p1, p3, p2);
            }
        }

        /// <summary>Kar başlıklı taşlar: köşeli gri taş, üstünde kenarından sarkan kalın kar; ikinci biçimde yanında buz kristalleri.</summary>
        private static void SnowStones(PlantMesh m, System.Random r, bool low, int variant)
        {
            var n = low ? 1 : variant == 0 ? 3 : 2;
            for (var k = 0; k < n; k++)
            {
                var c = k == 0 ? Vector3.zero : Dir(R(r, 0f, 6.283f)) * R(r, 0.22f, 0.32f); var rad = k == 0 ? R(r, 0.17f, 0.22f) : R(r, 0.06f, 0.11f); var h = rad * R(r, 0.85f, 1.15f); var side = low ? 5 : 7; var off = R(r, 0f, 3f); var i0 = m.V.Count;
                for (var q = 0; q < side; q++)
                {
                    var d = Dir(off + q * 6.28319f / side) * rad * R(r, 0.86f, 1.14f);
                    m.Add(c + d * 1.08f - Vector3.up * 0.04f, d.normalized, 0f, 0f, q % 2, 0.35f); m.Add(c + d * 1.02f + Vector3.up * h * 0.55f, d.normalized + Vector3.up * 0.25f, 0f, 0f, q % 2, 0.85f); m.Add(c + d * 0.74f + Vector3.up * h, d.normalized * 0.6f + Vector3.up, 0f, 0f, 1, 1f);
                }
                for (var q = 0; q < side; q++) { int x0 = i0 + q * 3, x1 = i0 + (q + 1) % side * 3; for (var j = 0; j < 2; j++) { m.Tri(x0 + j, x0 + j + 1, x1 + j); m.Tri(x1 + j, x0 + j + 1, x1 + j + 1); } }
                Pillow(m, r, c + Vector3.up * h * 0.93f, rad * 0.98f, rad * 0.94f, h * 0.52f, 0f, low, 2, false);
            }
            Pillow(m, r, new Vector3(0.12f, 0f, 0.05f), 0.36f, 0.27f, 0.06f, 0.35f, true, 2, true);
            if (low || variant == 0) return;
            for (var k = 0; k < 5; k++)      // buz kristalleri: altı köşeli değil dört köşeli ince prizma, ucu sivri
            {
                var b = Dir(R(r, 2.2f, 4.0f)) * R(r, 0.24f, 0.33f); var ax = (Vector3.up + Dir(R(r, 0f, 6.283f)) * R(r, 0.1f, 0.5f)).normalized; var len = R(r, 0.09f, 0.20f); var w = len * 0.15f; var i0 = m.V.Count;
                for (var q = 0; q < 4; q++) { var o = Dir(k + q * 1.5708f); m.Add(b + o * w - Vector3.up * 0.02f, o, 0f, 0f, 3, 0.7f); m.Add(b + ax * len * 0.72f + o * w * 0.9f, o + Vector3.up * 0.3f, 0f, 0f, 3, 1f); }
                var tip = m.Add(b + ax * len, ax, 0f, 0f, 2, 1f); for (var q = 0; q < 4; q++) { int x0 = i0 + q * 2, x1 = i0 + (q + 1) % 4 * 2; m.Tri(x0, x0 + 1, x1); m.Tri(x1, x0 + 1, x1 + 1); m.Tri(x0 + 1, tip, x1 + 1); }
            }
        }

        /// <summary>Kışa dayanan çalı: çıplak dallar, birkaç koyu yaprak, kırmızı ya da turuncu meyve salkımları, çatallarda kar.</summary>
        private static void SnowSprig(PlantMesh m, System.Random r, bool low, int variant)
        {
            Pillow(m, r, Vector3.zero, 0.30f, 0.26f, 0.09f, 0f, low, 2, true);
            var arms = low ? 4 : variant == 0 ? 8 : 6;
            for (var k = 0; k < arms; k++)
            {
                var a = k * 6.283f / arms + R(r, -0.3f, 0.3f); var p = Dir(a) * 0.03f; var d = (Dir(a) * R(r, 0.35f, 0.75f) + Vector3.up).normalized; var seg = low ? 1 : 3; var len = R(r, 0.42f, 0.68f) / seg;
                for (var i = 0; i < seg; i++)
                {
                    var q = p + d * len; Stem(m, p, q, 0.010f - 0.002f * i); p = q; d = (d + Dir(a + R(r, -1.2f, 1.2f)) * 0.42f + Vector3.up * R(r, -0.25f, 0.15f)).normalized;
                    if (low) { Berry(m, p, 0.045f, true); continue; }
                    var b = R(r, 0f, 6.283f); for (var j = 0; j < (i == seg - 1 ? 5 : 2); j++) Berry(m, p + Dir(b + j * 1.9f) * R(r, 0.018f, 0.035f) + Vector3.up * R(r, -0.035f, 0.012f), R(r, 0.014f, 0.020f), false);
                    if (i < seg - 1) for (var j = 0; j < 2; j++) Leaf(m, p, b + j * 2.8f, R(r, 0.09f, 0.13f), 0.026f, 30f, -30f, 2, true, 0.4f, 0.5f);
                    if ((i + k) % 2 == 0) Pillow(m, r, p + Vector3.up * 0.008f, 0.035f, 0.030f, 0.030f, 0f, true, 2, false);
                }
            }
        }

        private static void Berry(PlantMesh m, Vector3 c, float rad, bool low)
        {
            var t = m.Add(c + Vector3.up * rad, Vector3.up, 0f, 0.8f, 3, 1f); var b = m.Add(c - Vector3.up * rad, Vector3.down, 0f, 0.8f, 3, 0.35f); var side = low ? 3 : 5; var i0 = m.V.Count;
            for (var q = 0; q < side; q++) { var o = Dir(q * 6.28319f / side); m.Add(c + o * rad, o, 0f, 0.8f, 3, 0.75f); }
            for (var q = 0; q < side; q++) { int x0 = i0 + q, x1 = i0 + (q + 1) % side; m.Tri(t, x1, x0); m.Tri(b, x0, x1); }
        }

        /// <summary>Rüzgârın yığdığı kar: esme yönünde uzayan bir iki dalga ve yuvarlanmış kar topakları.</summary>
        private static void SnowDrift(PlantMesh m, System.Random r, bool low, int variant)
        {
            Pillow(m, r, Vector3.zero, R(r, 0.42f, 0.52f), R(r, 0.20f, 0.26f), R(r, 0.12f, 0.17f), 0.8f, low, 2, true);
            if (low) return;
            Pillow(m, r, new Vector3(0.18f, 0f, variant == 0 ? 0.34f : -0.32f), 0.30f, 0.13f, 0.075f, 0.9f, false, 2, true);
            for (var k = 0; k < 4; k++) { var c = new Vector3(R(r, -0.55f, -0.30f), 0.010f, R(r, -0.32f, 0.32f)); var s = R(r, 0.022f, 0.05f); Pillow(m, r, c, s, s * 0.9f, s * 1.2f, 0f, true, 2, false); }
        }
    }
}
