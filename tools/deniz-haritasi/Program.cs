// Kıyı haritasını (Logic/Island/CoastField) dosyaya yazar: canli.cjs denemelerinde _PofiLand dokusu. Oyun aynı haritayı açılışta kendisi kurar.
// Depo kökünden:  dotnet run --project tools/deniz-haritasi -- /tmp/kara.rg32f     (satır satır float: yükseklik, kıyıya uzaklık)
using System;
using System.IO;
using Pofi.Logic.Island;

public static class Program
{
    public static void Main(string[] a)
    {
        var t = Pofi.Tests.Logic.TestData.Terrain(); var s = System.Diagnostics.Stopwatch.StartNew(); var f = CoastField.Build(t.Height, t.MinX, t.MinZ, t.MaxX, t.MaxZ, 512);
        Console.WriteLine($"{f.Nx}x{f.Nz} alan {f.X0} {f.Z0} {f.W} {f.D} süre {s.ElapsedMilliseconds} ms");
        using var w = new BinaryWriter(File.Create(a[0])); for (var k = 0; k < f.Height.Length; k++) { w.Write(f.Height[k]); w.Write(f.Shore[k]); }
    }
}
