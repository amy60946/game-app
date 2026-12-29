using Pofi.Logic.Story;
using System.Collections.Generic;
using Pofi.UI;
using Pofi.World;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Gecenin konuğu (23 Aralık 2026, kullanıcı: "tekrara düşürmeyecek çeşitlilik, vay dedirten ayrıntı"): her gece ufka yakın bir yerde başka bir parıltı bekler; ışık ona değince
    /// kendi gösterisini yapar — sıçrayan balina, göğe yükselen fenerler, yıldız yağmuru, ışıkla oynayan yunuslar, ay gökkuşağı açan Pus. Görev değil, ödülü yok; anı resmi çekilir.
    /// </summary>
    public sealed partial class LightWatchScreen
    {
        private const int GuestKinds = 5; private int _gKind; private Vector3 _gAt; private Transform _gRoot, _gGlint; private readonly List<Transform> _gBody = new List<Transform>(); private readonly List<Look> _gLook = new List<Look>(); private readonly List<TrailRenderer> _gTrail = new List<TrailRenderer>(); private Material _gArc; private float _gHeld, _gT = -1f; private int _gStep; private bool _gShot;

        private void BuildGuest(int kind = -1)
        {
            _gBody.Clear(); _gLook.Clear(); _gTrail.Clear(); _gHeld = 0f; _gT = -1f; _gStep = 0; _gShot = false; _gArc = null; _gKind = ((Night - 1) % GuestKinds + GuestKinds) % GuestKinds; if (_gKind == 4 && StoryDirector.Pus(App.State.Story) < PusMood.Friend) _gKind = 3;   /* Pus şenlikten önce ışığa gelmez */ if (kind >= 0) _gKind = kind % GuestKinds; var side = (Night / GuestKinds + Night) % 2 == 0 ? -1f : 1f; _gAt = new Vector3(side * 13.5f, 0f, 26.5f); _gRoot = new GameObject("Guest").transform; _gRoot.SetParent(_set, false); _gRoot.localPosition = _gAt;
            _gGlint = GainFx.Glow(_gRoot, Theme.Hex(_gKind == 1 || _gKind == 2 ? "#FFD88A" : "#9FF0FF"), 0.9f, false); _gGlint.localPosition = Vector3.up * 0.7f;
            switch (_gKind)
            {
                case 0: Body("sf_whale", 3.4f, "#4F7FC4"); for (var i = 0; i < 9; i++) Glow("#BFF6FF", 0.9f); break;
                case 1: Body("fn_boat_b", 1.1f, "#C98A4B"); for (var i = 0; i < 18; i++) Glow(i % 3 == 0 ? "#FFB066" : i % 3 == 1 ? "#FFD88A" : "#FF9E8A", 1.15f); break;
                case 2: for (var i = 0; i < 13; i++) { var t = Trail(_gRoot, Vector3.zero, 1.5f, 1.1f, Theme.Hex(i % 3 == 0 ? "#BFE6FF" : "#FFF3C4")); t.emitting = false; _gTrail.Add(t); } break;
                case 3: Body("sf_dolphin", 1.7f, "#5B8FC9"); Body("sf_dolphin", 1.35f, "#5B8FC9"); break;
                default: { Body("res_pus", 2.4f, "#FFFFFF"); _gArc = ShaderMat("Pofi/Trail", Color.white); _gArc.SetColor("_Color", new Color(1f, 1f, 1f, 0f)); Shape("Moonbow", _gRoot, Own(PusRain.Arc(6.5f, 0.42f)), _gArc, new Vector3(0f, -0.5f, 3f)); break; }
            }
        }

        private string DebugGuest(string arg) { if (_gRoot != null) Destroy(_gRoot.gameObject); BuildGuest(arg.Length > 6 ? arg[6] - '0' : -1); _aim = _light = new Vector2(_gAt.x, _gAt.z); _gHeld = 0.74f; return "konuk " + _gKind; }

        private void Body(string model, float size, string tone) { var t = Model(model, _gRoot, new Vector3(0f, -9f, 0f), size, 0f, false, Theme.Hex(tone), 1.4f); _gBody.Add(t); _gLook.Add(new Look(t)); }
        private void Glow(string hex, float power) { var g = GainFx.Glow(_gRoot, Theme.Hex(hex), power, false); g.localScale = Vector3.zero; _gBody.Add(g); }

        private void Guest(float dt, bool lit)
        {
            if (_gRoot == null) return; var t = Time.time; var calm = _real ? Color.white : new Color(0.72f, 0.78f, 1.08f);
            if (_gT < 0f)
            {
                _gGlint.localScale = Vector3.one * (1.1f + 0.35f * Mathf.Sin(t * 2.4f)) * (1f - _dawn); if (_gKind == 1) { _gBody[0].localPosition = new Vector3(0f, 0.05f * Mathf.Sin(t), 0f); _gLook[0].Set(calm); } if (_gKind == 4) { _gBody[0].localPosition = new Vector3(0f, 3.2f + 0.2f * Mathf.Sin(t), 0f); _gBody[0].localRotation = Quaternion.Euler(0f, 180f, 0f); _gLook[0].Set(calm); }
                _gHeld = Playing && lit && _dawn < 0.35f && _power > 0.6f ? _gHeld + dt : Mathf.Max(0f, _gHeld - dt); if (_gHeld < 0.75f) return;
                _gT = 0f; Audio.Sfx.Play(Audio.SfxKind.Sparkle); Audio.Haptics.Medium(); Say.Say(T("beam.guest." + _gKind), 3f);
            }
            _gT += dt; var warm = _real ? Color.white : new Color(1.2f, 1.08f, 0.86f); _gGlint.localScale = Vector3.one * Mathf.Max(0f, 1.4f - _gT * 1.5f); foreach (var l in _gLook) l.Set(Color.Lerp(warm, calm, Mathf.Clamp01((_gT - 5f) / 3f))); if (!_gShot && _gT > (_gKind == 0 ? 1.0f : 2.1f)) { _gShot = true; Photo(); }
            switch (_gKind)
            {
                case 0:      // balina: iki kez sıçrar, soluğu ışıl ışıl
                {
                    var k = _gT / 2.6f; var j = Mathf.Floor(k); var f = k - j; var b = _gBody[0]; if (j < 2f) { b.localPosition = new Vector3(Mathf.Lerp(-4f, 4f, f) * (j > 0f ? -1f : 1f), Mathf.Sin(f * Mathf.PI) * 5.2f - 1.6f, 0f); b.localRotation = Quaternion.Euler(Mathf.Lerp(-48f, 52f, f), (j > 0f ? 270f : 90f) + 180f, 0f); if (_gStep < j * 2f + 1f && f > 0.12f) { _gStep = (int)j * 2 + 1; Audio.Sfx.Note((int)j * 2, true); Puff.Splash(_gRoot.TransformPoint(new Vector3(b.localPosition.x, 0.1f, 0f)), 2.2f); } if (_gStep < j * 2f + 2f && f > 0.86f) { _gStep = (int)j * 2 + 2; Audio.Sfx.Play(Audio.SfxKind.Splash); Puff.Splash(_gRoot.TransformPoint(new Vector3(b.localPosition.x, 0.1f, 0f)), 2.8f); } } else b.localPosition = new Vector3(0f, -9f, 0f);
                    for (var i = 1; i < _gBody.Count; i++) { var q = Mathf.Repeat(_gT * 0.5f + i / 9f, 1f); var on = _gT < 7f ? 1f : 0f; _gBody[i].localPosition = new Vector3(Mathf.Sin(i * 2.3f) * q * 3f, 0.4f + Mathf.Sin(q * Mathf.PI) * 3.4f, Mathf.Cos(i * 1.9f) * q * 1.6f); _gBody[i].localScale = Vector3.one * 0.9f * Mathf.Sin(q * Mathf.PI) * on; } break;
                }
                case 1:      // göğe yükselen fenerler
                    _gBody[0].localPosition = new Vector3(0f, 0.05f * Mathf.Sin(t), 0f); for (var i = 1; i < _gBody.Count; i++) { var q = _gT - i * 0.24f; if (q <= 0f) { _gBody[i].localScale = Vector3.zero; continue; } if (_gStep < i) { _gStep = i; if (i % 3 == 1) Audio.Sfx.Note((i / 3) % 6, false); } _gBody[i].localPosition = new Vector3(Mathf.Sin(i * 2.4f + q * 0.35f) * (0.6f + q * 0.42f), 0.8f + q * (0.95f + 0.05f * (i % 5)), Mathf.Cos(i * 1.7f) * q * 0.3f); _gBody[i].localScale = Vector3.one * (1.05f + 0.12f * Mathf.Sin(t * 3f + i)) * Mathf.Clamp01(q * 2f) * Mathf.Clamp01((24f - q) / 5f); } break;
                case 2:      // yıldız yağmuru
                    for (var i = 0; i < _gTrail.Count; i++) { var q = _gT - i * 0.42f; var tr = _gTrail[i]; if (q < 0f) continue; var sx = -_gAt.x + (i * 37 % 23 - 11) * 6.5f; var from = new Vector3(sx + 24f, 74f + (i * 29 % 11) * 3f, 170f); if (!tr.emitting && q < 0.2f) { tr.transform.localPosition = from; tr.Clear(); tr.emitting = true; if (i % 2 == 0) Audio.Sfx.Note(5 - i % 6, false); } tr.transform.localPosition = from + new Vector3(-46f, -30f, 0f) * Mathf.Min(q, 1.5f); if (q > 1.5f) tr.emitting = false; } break;
                case 3:      // ışıkla oynayan yunuslar
                    for (var i = 0; i < _gBody.Count; i++) { var k = (_gT - i * 0.35f) / 1.5f; var j = Mathf.Floor(k); var f = k - j; var b = _gBody[i]; if (k < 0f || j > 4f) { b.localPosition = new Vector3(0f, -9f, 0f); continue; } var s = j % 2f == 0f ? 1f : -1f; b.localPosition = new Vector3(Mathf.Lerp(-2.6f, 2.6f, f) * s, Mathf.Sin(f * Mathf.PI) * 3.1f - 0.7f, i * 1.6f); b.localRotation = Quaternion.Euler(Mathf.Lerp(-58f, 58f, f), 180f + 90f * s, 0f); if (i == 0 && _gStep < (int)j + 1 && f > 0.8f) { _gStep = (int)j + 1; Audio.Sfx.Play(Audio.SfxKind.Splash); Puff.Splash(_gRoot.TransformPoint(new Vector3(b.localPosition.x, 0.1f, 0f)), 1.3f); } } break;
                default:      // Pus ay ışığında gökkuşağı açar
                    _gBody[0].localPosition = new Vector3(0f, 3.2f + 0.2f * Mathf.Sin(t) + 0.7f * Mathf.Abs(Mathf.Sin(_gT * 3f)) * Mathf.Clamp01(3f - _gT), 0f); _gBody[0].localRotation = Quaternion.Euler(0f, 180f + 20f * Mathf.Sin(_gT * 2f), 0f); _gArc.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(_gT * 0.6f) * 0.8f)); if (_gStep < 6 && _gT > _gStep * 0.22f) Audio.Sfx.Note(_gStep++, false); break;
            }
        }
    }
}
