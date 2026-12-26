using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Günün küçük sürprizleri (O3, 23 Ekim 2026): kumsalda şişe içinde not, yürüyüşe çıkmış yengeç ailesi, deniz kabukları,
    /// el sallayan deniz yıldızı; içeride kelebek ve tepede tur atan martı. Hepsi kodla (kredisiz). Dokununca küçük bir tepki
    /// verip kaybolur; ödül bir kez (Logic.Story.DailySurprises). Kaçırılırsa ceza yok. Dokunma için "surprise_N" collider.
    /// </summary>
    public sealed class SurpriseView : MonoBehaviour
    {
        public string Kind { get; private set; }
        /// <summary>Bulundu: tepkisi oynuyor, birazdan kaybolur.</summary>
        public bool Taken => _gone >= 0f;
        private readonly List<Transform> _parts = new List<Transform>();
        private readonly List<Vector3> _base = new List<Vector3>();
        private float _t, _gone = -1f, _seed;

        public static SurpriseView Create(Transform parent, int index, string kind, Vector3 local)
        {
            var root = new GameObject("surprise_" + index).transform;
            root.SetParent(parent, false);
            root.localPosition = local;
            root.localRotation = Quaternion.Euler(0f, (index * 137) % 360, 0f);
            var v = root.gameObject.AddComponent<SurpriseView>();
            v.Kind = kind; v._seed = index * 1.7f;
            var col = root.gameObject.AddComponent<SphereCollider>();
            col.radius = kind == "gull" ? 3.2f : kind == "butterfly" ? 1.2f : 1.0f;
            col.center = new Vector3(0f, kind == "gull" ? 4.5f : kind == "butterfly" ? 1.3f : 0.35f, 0f);
            v.Build();
            return v;
        }

        private Transform Group(string name, Vector3 at)
        {
            var g = new GameObject(name).transform; g.SetParent(transform, false); g.localPosition = at;
            _parts.Add(g); _base.Add(at);
            return g;
        }

        private void Build()
        {
            // modeller SurpriseModels'te (her biri tek ağ); hareket aşağıda, _parts sırasıyla
            switch (Kind)
            {
                case "bottle": { var g = Group("bottle", new Vector3(0f, 0.11f, 0f)); var b = SeaFinds.Build(3, g); b.localScale = Vector3.one * 0.62f; b.localPosition = new Vector3(0f, -0.105f, 0f); break; }
                case "crabs":
                    // anne, baba ve yavru yengeç (yan yan yürür)
                    for (var i = 0; i < 3; i++) { var g = Group("crab" + i, new Vector3((i - 1) * 1.1f, 0f, 0f)); var model = RealAssets.EnvScaled("p_crab", g, i == 2 ? 1.2f : 2f, 90f); if (model != null) CrabLegs.Attach(model); }
                    break;
                case "shells": SurpriseModels.Shells(Group("shells", Vector3.zero)); break;
                case "starfish": RealAssets.EnvScaled("p_starfish", Group("star", new Vector3(0f, 0.05f, 0f)), 1.3f, 0f); break;
                case "butterfly": SurpriseModels.Butterfly(Group("butterfly", new Vector3(0f, 1.3f, 0f))); break;
                case "turtles": for (var i = 0; i < 3; i++) RealAssets.EnvScaled("sf_turtle", Group("turtle" + i, new Vector3((i - 1) * 0.75f, 0.02f, (i % 2) * 0.35f)), 0.42f); break;      // üç yavru, sırayla paytak paytak
                case "balloon": SurpriseModels.Balloon(Group("balloon", new Vector3(0f, 1.5f, 0f))); break;
                case "mushrooms": for (var i = 0; i < 6; i++) { var a = i * Mathf.PI / 3f; SurpriseModels.Mushroom(Group("mush" + i, new Vector3(Mathf.Cos(a) * 0.75f, 0f, Mathf.Sin(a) * 0.75f)), i, 0.8f + 0.175f * (i % 3)); } break;
                case "kite": SurpriseModels.Kite(Group("kite", new Vector3(0f, 0.95f, 0f))); break;
                case "castle": SurpriseModels.Castle(Group("castle", Vector3.zero)); break;
                case "gull": { var bird = Delights.Flying(Group("gull", new Vector3(0f, 4.5f, 0f))); bird.localPosition = new Vector3(3f, 0f, 0f); break; }
            }
        }

        /// <summary>Dokunuldu: türüne göre kısa tepki, sonra kaybolur.</summary>
        public void React()
        {
            if (_gone >= 0f) return;
            _gone = 0f;
            var c = GetComponent<Collider>(); if (c != null) c.enabled = false;
            Audio.Sfx.Play(Kind == "bottle" ? Audio.SfxKind.Clink : Audio.SfxKind.Sparkle);
        }

        private void Update()
        {
            _t += Time.deltaTime;
            var t = _t + _seed;
            var g = _gone >= 0f ? (_gone += Time.deltaTime) : -1f;
            for (var i = 0; i < _parts.Count; i++)
            {
                var p = _parts[i]; var b = _base[i];
                switch (Kind)
                {
                    case "bottle":
                        // dalga kenarında hafifçe yuvarlanır
                        p.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.4f) * 10f, 0f, 0f);
                        if (g >= 0f) { p.localPosition = b + Vector3.up * Mathf.Sin(Mathf.Min(g, 0.5f) / 0.5f * Mathf.PI) * 0.5f; p.localRotation = Quaternion.Euler(0f, g * 720f, 0f); }
                        break;
                    case "crabs":
                    {
                        // birlikte yan yan bir sağa bir sola; dokununca hızla kaçar
                        var off = g >= 0f ? g * 4f : Mathf.Sin(t * 0.7f) * 1.2f;
                        p.localPosition = b + new Vector3(0f, 0f, off) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 14f + i)) * 0.03f;
                        p.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f + i) * 4f);
                        break;
                    }
                    case "shells":
                        p.localScale = Vector3.one * (g >= 0f ? Mathf.Max(0f, 1f - g * 2f) : 1f + Mathf.Sin(t * 2.2f) * 0.03f);
                        break;
                    case "starfish":
                        // el sallar gibi kalkıp iner
                        p.localRotation = Quaternion.Euler(g >= 0f ? 0f : Mathf.Max(0f, Mathf.Sin(t * 2.5f)) * 35f, t * 10f, Mathf.Sin(t * 5f) * 8f);
                        if (g >= 0f) p.localPosition = b + Vector3.up * Mathf.Sin(Mathf.Min(g, 0.6f) / 0.6f * Mathf.PI) * 0.6f;
                        break;
                    case "butterfly":
                    {
                        var r = g >= 0f ? 0.6f + g * 3f : 0.6f;
                        p.localPosition = b + new Vector3(Mathf.Cos(t * 1.1f) * r, Mathf.Sin(t * 2.3f) * 0.25f + (g >= 0f ? g * 2.5f : 0f), Mathf.Sin(t * 1.1f) * r);
                        p.localRotation = Quaternion.Euler(0f, -t * 1.1f * Mathf.Rad2Deg, 0f);
                        Flap(p, t * 22f, 70f);
                        break;
                    }
                    case "turtles":
                        p.localPosition = b + Vector3.forward * (g >= 0f ? g * 1.6f : Mathf.Sin(t * 0.5f) * 0.4f) + Vector3.up * Mathf.Abs(Mathf.Sin(t * 5f + i)) * 0.03f;
                        p.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 5f + i) * 8f, Mathf.Sin(t * 5f + i) * 7f);
                        break;
                    case "balloon":
                        p.localPosition = b + new Vector3(Mathf.Sin(t * 0.8f) * 0.15f, Mathf.Sin(t * 1.3f) * 0.12f + (g >= 0f ? g * g * 5f : 0f), 0f);
                        p.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.8f) * 6f);
                        break;
                    case "mushrooms":
                    {
                        var hop = g >= 0f ? Mathf.Abs(Mathf.Sin(g * 9f + i)) * 0.35f : 0f;
                        p.localPosition = b + Vector3.up * hop; p.localScale = Vector3.one * (g > 0.9f ? Mathf.Max(0f, 1f - (g - 0.9f) * 4f) : 1f + Mathf.Sin(t * 1.8f + i) * 0.04f);
                        break;
                    }
                    case "kite":
                        p.localPosition = b + new Vector3(g >= 0f ? g * 1.5f : 0f, g >= 0f ? g * g * 6f : Mathf.Abs(Mathf.Sin(t * 1.4f)) * 0.08f, 0f);
                        p.localRotation = Quaternion.Euler(-18f, 0f, Mathf.Sin(t * 1.7f) * 9f);
                        break;
                    case "castle":
                        p.localScale = new Vector3(1f, 1f + (g >= 0f ? Mathf.Sin(Mathf.Min(1f, g) * Mathf.PI) * 0.18f : 0f), 1f);
                        break;
                    case "gull":
                    {
                        var a = t * 0.55f;
                        p.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                        p.localPosition = b + Vector3.up * (Mathf.Sin(t * 0.8f) * 0.4f + (g >= 0f ? g * 4f : 0f));
                        var bird = p.childCount > 0 ? p.GetChild(0) : null;
                        if (bird != null) { bird.localRotation = Quaternion.Euler(0f, 0f, -18f); Flap(bird, t * 9f, 30f); }
                        break;
                    }
                }
            }
            if (g >= 1.2f) Destroy(gameObject);
        }

        private static void Flap(Transform t, float phase, float deg)
        {
            for (var i = 0; i < t.childCount; i++)
            {
                var w = t.GetChild(i);
                if (!w.name.StartsWith("wing")) continue;
                var s = w.name == "wing0" ? 1f : -1f;
                w.localRotation = Quaternion.Euler(0f, 0f, s * Mathf.Sin(phase) * deg);
            }
        }
    }
}
