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
        public readonly List<Vector2> U = new List<Vector2>();       // x: en, y: esneklik
        public readonly List<Vector2> S = new List<Vector2>();       // x: renk yuvası, y: dip gölgesi (0 dip)
        public readonly List<int> T = new List<int>();

        public int Add(Vector3 p, Vector3 n, float across, float flex, int slot, float light)
        {
            V.Add(p); N.Add(n.normalized); U.Add(new Vector2(across, flex)); S.Add(new Vector2(slot, light));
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
                case PlantKind.TallGrass: Grass(m, rnd, low, variant == 0 ? 15 : 11, 0.34f, 0.60f, 0.14f, variant == 0 ? 0 : 4); break;
                case PlantKind.Lupin: Lupin(m, rnd, low, variant == 0 ? 3 : 2); break;
                case PlantKind.Daisy: Daisy(m, rnd, low, variant == 0 ? 6 : 4); break;
                case PlantKind.Poppy: Poppy(m, rnd, low, variant == 0 ? 4 : 3); break;
                case PlantKind.Broadleaf: Broadleaf(m, rnd, low, variant == 0 ? 9 : 7); break;
                case PlantKind.Reed: Reed(m, rnd, low, variant == 0 ? 3 : 1); break;
                case PlantKind.Shrub: Shrub(m, rnd, low, variant); break;
                case PlantKind.Clover: Clover(m, rnd, low, variant == 0 ? 15 : 11); break;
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
                case PlantKind.Fern: slots[0] = Mix(0.25f, 0.46f, 0.18f, 0.42f, 0.60f, 0.22f); break;
                case PlantKind.Broadleaf: slots[0] = Mix(0.20f, 0.42f, 0.25f, 0.34f, 0.56f, 0.27f); break;
                case PlantKind.TallGrass: slots[0] = Mix(0.38f, 0.55f, 0.20f, 0.60f, 0.68f, 0.30f); break;
                case PlantKind.Reed: slots[0] = Mix(0.34f, 0.52f, 0.24f, 0.50f, 0.62f, 0.28f); break;
                case PlantKind.Clover: slots[0] = Mix(0.13f, 0.30f, 0.12f, 0.24f, 0.42f, 0.14f); break;
                case PlantKind.Shrub: slots[0] = Mix(0.17f, 0.36f, 0.15f, 0.30f, 0.47f, 0.17f); break;
                case PlantKind.Clod: slots[0] = Mix(0.46f, 0.33f, 0.21f, 0.60f, 0.46f, 0.30f); break;
                case PlantKind.SnowTuft: slots[0] = Mix(0.62f, 0.45f, 0.24f, 0.80f, 0.64f, 0.36f); break;
                case PlantKind.SnowStone: slots[0] = Mix(0.38f, 0.38f, 0.43f, 0.58f, 0.52f, 0.50f); break;
                case PlantKind.SnowSprig: slots[0] = Mix(0.32f, 0.21f, 0.16f, 0.44f, 0.30f, 0.22f); break;
                default: slots[0] = Mix(0.28f, 0.48f, 0.20f, 0.40f, 0.58f, 0.24f); break;
            }
            slots[1] = Color.Lerp(slots[0], new Color(0.74f, 0.82f, 0.40f), 0.42f);
            slots[2] = Color.white; slots[3] = new Color(0.80f, 0.68f, 0.40f);
            switch (kind)
            {
                case PlantKind.SnowTuft: slots[1] = Color.Lerp(slots[0], new Color(0.97f, 0.92f, 0.78f), 0.55f); slots[2] = Snow; slots[3] = new Color(0.90f, 0.95f, 1f); break;
                case PlantKind.SnowStone: slots[1] = Color.Lerp(slots[0], new Color(0.70f, 0.72f, 0.78f), 0.4f); slots[2] = Snow; slots[3] = new Color(0.62f, 0.84f, 0.96f); break;
                case PlantKind.SnowSprig: slots[1] = Mix(0.16f, 0.36f, 0.24f, 0.26f, 0.46f, 0.26f); slots[2] = Snow; slots[3] = tone < 0.7f ? new Color(0.86f, 0.17f, 0.15f) : new Color(0.95f, 0.50f, 0.16f); break;
                case PlantKind.SnowDrift: slots[0] = new Color(0.80f, 0.88f, 0.98f); slots[1] = Snow; slots[2] = Snow; slots[3] = new Color(0.70f, 0.88f, 0.98f); break;
                case PlantKind.Clod: slots[1] = Color.Lerp(slots[0], new Color(0.72f, 0.60f, 0.42f), 0.4f); slots[3] = Color.Lerp(new Color(0.50f, 0.49f, 0.47f), new Color(0.72f, 0.68f, 0.60f), tone); break;
                case PlantKind.Clover: slots[2] = new Color(0.93f, 0.90f, 0.95f); break;
                case PlantKind.Shrub:
                    slots[2] = tone < 0.34f ? new Color(0.95f, 0.52f, 0.66f) : tone < 0.58f ? new Color(0.97f, 0.94f, 0.90f) : tone < 0.80f ? new Color(0.98f, 0.62f, 0.34f) : new Color(0.80f, 0.42f, 0.78f);
                    slots[3] = new Color(0.98f, 0.82f, 0.36f); break;
                case PlantKind.Lupin:
                    slots[2] = tone < 0.52f ? Color.Lerp(new Color(0.36f, 0.32f, 0.80f), new Color(0.52f, 0.40f, 0.86f), tone * 1.9f)
                        : tone < 0.82f ? new Color(0.88f, 0.46f, 0.66f) : new Color(0.90f, 0.86f, 0.97f);
                    slots[3] = Color.Lerp(slots[2], Color.white, 0.35f); break;
                case PlantKind.Daisy: slots[2] = tone < 0.8f ? new Color(0.97f, 0.96f, 0.91f) : new Color(0.98f, 0.86f, 0.52f); slots[3] = new Color(0.95f, 0.72f, 0.20f); break;
                case PlantKind.Poppy: slots[2] = tone < 0.65f ? new Color(0.90f, 0.30f, 0.20f) : new Color(0.96f, 0.56f, 0.26f); slots[3] = new Color(0.26f, 0.22f, 0.16f); break;
                case PlantKind.Reed: slots[3] = new Color(0.42f, 0.27f, 0.16f); break;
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

        /// <summary>Eğrelti: yay gibi açılan dallar, iki yanında sık yaprakçıklar (dişli kenar gerçek geometri).</summary>
        private static void Fern(PlantMesh m, System.Random r, bool low, int variant)
        {
            var fronds = low ? 7 : variant == 0 ? 10 : 8;
            for (var k = 0; k < fronds; k++)
            {
                var ang = (k + R(r, -0.25f, 0.25f)) * Mathf.PI * 2f / fronds; var len = R(r, 0.46f, 0.72f);
                var r0 = R(r, 62f, 78f); var r1 = R(r, -38f, -8f);
                if (low) { Leaf(m, Dir(ang) * 0.02f, ang, len, 0.085f, r0, r1, 3, false, 0.1f, 0.35f); continue; }
                var dir = Dir(ang); var side = new Vector3(-dir.z, 0f, dir.x); var p = dir * 0.02f;
                const int pairs = 10; var step = len / pairs;
                for (var i = 0; i < pairs; i++)
                {
                    var s = (i + 0.5f) / pairs; var el = Mathf.Lerp(r0, r1, s) * Mathf.Deg2Rad;
                    var tan = dir * Mathf.Cos(el) + Vector3.up * Mathf.Sin(el);
                    var nor = Vector3.Cross(side, tan); if (nor.y < 0f) nor = -nor;
                    var w = 0.155f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.10f + 0.88f * Mathf.Pow(s, 0.8f))), 0.8f);
                    var lt = 0.10f + 0.90f * Mathf.Sqrt(s); var f = 0.1f + 0.9f * s;
                    if (s > 0.12f)
                        for (var q = -1; q <= 1; q += 2)
                        {
                            var n2 = nor + side * q * 0.3f;
                            var a = m.Add(p - tan * step * 0.10f, n2, 0f, f, 0, lt * 0.8f); var b = m.Add(p + tan * step * 0.92f, n2, 0f, f, 0, lt * 0.8f);
                            var c = m.Add(p + side * q * w + tan * (step * 0.75f + w * 0.28f) - nor * w * 0.16f, n2, q, f, 1, lt);
                            m.Tri(a, c, b);
                        }
                    p += tan * step;
                }
            }
        }

        private static void Grass(PlantMesh m, System.Random r, bool low, int blades, float h0, float h1, float spread, int heads)
        {
            var n = low ? Mathf.Max(5, blades / 2) : blades;
            for (var k = 0; k < n; k++)
            {
                var a = R(r, 0f, Mathf.PI * 2f); var root = Dir(a) * (Mathf.Sqrt(R(r, 0f, 1f)) * spread * 0.6f);
                Leaf(m, root, a + R(r, -0.5f, 0.5f), R(r, h0, h1) * 1.12f, low ? 0.016f : 0.010f, R(r, 74f, 88f), R(r, 18f, 62f), low ? 2 : 3, false, 0f, 0.3f);
            }
            if (low) return;
            for (var k = 0; k < heads; k++)      // başaklı ince saplar: silueti çeşitlendirir
            {
                var a = R(r, 0f, Mathf.PI * 2f); var root = Dir(a) * 0.05f; var top = root + Dir(a) * R(r, 0.06f, 0.16f) + Vector3.up * R(r, h1 * 0.95f, h1 * 1.2f);
                Stem(m, root, top, 0.004f);
                var d = (top - root).normalized; var sd = Dir(a + 1.57f);
                var p0 = m.Add(top - d * 0.02f, Vector3.up, 0f, 0.9f, 3, 0.8f); var p1 = m.Add(top + d * 0.05f + sd * 0.014f, sd, 1f, 1f, 3, 1f);
                var p2 = m.Add(top + d * 0.05f - sd * 0.014f, -sd, -1f, 1f, 3, 1f); var p3 = m.Add(top + d * 0.14f + Dir(a) * 0.02f, Vector3.up, 0f, 1f, 3, 1f);
                m.Tri(p0, p1, p2); m.Tri(p1, p3, p2);
            }
        }

        private static void Broadleaf(PlantMesh m, System.Random r, bool low, int leaves)
        {
            for (var k = 0; k < leaves; k++)
            {
                var inner = k % 3 == 2; var a = (k + R(r, -0.3f, 0.3f)) * 2.4f;
                Leaf(m, Dir(a) * 0.03f, a, R(r, 0.30f, 0.46f) * (inner ? 0.8f : 1f), R(r, 0.075f, 0.11f), inner ? 82f : 64f, inner ? 20f : -30f, low ? 2 : 4, !low, 0.05f, 0.45f);
            }
        }

        /// <summary>Acı bakla: el biçimli yapraklar + dik çiçek başağı (halka halka çiçekler, uca doğru küçülür ve açılır).</summary>
        private static void Lupin(PlantMesh m, System.Random r, bool low, int spikes)
        {
            var clusters = low ? 3 : 6;
            for (var k = 0; k < clusters; k++)
            {
                var a = (k + R(r, -0.2f, 0.2f)) * Mathf.PI * 2f / clusters; var hub = Dir(a) * R(r, 0.10f, 0.17f) + Vector3.up * R(r, 0.12f, 0.24f);
                var fingers = low ? 3 : 7;
                for (var q = 0; q < fingers; q++)
                {
                    var b = a + q * Mathf.PI * 2f / fingers; var d = Dir(b); var sd = new Vector3(-d.z, 0f, d.x);
                    var w = low ? 0.045f : 0.02f; var len = 0.12f;
                    var p0 = m.Add(hub, Vector3.up, 0f, 0.4f, 0, 0.4f); var p1 = m.Add(hub + d * len * 0.6f + sd * w + Vector3.up * 0.03f, Vector3.up + sd * 0.3f, 1f, 0.5f, 1, 0.75f);
                    var p2 = m.Add(hub + d * len * 0.6f - sd * w + Vector3.up * 0.03f, Vector3.up - sd * 0.3f, -1f, 0.5f, 0, 0.75f); var p3 = m.Add(hub + d * len, Vector3.up + d * 0.4f, 0f, 0.55f, 1, 0.9f);
                    m.Tri(p0, p1, p2); m.Tri(p1, p3, p2);
                }
            }
            for (var k = 0; k < spikes; k++)
            {
                var a = R(r, 0f, Mathf.PI * 2f); var root = Dir(a) * 0.05f; var h = R(r, 0.62f, 0.90f) - k * 0.09f;
                var axis = (Vector3.up + Dir(a) * R(r, 0.05f, 0.16f)).normalized; Stem(m, root, root + axis * h, 0.008f);
                var rings = low ? 1 : 10; var from = 0.42f;
                if (low)
                {
                    var c0 = root + axis * h * from; var tip = m.Add(root + axis * h, Vector3.up, 0f, 1f, 3, 1f); var ring = new int[4];
                    for (var q = 0; q < 4; q++) { var d = Dir(q * 1.57f); ring[q] = m.Add(c0 + d * 0.05f, d, 0f, 0.6f, 2, 0.7f); }
                    for (var q = 0; q < 4; q++) m.Tri(ring[q], tip, ring[(q + 1) % 4]);
                    continue;
                }
                for (var i = 0; i < rings; i++)
                {
                    var s = i / (rings - 1f); var c = root + axis * h * Mathf.Lerp(from, 1f, s); var rad = Mathf.Lerp(0.052f, 0.012f, Mathf.Pow(s, 1.4f)); var sz = Mathf.Lerp(0.034f, 0.014f, s);
                    var n = s > 0.8f ? 3 : 5;
                    for (var q = 0; q < n; q++)
                    {
                        var d = Dir((q + (i % 2) * 0.5f) * Mathf.PI * 2f / n + a); var sd = new Vector3(-d.z, 0f, d.x); var o = c + d * rad;
                        var f = 0.55f + 0.45f * s; var lt = 0.7f + 0.3f * s;
                        var p0 = m.Add(o - Vector3.up * sz * 0.55f - d * rad * 0.4f, d - Vector3.up * 0.2f, 0f, f, 2, lt * 0.8f); var p1 = m.Add(o + sd * sz * 0.55f, d + sd * 0.5f, 1f, f, 2, lt);
                        var p2 = m.Add(o - sd * sz * 0.55f, d - sd * 0.5f, -1f, f, 2, lt); var p3 = m.Add(o + Vector3.up * sz * 0.8f - d * rad * 0.2f, d + Vector3.up * 0.6f, 0f, f, 3, 1f);
                        m.Tri(p0, p1, p2); m.Tri(p1, p3, p2);
                    }
                }
            }
        }

        private static void Daisy(PlantMesh m, System.Random r, bool low, int stems)
        {
            for (var k = 0; k < (low ? 2 : 5); k++) Leaf(m, Vector3.zero, R(r, 0f, 6.28f), R(r, 0.12f, 0.2f), 0.022f, 60f, 5f, 2, false, 0f, 0.5f);
            for (var k = 0; k < (low ? Mathf.Max(3, stems - 2) : stems); k++)
            {
                var a = R(r, 0f, Mathf.PI * 2f); var root = Dir(a) * R(r, 0.02f, 0.11f); var top = root + Dir(a) * R(r, 0.02f, 0.12f) + Vector3.up * R(r, 0.24f, 0.44f);
                Stem(m, root, top, 0.005f);
                var nor = (Vector3.up + Dir(R(r, 0f, 6.28f)) * R(r, 0.15f, 0.55f)).normalized; var ax = Vector3.Cross(nor, Vector3.right).normalized; var az = Vector3.Cross(nor, ax);
                var petals = low ? 5 : 11; var rad = R(r, 0.042f, 0.056f);
                for (var q = 0; q < petals; q++)
                {
                    float b = q * Mathf.PI * 2f / petals, w = Mathf.PI / petals * (low ? 1.0f : 0.78f);
                    Vector3 P(float an, float rr) => top + (ax * Mathf.Cos(an) + az * Mathf.Sin(an)) * rr;
                    var c = m.Add(top, nor, 0f, 0.95f, 2, 0.7f);
                    m.Tri(c, m.Add(P(b - w, rad) + nor * 0.004f, nor, -1f, 1f, 2, 1f), m.Add(P(b + w, rad) + nor * 0.004f, nor, 1f, 1f, 2, 1f));
                }
                var cc = m.Add(top + nor * 0.016f, nor, 0f, 1f, 3, 1f); var ring = low ? 3 : 6; var first = 0; var last = 0;
                for (var q = 0; q < ring; q++)
                {
                    var b = q * Mathf.PI * 2f / ring; var d = ax * Mathf.Cos(b) + az * Mathf.Sin(b);
                    var id = m.Add(top + d * 0.017f + nor * 0.006f, nor + d * 0.6f, 0f, 1f, 3, 0.85f);
                    if (q == 0) first = id; else m.Tri(cc, last, id);
                    last = id;
                }
                m.Tri(cc, last, first);
            }
        }

        /// <summary>Çiçekli çalı: yelpaze gibi açılan kemerli dallar, dal boyunca küçük yapraklar, uçlarda çiçek kümeleri. Kubbe değil: dal araları boş.</summary>
        private static void Shrub(PlantMesh m, System.Random r, bool low, int variant)
        {
            var n = low ? 6 : variant == 0 ? 10 : 8;
            for (var k = 0; k < n; k++)
            {
                var a = k * 6.283f / n + R(r, -0.35f, 0.35f); var d = Dir(a); var len = R(r, 0.55f, 0.95f); var el = R(r, 48f, 82f) * Mathf.Deg2Rad; var p = d * 0.04f; var last = p;
                var seg = low ? 3 : 5;
                for (var i = 1; i <= seg; i++)
                {
                    var e = el - i / (float)seg * R(r, 0.5f, 0.85f); p += (d * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e)) * (len / seg); Stem(m, last, p, (low ? 0.014f : 0.010f) * (1.2f - i / (float)seg)); last = p; var s = i / (float)seg;
                    for (var q = 0; q < (low ? 2 : 4); q++) Leaf(m, p, a + R(r, -1.7f, 1.7f), R(r, 0.10f, 0.17f), low ? 0.055f : 0.036f, R(r, 5f, 65f), R(r, -30f, 15f), low ? 1 : 2, false, s * 0.55f, 0.45f);
                }
                var heads = low ? 1 : 3; for (var q = 0; q < heads; q++) Bloom(m, r, last + new Vector3(R(r, -0.07f, 0.07f), R(r, -0.05f, 0.05f), R(r, -0.07f, 0.07f)), R(r, 0.045f, 0.065f) * (low ? 1.5f : 1f), low);
            }
        }

        private static void Bloom(PlantMesh m, System.Random r, Vector3 at, float rad, bool low)
        {
            var c = m.Add(at + Vector3.up * rad * 0.35f, Vector3.up, 0f, 0.8f, low ? 2 : 3, 1f); var n = low ? 4 : 5; var off = R(r, 0f, 3f); var up = new Vector3(R(r, -0.5f, 0.5f), 1f, R(r, -0.5f, 0.5f)).normalized;
            var x = Vector3.Cross(up, Vector3.forward).normalized; var z = Vector3.Cross(x, up);
            for (var q = 0; q < n; q++)
            {
                float a = off + q * 6.283f / n, w = 6.283f / n * 0.46f; Vector3 P(float g, float k) => at + (x * Mathf.Cos(g) + z * Mathf.Sin(g)) * rad * k;
                var u = m.Add(P(a - w, 0.78f), up, 0f, 0.85f, 2, 0.82f); var t = m.Add(P(a, 1.08f) + up * rad * 0.12f, up, 0f, 0.9f, 2, 1f); var v = m.Add(P(a + w, 0.78f), up, 0f, 0.85f, 2, 0.82f); m.Tri(c, t, u); m.Tri(c, v, t);
            }
        }

        /// <summary>Yonca halısı: kısa saplarda üçlü yapraklar, arada tek tük minik beyaz çiçek.</summary>
        private static void Clover(PlantMesh m, System.Random r, bool low, int count)
        {
            var n = low ? 6 : count; for (var k = 0; k < n; k++)
            {
                float a = R(r, 0f, 6.283f), d = Mathf.Sqrt(R(r, 0f, 1f)) * 0.42f, h = R(r, 0.07f, 0.17f), size = R(r, 0.050f, 0.085f) * (low ? 1.9f : 1f); var top = Dir(a) * d + Vector3.up * h; var off = R(r, 0f, 6.283f);
                for (var q = 0; q < 3; q++) Leaf(m, top, off + q * 2.094f, size * 1.25f, size * 0.55f, 24f, -14f, 1, !low && k % 2 == 0, 0.25f, 0.62f);
                if (!low && k % 6 == 0) Bloom(m, r, top + Vector3.up * 0.05f, 0.026f, true);
            }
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

        private static void Poppy(PlantMesh m, System.Random r, bool low, int stems)
        {
            for (var k = 0; k < (low ? 3 : 6); k++) Leaf(m, Vector3.zero, k * 1.05f + R(r, -0.2f, 0.2f), R(r, 0.14f, 0.24f), 0.024f, 58f, -5f, 2, false, 0f, 0.5f);
            for (var k = 0; k < stems; k++)
            {
                var a = R(r, 0f, Mathf.PI * 2f); var root = Dir(a) * 0.03f; var top = root + Dir(a) * R(r, 0.04f, 0.14f) + Vector3.up * R(r, 0.28f, 0.46f);
                Stem(m, root, top, 0.005f);
                var petals = low ? 3 : 5; var rad = R(r, 0.052f, 0.068f);
                for (var q = 0; q < petals; q++)     // çanak: taç yaprakları dışa ve yukarı açılır
                {
                    var b = q * Mathf.PI * 2f / petals; var d = Dir(b); var sd = new Vector3(-d.z, 0f, d.x); var w = rad * (low ? 0.9f : 0.68f);
                    var p0 = m.Add(top, Vector3.up, 0f, 0.95f, 2, 0.55f); var p1 = m.Add(top + d * rad * 0.8f + sd * w + Vector3.up * 0.022f, Vector3.up - d * 0.4f + sd * 0.3f, 1f, 1f, 2, 0.95f);
                    var p2 = m.Add(top + d * rad * 0.8f - sd * w + Vector3.up * 0.022f, Vector3.up - d * 0.4f - sd * 0.3f, -1f, 1f, 2, 0.95f); var p3 = m.Add(top + d * rad * 1.05f + Vector3.up * 0.05f, Vector3.up - d * 0.6f, 0f, 1f, 2, 1f);
                    m.Tri(p0, p1, p2); m.Tri(p1, p3, p2);
                }
                var cc = m.Add(top + Vector3.up * 0.026f, Vector3.up, 0f, 1f, 3, 1f);
                for (var q = 0; q < 4; q++) m.Tri(cc, m.Add(top + Dir(q * 1.57f) * 0.015f + Vector3.up * 0.008f, Dir(q * 1.57f) + Vector3.up, 0f, 1f, 3, 0.8f), m.Add(top + Dir(q * 1.57f + 1.57f) * 0.015f + Vector3.up * 0.008f, Dir(q * 1.57f + 1.57f) + Vector3.up, 0f, 1f, 3, 0.8f));
            }
        }

        private static void Reed(PlantMesh m, System.Random r, bool low, int tails)
        {
            var n = low ? 6 : 12;
            for (var k = 0; k < n; k++)
            {
                var a = R(r, 0f, Mathf.PI * 2f);
                Leaf(m, Dir(a) * R(r, 0.02f, 0.12f), a, R(r, 0.75f, 1.25f), low ? 0.026f : 0.016f, R(r, 80f, 89f), R(r, 35f, 78f), low ? 2 : 4, false, 0f, 0.3f);
            }
            for (var k = 0; k < tails; k++)
            {
                var a = R(r, 0f, Mathf.PI * 2f); var root = Dir(a) * 0.05f; var h = R(r, 0.95f, 1.25f); var top = root + Dir(a) * R(r, 0.02f, 0.12f) + Vector3.up * h;
                Stem(m, root, top, 0.006f);
                var d = (top - root).normalized; const int ring = 5; var c0 = top - d * 0.2f; var c1 = top - d * 0.05f; var i0 = m.V.Count;
                for (var q = 0; q < ring; q++) { var o = Dir(q * 6.2832f / ring); m.Add(c0 + o * 0.022f, o, 0f, 0.85f, 3, 0.75f); m.Add(c1 + o * 0.022f, o + Vector3.up * 0.4f, 0f, 0.95f, 3, 1f); }
                var cap = m.Add(top - d * 0.02f, Vector3.up, 0f, 1f, 3, 1f);
                for (var q = 0; q < ring; q++) { int x0 = i0 + q * 2, x1 = i0 + (q + 1) % ring * 2; m.Tri(x0, x0 + 1, x1); m.Tri(x1, x0 + 1, x1 + 1); m.Tri(x0 + 1, cap, x1 + 1); }
            }
        }
    }
}
