using System.Collections.Generic;
using Pofi.Logic.App;
using Pofi.Logic.Island;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Keşif anı ve yakındaki şeylerin ışığı (22 Aralık 2026, kullanıcı: "oyunun içindeymiş gibi"). Çocuk adı olan bir köşeye ilk kez varınca
    /// yerin adı kısa bir kurdelede belirir (Logic Discovery; ödül ve eksik listesi yok). Toplanabilir en yakın şeyin dibinde yumuşak halka.
    /// </summary>
    public sealed partial class MapScreen
    {
        private readonly List<(string Id, float X, float Z, float R)> _finds = new List<(string, float, float, float)>();
        private RectTransform _find;
        private CanvasGroup _findGroup;
        private float _findT = -1f, _findCheck = 2.5f;

        private void BuildFinds()
        {
            _finds.Clear();
            var lay = _terrain.Baked?.Layout;
            if (lay == null) return;
            foreach (var (key, x, z) in Places)
            {
                float px, pz;
                if (key[0] == '@') { px = x; pz = z; }
                else if (lay.Spots.TryGetValue(key, out var s) && s.Length >= 2) { px = s[0] + x; pz = s[1] + z; }
                else continue;
                var id = key.TrimStart('@');
                if (id == "sea_stack") continue;            // denizin ortasında: varılmaz
                _finds.Add((id, px, pz, id == "lake" ? lay.Lake.R + 5f : id == "ski_piste" || id == "forest" || id == "bluebell" ? 9f : 7f));
            }
        }

        private void UpdateFinds(float dt)
        {
            if (_findT >= 0f)
            {
                _findT += dt;
                var a = Mathf.Clamp01(_findT / 0.35f) * Mathf.Clamp01((3.4f - _findT) / 0.5f);
                _findGroup.alpha = a;
                var pop = Theme.ReduceMotion ? 1f : 1f + 0.18f * Mathf.Exp(-6f * _findT) * Mathf.Cos(14f * _findT);
                _find.localScale = Vector3.one * (pop * Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(_findT / 0.25f)));
                if (_findT > 3.4f || _overview || StoryPlayer.Playing) { _findT = -1f; Destroy(_find.gameObject); _find = null; }
                return;
            }
            // sakin anda bakılır: hikâye, kuşbakışı, süzülme ve tanıtım bandı açıkken bekler
            if ((_findCheck -= dt) > 0f) return;
            _findCheck = 0.5f;
            var w = _world.Walker;
            if (w == null || _overview || _cine || StoryPlayer.Playing || w.Gliding || w.Performing || _coach != null || LevelUpCelebration.Showing || FirstDayNow <= FirstDayStep.Feed) return;
            var id = Discovery.At(_finds, App.State.SeenTips, w.Position.x, w.Position.y);
            if (id == null) return;
            App.State.SeenTips.Add(Discovery.Prefix + id); App.Save();
            ShowFind(T("place." + id));
        }

        private void ShowFind(string place)
        {
            _find = Ui.Rect(Root, "Find", new Vector2(0.5f, 1f), new Vector2(760f, 190f), new Vector2(0f, -210f));
            _findGroup = _find.gameObject.AddComponent<CanvasGroup>(); _findGroup.alpha = 0f; _findGroup.blocksRaycasts = false; _findGroup.interactable = false;
            GoldKit.Ribbon(_find, place, GoldKit.Tone.Green, 92f, 46, new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), 40f);
            Candy.Caption(_find, T("place.found"), 32, new Vector2(0.5f, 0.5f), new Vector2(740f, 48f), new Vector2(0f, 54f));
            _findT = 0f;
            Audio.Sfx.Play(Audio.SfxKind.Chime); Audio.Haptics.Light();
            Audio.Voice.Say(T("place.found"));
            _world.Walker.React(Logic.Story.OktiReactions.Wave);
        }

        // ------------------------------------------------------------------ toplanabilir şeyin dibindeki ışık
        private Transform _pick;
        private Material _pickMat;
        private float _pickK;

        /// <summary>En yakın toplanacak şey (7 m içinde): dibinde nefes alan yumuşak halka. Tek çizim.</summary>
        private void UpdatePickGlow(float dt)
        {
            var w = _world.Walker;
            if (w == null) return;
            var best = 49f; GatherSpot spot = null;
            if (!_overview && !_cine)
                foreach (var n in _gNodes)
                {
                    float dx = n.X - w.Position.x, dz = n.Z - w.Position.y, d = dx * dx + dz * dz;
                    if (d < best && _gSpots.TryGetValue(n.Index, out var s) && s.gameObject.activeSelf) { best = d; spot = s; }
                }
            if (_pick == null)
            {
                if (spot == null) return;
                _pick = GainFx.Glow(_world.transform, new Color(1f, 0.86f, 0.42f), 0.5f, true); _pick.name = "pick_glow";
                _pick.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var r = _pick.GetComponent<MeshRenderer>(); _pickMat = new Material(r.sharedMaterial); r.sharedMaterial = _pickMat;
                _pickMat.SetFloat("_Radius", 0.72f);
            }
            if (spot != null)
            {
                var at = spot.transform.localPosition; at.y = _terrain.Height(at.x, at.z) + 0.07f;
                if (_pickK <= 0.02f) _pick.localPosition = at;
                else if ((_pick.localPosition - at).sqrMagnitude > 0.01f) spot = null;      // başka şeye geçerken önce söner
                if (spot != null) _pick.localScale = Vector3.one * (spot.Radius * 2.2f + 0.9f) * (Theme.ReduceMotion ? 1f : 1f + 0.05f * Mathf.Sin(Time.time * 2.4f));
            }
            _pickK = Mathf.MoveTowards(_pickK, spot != null ? 1f : 0f, dt / 0.35f);
            _pickMat.SetFloat("_Intensity", 0.42f * _pickK);
            if (_pick.gameObject.activeSelf != _pickK > 0.01f) _pick.gameObject.SetActive(_pickK > 0.01f);
        }
    }
}
