// El işi eşyayı dosyaya yazar: dotnet run --project tools/esya-bak -- <çıktı klasörü> <Sınıf.Yöntem[:bağ,bağ]> …   (ör. HomeCraft.Build:home_tent · CoveSet.Preview_cove)
// Çıktı: <ad>.esya = sayı: parça; her parça: köşe sayısı, üçgen sayısı, iki yüz, köşe başına 14 sayı (yer, yön, uv, gölge, ışık, renk, tür), üçgenler. Eksen Blender'ınki: (x, z, y).
using System; using System.IO; using System.Linq; using System.Reflection; using System.Globalization; using UnityEngine;

internal static class Program
{
    private static int Main(string[] a)
    {
        Directory.CreateDirectory(a[0]);
        foreach (var s in a.Skip(1))
        {
            var p = s.Split(':'); var i = p[0].LastIndexOf('.'); var t = Type.GetType("Pofi.World." + p[0].Substring(0, i)) ?? throw new Exception("sınıf yok: " + p[0]); var k = new GameObject("kok").transform; var g = p.Length > 1 ? p[1].Split(',') : Array.Empty<string>();
            var y = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(m => m.Name == p[0].Substring(i + 1)).OrderBy(m => m.GetParameters().Length).First(m => m.GetParameters().Count(q => !q.HasDefaultValue && q.ParameterType != typeof(Transform) && q.ParameterType != typeof(Pofi.World.Craft)) <= g.Length); var n = 0; var el = y.GetParameters().Any(q => q.ParameterType == typeof(Pofi.World.Craft));
            if (el) { Pofi.World.Craft.Put(k, p[0], c => { y.Invoke(null, y.GetParameters().Select(q => q.ParameterType == typeof(Pofi.World.Craft) ? (object)c : q.ParameterType == typeof(Transform) ? k : n < g.Length ? Cevir(g[n++], q.ParameterType) : q.DefaultValue).ToArray()); }, Pofi.World.Craft.Sail); goto yaz; }
            var o = y.GetParameters().Select(q => q.ParameterType == typeof(Transform) ? k : n < g.Length ? Cevir(g[n++], q.ParameterType) : q.DefaultValue).ToArray(); y.Invoke(null, o); yaz: Yaz(Path.Combine(a[0], (g.Length > 0 && p.Length < 3 ? g[0] : p.Length > 2 ? p[2] : p[0].Substring(i + 1)) + ".esya"), k);
        }
        return 0;
    }
    private static object Cevir(string s, Type t) => t == typeof(string) ? s : t == typeof(float) ? float.Parse(s, CultureInfo.InvariantCulture) : t == typeof(int) ? int.Parse(s) : t == typeof(bool) ? s == "1" : t == typeof(Vector3) ? (object)Uc(s) : t.IsEnum ? Enum.Parse(t, s) : t == typeof(Color) ? Pofi.UI.Theme.Hex(s) : throw new Exception("bağ türü: " + t);
    private static Vector3 Uc(string s) { var q = s.Split(';').Select(z => float.Parse(z, CultureInfo.InvariantCulture)).ToArray(); return new Vector3(q[0], q[1], q[2]); }
    private static void Yaz(string yol, Transform k)
    {
        var L = k.All().Where(t => t.gameObject.activeSelf && t.gameObject.GetComponent<MeshFilter>()?.sharedMesh != null).ToList(); using var w = new BinaryWriter(File.Create(yol)); w.Write(L.Count); var top = 0;
        foreach (var t in L)
        {
            var m = t.gameObject.GetComponent<MeshFilter>().sharedMesh; var mt = t.gameObject.GetComponent<MeshRenderer>()?.sharedMaterial; var d = t.localToWorldMatrix; var ters = d.Mirror; w.Write(m.V.Count); w.Write(m.T.Count / 3); w.Write(mt != null && mt.P.TryGetValue("_Cull", out var c) && (float)c < 1f ? 1 : 0); top += m.T.Count / 3;
            for (var i = 0; i < m.V.Count; i++) { var v = d.MultiplyPoint3x4(m.V[i]); var n = d.Normal(m.N[i]); var u = i < m.U.Count ? m.U[i] : default; var r = i < m.C.Count ? m.C[i] : Color.white; foreach (var q in new[] { v.x, v.z, v.y, n.x, n.z, n.y, u.x, u.y, u.z, u.w, r.r, r.g, r.b, r.a }) w.Write(q); }
            for (var i = 0; i < m.T.Count; i += 3) { w.Write(m.T[i]); w.Write(m.T[i + (ters ? 2 : 1)]); w.Write(m.T[i + (ters ? 1 : 2)]); }
        }
        Console.WriteLine($"{Path.GetFileName(yol)}: {L.Count} parça, {top} üçgen");
    }
}
