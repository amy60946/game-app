using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Gerçekçi hayvanların modeli ve malzemesi (26 Aralık 2026). Tek ayar <see cref="Fauna.On"/>: kapalıyken ya da model yoksa ada eski hâliyle kurulur.
    /// Malzemeler ortaktır (hayvan başına bir tane) ve hiç yok edilmez; kelebeğinki kanat rengi için kendine özeldir, onu Butterflies kaldırır.
    /// </summary>
    public static class FaunaKit
    {
        public const string Tortoise = "hy_kaplumbaga", Gull = "hy_marti", Butterfly = "hy_kelebek";
        private static readonly Dictionary<string, Material> Skins = new Dictionary<string, Material>();

        public static GameObject Model(string ad) => Fauna.On ? Resources.Load<GameObject>("Fauna/" + ad + "/" + ad) : null;

        public static Material NewSkin(string ad)
        {
            var sh = Shader.Find("Pofi/Hayvan"); var renk = Resources.Load<Texture2D>("Fauna/" + ad + "/" + ad + "_renk"); if (sh == null || renk == null) return null;
            var m = new Material(sh) { name = ad }; m.SetTexture("_BaseMap", renk); m.SetTexture("_Yuzey", Resources.Load<Texture2D>("Fauna/" + ad + "/" + ad + "_yuzey"));
            if (ad != Tortoise) { m.SetFloat("_Kes", 0.4f); m.SetFloat("_Cull", 0f); m.SetFloat("_Isik", ad == Butterfly ? 0.55f : 0.12f); m.renderQueue = (int)RenderQueue.AlphaTest; }
            if (ad == Butterfly) { m.SetFloat("_Kanat", 1f); m.SetFloat("_Kabartma", 0.6f); }
            return m;
        }

        /// <summary>İskeletli hayvanı <paramref name="parent"/> altına kurar (ön +z, ayak y = 0); model, doku ya da gölgelendirici yoksa null.</summary>
        public static BoneRig Attach(string ad, Transform parent, string[] bones)
        {
            var pf = Model(ad); if (pf == null) return null; if (!Skins.TryGetValue(ad, out var m) || m == null) { m = NewSkin(ad); if (m == null) return null; Skins[ad] = m; }
            var go = Object.Instantiate(pf, parent, false); go.name = ad;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; r.gameObject.layer = parent.gameObject.layer; }
            return new BoneRig(parent, go.transform, bones);
        }
    }

    /// <summary>Kodla verilen sapmaları (<see cref="Bend"/>, hayvanın kendi eksenlerinde) kemiklere uygular. Dinlenme duruşu kurulurken okunur.</summary>
    public sealed class BoneRig
    {
        private struct Joint { public Transform T; public Quaternion Rest, In, Out; public Vector3 Pos, Fwd, Up, Size; }
        private readonly Joint[] _j; private readonly Renderer[] _r; private bool _shadow = true;
        public readonly Bend[] Pose; public readonly Transform Model;
        public bool Ok { get; }

        public BoneRig(Transform root, Transform model, string[] bones)
        {
            Model = model; Pose = new Bend[bones.Length]; _j = new Joint[bones.Length]; _r = model.GetComponentsInChildren<Renderer>(true); Ok = true;
            var all = new Dictionary<string, Transform>(); foreach (var t in model.GetComponentsInChildren<Transform>(true)) all[t.name] = t; var inv = Quaternion.Inverse(root.rotation); var size = root.lossyScale.x;
            for (var i = 0; i < bones.Length; i++)
            {
                if (!all.TryGetValue(bones[i], out var t)) { Ok = false; continue; }
                var q = inv * t.parent.rotation; var qi = Quaternion.Inverse(q); var k = size / Mathf.Max(1e-5f, t.parent.lossyScale.x);
                _j[i] = new Joint { T = t, Rest = q * t.localRotation, In = qi, Out = Quaternion.identity, Pos = t.localPosition, Fwd = qi * Vector3.forward * k, Up = qi * Vector3.up * k, Size = t.localScale };
            }
        }

        public void Apply()
        {
            for (var i = 0; i < _j.Length; i++)
            {
                ref var j = ref _j[i]; if (j.T == null) continue; var b = Pose[i];
                j.T.localRotation = j.In * (Quaternion.Euler(b.X, b.Y, b.Z) * j.Rest); j.T.localPosition = j.Pos + j.Fwd * b.Fwd + j.Up * b.Up; j.T.localScale = j.Size * b.S;
            }
        }

        /// <summary>Herhangi bir kamera görüyor mu (gölge dahil).</summary>
        public bool Seen { get { foreach (var r in _r) if (r != null && r.isVisible) return true; return false; } }
        /// <summary>Hafif görüntüde hayvanın gölgesi çizilmez.</summary>
        public void Shadow(bool on) { if (_shadow == on) return; _shadow = on; foreach (var r in _r) if (r != null) r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off; }
    }

    /// <summary>Tek martı: duruşu <see cref="GullPose"/> verir; adımı gövdenin yerdeki hareketinden ve dönüşünden okur.</summary>
    public sealed class GullRig
    {
        public const float Size = 0.94f;
        private readonly GullPose _pose = new GullPose(); private readonly BoneRig _rig; private readonly Transform _root; private Vector3 _last; private float _yaw, _step, _walk; private bool _has;

        private GullRig(BoneRig rig, Transform root) { _rig = rig; _root = root; }

        public static GullRig Attach(Transform root)
        {
            var h = new GameObject("model").transform; h.SetParent(root, false); h.localScale = Vector3.one * Size; h.gameObject.layer = root.gameObject.layer;
            var r = FaunaKit.Attach(FaunaKit.Gull, h, GullPose.Bones); if (r != null && r.Ok) return new GullRig(r, root); Object.Destroy(h.gameObject); return null;
        }

        internal bool Seen => _rig.Seen;

        /// <param name="down">Ayaklar inişe uzanır (havadayken).</param>
        public void Step(float open, float beat, float peck, float look, bool down, float t, float dt)
        {
            var p = _root.localPosition; var yaw = _root.localEulerAngles.y; if (!_has) { _has = true; _last = p; _yaw = yaw; }
            var v = new Vector2(p.x - _last.x, p.z - _last.z).magnitude / Mathf.Max(1e-4f, dt); var spin = Mathf.Abs(Mathf.DeltaAngle(_yaw, yaw)) / Mathf.Max(1e-4f, dt); _last = p; _yaw = yaw;
            var pace = open < 0.1f ? v / (GullPose.Stride * Size * Mathf.Max(0.2f, _root.localScale.x)) + spin / 75f : 0f; _walk = Mathf.MoveTowards(_walk, pace > 0.25f ? 1f : 0f, dt * 6f); _step = Mathf.Repeat(_step + Mathf.Min(4f, pace) * dt, 1f);
            _pose.Eval(_rig.Pose, open, beat, peck, look, _step, _walk, t, dt, down); _rig.Shadow(ViewCare.Level > 0); _rig.Apply();
        }
    }

    /// <summary>Günün sürprizindeki uçan martı: kanadını kendi çırpar, arada süzülür.</summary>
    public sealed class GullFlight : MonoBehaviour
    {
        internal GullRig Rig; private float _t;
        private void LateUpdate() { if (Rig == null) return; var dt = Mathf.Min(0.05f, Time.deltaTime); _t += dt; if (_t > 0.2f && !Rig.Seen) return; Rig.Step(1f, Mathf.Sin(_t * 0.9f) > 0.35f ? 9f + 3f * Mathf.Sin(_t * 1.7f) : 27f * Mathf.Sin(_t * 12f), 0f, 12f * Mathf.Sin(_t * 0.6f), false, _t, dt); }
    }

    /// <summary>
    /// Adada gezen kaplumbağalar: davranış <see cref="Logic.Island.Tortoise"/>, duruş <see cref="TortoisePose"/>. Gövde yamaca yatar; uzaktakiler durur ve çizilmez,
    /// hafif görüntüde yalnız ilki gezer.
    /// </summary>
    public sealed class Tortoises : MonoBehaviour
    {
        private const float Size = 0.72f, See = 44f;
        private sealed class One { public Transform T; public BoneRig Rig; public Tortoise Mind; public float Age; }
        private readonly List<One> _all = new List<One>(); private MapWorld _world;

        public static void Place(MapWorld world)
        {
            if (!Fauna.On || world == null || world.Terrain.Baked == null || FaunaKit.Model(FaunaKit.Tortoise) == null) return;
            var go = new GameObject("tortoises"); go.transform.SetParent(world.transform, false); var c = go.AddComponent<Tortoises>(); c._world = world;
            for (var i = 0; i < FaunaSpots.Tortoises.Length; i++)
            {
                var (x, z, r) = FaunaSpots.Tortoises[i]; var mind = new Tortoise(world.Terrain, x, z, r, Size, 40 + i); if (!mind.Ok) continue; world.Plants?.KeepClear(x, z, r);      // iri otlar kaplumbağayı örtmesin; çim kalır
                var t = new GameObject("tortoise").transform; t.SetParent(go.transform, false); t.localScale = Vector3.one * Size; var rig = FaunaKit.Attach(FaunaKit.Tortoise, t, TortoisePose.Bones); if (rig == null || !rig.Ok) { Destroy(t.gameObject); continue; }
                var o = new One { T = t, Rig = rig, Mind = mind, Age = i * 7.3f }; c._all.Add(o); c.Put(o, 1f);
            }
        }

        private void Update()
        {
            var w = _world != null ? _world.Walker : null; if (w == null) return; var dt = Mathf.Min(0.05f, Time.deltaTime); var p = w.Position; var low = w.Gliding || w.Swimming || w.Hop.Y - _world.Terrain.Height(p.x, p.y) > 1.2f;
            for (var i = 0; i < _all.Count; i++)
            {
                var o = _all[i]; var on = (i == 0 || ViewCare.Level > 0) && IslandTerrain.Dist(p.x, p.y, o.Mind.X, o.Mind.Z) < See; if (o.T.gameObject.activeSelf != on) o.T.gameObject.SetActive(on); if (!on) continue;
                o.Age += dt; o.Mind.Step(dt, low ? 1e4f : p.x, low ? 1e4f : p.y, w.Moving ? w.SpeedRatio : 0f, w.Height * 0.8f - 0.3f); if (!low) o.Mind.MakeRoom(p.x, p.y, dt); Put(o, 1f - Mathf.Exp(-6f * dt));
            }
        }

        private void Put(One o, float k)
        {
            var m = o.Mind; var g = _world.Terrain; var a = m.Yaw * Mathf.Deg2Rad; float sx = Mathf.Sin(a), cz = Mathf.Cos(a); const float f = 0.30f, s = 0.22f;
            float on = g.Height(m.X + sx * f, m.Z + cz * f), ar = g.Height(m.X - sx * f, m.Z - cz * f), sg = g.Height(m.X + cz * s, m.Z - sx * s), sl = g.Height(m.X - cz * s, m.Z + sx * s);
            var q = Quaternion.LookRotation(new Vector3(sx * 2f * f, on - ar, cz * 2f * f)) * Quaternion.Euler(0f, 0f, Mathf.Atan2(sg - sl, 2f * s) * Mathf.Rad2Deg);
            o.T.localPosition = new Vector3(m.X, Mathf.Max(g.Height(m.X, m.Z), (on + ar + sg + sl) * 0.25f) - 0.01f, m.Z); o.T.localRotation = Quaternion.Slerp(o.T.localRotation, q, k);
            TortoisePose.Eval(o.Rig.Pose, m.Walk, m.Phase, m.LookYaw, m.LookUp, m.Graze, m.Hide, o.Age); o.Rig.Shadow(ViewCare.Level > 0); o.Rig.Apply();
        }

        internal string Debug(string arg)
        {
            if (_all.Count == 0) return "yok"; var s = ""; foreach (var o in _all) s += $"({o.Mind.X:F1}; {o.Mind.Z:F1}) {o.Mind.State} bakış {o.Mind.LookYaw:F0} sakla {o.Mind.Hide:F2} · "; return s;
        }
        internal Vector2 At(int i) { var m = _all[Mathf.Abs(i) % _all.Count].Mind; return new Vector2(m.X, m.Z); }
        internal int Count => _all.Count;
    }
}
