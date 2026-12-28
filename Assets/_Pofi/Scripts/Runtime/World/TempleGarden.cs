using System.Collections;
using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Tapınak avlusunun ayrıntıları (23 Aralık 2026): balıklı havuz ve nilüferler, çalınan tunç çan, çiçek açmış ağaç, taş kaplumbağalar, bez sancaklar,
    /// fener ipleri ve tıkırdayan bambu oluk. Yerler tapınağın yerel ölçüsünde (IslandTerrain.TempleGarden ile aynı sayılar: engeller oradan).
    /// </summary>
    public sealed class TempleGarden : MonoBehaviour
    {
        public static TempleGarden Instance { get; private set; }
        /// <summary>Çanın yeri (dünya) ve Okti'nin durup çalacağı uzaklık.</summary>
        public Vector3 BellAt => _bellRoot != null ? _bellRoot.position : transform.position; public const float BellReach = 2.6f;

        private Transform _bellRoot, _bell, _log, _pipe, _water; private Material _pond; private readonly List<(Transform T, float R, float S, float P)> _koi = new List<(Transform, float, float, float)>(); private float _t, _ring; private bool _ringing; private static readonly string[] Pinks = { "#FFD3E0", "#FFB3CC", "#FFE6EE", "#F79AB8" };

        public static TempleGarden Build(Transform parent, Vector3 centre)
        {
            var go = new GameObject("temple_garden"); go.transform.SetParent(parent, false); go.transform.localPosition = centre; var g = go.AddComponent<TempleGarden>(); g.Make(); Instance = g; return g;
        }
        internal static void Preview_temple(Transform t) { Build(t, Vector3.zero); Craft.Put(t, "floor", c => c.With("#8FA05A", Craft.Stone).Push(new Vector3(0f, 0.5f, 1f)).Box(new Vector3(30f, 1f, 22f), 0.05f).Pop()); }

        private const float Low = 1.0f;

        private void Make()
        {
            Pond(new Vector3(8.2f, Low, -7.5f)); Bell(new Vector3(12.7f, Low, -7.2f)); Blossom(new Vector3(12.9f, Low, -4.6f)); Spout(new Vector3(-11.6f, Low, -4.6f));
            foreach (var s in new[] { -1f, 1f }) { var t = Turtle(transform); t.localPosition = new Vector3(s * 3.1f, Low, -3.3f); t.localRotation = Quaternion.Euler(0f, 180f - s * 14f, 0f); Banner(new Vector3(s * 3.4f, Low, -9.3f), s < 0f ? 0 : 2); }
            // avlunun üstünde fener ipleri
            var a = new[] { new Vector3(-5.0f, Low, -9.2f), new Vector3(-4.6f, Low, -5.0f), new Vector3(5.2f, Low, -5.6f), new Vector3(5.4f, Low, -9.4f) }; foreach (var p in a) FestivalProps.Pole(transform, 3.4f).localPosition = p; Vector3 Top(int i) => a[i] + Vector3.up * 3.3f;
            FestivalProps.Garland(transform, Top(0), Top(2), 0.42f, 0, 5); FestivalProps.Garland(transform, Top(1), Top(3), 0.42f, 0, 5);
            // basamak taşları ve kenar saksıları
            for (var i = 0; i < 5; i++) { var st = Craft.Put(transform, "path_stone", c => c.With("#C9BC9D", Craft.Stone).Push(Vector3.zero, Quaternion.identity, new Vector3(0.44f, 0.07f, 0.34f)).Ball(Vector3.one, 16, 8, d => 1f + 0.08f * Mathf.Sin(d.x * 5f + d.z * 4f)).Pop(), null, false); st.localPosition = new Vector3(3.4f + i * 0.85f, Low + 0.02f, -6.4f + 0.18f * Mathf.Sin(i * 2f)); st.localRotation = Quaternion.Euler(0f, i * 47f, 0f); }
            foreach (var (x, z) in new[] { (-2.9f, -9.4f), (2.7f, -9.4f), (-13.4f, -9.2f), (13.6f, -9.4f) }) Pot(new Vector3(x, Low, z));
        }

        private void Pond(Vector3 at)
        {
            var t = new GameObject("pond").transform; t.SetParent(transform, false); t.localPosition = at + Vector3.up * 0.22f; const float rx = 2.15f, rz = 1.45f;      // terasın çimi 0,34 m: su onun üstünde kalır (28 Aralık 2026: çim suyun içinden çıkıyordu)
            Craft.Put(t, "pond_rim", c =>
            {
                var rnd = new System.Random(9); float R(float x, float y) => Mathf.Lerp(x, y, (float)rnd.NextDouble()); c.With("#8B857C", Craft.Stone, 0.85f).Push(Vector3.zero, Quaternion.identity, new Vector3(rx, 1f, rz)).Lathe(new[] { new Vector2(1.10f, -0.34f), new Vector2(1.07f, -0.06f), new Vector2(1.01f, 0.09f), new Vector2(0.94f, 0.10f) }, 44).Pop();
                for (var i = 0; i < 26; i++) { var an = (i + 0.5f) / 26f * Mathf.PI * 2f; var ph = R(0f, 9f); c.With(new[] { "#8F8A83", "#A39A8C", "#857F77" }[i % 3], Craft.Stone, R(0.75f, 0.9f)).Push(new Vector3(Mathf.Cos(an) * (rx + 0.10f), -0.10f, Mathf.Sin(an) * (rz + 0.10f)), Quaternion.Euler(R(-8f, 8f), -an * Mathf.Rad2Deg + 90f, R(-8f, 8f)), new Vector3(R(0.28f, 0.36f), R(0.18f, 0.24f), R(0.20f, 0.26f))).Ball(Vector3.one, 14, 9, d => 1f + 0.09f * Mathf.Sin(d.x * 4f + ph) * Mathf.Cos(d.y * 5f + ph)).Pop(); }
                for (var i = 0; i < 30; i++) { var an = i / 30f * Mathf.PI * 2f; var s = new Vector3(R(0.22f, 0.32f), R(0.15f, 0.26f), R(0.18f, 0.26f)); var ph = R(0f, 9f); c.With(new[] { "#A9A296", "#8F8A83", "#BDB29C", "#989083" }[i % 4], Craft.Stone, R(0.85f, 1f)).Push(new Vector3(Mathf.Cos(an) * rx, 0.09f, Mathf.Sin(an) * rz), Quaternion.Euler(R(-10f, 10f), -an * Mathf.Rad2Deg + 90f, R(-10f, 10f)), s).Ball(Vector3.one, 14, 9, d => 1f + 0.09f * Mathf.Sin(d.x * 4f + ph) * Mathf.Cos(d.y * 5f + ph)).Pop(); if (i % 4 == 0) c.With("#5D7838", Craft.Cloth, 0.85f).Push(new Vector3(Mathf.Cos(an) * rx, 0.09f + s.y * 0.75f, Mathf.Sin(an) * rz), Quaternion.Euler(0f, i * 31f, 0f), new Vector3(s.x * 0.5f, 0.07f, s.z * 0.62f)).Ball(Vector3.one, 12, 6).Pop(); }
                c.With("#2F6E6B", Craft.Stone, 0.7f).Push(new Vector3(0f, 0.012f, 0f), Quaternion.identity, new Vector3(rx, 0.01f, rz)).Ball(Vector3.one, 36, 6).Pop();
                // nilüfer yaprakları ve çiçekleri
                foreach (var (x, z, r, fl) in new[] { (-1.1f, 0.35f, 0.30f, true), (-0.75f, 0.72f, 0.22f, false), (1.15f, -0.45f, 0.32f, true), (0.72f, -0.80f, 0.20f, false), (-1.35f, -0.30f, 0.20f, false), (1.45f, 0.30f, 0.24f, false) })
                {
                    c.Kind = Craft.Cloth; c.Light = 0f; c.Shade = 1f; var rr = r; c.Push(new Vector3(x, 0.135f, z), Quaternion.Euler(0f, x * 90f, 0f)); c.Sheet(20, 3, (u, w) => { var q = Mathf.Lerp(0.18f, Mathf.PI * 2f - 0.18f, u); return new Vector3(Mathf.Cos(q) * rr * w, 0.012f * w * w, Mathf.Sin(q) * rr * w); }, new Vector2(1f, 0.3f), true, null, (u, w) => Color.Lerp(UI.Theme.Hex("#7DB548"), UI.Theme.Hex("#4C8A34"), w)); if (fl) { for (var k = 0; k < 14; k++) { var q = k * 0.785f + (k > 7 ? 0.4f : 0f); var up = k > 7 ? 1.3f : 0.5f; c.With(k > 7 ? "#FFE3EE" : "#FF9EC0", Craft.Cloth).Leaf(new Vector3(0f, 0.03f, 0f), new Vector3(Mathf.Cos(q), up, Mathf.Sin(q)), Vector3.up, 0.17f, 0.075f, 0.35f, 4); } c.With("#FFC94A", Craft.Shine).Push(Vector3.up * 0.07f).Ball(Vector3.one * 0.035f, 10, 7).Pop(); } c.Pop();
                }
                // sazlar
                for (var i = 0; i < 9; i++) { var p = new Vector3(-1.75f + R(-0.2f, 0.2f), 0.05f, 0.75f + R(-0.25f, 0.2f)); var h = R(0.7f, 1.15f); c.With("#5E8F3A", Craft.Cloth).Leaf(p, new Vector3(R(-0.25f, 0.25f), 1f, R(-0.2f, 0.2f)), Vector3.forward, h, 0.05f, 0.25f, 5); if (i % 3 == 0) c.With("#8A5A34", Craft.Cloth).Push(p + Vector3.up * h * 0.95f, Quaternion.identity, new Vector3(0.035f, 0.12f, 0.035f)).Ball(Vector3.one, 9, 7).Pop().Tube(p, p + Vector3.up * h * 0.9f, 0.010f, 0.008f, 5); }
            }, Craft.Sail);
            _pond = Craft.Make(2f, 0f); _water = Craft.Put(t, "pond_water", c => { c.Kind = Craft.Shine; c.Light = 0.12f; c.Sheet(44, 7, (u, w) => { var q = u * Mathf.PI * 2f; return new Vector3(Mathf.Cos(q) * rx * 0.97f * w, 0.115f + 0.004f * w * Mathf.Sin(q * 6f + w * 12f), Mathf.Sin(q) * rz * 0.97f * w); }, new Vector2(4f, 1.6f), true, null, (u, w) => Color.Lerp(UI.Theme.Hex("#2E8E93"), UI.Theme.Hex("#8ED6C6"), w * w)); }, _pond, false);
            for (var i = 0; i < 5; i++) { var k = Craft.Put(t, "koi" + i % 3, c => { var h = new[] { "#FF7A35", "#FFFFFF", "#FFC23A" }[i % 3]; c.Kind = Craft.Shine; c.Light = 0f; c.Shade = 1f; c.Sheet(12, 12, (u, w) => { var q = u * Mathf.PI * 2f; var r = 0.062f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(w * 0.93f + 0.03f) * Mathf.PI))); return new Vector3(Mathf.Cos(q) * r, Mathf.Sin(q) * r * 0.55f, 0.19f - w * 0.38f); }, new Vector2(0.4f, 0.4f), false, null, (u, w) => Mathf.Sin(w * 11f + u * 6f + i) > 0.35f ? Color.white : UI.Theme.Hex(h)); foreach (var s in new[] { -1f, 1f }) c.With(h, Craft.Cloth).Leaf(new Vector3(0f, 0f, -0.17f), new Vector3(s * 0.45f, 0f, -1f), Vector3.up, 0.16f, 0.06f, 0f, 3).Leaf(new Vector3(s * 0.04f, 0f, 0.07f), new Vector3(s, 0f, -0.6f), Vector3.up, 0.10f, 0.045f, 0f, 3); }, Craft.Sail, false); _koi.Add((k, 0.45f + 0.17f * i, (i % 2 == 0 ? 1f : -1f) * (0.32f + 0.05f * i), i * 1.7f)); }
        }

        private void Bell(Vector3 at)
        {
            _bellRoot = new GameObject("bell").transform; _bellRoot.SetParent(transform, false); _bellRoot.localPosition = at;
            Craft.Put(_bellRoot, "bell_frame", c =>
            {
                foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f }) { c.With("#B9412F", Craft.Wood).Tube(new Vector3(x * 0.98f, 0f, z * 0.80f), new Vector3(x * 0.80f, 2.55f, z * 0.64f), 0.085f, 0.075f, 11); c.With("#A9A296", Craft.Stone).Push(new Vector3(x * 0.98f, 0.06f, z * 0.80f)).Box(new Vector3(0.34f, 0.16f, 0.34f), 0.04f).Pop(); }
                foreach (var z in new[] { -1f, 1f }) c.With("#A33828", Craft.Wood).Tube(new Vector3(-0.98f, 2.35f, z * 0.66f), new Vector3(0.98f, 2.35f, z * 0.66f), 0.06f, 0.06f, 9); c.With("#8C2F22", Craft.Wood).Tube(new Vector3(0f, 2.42f, -0.8f), new Vector3(0f, 2.42f, 0.8f), 0.075f, 0.075f, 10);
                // çift eğimli kiremit çatı, uçları kalkık
                for (var s = -1; s <= 1; s += 2) { c.Kind = Craft.Wood; c.Light = 0f; c.Shade = 1f; var ss = s; c.Sheet(22, 9, (u, w) => new Vector3((u - 0.5f) * 3.0f * (1f + 0.05f * w), 3.28f - 0.80f * w + 0.26f * w * w + 0.16f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 3f) * w + 0.028f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 14f)), ss * w * 1.38f), new Vector2(3f, 1.5f), s < 0, (u, w) => 0.72f + 0.35f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 14f)), (u, w) => Color.Lerp(UI.Theme.Hex("#46606B"), UI.Theme.Hex("#6F8E96"), Mathf.Repeat(w * 6f, 1f))); }
                c.With("#39505A", Craft.Wood).Tube(new[] { new Vector3(-1.62f, 3.42f, 0f), new Vector3(-0.8f, 3.31f, 0f), new Vector3(0.8f, 3.31f, 0f), new Vector3(1.62f, 3.42f, 0f) }, _ => 0.085f, 10); foreach (var x in new[] { -1f, 1f }) c.With("#E8B24A", Craft.Shine).Push(new Vector3(x * 1.64f, 3.46f, 0f)).Ball(Vector3.one * 0.10f, 14, 9).Pop();
                c.With("#D9B27A", Craft.Weave).Tube(new Vector3(-0.42f, 2.38f, -0.62f), new Vector3(-0.42f, 1.28f, -0.98f), 0.018f, 0.018f, 6).Tube(new Vector3(0.42f, 2.38f, -0.62f), new Vector3(0.42f, 1.28f, -0.98f), 0.018f, 0.018f, 6);
            });
            _bell = Craft.Put(_bellRoot, "bell_body", c =>
            {
                c.With("#8D8578", Craft.Shine).Push(Vector3.down * 0.06f).Ring(0.07f, 0.022f, 16, 6).Pop(); c.With("#C08A3E", Craft.Shine).Lathe(new[] { new Vector2(0.56f, -1.24f), new Vector2(0.55f, -1.14f), new Vector2(0.47f, -0.98f), new Vector2(0.43f, -0.62f), new Vector2(0.38f, -0.34f), new Vector2(0.24f, -0.18f), new Vector2(0f, -0.13f) }, 34, false, null, k => Mathf.Lerp(0.72f, 1.05f, k)); c.With("#6B4A22", Craft.Stone, 0.5f).Lathe(new[] { new Vector2(0.50f, -1.235f), new Vector2(0.40f, -0.7f), new Vector2(0f, -0.3f) }, 28, true);
                foreach (var y in new[] { -1.10f, -0.86f, -0.44f }) c.With("#E2B254", Craft.Shine).Push(Vector3.up * y, Quaternion.Euler(90f, 0f, 0f)).Ring(y < -1f ? 0.545f : y < -0.8f ? 0.460f : 0.405f, 0.018f, 36, 6).Pop(); for (var i = 0; i < 12; i++) { var q = i * Mathf.PI / 6f; c.With("#E2B254", Craft.Shine).Push(new Vector3(Mathf.Cos(q) * 0.435f, -0.65f, Mathf.Sin(q) * 0.435f)).Ball(Vector3.one * 0.030f, 9, 6).Pop(); }
            }); _bell.localPosition = Vector3.up * 2.40f;
            _log = Craft.Put(_bellRoot, "bell_log", c => { c.With("#8C6239", Craft.Wood).Tube(new Vector3(-0.62f, 0f, 0f), new Vector3(0.62f, 0f, 0f), 0.095f, 0.095f, 12, false).Cap(new Vector3(-0.62f, 0f, 0f), Vector3.left, 0.095f, 12); c.With("#E0B982", Craft.Wood).Cap(new Vector3(0.62f, 0f, 0f), Vector3.right, 0.095f, 12); foreach (var x in new[] { -0.42f, 0.42f }) c.With("#D9B27A", Craft.Weave).Push(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, 90f, 0f)).Ring(0.105f, 0.022f, 16, 6).Pop(); }); _log.localPosition = new Vector3(0f, 1.24f, -1.02f); _log.localRotation = Quaternion.Euler(0f, -90f, 0f);
        }

        /// <summary>Çiçek açmış ağaç: kıvrık gövde, dal uçlarında çiçek kümeleri.</summary>
        private void Blossom(Vector3 at)
        {
            var t = Craft.Put(transform, "blossom", c =>
            {
                var rnd = new System.Random(21); float R(float x, float y) => Mathf.Lerp(x, y, (float)rnd.NextDouble()); var tips = new List<(Vector3, float)>();
                void Branch(Vector3 p, Vector3 d, float len, float r, int depth)
                {
                    var pts = new List<Vector3> { p }; var q = p; var dir = d; for (var i = 0; i < 4; i++) { dir = (dir + new Vector3(R(-0.35f, 0.35f), R(-0.05f, 0.25f), R(-0.35f, 0.35f)) * 0.55f).normalized; q += dir * len / 4f; pts.Add(q); if (depth >= 2 || (depth == 1 && i > 1)) tips.Add((q, R(0.34f, 0.52f))); }
                    c.With("#6A4A3A", Craft.Wood).Tube(pts, k => r * Mathf.Lerp(1f, 0.55f, k), depth == 0 ? 12 : 7); if (depth >= 3) return; var n = depth == 0 ? 5 : 3; for (var i = 0; i < n; i++) { var a = (i + R(0f, 0.6f)) / n * Mathf.PI * 2f; Branch(Vector3.Lerp(pts[3], pts[4], R(0f, 1f)), (dir * 0.45f + new Vector3(Mathf.Cos(a), R(0.05f, 0.5f), Mathf.Sin(a))).normalized, len * R(0.58f, 0.74f), r * 0.55f, depth + 1); }
                }
                Branch(new Vector3(0f, -0.2f, 0f), new Vector3(-0.28f, 1f, -0.12f).normalized, 2.0f, 0.24f, 0);
                foreach (var (p, r) in tips) for (var i = 0; i < 11; i++) { var o = new Vector3(R(-1f, 1f), R(-0.8f, 1f), R(-1f, 1f)); if (o.magnitude < 0.2f) o = Vector3.up; var u = p + o * r * 0.62f; c.With(Pinks[rnd.Next(4)], Craft.Cloth, Mathf.Lerp(0.70f, 1.05f, Mathf.InverseLerp(-1f, 1f, o.y)), 0.06f).Leaf(u, new Vector3(R(-1f, 1f), R(-0.5f, 0.8f), R(-1f, 1f)).normalized, o.normalized, R(0.20f, 0.30f), R(0.12f, 0.17f), 0.25f, 2); }
                for (var i = 0; i < 60; i++) { var a = R(0f, 6.28f); var r = 2.3f * Mathf.Sqrt(R(0.05f, 1f)); c.With(Pinks[i % 4], Craft.Cloth).Leaf(new Vector3(Mathf.Cos(a) * r - 0.6f, 0.03f, Mathf.Sin(a) * r - 0.4f), new Vector3(Mathf.Cos(i), 0.05f, Mathf.Sin(i)), Vector3.up, 0.10f, 0.06f, 0.1f, 2); }
            }, Craft.Sail); t.localPosition = at;
        }

        private static Transform Turtle(Transform parent) => Craft.Put(parent, "stone_turtle", c =>
        {
            c.With("#9A948A", Craft.Stone).Push(new Vector3(0f, 0.16f, 0f)).Box(new Vector3(1.05f, 0.32f, 1.25f), 0.05f).Pop(); c.With("#ABA498", Craft.Stone); c.Push(new Vector3(0f, 0.50f, -0.05f), Quaternion.identity, new Vector3(0.44f, 0.30f, 0.50f)).Ball(Vector3.one, 24, 14, d => 1f + (Mathf.Abs(Mathf.Repeat(Mathf.Atan2(d.x, d.z) * 1.273f, 1f) - 0.5f) < 0.06f && d.y > 0.1f && d.y < 0.8f ? -0.035f : 0f)).Pop();
            c.With("#8E887E", Craft.Stone).Push(new Vector3(0f, 0.40f, -0.05f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.96f, 1.1f, 1f)).Ring(0.44f, 0.045f, 30, 7).Pop(); c.With("#ABA498", Craft.Stone).Tube(new[] { new Vector3(0f, 0.42f, 0.36f), new Vector3(0f, 0.55f, 0.54f), new Vector3(0f, 0.66f, 0.62f) }, k => 0.115f, 12).Push(new Vector3(0f, 0.74f, 0.68f), Quaternion.identity, new Vector3(0.165f, 0.145f, 0.19f)).Ball(Vector3.one, 18, 12).Pop();
            foreach (var s in new[] { -1f, 1f }) { c.With("#5D5850", Craft.Stone).Push(new Vector3(s * 0.115f, 0.78f, 0.79f)).Ball(Vector3.one * 0.030f, 9, 6).Pop(); foreach (var z in new[] { 0.28f, -0.38f }) c.With("#A29B8F", Craft.Stone).Push(new Vector3(s * 0.40f, 0.38f, z), Quaternion.Euler(0f, s * (z > 0f ? 50f : 125f), 0f), new Vector3(0.11f, 0.07f, 0.22f)).Ball(Vector3.one, 12, 8).Pop(); }
            c.With("#6E8F3C", Craft.Cloth, 0.95f); foreach (var (x, y, z, r) in new[] { (0.08f, 0.79f, -0.12f, 0.24f), (-0.2f, 0.70f, 0.1f, 0.15f), (0.36f, 0.33f, -0.4f, 0.14f), (-0.42f, 0.32f, 0.45f, 0.13f) }) c.Push(new Vector3(x, y, z), Quaternion.Euler(0f, x * 300f, 0f), new Vector3(r, 0.035f, r * 0.8f)).Ball(Vector3.one, 14, 6).Pop();
        });

        private void Banner(Vector3 at, int kind)
        {
            var hex = FestivalProps.Lane[kind]; var t = Craft.Put(transform, "banner" + kind, c =>
            {
                c.With("#8C2F22", Craft.Wood).Tube(new Vector3(0f, -0.2f, 0f), new Vector3(0f, 3.7f, 0f), 0.06f, 0.045f, 10).Tube(new Vector3(-0.08f, 3.45f, 0f), new Vector3(0.92f, 3.52f, 0f), 0.030f, 0.026f, 8); c.With("#E8B24A", Craft.Shine).Push(Vector3.up * 3.77f).Ball(Vector3.one * 0.085f, 14, 9).Pop(); c.With("#A9A296", Craft.Stone).Push(Vector3.up * 0.05f).Box(new Vector3(0.4f, 0.22f, 0.4f), 0.05f).Pop();
                c.Kind = Craft.Cloth; c.Light = 0f; c.Shade = 1f; Color red = UI.Theme.Hex(hex), cream = UI.Theme.Hex("#FFF1D2"), hem = UI.Theme.Hex("#F3D9A0"), wave = Color.Lerp(red, Color.white, 0.55f);
                // desen kenarı bir ilmek boyunca yumuşak geçer: keskin eşik ağın karelerini basamak basamak gösteriyordu (28 Aralık 2026)
                float In(float d) => Mathf.Clamp01(0.5f - d / 0.022f);
                Color F(float u, float w)
                {
                    float x = (u - 0.5f) * 0.78f, y = 0.65f - w * 2.5f; var r = Mathf.Sqrt(x * x + y * y);
                    var k = Mathf.Max(In(Mathf.Abs(r - 0.23f) - 0.03f), In(r - 0.23f) * In(y - 0.045f * Mathf.Sin(x * 24f)));
                    var q = Mathf.Repeat(w * 13f + 0.35f * Mathf.Sin(u * 12.566f) + 0.33f, 1f) - 0.5f; var s = In((Mathf.Abs(q) - 0.17f) * 0.192f) * In((0.60f - w) * 2.5f);
                    var side = Mathf.Min(Mathf.Min(u, 1f - u) * 0.78f - 0.055f, Mathf.Min(w, 1f - w) * 2.5f - 0.075f);
                    return Color.Lerp(Color.Lerp(Color.Lerp(red, wave, s), cream, k), hem, In(side));
                }
                c.Sheet(52, 130, (u, w) => new Vector3(0.05f + u * 0.78f, 3.40f - w * 2.5f, 0.05f * Mathf.Sin(w * 5f + u * 2f) * w), new Vector2(0.78f, 2.5f), false, null, F);
            }, Craft.Sail); t.localPosition = at; t.localRotation = Quaternion.Euler(0f, kind == 0 ? 180f : 0f, 0f);
        }

        /// <summary>Bambu oluk: su dolunca devrilir, taşa "tak" diye vurur, yeniden kalkar.</summary>
        private void Spout(Vector3 at)
        {
            var t = Craft.Put(transform, "spout_base", c =>
            {
                c.With("#9A948A", Craft.Stone).Lathe(new[] { new Vector2(0.62f, 0f), new Vector2(0.70f, 0.22f), new Vector2(0.62f, 0.44f), new Vector2(0.50f, 0.46f), new Vector2(0.44f, 0.36f) }, 26, false, (a, y) => 1f + 0.05f * Mathf.Sin(a * 3f + 1f) + 0.02f * Mathf.Sin(a * 9f)); c.With("#6FC9C4", Craft.Shine, 1f, 0.12f).Push(Vector3.up * 0.39f, Quaternion.identity, new Vector3(0.48f, 0.012f, 0.48f)).Ball(Vector3.one, 26, 6).Pop();
                foreach (var z in new[] { -1f, 1f }) c.With("#C9A55A", Craft.Wood).Tube(new Vector3(-0.95f, 0f, z * 0.13f), new Vector3(-0.95f, 0.92f, z * 0.13f), 0.045f, 0.04f, 9); c.With("#C9A55A", Craft.Wood).Tube(new Vector3(-1.55f, 0f, 0f), new Vector3(-1.55f, 1.35f, 0f), 0.06f, 0.055f, 10).Tube(new Vector3(-1.62f, 1.28f, 0f), new Vector3(-1.08f, 1.12f, 0f), 0.040f, 0.036f, 9);
                for (var i = 0; i < 9; i++) { var q = i * 0.7f + 0.4f; c.With(i % 2 == 0 ? "#A9A296" : "#BDB29C", Craft.Stone).Push(new Vector3(Mathf.Cos(q) * 0.92f, 0.05f, Mathf.Sin(q) * 0.88f), Quaternion.Euler(0f, i * 50f, 0f), new Vector3(0.19f, 0.11f, 0.15f)).Ball(Vector3.one, 11, 7).Pop(); }
            }); t.localPosition = at; _pipe = Craft.Put(t, "spout_pipe", c => { c.With("#BFD07A", Craft.Wood).Tube(new Vector3(-0.42f, 0f, 0f), new Vector3(0.52f, 0f, 0f), 0.062f, 0.058f, 12); foreach (var x in new[] { -0.2f, 0.18f }) c.With("#8FA050", Craft.Wood).Push(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, 90f, 0f)).Ring(0.063f, 0.012f, 14, 5).Pop(); }); _pipe.localPosition = new Vector3(-0.95f, 0.86f, 0f);
        }

        private void Pot(Vector3 at) => Craft.Put(transform, "bonsai", c =>
        {
            c.With("#2F7F8C", Craft.Shine).Lathe(new[] { new Vector2(0.20f, 0f), new Vector2(0.30f, 0.20f), new Vector2(0.33f, 0.34f), new Vector2(0.29f, 0.35f) }, 22); c.With("#5C4A3B", Craft.Stone).Push(Vector3.up * 0.33f, Quaternion.identity, new Vector3(0.29f, 0.03f, 0.29f)).Ball(Vector3.one, 16, 6).Pop(); c.With("#7A5638", Craft.Wood).Tube(new[] { new Vector3(0f, 0.33f, 0f), new Vector3(0.08f, 0.50f, 0f), new Vector3(-0.06f, 0.68f, 0.03f), new Vector3(0.05f, 0.88f, 0f) }, k => Mathf.Lerp(0.055f, 0.025f, k), 9).Tube(new Vector3(-0.04f, 0.65f, 0.02f), new Vector3(-0.26f, 0.76f, 0.04f), 0.024f, 0.014f, 6);
            var rnd = new System.Random(4); float R(float x, float y) => Mathf.Lerp(x, y, (float)rnd.NextDouble()); foreach (var (p, r) in new[] { (new Vector3(0.05f, 0.98f, 0f), 0.24f), (new Vector3(-0.28f, 0.82f, 0.04f), 0.17f), (new Vector3(0.24f, 0.78f, 0f), 0.16f) }) for (var i = 0; i < 46; i++) { var o = new Vector3(R(-1f, 1f), R(-0.3f, 1f), R(-1f, 1f)).normalized; c.With(new[] { "#4E8A34", "#6BA53E", "#3E7430" }[i % 3], Craft.Cloth, Mathf.Lerp(0.6f, 1.05f, o.y)).Leaf(p + new Vector3(o.x, o.y * 0.5f, o.z) * r, o + Vector3.up * 0.3f, o, 0.11f, 0.06f, 0.2f, 2); }
        }, Craft.Sail).localPosition = at;

        /// <summary>Okti çanı çalar: tokmak geri çekilir, vurur; çan sallanır, ses halkaları yayılır, çiçek yaprakları dökülür.</summary>
        public bool Ring(Transform okti) { if (_ringing) return false; StartCoroutine(RingSeq(okti)); return true; }

        private IEnumerator RingSeq(Transform okti)
        {
            _ringing = true; var rest = _log.localPosition; for (var t = 0f; t < 1f; t += Time.deltaTime / 0.55f) { _log.localPosition = rest + Vector3.back * (0.42f * Mathf.Sin(t * Mathf.PI * 0.5f)); yield return null; }
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.16f) { _log.localPosition = rest + new Vector3(0f, 0f, Mathf.Lerp(-0.42f, 0.10f, t * t)); yield return null; }
            _ring = 1f; Audio.Sfx.Bell(); for (var i = 0; i < 3; i++) { Ripple.Spawn(transform.TransformPoint(new Vector3(12.7f, Low + 0.08f, -7.2f)), 2.2f + i * 1.3f, 2, new Color(1f, 0.86f, 0.5f)); yield return new WaitForSeconds(0.12f); } if (okti != null) Whirl.Play(okti, 1.7f, Pinks, 40, 1.25f);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { _log.localPosition = rest + Vector3.back * (0.14f * Mathf.Sin(t * 9f) * (1f - t)); yield return null; } _log.localPosition = rest; yield return new WaitForSeconds(1.2f); _ringing = false;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; if (_pond != null) Destroy(_pond); }

        private void Update()
        {
            var dt = Time.deltaTime; _t += dt; _ring = Mathf.MoveTowards(_ring, 0f, dt / 4.5f); if (_bell != null) _bell.localRotation = Quaternion.Euler(Mathf.Sin(_t * 5.2f) * 9f * _ring * _ring + Mathf.Sin(_t * 0.8f) * 0.6f, 0f, 0f);
            foreach (var (k, r, s, p) in _koi) { var a = _t * s + p + 0.35f * Mathf.Sin(_t * 0.4f + p); var pos = new Vector3(Mathf.Cos(a) * r * 1.55f, 0.123f, Mathf.Sin(a) * r); var d = new Vector3(-Mathf.Sin(a) * 1.55f, 0f, Mathf.Cos(a)) * Mathf.Sign(s); k.localPosition = pos; k.localScale = new Vector3(1f, 0.3f, 1f); k.localRotation = Quaternion.LookRotation(d) * Quaternion.Euler(0f, Mathf.Sin(_t * 6f + p) * 9f, 0f); }
            if (_pipe != null) { var q = Mathf.Repeat(_t, 6.5f); var tilt = q < 4.6f ? Mathf.Lerp(-18f, -8f, q / 4.6f) : q < 5.0f ? Mathf.Lerp(-8f, 34f, (q - 4.6f) / 0.4f) : q < 5.7f ? 34f : Mathf.Lerp(34f, -18f, (q - 5.7f) / 0.35f); _pipe.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Clamp(tilt, -18f, 34f)); }
        }
    }
}
