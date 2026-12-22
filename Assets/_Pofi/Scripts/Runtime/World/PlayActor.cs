using UnityEngine;

namespace Pofi.World
{
    /// <summary>"Oyna" oyunlarında Okti: adada (PetWalker) ve evde (Stage) aynı oyun, ayrı sahne.</summary>
    public interface IPlayActor
    {
        float Height { get; }
        Transform Body { get; }
        /// <summary>Oyun alanı: başlangıç noktasından yana/derine metre → dünyadaki zemin noktası (yürünemeyen yere taşmaz).</summary>
        Vector3 Ground(float side, float depth);
        Vector3 Right { get; }
        Vector3 Away { get; }
        /// <summary>Yana ve derine kullanılabilir yarı genişlik (m).</summary>
        float Side { get; }
        float Depth { get; }
        /// <summary>Okti'yi yerleştirir. <paramref name="face"/>: baktığı dünya yönü; <paramref name="clip"/> null ise sürer.</summary>
        void Place(float side, float depth, Vector3 face, string clip, float up, float squash);
        bool Trick(string clip, float seconds);
        /// <summary>Saklanma nesnesi (adada çalı, evde kasa).</summary>
        /// <summary>Saklambaç yeri: her sırada başka nesne (çalı, kaya, sandık, mantar), verilen boy ve genişliğe sığdırılır.</summary>
        Transform Hideout(int i, float height, float width);
        void End();
    }

    internal static class HideoutProp
    {
        public static Transform Make(Transform parent, string model, float height, float width)
        {
            var t = RealAssets.EnvFootprint(model, parent, width) ?? RealAssets.EnvFootprint("t_bush", parent, width);
            if (t == null) return null;
            var top = 0f; foreach (var r in t.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - t.position.y);
            if (top > 0.05f) { var s = t.localScale; s.y *= Mathf.Clamp(height / top, 0.6f, 2f); t.localScale = s; }   // Okti arkasında görünmesin
            return t;
        }
    }

    /// <summary>Adadaki Okti.</summary>
    public sealed class IslandActor : IPlayActor
    {
        private readonly MapWorld _world;
        private readonly PetWalker _w;
        private readonly Vector2 _from, _r, _f;
        private readonly float _left, _right, _far, _near;

        public IslandActor(MapWorld world, float camYaw)
        {
            _world = world; _w = world.Walker; _from = _w.Position;
            var rad = camYaw * Mathf.Deg2Rad;
            _f = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)); _r = new Vector2(_f.y, -_f.x);
            _right = Reach(_r, 2.4f); _left = Reach(-_r, 2.4f); _far = Reach(_f, 3f); _near = Reach(-_f, 1.2f);
        }

        /// <summary>
        /// Oyun için yeterli açıklık var mı? Durulan yer dar ise 7 m içindeki en yakın açıklığı verir (true = oraya yürünsün).
        /// </summary>
        public static bool OpenSpot(MapWorld world, float camYaw, out Vector2 at)
        {
            var w = world.Walker; at = w.Position;
            var rad = camYaw * Mathf.Deg2Rad;
            var f = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)); var r = new Vector2(f.y, -f.x);
            if (Clear(at)) return false;
            for (var d = 1.5f; d <= 7f; d += 1.1f)
                for (var k = 0; k < 12; k++)
                {
                    var a = k * Mathf.PI / 6f; var p = w.Position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (Clear(p) && world.Terrain.FindPath(w.Position.x, w.Position.y, p.x, p.y).Count > 0) { at = p; return true; }
                }
            return false;

            bool Clear(Vector2 c)
            {
                for (var x = -2f; x <= 2f; x += 0.5f)
                    for (var y = -0.5f; y <= 1f; y += 0.5f)
                    {
                        var q = c + r * x + f * y;
                        if (!w.CanStand(q.x, q.y)) return false;
                    }
                return true;
            }
        }

        private float Reach(Vector2 dir, float max)
        {
            for (var d = 0.25f; d <= max; d += 0.25f)
                if (!_w.CanStand(_from.x + dir.x * d, _from.y + dir.y * d)) return Mathf.Max(0f, d - 0.4f);
            return max;
        }

        public float Height => _w.Height;
        public Transform Body => _w.transform;
        public Vector3 Right => new Vector3(_r.x, 0f, _r.y);
        public Vector3 Away => new Vector3(_f.x, 0f, _f.y);
        public float Side => Mathf.Max(0.6f, Mathf.Min(_left, _right));
        public float Depth => Mathf.Max(0.5f, _far);

        private Vector2 Spot(float side, float depth)
        {
            side = Mathf.Clamp(side, -_left, _right); depth = Mathf.Clamp(depth, -_near, _far);
            var p = _from + _r * side + _f * depth;
            // köşede engel varsa başlangıca doğru çekilir
            for (var k = 0; k < 6 && !_w.CanStand(p.x, p.y); k++) p = Vector2.Lerp(p, _from, 0.3f);
            return p;
        }

        public Vector3 Ground(float side, float depth) { var p = Spot(side, depth); return _world.World(p.x, p.y); }

        public void Place(float side, float depth, Vector3 face, string clip, float up, float squash)
        {
            var p = Spot(side, depth);
            _w.PerformSquash(squash);
            _w.Perform(p.x, p.y, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, clip, up);
        }

        public bool Trick(string clip, float seconds) => _w.Trick(clip, seconds);
        public Transform Hideout(int i, float height, float width) => HideoutProp.Make(_world.transform, Props[i % Props.Length], height, width);
        private static readonly string[] Props = { "t_bush", "r_boulder", "p_crates", "kr_shroom", "r_boulder_b" };
        public void End() { if (_w != null) { _w.PerformSquash(0f); _w.EndPerform(); } }
    }

    /// <summary>Evdeki Okti (sahne kamerası sabit).</summary>
    public sealed class HomeActor : IPlayActor
    {
        private readonly Stage _s;
        private float _trick;
        private string _clip;
        public HomeActor(Stage s) { _s = s; }
        public float Height => _s.PetHeight;
        public Transform Body => _s.PetAnchor;
        public Vector3 Right => Vector3.right;
        public Vector3 Away => Vector3.forward;
        public float Side => 1.1f;
        public float Depth => 0.6f;
        public Vector3 Ground(float side, float depth) => _s.PlayOrigin + new Vector3(Mathf.Clamp(side, -1.5f, 1.5f), 0f, Mathf.Clamp(depth, -0.4f, 0.9f));

        public void Place(float side, float depth, Vector3 face, string clip, float up, float squash)
        {
            var g = Ground(side, depth);
            _s.Perform(g + Vector3.up * up, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, squash);
            if (clip == null || Time.time < _trick || clip == _clip) return;
            if (RealAssets.Play(_s.Pet, clip, false) || (clip == "run" && RealAssets.Play(_s.Pet, "walk", false))) _clip = clip;
        }

        public bool Trick(string clip, float seconds)
        {
            if (!RealAssets.Play(_s.Pet, clip, false)) return false;
            _trick = Time.time + seconds; _clip = null; return true;
        }

        public Transform Hideout(int i, float height, float width) => HideoutProp.Make(_s.transform, Props[i % Props.Length], height, width);
        private static readonly string[] Props = { "p_crates", "t_bush", "kr_shroom", "p_crates", "t_bush" };
        public void End() { if (_s != null) { _s.EndPerform(); RealAssets.Play(_s.Pet, "idle", false); } }
    }
}
