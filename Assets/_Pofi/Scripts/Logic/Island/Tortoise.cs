using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Adada dolaşan kaplumbağa (26 Aralık 2026): kendi köşesinde ağır ağır yürür, otlar, durup etrafa bakar. Arkadaş sakince yaklaşırsa başını
    /// kaldırıp ona bakar; koşarak gelirse kabuğuna çekilir, biraz sonra başını uzatır. Görev, ödül ve kayıt yok.
    /// </summary>
    public sealed class Tortoise
    {
        public enum Mood { Walk, Graze, Look, Hide }
        public const float Speed = 0.17f, TurnRate = 26f, See = 4.2f, Near = 2.6f, Touch = 0.72f, HideFor = 3.2f;

        public float X { get; private set; }
        public float Z { get; private set; }
        /// <summary>Derece; 0 = +z, 90 = +x.</summary>
        public float Yaw { get; private set; }
        public Mood State { get; private set; } = Mood.Look;
        /// <summary>Adım döngüsü (tur) ve yürüyüşün gücü (0…1): <see cref="TortoisePose.Eval"/> okur.</summary>
        public float Phase { get; private set; }
        public float Walk { get; private set; }
        public float Graze { get; private set; }
        public float Hide { get; private set; }
        public float LookYaw { get; private set; }
        public float LookUp { get; private set; }

        private readonly IslandTerrain _t; private readonly Random _r; private readonly float _cx, _cz, _radius, _scale;
        private float _tx, _tz, _wait = 2f, _calm, _glance, _idleYaw;

        /// <param name="scale">Modelin oyundaki ölçeği: adım boyu buna göre uzar.</param>
        public Tortoise(IslandTerrain t, float x, float z, float radius, float scale, int seed)
        {
            _t = t; _r = new Random(seed); _radius = radius; _scale = scale; var p = t.NearestWalkable(x, z, 6f); _cx = X = _tx = p.x; _cz = Z = _tz = p.z; Yaw = (float)_r.NextDouble() * 360f;
        }

        public bool Ok => !float.IsNaN(X);
        /// <summary>Kaplumbağanın gezebileceği yer: kuru, düz, patikanın ve kapının dışında.</summary>
        public static bool Fits(IslandTerrain t, float x, float z) => t.Walkable(x, z) && !t.InLake(x, z) && !t.InStream(x, z) && t.Height(x, z) > 0.35f && t.Slope(x, z) < 0.30f && t.PathDistance(x, z) > 1.4f;

        private static float Delta(float a, float b) { var d = (b - a) % 360f; return d > 180f ? d - 360f : d < -180f ? d + 360f : d; }
        private static float Ease(float from, float to, float rate, float dt) => from + (to - from) * (1f - (float)Math.Exp(-rate * dt));

        /// <param name="petPace">Arkadaşın hızı: 0 durur … 0,5 yürür … 1 koşar.</param><param name="petHead">Arkadaşın başının, kaplumbağanın başından yüksekliği (m).</param>
        public void Step(float dt, float petX, float petZ, float petPace, float petHead)
        {
            if (!Ok || dt <= 0f) return;
            float dx = petX - X, dz = petZ - Z; var d = (float)Math.Sqrt(dx * dx + dz * dz); var side = Delta(Yaw, (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI));
            if ((d < Near && petPace > 0.72f) || d < Touch) { State = Mood.Hide; _calm = HideFor; }
            switch (State)
            {
                case Mood.Hide:
                    if ((_calm -= dt) <= 0f) { State = Mood.Look; _wait = 3.5f; } break;
                case Mood.Look:
                    if (d < See) _wait = Math.Max(_wait, 0.8f); if ((_wait -= dt) <= 0f) Next(); break;
                case Mood.Graze:
                    if (d < See * 0.8f) { State = Mood.Look; _wait = 3f; } else if ((_wait -= dt) <= 0f) Next(); break;
                case Mood.Walk:
                    if (d < See * 0.7f) { State = Mood.Look; _wait = 3f; } break;
            }
            // bakarken arkadaş yanda ya da arkada kaldıysa yerinde ağır ağır ona döner
            var pivot = State == Mood.Look && d < See && Hide < 0.2f && Math.Abs(side) > 38f; if (pivot) { Yaw = (Yaw + Math.Sign(side) * 20f * Walk * dt + 360f) % 360f; Phase = (Phase + 0.30f * dt) % 1f; }
            var go = 0f;
            if (State == Mood.Walk)
            {
                float ex = _tx - X, ez = _tz - Z; var left = (float)Math.Sqrt(ex * ex + ez * ez); var turn = Delta(Yaw, (float)(Math.Atan2(ex, ez) * 180.0 / Math.PI));
                if (left < 0.25f) { State = _r.NextDouble() < 0.6 ? Mood.Graze : Mood.Look; _wait = 5f + 6f * (float)_r.NextDouble(); }
                else
                {
                    var most = TurnRate * dt; Yaw = (Yaw + Math.Max(-most, Math.Min(most, turn)) + 360f) % 360f; go = Math.Abs(turn) > 50f ? 0.45f : 1f;
                    var a = Yaw * Math.PI / 180.0; var s = Speed * _scale * Walk * go * dt; float nx = X + (float)Math.Sin(a) * s, nz = Z + (float)Math.Cos(a) * s;
                    if (Fits(_t, nx, nz)) { X = nx; Z = nz; Phase = (Phase + s / (TortoisePose.Stride * _scale)) % 1f; if (Math.Abs(turn) > 50f) Phase = (Phase + 0.22f * dt) % 1f; }
                    else { Next(); go = 0f; }
                }
            }
            Walk = Ease(Walk, State == Mood.Walk ? 1f : pivot ? 0.7f : 0f, 3.2f, dt); Graze = Ease(Graze, State == Mood.Graze ? 1f : 0f, 1.8f, dt); Hide = Ease(Hide, State == Mood.Hide ? 1f : 0f, State == Mood.Hide ? 9f : 1.3f, dt);
            // baş: yakındaki arkadaşa döner; yalnızken arada bir yana bakar
            if ((_glance -= dt) <= 0f) { _glance = 2.5f + 4f * (float)_r.NextDouble(); _idleYaw = ((float)_r.NextDouble() * 2f - 1f) * 34f; }
            var sees = State == Mood.Look && d < See * 1.3f && Math.Abs(side) < 150f; var up = (float)(Math.Atan2(petHead, Math.Max(0.6f, d)) * 180.0 / Math.PI);
            LookYaw = Ease(LookYaw, sees ? Math.Max(-62f, Math.Min(62f, side)) : State == Mood.Look ? _idleYaw : 0f, 2.4f, dt); LookUp = Ease(LookUp, sees ? Math.Max(6f, Math.Min(38f, up)) : State == Mood.Look ? 9f : 0f, 2.2f, dt);
        }

        private void Next()
        {
            for (var i = 0; i < 14; i++)
            {
                var a = _r.NextDouble() * 2.0 * Math.PI; var q = _radius * (float)Math.Sqrt(_r.NextDouble()); float x = _cx + (float)Math.Cos(a) * q, z = _cz + (float)Math.Sin(a) * q;
                if (IslandTerrain.Dist(X, Z, x, z) < 1.2f || !Clear(x, z)) continue; _tx = x; _tz = z; State = Mood.Walk; return;
            }
            State = Mood.Look; _wait = 3f;
        }

        private bool Clear(float x, float z)
        {
            var n = (int)Math.Ceiling(IslandTerrain.Dist(X, Z, x, z) / 0.4f); for (var i = 1; i <= n; i++) if (!Fits(_t, X + (x - X) * i / n, Z + (z - Z) * i / n)) return false; return true;
        }

        /// <summary>Arkadaş üstüne gelirse yer verir: ağır ağır yana kayar (yalnız gidebileceği yere).</summary>
        public void MakeRoom(float petX, float petZ, float dt)
        {
            float dx = X - petX, dz = Z - petZ; var d = (float)Math.Sqrt(dx * dx + dz * dz); if (d >= Touch || d < 1e-3f) return; var s = Math.Min(Touch - d, 0.9f * dt) / d; float nx = X + dx * s, nz = Z + dz * s; if (Fits(_t, nx, nz)) { X = nx; Z = nz; }
        }
    }
}
