using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Pofi.Logic.App;
using Pofi.Logic.Island;

// dotnet run --project tools/adali-kare -- <çıktı klasörü>
//   yol.json: Okti gezer, Mavi eşlik eder · yuz_<ad>.json: ruh hâlleri, konuşma, dokunma, bekleme hareketleri
internal static class Program
{
    private const int Fps = 24;
    private static readonly string[] Who = { "mavi", "kiskac", "pus", "tosbi", "pitir", "hisir", "nur" };
    private static string N(float v) => Math.Round(v, 4).ToString(CultureInfo.InvariantCulture);

    private static string Pose(ResidentPose p)
    {
        var s = new StringBuilder("\"b\":{"); var first = true;
        for (var i = 0; i < p.Bones.Length; i++)
        {
            var b = p.Bones[i]; if (b.Rx == 0 && b.Ry == 0 && b.Rz == 0 && b.Px == 0 && b.Py == 0 && b.Pz == 0 && b.S == 1 && b.Sy == 1) continue;
            s.Append(first ? "" : ",").Append('"').Append(ResidentPose.Names[i]).Append("\":[").Append(string.Join(",", N(b.Rx), N(b.Ry), N(b.Rz), N(b.Px), N(b.Py), N(b.Pz), N(b.S), N(b.Sy))).Append(']'); first = false;
        }
        return s.Append("},\"k\":[").Append(string.Join(",", N(p.Smile), N(p.Sad), N(p.Oh), N(p.Open))).Append(']').ToString();
    }

    private static void Main(string[] a)
    {
        var dir = a[0]; Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "yol.json"), Road());
        foreach (var w in Who) File.WriteAllText(Path.Combine(dir, "yuz_" + w + ".json"), Face(w));
        if (a.Length < 2) return;
        // portre çerçevesi (LivePortrait ile aynı sayılar): dönüş, alt kesim → x, y, uzaklık (boy 1)
        var shapes = ResidentShape.Parse(File.ReadAllText(a[1])); var o = new List<string>();
        foreach (var (w, yaw, from) in new[] { ("kiskac", -16.0, 0.0), ("mavi", -24, 0), ("pus", -10, 0), ("tosbi", -22, 0), ("pitir", -22, .34), ("hisir", -20, .34), ("nur", -18, .2) })
        {
            var f = PortraitFit.Solve(ResidentShape.Facing(shapes[w], 1), new PortraitFit.Motion { Yaw = yaw, YawSwing = 3, Pitch = 5 }, 24, from, w == "pus" ? 0.85 : 0.5);
            o.Add($"\"{w}\":[{N((float)yaw)},{N((float)f.X)},{N((float)f.Y)},{N((float)f.Distance)}]");
        }
        File.WriteAllText(Path.Combine(dir, "cerceve.json"), "{" + string.Join(",", o) + "}");
    }

    private static string Road()
    {
        var c = new Companion { Side = -1f }; c.Place(-1.2f, 0f, .2f, 40f, false); var p = new ResidentPose("mavi"); var l = new Companion.Leader(); var f = new List<string>(); float t = 0, sp = 0;
        // bekler, yürür, koşar, süzülür gibi zıplamaz; yavaşlar, durur
        (float until, float speed, float turn)[] plan = { (2.2f, 0f, 0f), (6f, 2.4f, 9f), (11f, 5.2f, -11f), (12.5f, 2.2f, 0f), (18f, 0f, 0f) };
        for (; t < plan[^1].until; t += 1f / Fps)
        {
            var k = 0; while (t >= plan[k].until) k++;
            for (var sub = 0; sub < 3; sub++)
            {
                const float dt = 1f / Fps / 3; sp += Math.Clamp(plan[k].speed - sp, -9f * dt, 9f * dt); l.Yaw += plan[k].turn * dt * (sp > .3f ? 1 : 0); l.Speed = sp;
                l.X += (float)Math.Sin(l.Yaw * Math.PI / 180) * sp * dt; l.Z += (float)Math.Cos(l.Yaw * Math.PI / 180) * sp * dt;
                c.Tick(dt, l, (x, z) => 0f, null);
            }
            if (Math.Abs(t - 15.3f) < .5f / Fps) p.React();
            float dx = l.X - c.X, dz = l.Z - c.Z, yaw = (float)(Math.Atan2(dx, dz) * 180 / Math.PI) - c.Yaw; yaw = (yaw % 360 + 540) % 360 - 180;
            p.Tick(1f / Fps, new ResidentPose.Input { Mood = "normal", Speed = c.Speed, Step = c.Step, Fly = c.Fly, Flap = c.Flap, Climb = c.Climb, Turn = c.Turn, Waiting = c.Waiting, LookYaw = yaw, LookPitch = -8f + c.Y * 10f, Look = Math.Abs(yaw) < 115f ? .85f : 0f });
            f.Add("{\"o\":[" + string.Join(",", N(l.X), N(l.Z), N(l.Yaw), N(sp)) + "],\"m\":[" + string.Join(",", N(c.X), N(c.Y), N(c.Z), N(c.Yaw), N(c.Fly)) + "]," + Pose(p) + "}");
        }
        return "[" + string.Join(",\n", f) + "]";
    }

    private static string Face(string who)
    {
        var p = new ResidentPose(who); var f = new List<string>();
        // ruh hâlleri (konuşarak), dokunma, üç bekleme hareketi
        for (var i = 0; i < (ResidentPose.Moods.Length * 2 + 2 + 9) * Fps; i++)
        {
            var t = i / (float)Fps; var m = (int)(t / 2f); var mood = m < ResidentPose.Moods.Length ? ResidentPose.Moods[m] : "normal"; var part = t - ResidentPose.Moods.Length * 2;
            if (Math.Abs(part - .3f) < .5f / Fps) p.React();
            for (var k = 0; k < 3; k++) if (Math.Abs(part - 2f - k * 3f) < .5f / Fps) p.Idle(k);
            p.Tick(1f / Fps, new ResidentPose.Input { Mood = mood, Talking = part < 0 && t % 2f is > .4f and < 1.7f, Look = part < 2f ? .85f : .2f, LookYaw = 0f });
            f.Add("{\"r\":\"" + (part < 0 ? mood : part < 2f ? "dokunma" : "bekleme") + "\"," + Pose(p) + "}");
        }
        return "[" + string.Join(",\n", f) + "]";
    }
}
