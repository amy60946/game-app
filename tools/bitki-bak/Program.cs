// Bitki kalıplarını dosyaya yazar: dotnet run --project tools/bitki-bak -- <çıktı.json>
// Adanın bir yerindeki bitki örtüsü (canlı denemede oyuna takılır, tools/preview/canli.cjs EKAG): … -- alan <x> <z> <yarıçap> <çıktı.ekag>
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using Pofi.Logic.Island; using UnityEngine;

namespace UnityEngine
{
    public struct Vector2 { public float x, y; public Vector2(float a, float b) { x = a; y = b; } }
    public struct Vector4 { public float x, y, z, w; public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } }
    public struct Rect { public float x, y, width, height; public Rect(float a, float b, float c, float d) { x = a; y = b; width = c; height = d; } public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height; public Vector2 center => new Vector2(x + width * 0.5f, y + height * 0.5f); }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
        public static Vector3 zero => default; public static Vector3 up => new Vector3(0f, 1f, 0f); public static Vector3 down => new Vector3(0f, -1f, 0f); public static Vector3 right => new Vector3(1f, 0f, 0f); public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k); public static Vector3 operator *(float k, Vector3 a) => a * k; public static Vector3 operator /(Vector3 a, float k) => a * (1f / k);
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public float sqrMagnitude => Dot(this, this); public float magnitude => MathF.Sqrt(Dot(this, this)); public Vector3 normalized { get { var m = magnitude; return m > 1e-5f ? this / m : zero; } } public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    }
    public struct Color
    {
        public float r, g, b, a; public Color(float x, float y, float z, float w = 1f) { r = x; g = y; b = z; a = w; } public static Color white => new Color(1f, 1f, 1f);
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k); public static Color Lerp(Color p, Color q, float t) { t = Mathf.Clamp01(t); return new Color(p.r + (q.r - p.r) * t, p.g + (q.g - p.g) * t, p.b + (q.b - p.b) * t, p.a + (q.a - p.a) * t); }
        private static float L(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f); public Color linear => new Color(L(r), L(g), L(b), a);
    }
    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180f; public static float Cos(float a) => MathF.Cos(a); public static float Sin(float a) => MathF.Sin(a); public static float Sqrt(float a) => MathF.Sqrt(a); public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Abs(float a) => MathF.Abs(a); public static int Abs(int a) => Math.Abs(a); public static float Max(float a, float b) => MathF.Max(a, b); public static int Max(int a, int b) => Math.Max(a, b); public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Clamp01(float a) => Math.Clamp(a, 0f, 1f); public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }
}

internal static class Program
{
    private static void Main(string[] a)
    {
        if (a[0] == "alan") { Alan(float.Parse(a[1], CultureInfo.InvariantCulture), float.Parse(a[2], CultureInfo.InvariantCulture), float.Parse(a[3], CultureInfo.InvariantCulture), a[4]); return; }
        if (a[0] == "doga") { Doga(a); return; }
        var o = new StringBuilder("["); var ilk = true; var yuva = new Color[4]; string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        foreach (PlantKind k in Enum.GetValues(typeof(PlantKind)))
            for (var q = 0; q < Pofi.World.PlantMeshes.Variants * 2; q++)
            {
                var low = q >= Pofi.World.PlantMeshes.Variants; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector4>(); var c = new List<Color>(); var t = new List<int>();
                Pofi.World.PlantMeshes.Append(k, q % Pofi.World.PlantMeshes.Variants, low, Vector3.zero, 0f, 1f, 0.2f + 0.45f * (q % 2), yuva, v, n, u, c, t);
                if (!ilk) o.Append(','); ilk = false;
                o.Append("{\"ad\":\"" + k + "\",\"cesit\":" + q % 2 + ",\"uzak\":" + (low ? 1 : 0) + ",\"v\":[" + string.Join(",", v.Select(p => F(p.x) + "," + F(p.y) + "," + F(p.z))) + "],\"n\":[" + string.Join(",", n.Select(p => F(p.x) + "," + F(p.y) + "," + F(p.z))) + "],\"u\":[" + string.Join(",", u.Select(p => F(p.x) + "," + F(p.y) + "," + F(p.z) + "," + F(p.w))) + "],\"c\":[" + string.Join(",", c.Select(p => F(p.r) + "," + F(p.g) + "," + F(p.b) + "," + F(p.a))) + "],\"t\":[" + string.Join(",", t) + "]}");
                Console.WriteLine($"{k,-11} {(low ? "uzak" : "yakın")} {q % 2}: {v.Count} köşe, {t.Count / 3} üçgen, boy {v.Max(p => p.y):0.00} m, yarıçap {v.Max(p => MathF.Sqrt(p.x * p.x + p.z * p.z)):0.00} m");
            }
        File.WriteAllText(a[0], o.Append(']').ToString());
    }

