// Zemin ayrıntı maskesi (Env/ground_v6/ground_v6_detail_mask.png): r = yola yakınlık (3 m), g = ağaç gölgesi, b = göl kıyısı (2,5 m).
// Yol, ağaç ya da göl yeri değişince depo kökünden:  dotnet run --project tools/flora-bake -- /tmp/mask.ppm
// sonra:  python3 -c "from PIL import Image; Image.open('/tmp/mask.ppm').save('Assets/_Pofi/Resources/Env/ground_v6/ground_v6_detail_mask.png', optimize=True)"
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Pofi.Logic.Island;

public static class Program
{
    public static void Main(string[] a)
    {
        var t = Pofi.Tests.Logic.TestData.Terrain(); var flora = new Flora(t); var f = t.Baked.Field; var lake = t.Baked.Layout.Lake;
        const int n = 1024; var m = (int)MathF.Round(n * (f.Z1 - f.Z0) / (f.X1 - f.X0));
        var px = new byte[n * m * 3];
        static byte Q(float v) => (byte)(Math.Clamp(v, 0f, 1f) * 255f + 0.5f);
        Parallel.For(0, m, j =>
        {
            for (var i = 0; i < n; i++)
            {
                float x = f.X0 + (i + 0.5f) / n * (f.X1 - f.X0), z = f.Z0 + (j + 0.5f) / m * (f.Z1 - f.Z0);
                float dx = x - lake.X, dz = z - lake.Z, d = MathF.Sqrt(dx * dx + dz * dz);
                var shore = d > lake.R + 8f ? 9f : d - t.LakeShore(MathF.Atan2(dz, dx));
                var o = ((m - 1 - j) * n + i) * 3;                 // resmin üstü kuzey
                px[o] = Q(1f - t.PathDistance(x, z) / 3f); px[o + 1] = Q(flora.Shade(x, z)); px[o + 2] = Q(1f - Math.Max(0f, shore) / 2.5f);
            }
        });
        using var w = File.Create(a[0]);
        w.Write(Encoding.ASCII.GetBytes($"P6\n{n} {m}\n255\n")); w.Write(px);
        Console.WriteLine($"{n}x{m} {a[0]}");
    }
}
