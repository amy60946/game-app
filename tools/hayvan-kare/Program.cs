using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Pofi.Logic.Island;

// dotnet run --project tools/hayvan-kare -- <çıktı klasörü>  →  <sahne>.json: [{ "ileri": m, "kemik": { ad: [X, Y, Z, Fwd, Up, S] } }, …]
internal static class Program
{
    private static string N(float v) => Math.Round(v, 4).ToString(CultureInfo.InvariantCulture);
    private static string Row(string[] ad, Bend[] o, float ileri) => "{\"ileri\":" + N(ileri) + ",\"kemik\":{" + string.Join(",", ad.Select((n, i) => "\"" + n + "\":[" + string.Join(",", N(o[i].X), N(o[i].Y), N(o[i].Z), N(o[i].Fwd), N(o[i].Up), N(o[i].S)) + "]")) + "}}";
    private static void Yaz(string dir, string ad, IEnumerable<string> r) => File.WriteAllText(Path.Combine(dir, ad + ".json"), "[" + string.Join(",\n", r) + "]");

    private static void Main(string[] a)
    {
        var dir = a[0]; Directory.CreateDirectory(dir); var k = new Bend[TortoisePose.Bones.Length];
        string K(float walk, float ph, float yaw = 0, float up = 0, float graze = 0, float hide = 0, float t = 0.3f) { TortoisePose.Eval(k, walk, ph, yaw, up, graze, hide, t); return Row(TortoisePose.Bones, k, ph * TortoisePose.Stride * walk); }
        Yaz(dir, "k_yuru", Enumerable.Range(0, 6).Select(i => K(1, i / 6f)));
        Yaz(dir, "k_hal", new[] { K(0, 0, 45, 30), K(0, 0, 0, 0, 1, 0, 0.3f), K(0, 0, 0, 0, 0, 0.5f), K(0, 0, 0, 0, 0, 1) });
        var m = new Bend[GullPose.Bones.Length];
        IEnumerable<string> Uc(float hiz, float genlik, int n) { var g = new GullPose(); var dt = 1f / 120f; var t = 0f; for (var i = 0; i < 240; i++, t += dt) g.Eval(m, 1, genlik * (float)Math.Sin(t * hiz), 0, 0, 0, 0, t, dt); var tur = 2f * (float)Math.PI / hiz; for (var j = 0; j < n; j++) { for (var i = 0; i < (int)(tur / n / dt); i++, t += dt) g.Eval(m, 1, genlik * (float)Math.Sin(t * hiz), 0, 0, 0, 0, t, dt); yield return Row(GullPose.Bones, m, 0); } }
        Yaz(dir, "m_uc", Uc(13f, 26f, 6)); Yaz(dir, "m_kalk", Uc(21f, 38f, 6));
        IEnumerable<string> Kon() { var g = new GullPose(); var t = 0f; for (var i = 0; i < 240; i++, t += 1f / 120f) g.Eval(m, 1, 12, 0, 0, 0, 0, t, 1f / 120f); for (var j = 1; j <= 120; j++, t += 1f / 120f) { var k = 0.62f + 0.38f * j / 120f; g.Eval(m, 1f - TortoisePose.Smooth(0.88f, 1f, k), 30f * (float)Math.Sin(t * 17f), 0, 0, 0, 0, t, 1f / 120f, true); if (j % 20 == 0) yield return Row(GullPose.Bones, m, 0); } }
        Yaz(dir, "m_kon", Kon());
        string M(float open, float peck, float look, float step, float walk) { new GullPose().Eval(m, open, 0, peck, look, step, walk, 0.4f, 0.016f); return Row(GullPose.Bones, m, 0); }
        Yaz(dir, "m_yer", new[] { M(0, 0, 0, 0, 0), M(0, 58, 0, 0, 0), M(0, 0, 40, 0, 0), M(0, 0, 0, 0.1f, 1), M(0, 0, 0, 0.45f, 1), M(0, 0, 0, 0.8f, 1) });
        Yaz(dir, "m_ac", new[] { M(0.15f, 0, 0, 0, 0), M(0.3f, 0, 0, 0, 0), M(0.5f, 0, 0, 0, 0), M(0.75f, 0, 0, 0, 0) });
    }
}
