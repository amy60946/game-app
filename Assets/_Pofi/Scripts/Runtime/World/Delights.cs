using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Yol üstü küçük sürprizler (23 Aralık 2026, kullanıcı: "tapınaktaki yaprakların sarması çok hoşuma gitti, başka yerlere de böyle küçük
    /// ayrıntılar ekle"): kumda dinlenen martılar Okti yaklaşınca havalanır, tepede döner, ortalık sakinleşince geri konar; çiçek tarlasından
    /// koşarken taç yaprakları Okti'yi sarar ve küçük çanlar çalar; denize girince su damlaları halka olur. Görev değildir, bir şey istemez.
    /// </summary>
    public sealed class Delights : MonoBehaviour
    {
        private enum Mode { Rest, Rise, Circle, Land }
        private sealed class Gull { public Transform T, L, R, Head; public Vector3 Home; public float Yaw, Phase, K, Wait, Turn, Peck; public Mode Mode; public Vector3 From, Mid, To; public GullRig Rig; public float Open, Beat; public Vector3 Stroll; }
        private sealed class Flock { public Vector3 At; public readonly List<Gull> Gulls = new List<Gull>(); }

        private const float Near = 3.6f, Calm = 7f, See = 46f;
        private static readonly Vector2[] Spots = { new Vector2(-24f, -47f), new Vector2(33f, -53f), new Vector2(70f, -17f), new Vector2(57f, 41f) };
        private MapWorld _world; private System.Func<bool> _quiet; private readonly List<Flock> _flocks = new List<Flock>(); private float _bloom, _chime; private int _note = 99; private bool _swim;

        public static void Create(MapWorld world, System.Func<bool> quiet)
        {
            if (world == null || world.Terrain.Baked == null) return;
            var go = new GameObject("delights"); go.transform.SetParent(world.transform, false); var d = go.AddComponent<Delights>(); d._world = world; d._quiet = quiet; var r = new System.Random(23);
            foreach (var s in Spots)
            {
                var c = world.Terrain.NearestWalkable(s.x, s.y, 8f); var f = new Flock { At = new Vector3(c.x, world.Terrain.Height(c.x, c.z), c.z) }; d._flocks.Add(f);
                for (var i = 0; i < 3; i++)
                {
                    var a = i * 2.1f + (float)r.NextDouble(); var w = world.Terrain.NearestWalkable(c.x + Mathf.Cos(a) * (0.7f + 0.3f * i), c.z + Mathf.Sin(a) * (0.7f + 0.3f * i), 2f); var g = Make(go.transform);
                    g.Home = new Vector3(w.x, world.Terrain.Height(w.x, w.z), w.z); g.Yaw = (float)r.NextDouble() * 360f; g.Phase = i * 2.3f; g.Peck = 1f + i * 1.7f; g.T.localPosition = g.Home; g.T.localRotation = Quaternion.Euler(0f, g.Yaw, 0f); g.T.localScale = Vector3.one * (1.25f + 0.2f * (float)r.NextDouble()); Wings(g, 0f, 0f); f.Gulls.Add(g);
                }
            }
        }

        private void Update()
        {
            var w = _world != null ? _world.Walker : null; if (w == null) return; var dt = Mathf.Min(0.05f, Time.deltaTime); var p = w.Position; var quiet = _quiet != null && _quiet();
            Bloom(w, p, dt, quiet);
            foreach (var f in _flocks)
            {
                var far = (new Vector2(f.At.x, f.At.z) - p).magnitude; var scare = !quiet && far < Near && w.SpeedRatio > 0.12f; var any = false;
                foreach (var g in f.Gulls)
                {
                    var on = g.Mode != Mode.Rest || far < See && (g.Rig == null || ViewCare.Level > 0 || f.Gulls.IndexOf(g) < 2); if (g.T.gameObject.activeSelf != on) g.T.gameObject.SetActive(on); if (!on) continue;
                    if (g.Mode == Mode.Rest && scare && g.Wait <= 0f) { g.Wait = 0.02f + 0.16f * f.Gulls.IndexOf(g); any = true; }
                    Fly(g, f, dt, far, p); if (g.Rig != null) Pose(g, dt);
                }
                if (any) { Audio.Sfx.Play(Audio.SfxKind.Rustle); if (!w.Moving && w.SpeedRatio < 0.4f) w.Cheer(); }
            }
        }

        private void Fly(Gull g, Flock f, float dt, float far, Vector2 pet)
        {
            var t = Time.time + g.Phase;
            switch (g.Mode)
            {
                case Mode.Rest:
                    if (g.Wait > 0f && (g.Wait -= dt) <= 0f) { g.Wait = 0f; g.Mode = Mode.Rise; g.K = 0f; g.From = g.T.localPosition; var away = new Vector2(g.Home.x, g.Home.z) - pet; if (away.sqrMagnitude < 0.01f) away = Vector2.up; away.Normalize(); g.Turn = Mathf.Atan2(away.y, away.x) + (g.Phase - 2.3f) * 0.18f; g.To = Orbit(g, f, g.Turn); g.Mid = Vector3.Lerp(g.From, g.To, 0.45f) + Vector3.up * 1.2f; break; }
                    // kumda: arada bir başını eğip gagalar, küçük adımlarla döner
                    if ((g.Peck -= dt) < -0.7f) { g.Peck = 1.6f + Mathf.Repeat(t * 3.7f, 3f); g.Yaw += (Mathf.Repeat(t * 9.1f, 2f) - 1f) * 50f; if (g.Rig != null) Stroll(g, t); }
                    if (g.Rig != null) Walk(g, dt);
                    g.Head.localRotation = Quaternion.Euler(g.Peck < 0f ? 58f * Mathf.Abs(Mathf.Sin(g.Peck * 9f)) : 5f * Mathf.Sin(t * 1.3f), 22f * Mathf.Sin(t * 0.7f), 0f);
                    g.T.localRotation = Quaternion.Slerp(g.T.localRotation, Quaternion.Euler(0f, g.Yaw, 0f), 1f - Mathf.Exp(-5f * dt)); Wings(g, 0f, 0f); break;
                case Mode.Rise:
                    g.K += dt / 1.7f; Move(g, Bend(g, Mathf.Clamp01(g.K)), dt); Wings(g, 1f, 38f * Mathf.Sin(Time.time * 21f + g.Phase)); if (g.K >= 1f) { g.Mode = Mode.Circle; g.K = 9f + g.Phase; } break;
                case Mode.Circle:
                    g.K -= dt; g.Turn += dt * 0.62f; Move(g, Orbit(g, f, g.Turn), dt); Wings(g, 1f, Mathf.Sin(t * 0.9f) > 0.55f ? 26f * Mathf.Sin(Time.time * 13f) : 9f + 3f * Mathf.Sin(t * 1.7f));
                    if (g.K <= 0f && far > Calm) { g.Mode = Mode.Land; g.K = 0f; g.From = g.T.localPosition; g.To = g.Home; g.Mid = g.Home + Vector3.up * 2.2f + (g.From - g.Home).normalized * 2.4f; } break;
                case Mode.Land:
                    if (far < Near) { g.Mode = Mode.Circle; g.K = 6f; break; }
                    g.K += dt / 2.6f; var k = Mathf.Clamp01(g.K); Move(g, Bend(g, 1f - (1f - k) * (1f - k)), dt); Wings(g, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.88f, 1f, k)), k > 0.6f ? 30f * Mathf.Sin(Time.time * 17f + g.Phase) : 12f);
                    if (g.K >= 1f) { g.Mode = Mode.Rest; g.Wait = 0f; g.Yaw = g.T.localEulerAngles.y; g.T.localPosition = g.Home; } break;
            }
        }

        /// <summary>Gerçekçi martı (World/FaunaRig): kanat, baş ve ayaklar iskelette.</summary>
        private static void Pose(Gull g, float dt)
        {
            var h = g.Head.localEulerAngles; g.Rig.Step(g.Open, g.Beat, Mathf.DeltaAngle(0f, h.x), 1.5f * Mathf.DeltaAngle(0f, h.y), g.Mode == Mode.Land && g.K > 0.62f, Time.time + g.Phase, dt);
        }

        /// <summary>Kumda birkaç adım: yerinden en çok yarım metre uzağa, yalnız yürünebilir yere.</summary>
        private void Stroll(Gull g, float t)
        {
            var a = Mathf.Repeat(t * 5.3f, 2f * Mathf.PI); float x = g.Home.x + Mathf.Cos(a) * 0.5f, z = g.Home.z + Mathf.Sin(a) * 0.5f; if (_world.Terrain.Walkable(x, z)) g.Stroll = new Vector3(x, 0f, z);
        }

        private void Walk(Gull g, float dt)
        {
            if (g.Stroll == Vector3.zero || g.Peck < 0f) return; var p = g.T.localPosition; var v = new Vector3(g.Stroll.x - p.x, 0f, g.Stroll.z - p.z); if (v.magnitude < 0.03f) { g.Stroll = Vector3.zero; return; }
            g.Yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; if (Mathf.Abs(Mathf.DeltaAngle(g.T.localEulerAngles.y, g.Yaw)) > 40f) return; p += v.normalized * Mathf.Min(v.magnitude, 0.20f * dt); p.y = _world.Terrain.Height(p.x, p.z); g.T.localPosition = p;
        }

        private static Vector3 Bend(Gull g, float k) => Vector3.Lerp(Vector3.Lerp(g.From, g.Mid, k), Vector3.Lerp(g.Mid, g.To, k), k);
        private static Vector3 Orbit(Gull g, Flock f, float a) => f.At + new Vector3(Mathf.Cos(a) * (6.5f + 0.7f * g.Phase), 5.2f + 0.35f * g.Phase + 0.5f * Mathf.Sin(a * 1.7f), Mathf.Sin(a) * (6.5f + 0.7f * g.Phase));
        private static void Move(Gull g, Vector3 to, float dt)
        {
            var v = to - g.T.localPosition; g.T.localPosition = to; g.Head.localRotation = Quaternion.identity; if (v.sqrMagnitude < 1e-6f) return;
            var q = Quaternion.LookRotation(new Vector3(v.x, v.y * 0.5f, v.z)); var side = Vector3.SignedAngle(g.T.localRotation * Vector3.forward, v, Vector3.up); g.T.localRotation = Quaternion.Slerp(g.T.localRotation, q * Quaternion.Euler(0f, 0f, Mathf.Clamp(-side * 2f, -28f, 28f)), 1f - Mathf.Exp(-7f * dt));
        }

        /// <param name="open">0: kapalı, gövdeye yatık; 1: açık. <paramref name="beat"/>: çırpma açısı.</param>
        private static void Wings(Gull g, float open, float beat)
        {
            g.Open = open; g.Beat = beat; if (g.Rig != null) return;
            g.L.localRotation = Fold(-1f, open, -beat); g.R.localRotation = Fold(1f, open, beat);
            g.L.localScale = g.R.localScale = new Vector3(Mathf.Lerp(0.88f, 1f, open), 1f, Mathf.Lerp(0.40f, 1f, open));
        }

        /// <summary>Kapalıyken kanat arkaya döner ve sırta yatar, açılırken yana süzülür.</summary>
        private static Quaternion Fold(float s, float open, float beat) => Quaternion.Euler(0f, 0f, Mathf.Lerp(-24f * s, beat, open)) * Quaternion.Euler(Mathf.Lerp(-7f, 0f, open), Mathf.Lerp(80f * s, 0f, open), 0f);

        /// <summary>Çiçek tarlasından koşarken yapraklar döner, çanlar tırmanan üç nota çalar; denize girişte su halkası.</summary>
        private void Bloom(PetWalker w, Vector2 p, float dt, bool quiet)
        {
            _bloom -= dt; if (_note < 3 && (_chime -= dt) <= 0f) { Audio.Sfx.Note(_note, false); _note++; _chime = 0.16f; }
            var swim = w.Swimming; if (swim && !_swim && !quiet) Whirl.Play(w.transform, 0.9f, Whirl.Spray, 46, 1.1f); _swim = swim;
            if (_bloom > 0f || quiet || swim || w.SpeedRatio < 0.6f && !w.Moving) return;
            var bell = _world.Terrain.Bluebell(p.x, p.y); var orange = _world.Terrain.OrangeFlower(p.x, p.y); if (Mathf.Max(bell, orange) < 0.45f) return;
            _bloom = 15f; _note = 0; _chime = 0.05f; Whirl.Play(w.transform, 1.35f, bell >= orange ? Whirl.Bluebells : Whirl.Leaves, 52, 0.95f);
        }

        internal Vector2 At(int i) { if (_flocks.Count == 0) return Vector2.zero; var f = _flocks[Mathf.Abs(i) % _flocks.Count]; return new Vector2(f.At.x, f.At.z); }
        internal string Describe() { var s = ""; foreach (var f in _flocks) { s += "["; foreach (var g in f.Gulls) s += g.Mode + (g.Rig != null ? "* " : " "); s += "] "; } return s; }

        // ------------------------------------------------------------ martı (kodla)

        private static Gull Make(Transform parent)
        {
            var t = new GameObject("gull").transform; t.SetParent(parent, false); var g = new Gull { T = t };
            if (Fauna.On && (g.Rig = GullRig.Attach(t)) != null) { g.Head = new GameObject("head").transform; g.Head.SetParent(t, false); g.L = g.R = g.Head; return g; }
            Craft.Put(t, "gull_body", c =>
            {
                c.With("#F7F5EF", Craft.Paint).Push(new Vector3(0f, 0.165f, 0f), Quaternion.Euler(-9f, 0f, 0f)).Ball(new Vector3(0.082f, 0.078f, 0.165f), 16, 10).Pop();
                c.With("#B9C2CB", Craft.Paint).Push(new Vector3(0f, 0.198f, -0.035f), Quaternion.Euler(-12f, 0f, 0f)).Ball(new Vector3(0.072f, 0.055f, 0.135f), 14, 8).Pop();
                for (var i = -1; i <= 1; i++) c.With(i == 0 ? "#FFFFFF" : "#DDE2E6", Craft.Paint).Leaf(new Vector3(0.018f * i, 0.168f, -0.13f), new Vector3(0.28f * i, -0.10f, -1f).normalized, Vector3.up, 0.13f, 0.030f, 0.1f, 4);
                foreach (var x in new[] { -0.030f, 0.030f }) { c.With("#E8913A", Craft.Paint).Tube(new Vector3(x, 0.105f, 0.01f), new Vector3(x, 0.008f, 0.022f), 0.008f, 0.007f, 6); for (var k = -1; k <= 1; k++) c.Tube(new Vector3(x, 0.008f, 0.020f), new Vector3(x + 0.017f * k, 0.005f, 0.062f), 0.006f, 0.004f, 5); }
            });
            g.Head = new GameObject("head").transform; g.Head.SetParent(t, false); g.Head.localPosition = new Vector3(0f, 0.205f, 0.115f);
            Craft.Put(g.Head, "gull_head", c =>
            {
                c.With("#F7F5EF", Craft.Paint).Tube(new Vector3(0f, -0.045f, -0.035f), new Vector3(0f, 0.045f, 0.012f), 0.052f, 0.044f, 12).Push(new Vector3(0f, 0.062f, 0.022f)).Ball(new Vector3(0.053f, 0.051f, 0.060f), 14, 9).Pop();
                c.With("#F0A63C", Craft.Paint).Tube(new[] { new Vector3(0f, 0.056f, 0.066f), new Vector3(0f, 0.055f, 0.108f), new Vector3(0f, 0.038f, 0.132f) }, k => Mathf.Lerp(0.018f, 0.005f, k), 8); c.With("#D2502F", Craft.Paint).Push(new Vector3(0f, 0.041f, 0.112f)).Ball(new Vector3(0.007f, 0.006f, 0.010f), 7, 5).Pop();
                foreach (var x in new[] { -1f, 1f }) { c.With("#2A2320", Craft.Shine).Push(new Vector3(0.044f * x, 0.074f, 0.046f)).Ball(Vector3.one * 0.0105f, 8, 6).Pop(); c.With("#FFFFFF", Craft.Shine, 1f, 0.4f).Push(new Vector3(0.0505f * x, 0.079f, 0.051f)).Ball(Vector3.one * 0.0035f, 6, 4).Pop(); }
            });
            g.L = Wing(t, -1f); g.R = Wing(t, 1f); return g;
        }

        /// <summary>Uçan martı (günün sürprizi): kanatlar "wing0" ve "wing1", çırpması çağıranda.</summary>
        internal static Transform Flying(Transform parent)
        {
            var bird = new GameObject("bird").transform; bird.SetParent(parent, false); var g = Make(bird); g.T.localScale = Vector3.one * 2.1f; g.T.localPosition = new Vector3(0f, -0.35f, 0f); if (g.Rig != null) { bird.gameObject.AddComponent<GullFlight>().Rig = g.Rig; return bird; } foreach (var w in new[] { g.L, g.R }) w.SetParent(bird, true); g.L.name = "wing0"; g.R.name = "wing1"; return bird;
        }

        private static Transform Wing(Transform parent, float s)
        {
            var w = new GameObject("wing").transform; w.SetParent(parent, false); w.localPosition = new Vector3(0.058f * s, 0.205f, 0.045f);
            Craft.Put(w, s < 0f ? "gull_wing_l" : "gull_wing_r", c =>
            {
                // iki tüy sırası: önde açık gri kol, arkada beyaz kenar, uçta koyu telekler
                for (var i = 0; i < 9; i++) { var k = i / 8f; var root = new Vector3(s * Mathf.Lerp(0f, 0.27f, k), 0.004f * Mathf.Sin(k * 3f), 0.012f * Mathf.Sin(k * Mathf.PI)); var dir = Vector3.Lerp(new Vector3(s * 0.18f, 0f, -1f), new Vector3(s * 1f, 0f, -0.34f), k * k).normalized; c.With(k > 0.74f ? "#3E4852" : i % 2 == 0 ? "#C3CBD3" : "#B2BCC6", Craft.Paint).Leaf(root, dir, Vector3.up, Mathf.Lerp(0.13f, 0.19f, k), 0.046f, 0.12f, 4); }
                c.With("#CDD4DA", Craft.Paint).Tube(new[] { Vector3.zero, new Vector3(s * 0.14f, 0.012f, 0.020f), new Vector3(s * 0.28f, 0.002f, 0.004f) }, k => Mathf.Lerp(0.019f, 0.008f, k), 7);
            }); return w;
        }

        public static void Preview_gull(Transform p)
        {
            for (var i = 0; i < 3; i++) { var g = Make(p); g.T.localPosition = new Vector3(-0.55f + 0.55f * i, i == 2 ? 0.25f : 0f, 0f); g.T.localRotation = Quaternion.Euler(0f, 150f + 40f * i, 0f); g.Head.localRotation = Quaternion.Euler(i == 1 ? 45f : 0f, 0f, 0f); Wings(g, i == 2 ? 1f : 0f, 18f); if (g.Rig != null) Pose(g, 0.02f); }
        }
    }
}
