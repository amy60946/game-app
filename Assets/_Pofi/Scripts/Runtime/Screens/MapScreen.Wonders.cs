using Pofi.Logic.App;
using Pofi.UI;
using Pofi.World;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Adanın kendi harikaları (23 Aralık 2026, kullanıcı: "sahil, tapınak… vay dedirtecek ayrıntılar; düzen sekteye uğramasın"): kumsaldaki kova (Kumsal Ustası oyunu),
    /// tapınak avlusunda yaprak dansı, 9. bölümden sonra Pus'un gezici yağmuru. Hiçbiri görev değildir; rehber ve hikâye sürerken araya girmez.
    /// </summary>
    public sealed partial class MapScreen
    {
        private TempleGarden _temple; private const float SandReach = 3.4f; private Vector2? _sandAt; private LeafDance _leaves; private PusRain _rain;

        private void BuildWonders()
        {
            Toast.Cheered -= OnCheered; Toast.Cheered += OnCheered;
            var ok = _world.Walker != null ? _world.Walker.transform : null; var w = _terrain.NearestWalkable(-8f, -46f, 10f);
            if (_terrain.Baked != null)
            {
                _sandAt = new Vector2(w.x, w.z); var root = new GameObject("sand_spot").transform; root.SetParent(_world.transform, false); root.localPosition = new Vector3(w.x, _terrain.Height(w.x, w.z) - 0.04f, w.z); root.localRotation = Quaternion.Euler(0f, 150f, 0f);
                RealAssets.ItemFootprint("decor_sandcastle", root, 1.7f); var star = RealAssets.EnvScaled("p_starfish", root, 0.9f); if (star != null) star.localPosition = new Vector3(1.25f, 0.02f, -0.5f); _world.Plants?.KeepClear(w.x, w.z, 2.2f);
            }
            if (_terrain.Temple.HasValue) { var tm = _terrain.Temple.Value; _temple = TempleGarden.Build(_world.transform, new Vector3(tm.X, tm.Y, tm.Z)); }
            Delights.Create(_world, () => _overview || _cine || StoryPlayer.Playing);
            if (ok == null) return; _leaves = LeafDance.Create(_world, ok, App.State.Counters.Total("leaves_danced") + Day, () => _overview || _cine || StoryPlayer.Playing, OnLeafShape); if (_leaves != null) _leaves.First = () => { if (App.State.Counters.Total("leaves_danced") == 0) _toast.Say(T("leaves.pile")); };
            if (RainToday && _pus != null) { var at = PusRain.Today(_terrain, Day); _rain = PusRain.Create(_world, _pus.transform, ok, at, OnPusRained); }
        }

        /// <summary>Sevinçli haber gelince Okti adada da sevinir, çevresinde yapraklar döner (yürürken yalnız yapraklar).</summary>
        private void OnCheered(bool big)
        {
            if (this == null || _world == null || _world.Walker == null || _overview || _cine || StoryPlayer.Playing || !gameObject.activeInHierarchy) return;
            Whirl.Play(_world.Walker.transform, 1.6f, big ? Whirl.Petals : Whirl.Leaves, big ? 80 : 48);
            if (!_world.Walker.Moving) _world.Walker.Cheer();
        }

        /// <summary>Fener yanınca Pus sis olmaktan çıkar: her gün adanın başka bir köşesini sular.</summary>
        private bool RainToday => _terrain.Baked != null && App.State.Story.Seen.Contains("ch9_close");

        private void OnLeafShape(int shape)
        {
            App.RecordActivity("leaves_danced"); App.Save(); _toast.Say(T("leaves.shape." + shape % LeafDance.Shapes)); if (_world.Walker != null && !_world.Walker.Moving) _world.Walker.Cheer(); TriggerStory();
        }

        private void OnPusRained()
        {
            _pus?.React(); if (_world.Walker != null && !_world.Walker.Moving) _world.Walker.Cheer(); if (App.State.Counters.Day == Day && App.State.Counters.TodayCount("pus_rained") > 0) return; App.RecordActivity("pus_rained"); App.Save(); _toast.Say(T("pus.rained")); TriggerStory();
        }

        /// <summary>Eylem düğmesi: kumsaldaki kovanın yanında "Kumda oyna".</summary>
        private bool SandAction(Vector2 p, out System.Action act)
        {
            act = null; if (!_sandAt.HasValue || Vector2.Distance(p, _sandAt.Value) > SandReach || App.Level < 4 && Guide.Active(App.State, App.Level)) return false; act = () => App.OpenMiniGame("sand"); return true;
        }

        /// <summary>Eylem düğmesi: tapınak avlusundaki çan. Çalınca ses halkaları yayılır, çiçek yaprakları Okti'yi sarar.</summary>
        private bool BellAction(Vector2 p, out System.Action act)
        {
            act = null; if (_temple == null) return false; var b = _world.Local(_temple.BellAt); if (Vector2.Distance(p, b) > TempleGarden.BellReach) return false;
            act = () => { _world.Walker.Face(b.x, b.y); if (!_temple.Ring(_world.Walker.transform)) return; App.RecordActivity("bell_rung"); if (App.State.Counters.Total("bell_rung") == 1) _toast.Say(T("bell.first")); }; return true;
        }

        public string DebugWonder(string arg)
        {
            var w = _world.Walker; if (w == null) return "yürüyen yok"; arg = arg ?? "";
            if (arg.StartsWith("sand") && _sandAt.HasValue) { var p = _terrain.NearestWalkable(_sandAt.Value.x, _sandAt.Value.y + 2.6f, 3f); w.Teleport(p.x, p.z, 180f); return "kova"; }
            if (arg.StartsWith("leaves") && _leaves != null) { var p = _terrain.NearestWalkable(_leaves.Centre.x, _leaves.Centre.y, 3f); w.Teleport(p.x, p.z, 0f); _leaves.DebugAll(arg.Length > 7 ? arg[7] - '0' : -1); return "yapraklar"; }
            if (arg.StartsWith("bell") && _temple != null) { var b = _world.Local(_temple.BellAt); var p = _terrain.NearestWalkable(b.x, b.y - 1.9f, 3f); w.Teleport(p.x, p.z, 0f); if (arg == "bell ring") _temple.Ring(w.transform); return $"çan {b}"; }
            if (arg.StartsWith("rain")) { var at = PusRain.Today(_terrain, Day); if (_rain == null && _pus != null) { _pus.transform.localPosition = new Vector3(at.x, _terrain.Height(at.x, at.y) + 3.1f, at.y); _rain = PusRain.Create(_world, _pus.transform, w.transform, at, OnPusRained); } var p = _terrain.NearestWalkable(at.x, at.y, 2f); w.Teleport(p.x, p.z, 20f); return $"yağmur {at}"; }
            return $"kova {_sandAt} avlu {_leaves?.Centre} yaprak {_leaves?.Collected} yağmur {_rain != null}";
        }

        private void RebindWonders() { var ok = _world.Walker != null ? _world.Walker.transform : null; if (ok == null) return; if (_leaves != null) _leaves.Bind(ok); if (_rain != null) _rain.Bind(ok); }
    }
}
