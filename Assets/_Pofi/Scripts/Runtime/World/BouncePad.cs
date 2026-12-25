using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Zıplatan mantar (22 Aralık 2026): Okti üstüne basınca ya da düşünce ezilir, onu yukarı fırlatır. Görev, sayaç, ödül yok;
    /// adada gezerken bulunup oynanır. Yerler açıklıkta, yapılara ve kıyıya uzak seçilir (<see cref="PlaceAll"/>).
    /// </summary>
    public sealed class BouncePad : MonoBehaviour
    {
        private MapWorld _world;
        private int _row;      // üst üste fırlatma: üçten sonra Okti inip uzaklaşana dek mantar dinlenir
        private Vector2 _at;
        private Vector3 _scale;
        private float _s, _v, _cool;
        private const float Radius = 0.85f, Speed = 10.2f;

        public static void PlaceAll(MapWorld world)
        {
            var t = world.Terrain; var w = world.Walker;
            if (w == null) return;
            var lake = t.Baked?.Layout?.Lake;
            var seeds = new[]
            {
                new Vector2(t.PlazaX + 7f, t.PlazaZ + 9f),
                lake != null ? new Vector2(lake.X + lake.R + 5f, lake.Z - 4f) : new Vector2(t.PlazaX - 14f, t.PlazaZ),
                new Vector2(-66f, -4f),
            };
            foreach (var s in seeds) if (Find(world, s, out var at)) Create(world, w, at);
        }

        private static bool Find(MapWorld world, Vector2 seed, out Vector2 at)
        {
            var t = world.Terrain;
            for (var r = 0f; r < 14f; r += 1f)
            for (var k = 0; k < 12; k++)
            {
                var a = k * Mathf.PI / 6f;
                at = seed + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                var ok = world.Walker.CanStand(at.x, at.y) && t.Slope(at.x, at.y) < 0.25f;
                for (var j = 0; ok && j < 8; j++)
                {
                    var b = j * Mathf.PI / 4f;
                    ok = world.Walker.CanStand(at.x + Mathf.Cos(b) * 1.8f, at.y + Mathf.Sin(b) * 1.8f);
                }
                foreach (var g in t.Regions) if (ok && Vector2.Distance(at, new Vector2(g.X, g.Z)) < g.Size * 0.6f + 3f) ok = false;
                if (ok) return true;
            }
            at = seed;
            return false;
        }

        private static void Create(MapWorld world, PetWalker w, Vector2 at)
        {
            var root = new GameObject("bounce_pad").transform;
            root.SetParent(world.transform, false);
            root.position = world.World(at.x, at.y);
            var m = NatureMeshes.BounceShroom(root) ?? RealAssets.EnvFootprint("kr_shroom", root, 1.7f);
            if (m == null) { Destroy(root.gameObject); return; }
            var p = root.gameObject.AddComponent<BouncePad>();
            p._world = world; p._at = at; p._scale = root.localScale;
        }

        private void Update()
        {
            var dt = Mathf.Min(0.04f, Time.deltaTime);
            _cool -= dt;
            _v += (-300f * _s - 11f * _v) * dt; _s = Mathf.Clamp(_s + _v * dt, -0.45f, 0.35f);
            transform.localScale = new Vector3(_scale.x * (1f - _s * 0.5f), _scale.y * (1f + _s), _scale.z * (1f - _s * 0.5f));
            var w = _world != null ? _world.Walker : null;      // büyüyünce yürüyen yeniden kurulur: hep güncel olan
            if (w == null || _cool > 0f || w.Performing) return;
            var far = (w.Position - _at).sqrMagnitude;
            if (far > Radius * Radius) { if (!w.Hop.Air && far > Radius * Radius * 1.5f) _row = 0; return; }
            if (_row >= 3) return;
            var h = w.Hop;
            if (h.Air && (h.Vy > 0f || h.Y > transform.position.y - w.Floor + 0.55f)) return;
            _cool = 0.35f; _v = -7f; _row++;
            w.BounceUp(Speed);
            Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light();
            Puff.Pop(transform.position + Vector3.up * 0.5f, 0.6f, new Color(1f, 0.85f, 0.6f));
        }
    }
}
