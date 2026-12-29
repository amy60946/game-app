using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.UI;
using Pofi.World;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Mercan Koyu'nun derinliği (23 Aralık 2026; analiz: su altında yakın açık turkuaz, uzak koyu turkuaz, dev ağaç kalıntısı, ışık huzmeleri, baloncuklar): yosun ormanı, devrilmiş dev kütükler,
    /// yüzeyden inen ışık, Okti'yi görünce dağılan balık sürüsü ve uzaktan geçen balina. Oyunun kuralları (ReefDive) değişmez.
    /// </summary>
    public sealed partial class ReefScreen
    {
        private Material _weed; private Transform _whale; private FishSchool _school; private float _whaleT, _plunge; private bool _whaleSaid, _scareSaid, _snapped;

        private void DepthTones()
        {
            App.Stage.SetSkyTones(Theme.Hex("#4DB9C6"), Theme.Hex("#2A8CA3"), Theme.Hex("#1F6F88"), Theme.Hex("#164653"), 0f, 0f); Haze("#1F6F88", 0.94f, 8f, 13f); _bedMat.SetColor("_Water", Theme.Hex("#1F6F88")); _weed = ShaderMat("Pofi/Flora", Color.white); _weed.SetFloat("_Wind", 0.85f); _weed.SetVector("_Far", new Vector4(80f, 90f, 0f, 0f));
        }

        private void BuildDepths()
        {
            var len = _dive.Config.Length + 16f; var kelp = new List<Vector4>(); var logs = new[] { new Vector3(-11.6f, 0f, len * 0.26f), new Vector3(12.0f, 0f, len * 0.62f) };
            foreach (var s in new[] { -1f, 1f }) for (var z = -3f; z < len; z += 0.42f) { var cl = Mathf.PerlinNoise(z * 0.22f + (s > 0f ? 9f : 0f), 2.7f); if (cl < 0.36f) continue; kelp.Add(new Vector4(s * (12.1f + 3.2f * Rnd01()), -0.1f, z + Rnd01() - 0.5f, 2.2f + 4.4f * cl * (0.6f + 0.6f * Rnd01()))); }
            for (var i = 0; i < 26; i++) kelp.Add(new Vector4(-15f + 30f * Rnd01(), -0.1f, len + 1f + 6f * Rnd01(), 3.5f + 3.5f * Rnd01())); var mesh = Own(SeaDepths.Kelp(kelp, 17)); Shape("Kelp", _set, mesh, _weed, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (var i = 0; i < logs.Length; i++)
            {
                var t = NatureMeshes.Wild(_set, new WildSpot { Kind = WildKind.GiantLog, Variant = i, Size = 1.5f, Yaw = 0f }); if (t == null) break; var side = i == 0 ? -1f : 1f; t.localPosition = logs[i] + Vector3.up * 0.5f; t.localRotation = Quaternion.Euler(0f, side * 24f, side * 13f);
                for (var k = 0; k < 5; k++) { var z = logs[i] + new Vector3(-side * (0.4f + 0.5f * k), 0f, (k - 2) * 1.5f); Model(Corals[(k + i) % Corals.Length], _set, new Vector3(z.x + side * 1.2f, 0f, z.z), 0.55f + 0.3f * Rnd01(), 360f * Rnd01(), false, Theme.Hex("#FF7F7A"), 0.6f); }
            }
            // koyun ortası: deniz çayırı öbekleri, çakıl ve taş kümeleri, yan yatmış eski bir yelkenli
            bool Busy(float x, float z, float r) { foreach (var g in _dive.Gardens) if (Mathf.Abs(g.X - x) < r + 2.2f && Mathf.Abs(g.Z - z) < r + 2.2f) return true; foreach (var l in _dive.Litters) if (Mathf.Abs(l.X - x) < r && Mathf.Abs(l.Z - z) < r) return true; return false; }      // çöpler ve mercanlar örtülmesin
            var grass = new List<Vector4>(); for (var i = 0; i < 1500; i++) { float x = -11.5f + 23f * Rnd01(), z = -2f + (len - 2f) * Rnd01(); var m = Mathf.PerlinNoise(x * 0.23f + 31f, z * 0.23f + 7f); if (m < 0.57f || Busy(x, z, 0.8f)) continue; var tall = 0.40f + 2.4f * (m - 0.57f); for (var k = 0; k < 6; k++) grass.Add(new Vector4(x + 0.34f * (Rnd01() - 0.5f), -0.06f, z + 0.34f * (Rnd01() - 0.5f), tall * (0.6f + 0.7f * Rnd01()))); }      // her öbek altı ince ot
            if (grass.Count > 0) Shape("Meadow", _set, Own(SeaDepths.Kelp(grass, 23, 0.26f, 4)), _weed, Vector3.zero);
            for (var i = 0; i < 16; i++) { float x = -10.5f + 21f * Rnd01(), z = len * (i + 0.5f) / 16f; if (Busy(x, z, 1.8f)) continue; for (var k = 0; k < 3; k++) Rock(k == 0 ? RockKind.Boulder : RockKind.Slab, (i + k) % 5, new Vector3(x + (k - 1) * 0.75f, -0.10f, z + 0.5f * Rnd01()), k == 1 ? 0.62f : 0.22f + 0.2f * Rnd01(), 360f * Rnd01()); }
            var wreck = Model("fn_boat_b", _set, new Vector3(-9.6f, 0.15f, len * 0.55f), 1.5f, 0f, true, Theme.Hex("#6A5A48"), 2f); wreck.localRotation = Quaternion.Euler(8f, 40f, -34f);
            var sh = new List<(Vector3, float, float)>(); for (var i = 0; i < 13; i++) sh.Add((new Vector3(-13f + 26f * Rnd01(), 0.2f, len * (i + 0.5f) / 13f), 9f + 4f * Rnd01(), 0.7f + 0.9f * Rnd01())); Beams(sh, new Color(0.72f, 1f, 0.94f), Nature.On ? 0.18f : 0.30f);
            _school = FishSchool.Create(_set, _weed, "#2F7FB8", "#F4E9C8", 5); _school.Diver = () => new Vector3(_dive.X, 1.1f, _dive.Z); _school.Path = () => { var t = Time.time * 0.16f; return new Vector3(Mathf.Sin(t * 1.7f) * 6.5f, 2.0f + 0.5f * Mathf.Sin(t * 3.1f), _dive.Z + 6.5f + 4.0f * Mathf.Cos(t * 1.1f)); };
            _whale = Model("sf_whale", _set, new Vector3(-60f, 7f, 0f), 5.2f, 90f, false, Theme.Hex("#3F6FA8"), 2f); _whale.gameObject.SetActive(false); _whaleT = -11f; _plunge = 1f; _snapped = false;
        }

        private float Rnd01() => (float)Rnd.NextDouble();

        private void Depths(float dt)
        {
            _plunge = Mathf.MoveTowards(_plunge, 0f, dt / 1.7f); if (Playing || _whaleT > 0f) _whaleT += dt; var go = _whaleT > 0f && _whaleT < 22f; if (_whale != null && _whale.gameObject.activeSelf != go) _whale.gameObject.SetActive(go);
            if (go) { var k = _whaleT / 22f; _whale.localPosition = new Vector3(Mathf.Lerp(-27f, 27f, k), 4.2f + 0.8f * Mathf.Sin(k * 7f), _dive.Z + 17f); _whale.localRotation = Quaternion.Euler(4f * Mathf.Cos(k * 7f), 90f + 180f, 5f * Mathf.Sin(_whaleT * 1.1f)); if (!_whaleSaid && k > 0.18f) { _whaleSaid = true; Audio.Sfx.Note(1, true); if (!_ending && Playing) Say.Say(T("reef.whale"), 2.8f); } } else if (_whaleT > 60f) _whaleT = -20f;
            if (!_scareSaid && _school != null && _school.Startled && Playing && !_ending) { _scareSaid = true; Audio.Sfx.Play(Audio.SfxKind.Whoosh); Say.Say(T("reef.school"), 2.6f); }
            if (_ending && !_snapped && _endTimer < 2.4f) { _snapped = true; Photo(); }
        }
    }
}
