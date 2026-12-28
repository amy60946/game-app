using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Yengeç kervanı (22 Aralık 2026): evin önündeki kumsalda sırtlarında yükle gidip gelen dört yengeç ve en arkada bir yavru.
    /// Okti yaklaşınca kervan durup kıskaç sallar; yavru meraklanır, bir süre Okti'nin peşine takılır, sonra ailesine döner.
    /// Görev, sayaç, ödül ve kayıt yok: ada kendi hayatını yaşasın diye.
    /// </summary>
    public sealed class CrabCaravan : MonoBehaviour
    {
        // evin güneyindeki kum şeridi (terrain_v6; yol bulucu iki ucu %100 kumdan bağlar)
        private static readonly Vector2 From = new Vector2(-25f, -51f), To = new Vector2(15f, -51f);
        private const float Speed = 0.85f, Gap = 1.75f, FriendFor = 75f, GiveUp = 11f;
        private static readonly (string model, float width)[] Cargo =
            { ("p_flowers", 0.7f), ("p_coconut", 0.5f), ("p_starfish", 0.62f), ("p_lantern", 0.32f) };

        private sealed class Crab { public Transform T, Load; public CrabLegs Legs; public float Yaw, Wave; public Vector2 At; }

        private MapWorld _world;
        private readonly List<Vector2> _path = new List<Vector2>();
        private readonly List<float> _len = new List<float>();
        private readonly List<Crab> _row = new List<Crab>();
        private Crab _baby;
        private float _s, _dir = 1f, _rest, _greet, _greetCool, _friend, _friendCool = 4f, _hopY, _hopV;
        private bool _shown = true;

        public static void Place(MapWorld world)
        {
            if (world.GetComponentInChildren<CrabCaravan>(true) != null) return;
            var go = new GameObject("crab_caravan");
            go.transform.SetParent(world.transform, false);
            var c = go.AddComponent<CrabCaravan>();
            c._world = world;
            if (!c.Build()) Destroy(go);
        }

        private bool Build()
        {
            var a = _world.Terrain.NearestWalkable(From.x, From.y); var b = _world.Terrain.NearestWalkable(To.x, To.y);
            if (float.IsNaN(a.x) || float.IsNaN(b.x)) return false;
            foreach (var p in _world.Terrain.FindPath(a.x, a.z, b.x, b.z))
            {
                var v = new Vector2(p.x, p.z);
                if (_path.Count > 0 && (v - _path[_path.Count - 1]).sqrMagnitude < 0.01f) continue;
                _len.Add(_path.Count == 0 ? 0f : _len[_len.Count - 1] + Vector2.Distance(v, _path[_path.Count - 1]));
                _path.Add(v);
            }
            if (_path.Count < 2 || Total < 12f) return false;
            for (var i = 0; i < Cargo.Length; i++)
            {
                var c = Make(i == 0 ? 1.35f : 1.15f);
                if (c == null) return _row.Count > 0;
                c.Load = RealAssets.EnvFootprint(Cargo[i].model, c.T, Cargo[i].width, 90f);
                if (c.Load != null)
                {
                    c.Load.localPosition = new Vector3(0f, Top(c), 0f);
                    foreach (var r in c.Load.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                _row.Add(c);
            }
            _baby = Make(0.62f);
            _s = Total * 0.45f;
            for (var i = 0; i < _row.Count; i++) Put(_row[i], At(_s - i * Gap), 1f);
            if (_baby != null) Put(_baby, At(_s - _row.Count * Gap + 0.25f), 1f);
            return true;
        }

        public Vector2 Head => _row[0].At;
        public string Describe() => $"baş={_row[0].At} yavru={(_baby != null ? _baby.At.ToString() : "yok")} arkadaş={_friend:0} yol={Total:0}";

        private float Total => _len.Count > 0 ? _len[_len.Count - 1] : 0f;

        private Crab Make(float width)
        {
            var t = RealAssets.EnvFootprint("p_crab", transform, width);
            if (t == null) return null;
            // ölçüm (22 Aralık): gölgeli 60 parça kumsalda +116 çizim çağrısıydı → yalnız gövde gölge düşürür
            foreach (var r in t.GetComponentsInChildren<Renderer>())
                if (r.name != "body") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CrabLegs.Attach(t);
            return new Crab { T = t, Legs = t.GetComponent<CrabLegs>(), Wave = Random.value * 5f };
        }

        /// <summary>Kabuğun üstü (yerel): yük buraya oturur; gözler ve kıskaçlar sayılmaz.</summary>
        private static float Top(Crab c)
        {
            foreach (var r in c.T.GetComponentsInChildren<Renderer>())
                if (r.name == "body") return (r.bounds.max.y - c.T.position.y) / Mathf.Max(0.01f, c.T.lossyScale.y) - 0.03f;
            return 0.25f;
        }

        private Vector2 At(float s)
        {
            s = Mathf.Clamp(s, 0f, Total);
            for (var i = 1; i < _path.Count; i++)
                if (s <= _len[i]) return Vector2.Lerp(_path[i - 1], _path[i], (s - _len[i - 1]) / Mathf.Max(0.001f, _len[i] - _len[i - 1]));
            return _path[_path.Count - 1];
        }

        /// <summary>Yere oturtur; yengeç yan yürür (gidişe 90°), dönüşte yumuşak döner.</summary>
        private void Put(Crab c, Vector2 at, float turn, float up = 0f, Vector2? face = null)
        {
            var go = at - c.At;
            if (face.HasValue) c.Yaw = Mathf.LerpAngle(c.Yaw, Mathf.Atan2(face.Value.x, face.Value.y) * Mathf.Rad2Deg + 180f, turn);
            else if (go.sqrMagnitude > 1e-7f) c.Yaw = Mathf.LerpAngle(c.Yaw, Mathf.Atan2(go.x, go.y) * Mathf.Rad2Deg + 90f, turn);
            c.At = at;
            c.T.position = _world.World(at.x, at.y) + Vector3.up * (0.03f + up);
            c.T.rotation = Quaternion.Euler(0f, c.Yaw, 0f);
        }

        private void Update()
        {
            var w = _world != null ? _world.Walker : null;
            if (w == null || _row.Count == 0) return;
            var dt = Mathf.Min(0.05f, Time.deltaTime);
            var me = w.Position;
            var near = float.MaxValue; foreach (var c in _row) near = Mathf.Min(near, (c.At - me).magnitude);
            var show = near < 26f || _friend > 0f;
            if (show != _shown) { _shown = show; foreach (var c in _row) c.T.gameObject.SetActive(show); if (_baby != null) _baby.T.gameObject.SetActive(show); }
            if (!show) return;
            var ease = 1f - Mathf.Exp(-6f * dt);

            // selam: Okti yaklaşınca durur, ona döner, kıskaç sallar; sonra yola devam eder
            _greetCool -= dt; _greet -= dt; _rest -= dt;
            if (near < 3.2f && _greetCool <= 0f) { _greet = 2.6f; _greetCool = 14f; foreach (var c in _row) c.Legs?.Snap(); Audio.Sfx.Play(Audio.SfxKind.Tap); }
            var walk = _greet <= 0f && _rest <= 0f;
            if (walk)
            {
                _s += _dir * Speed * dt;
                var tail = (_row.Count + 0.5f) * Gap;
                if (_dir > 0f && _s > Total) { _s = Total - tail; _dir = -1f; _rest = 2.5f; _row.Reverse(); }        // uçta soluklanır, sıra ters döner
                else if (_dir < 0f && _s < 0f) { _s = tail; _dir = 1f; _rest = 2.5f; _row.Reverse(); }
            }
            for (var i = 0; i < _row.Count; i++)
            {
                var c = _row[i]; c.Wave += dt;
                var want = At(_s - _dir * i * Gap);
                var at = Vector2.MoveTowards(c.At, want, Speed * 2.2f * dt);
                var bob = _greet > 0f ? Mathf.Abs(Mathf.Sin(c.Wave * 7f)) * 0.05f : 0f;
                Put(c, at, ease, bob, _greet > 0f ? me - c.At : (Vector2?)null);
                if (c.Load != null) c.Load.localRotation = Quaternion.Euler(Mathf.Sin(c.Wave * 6f) * 3.5f, c.Load.localEulerAngles.y, Mathf.Cos(c.Wave * 5f) * 4f);
            }
            if (_baby != null) Baby(w, me, dt, ease);
        }

        private void Baby(PetWalker w, Vector2 me, float dt, float ease)
        {
            _friendCool -= dt; _baby.Wave += dt;
            var home = At(_s - _dir * (_row.Count * Gap - 0.2f));
            var d = (me - _baby.At).magnitude;
            var dry = _world.Terrain.Walkable(me.x, me.y);
            if (_friend <= 0f && _friendCool <= 0f && d < 2.2f && dry && !w.Hop.Air) { _friend = FriendFor; _baby.Legs?.Snap(); _hopV = 2.6f; Audio.Sfx.Play(Audio.SfxKind.Pop); }
            if (_friend > 0f)
            {
                _friend -= dt;
                if (d > GiveUp || _friend <= 0f) { _friend = 0f; _friendCool = 20f; }
            }
            Vector2 goal; float speed;
            if (_friend > 0f)
            {
                // Okti'nin yanında, bir adım gerisinde; Okti dururken çevresinde küçük tur atar
                var still = !w.Moving && !w.Steering;
                var a = w.Heading * Mathf.Deg2Rad; var back = -new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var side = new Vector2(-back.y, back.x);
                goal = me + (still ? new Vector2(Mathf.Cos(_baby.Wave * 0.7f), Mathf.Sin(_baby.Wave * 0.7f)) * 1.15f : back * 0.9f + side * 0.75f);
                speed = Mathf.Clamp(d * 2.6f, 0.9f, 7f);
                if (w.Hop.Air && _hopY <= 0f && _hopV <= 0f) _hopV = 3.2f;      // Okti zıplayınca o da zıplar
            }
            else { goal = home; speed = (home - _baby.At).magnitude > 1.2f ? 3.2f : Speed * 2f; }
            var at = Vector2.MoveTowards(_baby.At, goal, speed * dt);
            if (_friend > 0f && !_world.Terrain.Walkable(at.x, at.y)) at = _baby.At;      // suya ve engele girmez, kıyıda bekler
            if (_hopV != 0f || _hopY > 0f) { _hopY += _hopV * dt; _hopV -= 14f * dt; if (_hopY <= 0f) { _hopY = 0f; _hopV = 0f; } }
            Put(_baby, at, ease, _hopY);
        }
    }
}
