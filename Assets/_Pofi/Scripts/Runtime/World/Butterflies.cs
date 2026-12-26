using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Kelebekler (22 Aralık 2026, referans: çevre kahramana tepki verir): Okti'nin çevresindeki çiçeklere konar, yaklaşınca havalanır.
    /// Okti çiçekler arasında uzun süre kıpırdamadan durursa biri gelip başına konar; yürüyünce uçar. Kanat çırpma ekran kartında.
    /// </summary>
    public sealed class Butterflies : MonoBehaviour
    {
        private const int Count = 6;
        private enum Mode { Hidden, Fly, Rest, Visit, OnHead }
        private sealed class Fly { public Transform T; public Material M; public Mode Mode; public Vector3 Pos, To, Vel; public float Wait, Phase; public bool ToHead; }
        private readonly Fly[] _f = new Fly[Count];
        private MapWorld _world;
        private Mesh _mesh;
        private float _guest = 6f;

        private static readonly Color[] Inner = { new Color(1f, 0.74f, 0.26f), new Color(0.44f, 0.74f, 1f), new Color(1f, 0.96f, 0.78f), new Color(0.98f, 0.56f, 0.62f), new Color(0.74f, 0.62f, 1f), new Color(1f, 0.86f, 0.36f) };
        private static readonly Color[] Edge = { new Color(0.36f, 0.19f, 0.12f), new Color(0.13f, 0.22f, 0.45f), new Color(0.76f, 0.52f, 0.24f), new Color(0.48f, 0.16f, 0.26f), new Color(0.28f, 0.18f, 0.48f), new Color(0.42f, 0.26f, 0.12f) };

        // gerçek kelebeğin kanat renkleri (saydamlık: dokunun turuncusundan ne kadar uzaklaşacağı): kral kelebeği, mavi, limon, krem
        private static readonly Color[] Wing = { new Color(1f, 1f, 1f, 0f), new Color(0.20f, 0.52f, 1f, 0.92f), new Color(1f, 0.86f, 0.22f, 0.85f), new Color(1f, 1f, 1f, 0f), new Color(1f, 0.94f, 0.80f, 0.85f), new Color(1f, 0.40f, 0.24f, 0.55f) };
        private const float Size = 0.155f;

        public static void Create(MapWorld world)
        {
            if (world.Plants == null) return;
            var real = FaunaKit.Model(FaunaKit.Butterfly); var body = real != null ? real.GetComponentInChildren<MeshFilter>(true) : null; var skin = body != null && body.sharedMesh != null ? FaunaKit.NewSkin(FaunaKit.Butterfly) : null;
            var sh = Shader.Find("Pofi/Flutter");
            if (sh == null && skin == null) return;
            var go = new GameObject("butterflies"); go.transform.SetParent(world.transform, false);
            var b = go.AddComponent<Butterflies>(); b._world = world; if (skin == null) b._mesh = Wings();
            for (var i = 0; i < Count; i++)
            {
                var f = new GameObject("butterfly"); f.transform.SetParent(go.transform, false);
                f.AddComponent<MeshFilter>().sharedMesh = skin != null ? body.sharedMesh : b._mesh;
                var r = f.AddComponent<MeshRenderer>(); var m = skin != null ? (i == 0 ? skin : new Material(skin)) : new Material(sh);
                if (skin != null) { m.SetColor("_Boya", Wing[i]); f.transform.localScale = Vector3.one * Size * (0.88f + 0.06f * (i % 4)); r.localBounds = new Bounds(Vector3.zero, new Vector3(1.8f, 1.8f, 1.4f)); }
                else { m.SetColor("_ColorA", Inner[i]); m.SetColor("_ColorB", Edge[i]); }
                m.SetFloat("_Seed", i * 3.7f);
                r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                f.SetActive(false);
                b._f[i] = new Fly { T = f.transform, M = m, Phase = i * 1.9f, Wait = i * 0.7f };
            }
        }

        private void OnDestroy()
        {
            foreach (var f in _f) if (f?.M != null) Destroy(f.M);
            if (_mesh != null) Destroy(_mesh);
        }

        private Vector3 Head(PetWalker w) => new Vector3(w.Position.x, w.Hop.Y + w.Height * 1.0f, w.Position.y);

        private void Update()
        {
            var w = _world != null ? _world.Walker : null;
            if (w == null) return;
            var dt = Mathf.Min(0.05f, Time.deltaTime); var pet = w.Position; var still = w.IdleFor > 6f && !w.Swimming && !w.Performing;
            _guest = still ? _guest - dt : Mathf.Max(_guest, 3f);
            foreach (var f in _f)
            {
                var away = new Vector2(f.Pos.x, f.Pos.z) - pet;
                switch (f.Mode)
                {
                    case Mode.Hidden:
                        if ((f.Wait -= dt) > 0f) break;
                        f.Wait = Random.Range(1.5f, 3.5f);
                        if (w.Gliding || !_world.Plants.FlowerNear(pet, 5f, 15f, out var spot)) break;
                        f.Pos = spot + new Vector3(Random.Range(-2f, 2f), 3.2f, Random.Range(-2f, 2f)); f.To = spot; f.Vel = Vector3.zero; f.ToHead = false;
                        f.T.gameObject.SetActive(true); Set(f, Mode.Fly);
                        break;
                    case Mode.Fly:
                    case Mode.Visit:
                        if (f.Mode == Mode.Visit) { if (!still) { Flee(f, pet); break; } f.To = Head(w); }
                        Steer(f, dt);
                        if ((f.To - f.Pos).sqrMagnitude < 0.006f)
                        {
                            f.Pos = f.To; f.Wait = Random.Range(4f, 9f);
                            if (f.Mode == Mode.Visit) { Set(f, Mode.OnHead); Audio.Sfx.Play(Audio.SfxKind.Sparkle); f.Wait = 9f; }
                            else Set(f, Mode.Rest);
                        }
                        else if (away.sqrMagnitude > 24f * 24f) Hide(f);
                        break;
                    case Mode.Rest:
                        if (away.sqrMagnitude > 20f * 20f) { Hide(f); break; }
                        if (away.sqrMagnitude < 1.7f * 1.7f && w.IdleFor < 0.5f) { Flee(f, pet); break; }       // Okti yaklaştı: havalanır
                        if (still && _guest <= 0f) { _guest = 26f; Set(f, Mode.Visit); break; }
                        if ((f.Wait -= dt) <= 0f) { if (_world.Plants.FlowerNear(pet, 3f, 13f, out var next)) { f.To = next; Set(f, Mode.Fly); } else f.Wait = 3f; }
                        break;
                    case Mode.OnHead:
                        f.Pos = Head(w);
                        if (!still || (f.Wait -= dt) <= 0f) Flee(f, pet);
                        break;
                }
                if (f.Mode == Mode.Hidden) continue;
                f.T.localPosition = f.Pos;
                var flat = new Vector3(f.Vel.x, 0f, f.Vel.z);
                if (flat.sqrMagnitude > 0.02f) f.T.localRotation = Quaternion.Slerp(f.T.localRotation, Quaternion.LookRotation(flat), 1f - Mathf.Exp(-6f * dt));
            }
        }

        private void Steer(Fly f, float dt)
        {
            var to = f.To - f.Pos; var d = to.magnitude; var t = Time.time * 1.6f + f.Phase;
            var loose = Mathf.Clamp01((d - 0.25f) / 1.4f);       // yaklaşınca titremeyi bırakıp konar
            var want = to / Mathf.Max(0.001f, d) * Mathf.Min(1.9f, 0.35f + d * 1.5f) + new Vector3(Mathf.Sin(t * 1.7f), Mathf.Sin(t * 3.1f) * 0.9f + 0.35f, Mathf.Cos(t * 1.3f)) * 0.9f * loose;
            f.Vel = Vector3.Lerp(f.Vel, want, 1f - Mathf.Exp(-(4f + 8f * (1f - loose)) * dt));
            f.Pos += f.Vel * dt;
            var floor = _world.Terrain.Height(f.Pos.x, f.Pos.z) + 0.15f;
            if (f.Pos.y < floor) f.Pos.y = floor;
        }

        private void Flee(Fly f, Vector2 from)
        {
            var dir = new Vector2(f.Pos.x, f.Pos.z) - from; if (dir.sqrMagnitude < 0.01f) dir = Random.insideUnitCircle;
            dir = dir.normalized; f.Vel = new Vector3(dir.x * 2.2f, 2.4f, dir.y * 2.2f);
            f.To = _world.Plants.FlowerNear(from + dir * 6f, 0f, 6f, out var spot) ? spot : new Vector3(f.Pos.x + dir.x * 6f, f.Pos.y + 1f, f.Pos.z + dir.y * 6f);
            Set(f, Mode.Fly);
        }

        private static void Hide(Fly f) { f.Mode = Mode.Hidden; f.Wait = Random.Range(1f, 3f); f.T.gameObject.SetActive(false); }
        private static void Set(Fly f, Mode m) { f.Mode = m; f.M.SetFloat("_Flap", m == Mode.Rest || m == Mode.OnHead ? 0f : 1f); }

        /// <summary>İki ön, iki arka kanat ve gövde (yaklaşık 26 cm: uzaktan da seçilir). Önü +z.</summary>
        private static Mesh Wings()
        {
            var v = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var t = new System.Collections.Generic.List<int>();
            void Wing(float s, bool front)
            {
                var o = v.Count; var row = front ? 1f : 0f; const int n = 7;
                v.Add(new Vector3(0f, 0f, front ? 0.015f : -0.015f)); uv.Add(new Vector2(0f, row));
                for (var i = 0; i <= n; i++)
                {
                    var a = Mathf.Lerp(front ? 1.25f : 0.05f, front ? -0.10f : -1.30f, i / (float)n);
                    var r = (front ? 0.135f : 0.105f) * (0.78f + 0.22f * Mathf.Sin(Mathf.PI * i / n));
                    v.Add(new Vector3(s * Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r + (front ? 0.015f : -0.015f))); uv.Add(new Vector2(s, row));
                    if (i > 0) { t.Add(o); t.Add(o + i); t.Add(o + i + 1); }
                }
            }
            Wing(-1f, true); Wing(1f, true); Wing(-1f, false); Wing(1f, false);
            var b = v.Count;       // ince gövde
            v.Add(new Vector3(0f, 0.006f, 0.065f)); v.Add(new Vector3(-0.009f, 0.004f, 0f)); v.Add(new Vector3(0.009f, 0.004f, 0f)); v.Add(new Vector3(0f, 0.004f, -0.06f));
            for (var i = 0; i < 4; i++) uv.Add(Vector2.zero);
            t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b + 1); t.Add(b + 3); t.Add(b + 2);
            var m = new Mesh { name = "butterfly" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 0.4f);
            return m;
        }
    }
}