    /// <summary>doga &lt;çıktı.ekag&gt; tür:x:z:yön … — kodla kurulan kaya, kütük ve mantarı oyundaki yerinde dener (Pofi/Nature).</summary>
    private static void Doga(string[] a)
    {
        var t = Pofi.Tests.Logic.TestData.Terrain(); var ver = new List<float>(); var ix = new List<int>();
        foreach (var s in a.Skip(2))
        {
            var q = s.Split(':'); float x = float.Parse(q[1], CultureInfo.InvariantCulture), z = float.Parse(q[2], CultureInfo.InvariantCulture), yon = float.Parse(q[3], CultureInfo.InvariantCulture) * MathF.PI / 180f; var ol = 1f; TreeMesh m;
            switch (q[0]) { case "mantar": m = NatureShape.BounceShroom(); break; case "kutuk": m = NatureShape.Log(1, 1.55f, 0.17f); break; case "tomruk": m = NatureShape.Log(2, 2.7f, 0.30f); break; case "otur": m = NatureShape.Log(1, 3f, 0.34f); break; case "kutukdip": m = NatureShape.Stump(0); break; case "kutukdip1": m = NatureShape.Stump(1); break; case "obek": m = NatureShape.Mushrooms(0); break; default: m = NatureShape.Stone(RockKind.Boulder, 1, 3); ol = 0.52f; break; }
            var ilk = ver.Count / 14; float c = MathF.Cos(yon), n = MathF.Sin(yon), y = t.Height(x, z);
            for (var i = 0; i < m.Count; i++)
            {
                float px = m.V[i * 3] * ol, pz = m.V[i * 3 + 2] * ol, nx = m.N[i * 3], nz = m.N[i * 3 + 2];
                ver.AddRange(new[] { x + px * c + pz * n + 200f, y + m.V[i * 3 + 1] * ol, z - px * n + pz * c, nx * c + nz * n, m.N[i * 3 + 1], -nx * n + nz * c, m.Uv[i * 2], m.Uv[i * 2 + 1], 0f, 0f, m.C[i * 4], m.C[i * 4 + 1], m.C[i * 4 + 2], m.C[i * 4 + 3] });
            }
            foreach (var k in m.T) ix.Add(ilk + k); Console.WriteLine($"{q[0]}: {m.Count} köşe, {m.T.Count / 3} üçgen");
        }
        using var w = new BinaryWriter(File.Create(a[1])); w.Write(ver.Count / 14); w.Write(ix.Count); foreach (var v in ver) w.Write(v); foreach (var k in ix) w.Write(k);
    }

    /// <summary>World/Undergrowth.Build ile aynı yerleşim, tek ağda, dünya konumunda (MapWorld.Origin x = 200): köşe başına 14 sayı (konum, yön, resim yeri, renk) + üçgenler.</summary>
    private static void Alan(float x, float z, float r, string dosya)
    {
        var t = Pofi.Tests.Logic.TestData.Terrain(); var f = new Flora(t); var yuva = new Color[4]; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector4>(); var c = new List<Color>(); var k = new List<int>(); var bitki = new List<Plant>();
        for (var j = (int)MathF.Floor((z - r) / Flora.Chunk); j <= (z + r) / Flora.Chunk; j++) for (var i = (int)MathF.Floor((x - r) / Flora.Chunk); i <= (x + r) / Flora.Chunk; i++) f.Fill(i, j, bitki);
        foreach (var p in bitki)
        {
            var d = MathF.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)); if (d > r) continue;
            Pofi.World.PlantMeshes.Append(p.Kind, Math.Abs((int)p.Yaw), d > 20f, new Vector3(p.X, t.Height(p.X, p.Z) - 0.02f, p.Z), p.Yaw, p.Scale, p.Tone, yuva, v, n, u, c, k);
        }
        using var w = new BinaryWriter(File.Create(dosya)); w.Write(v.Count); w.Write(k.Count);
        for (var i = 0; i < v.Count; i++) { w.Write(v[i].x + 200f); w.Write(v[i].y); w.Write(v[i].z); w.Write(n[i].x); w.Write(n[i].y); w.Write(n[i].z); w.Write(u[i].x); w.Write(u[i].y); w.Write(u[i].z); w.Write(u[i].w); w.Write(c[i].r); w.Write(c[i].g); w.Write(c[i].b); w.Write(c[i].a); }
        foreach (var q in k) w.Write(q);
        Console.WriteLine($"{bitki.Count} bitki, {v.Count} köşe, {k.Count / 3} üçgen; " + string.Join(", ", bitki.GroupBy(p => p.Kind).Select(g => g.Key + " " + g.Count())));
    }
}
