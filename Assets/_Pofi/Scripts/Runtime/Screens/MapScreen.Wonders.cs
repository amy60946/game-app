using System.Linq;
using Pofi.Logic.App;
using Pofi.UI;
using Pofi.World;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Adanın kendi harikaları (23 Aralık 2026, kullanıcı: "sahil, tapınak… vay dedirtecek ayrıntılar; düzen sekteye uğramasın"): kumsaldaki kova (Kumsal Ustası oyunu),
    /// tapınak avlusunda yaprak dansı, hikâyenin sonunda Pus'un gezici yağmuru. Hiçbiri görev değildir; rehber ve hikâye sürerken araya girmez.
    /// </summary>
    public sealed partial class MapScreen
    {
        private TempleGarden _temple; private const float SandReach = 3.4f; private Vector2? _sandAt; private LeafDance _leaves; private PusRain _rain;

        /// <summary>Kum kalesinin önü: Seki kalenin içine değil karşısına gider.</summary>
        private Vector2 BesideSand() { var p = _terrain.NearestWalkable(_sandAt.Value.x, _sandAt.Value.y + 2.1f, 3f); return new Vector2(p.x, p.z); }

        private void BuildWonders()
        {
            Toast.Cheered -= OnCheered; Toast.Cheered += OnCheered;
            var ok = _world.Walker != null ? _world.Walker.transform : null; var w = _terrain.Baked != null ? _terrain.CastleSpot(-13f, -47.5f, 0.95f) : default;
            if (_terrain.Baked != null)
            {
                _sandAt = new Vector2(w.x, w.z); var root = new GameObject("sand_spot").transform; root.SetParent(_world.transform, false); root.localPosition = new Vector3(w.x, _terrain.Height(w.x, w.z) - 0.04f, w.z); root.localRotation = Quaternion.Euler(0f, 150f, 0f);
                RealAssets.ItemFootprint("decor_sandcastle", root, 1.7f); var star = RealAssets.EnvScaled("p_starfish", root, 0.9f); if (star != null) star.localPosition = new Vector3(1.25f, 0.02f, -0.5f); _world.Plants?.KeepClear(w.x, w.z, 2.2f);
            }
            if (_terrain.Temple.HasValue) { var tm = _terrain.Temple.Value; _temple = TempleGarden.Build(_world.transform, new Vector3(tm.X, tm.Y, tm.Z));
                // göz hizasındaki fenerler ve bayraklar Okti'nin önüne gelince solar (26 Aralık 2026: yaprak dansında arkadaşın önünü kapatıyordu)
                if (_world.GetComponent<World.CameraClear>() is { } clear) foreach (Transform c in _temple.GetComponentsInChildren<Transform>()) if (c.name.StartsWith("lantern") || c.name.StartsWith("banner")) clear.Add(c, 0f);
            }
            Delights.Create(_world, () => _overview || _cine || StoryPlayer.Playing);
            if (ok == null) return; _leaves = LeafDance.Create(_world, ok, App.State.Counters.Total("leaves_danced") + Day, () => _overview || _cine || StoryPlayer.Playing, OnLeafShape); if (_leaves != null) _leaves.First = () => { if (App.State.Counters.Total("leaves_danced") == 0) _toast.Say(T("leaves.pile")); };
            StartRain();
        }

        /// <summary>Sevinçli haber gelince Okti adada da sevinir, çevresinde yapraklar döner (yürürken yalnız yapraklar).</summary>
        private void OnCheered(bool big)
        {
            if (this == null || _world == null || _world.Walker == null || _overview || _cine || StoryPlayer.Playing || !gameObject.activeInHierarchy) return;
            Whirl.Play(_world.Walker.transform, 1.6f, big ? Whirl.Petals : Whirl.Leaves, big ? 80 : 48);
            if (!_world.Walker.Moving) _world.Walker.Cheer();
        }

        // ---- Pus hikâyeye göre (yeni hikâye, 23 Aralık 2026): koydan "koyun" olarak çıkar, fener yanınca kaçar, her gün başka yerde saklanır,
        // şenlikten sonra meydandadır, sonunda her gün adanın başka bir köşesini sular
        private Logic.Story.PusMood _pusMood; private Transform _pusProp; private int _pusDayBuilt; private float _pusTold = -1f;
        private static readonly string[] PusProps = { "p_rock", "p_stump_v6", "p_bush", "p_starfish" };
        private int PusDisguise { get { var n = App.State.Counters.Total("pus_found") - (PusFoundToday ? 1 : 0); return ((n % PusProps.Length) + PusProps.Length) % PusProps.Length; } }

        /// <summary>Pus'un yeri her gün değişen hâller: saklambaç ve yağmur.</summary>
        private static bool PusMoves(Logic.Story.PusMood m) => m == Logic.Story.PusMood.Hiding || m == Logic.Story.PusMood.Rain;
        private bool PusFoundToday => !Logic.Story.StoryDirector.NewDay(Day, App.State.Story.PusDay);

        private void UpdatePus()
        {
            if (_terrain == null || _world == null) return;
            var mood = Logic.Story.StoryDirector.Pus(App.State.Story); if (mood == _pusMood && (!PusMoves(mood) || _pusDayBuilt == Day)) return;
            if (_rain != null) { Destroy(_rain.gameObject); _rain = null; }   // yeni günün köşesi: yağmur da oraya taşınır
            _pusMood = mood; _pusDayBuilt = Day; if (_pus != null) { Destroy(_pus.gameObject); _pus = null; } if (_pusProp != null) { Destroy(_pusProp.gameObject); _pusProp = null; }
            if (mood == Logic.Story.PusMood.Absent) return;
            var hiding = mood == Logic.Story.PusMood.Hiding; var rain = mood == Logic.Story.PusMood.Rain && _terrain.Baked != null;
            var at = hiding || rain ? PusRain.Today(_terrain, Day) : new Vector2(_terrain.PlazaX + 7f, _terrain.PlazaZ + 5f);
            var y = _terrain.Height(at.x, at.y); var pet = _world.Walker != null ? _world.Walker.transform : null;
            _pus = Resident3D.Create(_world.transform, "pus", "res_pus", new Vector3(at.x, y + (rain ? 3.1f : hiding ? 0.25f : 1.6f), at.y), 1.6f, 200f, (x, z) => _terrain.Height(x, z), pet);
            if (!hiding) return;
            _pusTold = 25f; _pusProp = new GameObject("pus_kilik").transform; _pusProp.SetParent(_world.transform, false);
            _pusProp.localPosition = new Vector3(at.x + 1.5f, _terrain.Height(at.x + 1.5f, at.y - 0.6f), at.y - 0.6f); RealAssets.EnvScaled(PusProps[PusDisguise], _pusProp, 1f); _world.Plants?.KeepClear(at.x, at.y, 2.4f);
        }

        /// <summary>Saklambaç: Okti Pus'un yanına gelince (ya da ona dokununca) bulunur. Günde bir; süre, kaçırma ve geri sayım yok.</summary>
        private bool SeekPus(bool tapped)
        {
            if (_pusMood != Logic.Story.PusMood.Hiding || _pus == null || _world.Walker == null) return false;
            var at = new Vector2(_pus.transform.localPosition.x, _pus.transform.localPosition.z);
            if (PusFoundToday) { if (tapped) _toast.Say(T("pus.hide." + PusDisguise), 4f, "pus"); return tapped; }
            if (Vector2.Distance(_world.Walker.Position, at) > 3.2f) { if (tapped) GoTo(at.x, at.y, null); return tapped; }
            App.SaveTogether(() => { App.State.Story.PusDay = Day; App.RecordActivity("pus_found"); });
            _pus.React(); if (!_world.Walker.Moving) _world.Walker.Cheer();
            var total = App.State.Counters.Total("pus_found"); if (total != 1 && total != 3) _toast.Say(T("pus.hide." + PusDisguise), 4.5f, "pus");   // 1. ve 3. buluşun kendi sahnesi var
            TriggerStory(); return true;
        }

        /// <summary>Bugün henüz bulunmadıysa Mavi nereye bakılacağını söyler (adaya her gelişte bir kez, sakin anda).</summary>
        private void UpdatePusSeek(float dt)
        {
            if (_pusDayBuilt != Day && PusMoves(_pusMood)) { if (!_storyBusy) { UpdatePus(); StartRain(); } return; }   // gece yarısı: yeni yer, yeni kılık
            if (_pusMood != Logic.Story.PusMood.Hiding || _pus == null) return;
            SeekPus(false); if (_pusTold < 0f || PusFoundToday || _storyBusy || (_pusTold -= dt) > 0f) return;
            _pusTold = -1f;      // bir kez: süre tam sıfıra inince ikinci kez söylüyordu
            var p = _pus.transform.localPosition; var near = _views.OrderBy(v => (v.Region.X - p.x) * (v.Region.X - p.x) + (v.Region.Z - p.z) * (v.Region.Z - p.z)).FirstOrDefault();
            if (near != null) MaviNews(T("pus.seek", near.Region.Name), () => { });
        }

        private void StartRain()
        {
            if (_rain != null || !RainToday || _pus == null || _world.Walker == null) return;
            _rain = PusRain.Create(_world, _pus.transform, _world.Walker.transform, PusRain.Today(_terrain, Day), OnPusRained);
        }

        /// <summary>Hikâyenin sonunda Pus adanın yağmur bulutudur: her gün başka bir köşeyi sular.</summary>
        private bool RainToday => _terrain.Baked != null && Logic.Story.StoryDirector.Pus(App.State.Story) == Logic.Story.PusMood.Rain;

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
