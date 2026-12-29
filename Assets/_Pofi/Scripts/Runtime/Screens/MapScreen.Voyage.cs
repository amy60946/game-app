using System;
using System.Collections;
using System.Linq;
using Pofi.Logic.Economy;
using Pofi.Logic.Story;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Keşif teknesi adada (22 Aralık 2026): kumsalda bağlı küçük yelkenli. Dokununca kart: atıştırmalık koy, yer seç, tekne açılır; iki saat
    /// sonra kıyıda bir hatırayla bekler (Merak Dolabı, Defter). Bildirim, geri sayım ve seri yok. Kurallar: Logic.Story.Voyage.
    /// </summary>
    public sealed partial class MapScreen
    {
        private Transform _boat, _boatGlow;
        private Vector3 _boatHome, _boatSea;
        private bool _boatMoving;
        private float _boatCheck;
        private VoyageState Trip => App.State.Story.Voyage ?? (App.State.Story.Voyage = new VoyageState());

        private void BuildVoyage()
        {
            if (!Voyage.Open(App.Level, App.State.Counters.Total("hut_built") > 0) || App.Data.Story.Places.Count == 0) return;
            var home = _terrain.Regions.FirstOrDefault(r => r.Id == "region_home"); if (home == null) return;
            var s = VoyageSpot.Find(_terrain, home.X, home.Z); if (!s.HasValue) return;
            var v = s.Value; var dir = new Vector3(v.Dx, 0f, v.Dz);
            var root = new GameObject("voyage").transform; root.SetParent(_world.transform, false);
            root.localPosition = new Vector3(v.X, _terrain.Height(v.X, v.Z), v.Z);
            // kazık ve ip: teknenin yeri uzaktan da belli
            var side = new Vector3(-dir.z, 0f, dir.x);
            Craft.Put(root, "mooring_post", c =>
            {
                var rope = new Vector3[22];      // kazıktan kuma sarkan ip ucu: önce düşer, sonra kumda kıvrılır
                for (var k = 0; k < rope.Length; k++) { var u = k / 21f; var on = Mathf.Clamp01((u - 0.45f) / 0.55f); rope[k] = new Vector3(0.13f + 0.09f * Mathf.Sin(u * 2.4f) + 0.34f * on * on, Mathf.Max(0.02f, 0.62f * Mathf.Pow(Mathf.Max(0f, 1f - u * 1.7f), 0.8f)), 0.13f * Mathf.Sin(on * 5f)); }
                c.With("#9A6B42", Craft.Wood).Lathe(new[] { new Vector2(0.001f, -0.5f), new Vector2(0.125f, -0.5f), new Vector2(0.120f, 0.2f), new Vector2(0.108f, 0.86f), new Vector2(0.092f, 0.93f), new Vector2(0.001f, 0.94f) }, 18);
                for (var k = 0; k < 4; k++) c.With(k % 2 == 0 ? "#D9BE8A" : "#CDB07A", Craft.Weave).Push(Vector3.up * (0.60f + 0.045f * k), Quaternion.Euler(90f, 0f, 0f)).Ring(0.122f, 0.026f, 24, 7).Pop();
                c.With("#C9483C", Craft.Paint).Lathe(new[] { new Vector2(0.122f, 0.84f), new Vector2(0.124f, 0.93f), new Vector2(0.098f, 1.0f), new Vector2(0.05f, 1.035f), new Vector2(0.001f, 1.045f) }, 18);
                c.With("#D9BE8A", Craft.Weave).Tube(rope, k => 0.022f, 7);
            }).localPosition = dir * 1.2f + side * 1.1f;
            _boatHome = dir * v.Out; _boatSea = dir;
            // su kesimine kadar suda, dalgayla kalkıp iner, çevresinde köpük (28 Aralık 2026: gövdenin tamamı suyun üstünde, havada duruyordu)
            _boat = new GameObject("boat").transform; _boat.SetParent(root, false);
            var boat = RealAssets.EnvScaled("fn_boat_b", HullFoam.Float(_boat, new Vector2(1.19f, 0.44f)), 1.05f);
            if (boat == null) { Destroy(root.gameObject); _boat = null; return; }   // model yoksa dokunulacak bir şey de kalmasın
            boat.localPosition += Vector3.down * 0.38f; var bob = boat.gameObject.AddComponent<SwimBob>(); bob.Yaw = 2f; bob.Roll = 4f; bob.Rise = 0.04f; bob.Rate = 1.5f;
            var col = root.gameObject.AddComponent<SphereCollider>(); col.radius = 2.1f; col.center = dir * v.Out + Vector3.up * 1.2f;
            _boatGlow = GainFx.Glow(root, Theme.Hex("#FFE27A"), 0.8f, false); _boatGlow.localPosition = _boatHome + Vector3.up * 1.6f; _boatGlow.localScale = Vector3.zero;
            PlaceBoat();
        }

        private float SeaLocalY => Logic.Island.IslandTerrain.SeaLevel - _boat.parent.localPosition.y;

        private void PlaceBoat()
        {
            if (_boat == null || _boatMoving) return;
            _boat.gameObject.SetActive(!Voyage.Away(Trip) || Voyage.Back(Trip, DateTime.UtcNow));
        }

        private void UpdateVoyage()
        {
            if (_boat == null) return;
            if (!_boatMoving && _boat.gameObject.activeSelf)
            {
                _boat.localRotation = Quaternion.LookRotation(_boatSea) * Quaternion.Euler(0f, 62f, 0f); _boat.localPosition = _boatHome + Vector3.up * SeaLocalY;
            }
            _boatCheck -= Time.deltaTime; if (_boatCheck > 0f) return; _boatCheck = 1f;
            var back = Voyage.Back(Trip, DateTime.UtcNow);
            PlaceBoat();
            _boatGlow.localScale = Vector3.one * (back ? 3.4f : 0f);
            // haberi bir kez Mavi verir; olmazsa (Mavi meşgul, sahne var) sonraki sakin anda yeniden denenir
            if (back && !Trip.Told && Logic.App.Guide.Current(App.State, App.Level) == null && MaviNews(T("voyage.back_news"), VoyageCard)) { Trip.Told = true; App.Save(); }
        }

        private void TapVoyage(GameObject go) { var p = _world.Local(go.transform.position); GoTo(p.x, p.y, VoyageCard); }

        private const float BoatReach = 4.4f;
        private Renderer[] _boatRends;

        /// <summary>
        /// Eylem düğmesi: teknenin yanında "Tekne" (26 Aralık 2026, Oguz: "tekneye bir şey yapılamıyor, tıklanmıyor"). Yalnız dokunmayla açılıyordu:
        /// kıyıda duran arkadaşın gövdesi teknenin tam önüne geldiği için dokunuş hep arkadaşa gidiyordu.
        /// </summary>
        private bool VoyageAction(Vector2 p, out Action act)
        {
            act = null;
            if (_boat == null || _boatMoving || !_boat.gameObject.activeSelf) return false;
            var shore = _boat.parent.localPosition; var at = shore + _boatHome;
            if (Vector2.Distance(p, new Vector2(shore.x, shore.z)) > BoatReach && Vector2.Distance(p, new Vector2(at.x, at.z)) > BoatReach) return false;
            act = () => { _world.Walker.Face(at.x, at.z); VoyageCard(); };
            return true;
        }

        /// <summary>Dokunulan nokta teknenin ekrandaki yerinde mi (küçük pay ile)? Arkadaşın kendisine dokunulduysa ya da önünde başka bir şey varsa hayır.</summary>
        private bool OnBoat(Vector2 screen, Ray ray)
        {
            if (_boat == null || _boatMoving || !_boat.gameObject.activeSelf) return false;
            if (_boatRends == null || _boatRends.Length == 0 || _boatRends[0] == null) _boatRends = _boat.GetComponentsInChildren<Renderer>();
            var cam = App.Stage.Camera; float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var r in _boatRends)
            {
                if (r == null || !r.enabled) continue;
                var b = r.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var q = cam.WorldToScreenPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (q.z <= 0f) continue;
                    x0 = Mathf.Min(x0, q.x); y0 = Mathf.Min(y0, q.y); x1 = Mathf.Max(x1, q.x); y1 = Mathf.Max(y1, q.y);
                }
            }
            if (x1 <= x0) return false;
            var pad = Screen.height * 0.03f;
            if (screen.x < x0 - pad || screen.x > x1 + pad || screen.y < y0 - pad || screen.y > y1 + pad) return false;
            var far = Vector3.Distance(cam.transform.position, _boat.position) - 3f;
            foreach (var h in Physics.RaycastAll(ray, 400f))
                if (h.collider.gameObject.name == "pet" && h.distance < far + 3f || h.collider.gameObject.name != "voyage" && h.distance < far) return false;
            return true;
        }

        private static string PlaceIcon(string id) =>
            id == "reef" ? "sea_turtle" : id == "forest" ? "cu_pinecone" : id == "ice" ? "cu_iceberg" : id == "volcano" ? "cu_volcano" : "cu_starmap";

        private void VoyageCard()
        {
            var now = DateTime.UtcNow; var book = App.Data.Story;
            if (Voyage.Back(Trip, now)) { CollectVoyage(); return; }
            if (Voyage.Away(Trip))
            {
                var place = book.Places.FirstOrDefault(p => p.Id == Trip.Place)?.Name ?? ""; var left = Voyage.MinutesLeft(Trip, now);
                _toast.Say(T(left > 60 ? "voyage.away_long" : left > 15 ? "voyage.away_mid" : "voyage.away_soon", place));
                return;
            }
            var root = Modal(760f, out var box); ModalTitle(box, T("voyage.title"));
            var foods = App.Data.Items.Where(i => i.Id.StartsWith("food_")).ToDictionary(i => i.Id, i => App.State.Inventory.CountOf(i.Id));
            var snack = Voyage.Snack(foods); var text = T(snack != null ? "voyage.pick" : "voyage.no_snack");
            var lab = Ui.Label(box, text, Th.Font(38), Th.Text, new Vector2(0.5f, 0.8f), new Vector2(800f, 110f), FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(35f, 0f));
            VoiceButton.Attach(lab.rectTransform, new Vector2(-867f, 0f)).SetText(text); Audio.Voice.Say(text);      // solda: sağ üst köşe kapatma çarpısının
            ModalClose(box, () => { Audio.Voice.StopIf(text); Destroy(root.gameObject); });
            var places = book.Places; var open = Voyage.Places(book, App.Level);
            for (var i = 0; i < places.Count; i++)
            {
                var pl = places[i]; var can = open.Contains(pl); var x = (i + 0.5f) / places.Count;
                var b = Candy.Round(box, can && snack != null ? Candy.White : new Color(0.8f, 0.8f, 0.82f), PlaceIcon(pl.Id), 150f, new Vector2(0.06f + x * 0.88f, 0.49f), Vector2.zero, () =>
                {
                    if (!can) { Toast.Post(App.Overlay.transform, Th, T("voyage.locked", pl.MinLevel)); return; }
                    if (snack == null) { Toast.Post(App.Overlay.transform, Th, T("voyage.no_snack")); return; }
                    if (Voyage.Finished(book, Trip, pl.Id, App.Level)) { Toast.Post(App.Overlay.transform, Th, T("voyage.full")); return; }
                    Audio.Voice.StopIf(text);
                    var it = App.Data.Item(snack);
                    if (it == null || !Voyage.Send(book, Trip, pl.Id, App.Level, DateTime.UtcNow, Environment.TickCount)) return;
                    App.State.Inventory.Remove(it, 1);
                    App.RecordActivity("voyage_sent"); App.Save();
                    Destroy(root.gameObject); StartCoroutine(SailAway(pl.Name));
                });
                var cap = Ui.Label(b.transform, (can ? pl.Name : T("voyage.level", pl.MinLevel)).Replace(' ', '\n'), Th.Font(26), Th.Text, new Vector2(0.5f, 0f), new Vector2(168f, 72f), FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0f, -44f));
                cap.lineSpacing = 0.82f; cap.resizeTextForBestFit = true; cap.resizeTextMinSize = 18; cap.resizeTextMaxSize = cap.fontSize;   // yan yana beş ad birbirine binmesin
                if (can) Ui.Label(b.transform, Voyage.FoundIn(book, Trip, pl.Id) + "/" + book.Curios.Count(c => c.Place == pl.Id), Th.Font(28), Th.SubtleText, new Vector2(0.5f, 0f), new Vector2(160f, 40f), FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0f, -98f));
            }
            if (snack != null)
            {
                Ui.IconImage(box, snack, new Vector2(0.34f, 0.12f), 92f);
                Ui.Label(box, T("voyage.snack", App.Data.Item(snack)?.Name ?? ""), Th.Font(32), Th.Text, new Vector2(0.62f, 0.12f), new Vector2(420f, 60f), FontStyle.Bold, TextAnchor.MiddleLeft);
            }
        }

        /// <summary>Tekne yelken açar: kıyıdan döner, hızlanır, ufka doğru küçülür.</summary>
        private IEnumerator SailAway(string place)
        {
            _boatMoving = true; Audio.Sfx.Play(Audio.SfxKind.Whoosh); _toast.Say(T("voyage.sent", place));
            if (_world.Walker != null) { var to = _boat.parent.localPosition + _boatHome + _boatSea * 10f; _world.Walker.Face(to.x, to.z); _world.Walker.Cheer(); }
            var from = _boat.localRotation;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 6f)
            {
                if (_boat == null) yield break;
                var turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 3.5f)); var go = t * t * 24f;
                _boat.localRotation = Quaternion.Slerp(from, Quaternion.LookRotation(_boatSea), turn);
                _boat.localPosition = _boatHome + _boatSea * go + Vector3.up * SeaLocalY;
                _boat.localScale = Vector3.one * Mathf.Lerp(1f, 0.15f, Mathf.InverseLerp(0.75f, 1f, t));
                yield return null;
            }
            _boat.gameObject.SetActive(false); _boat.localScale = Vector3.one; _boatMoving = false;
        }

        private void CollectVoyage()
        {
            var got = Voyage.Collect(App.Data.Story, Trip, DateTime.UtcNow); if (!got.HasValue) return;
            var c = got.Value.Curio;
            App.SaveTogether(() =>   // hatıra + XP tek kayıtta: pencere kapanmadan çıkılsa da kaybolmaz, iki kez verilmez
            {
                App.RecordActivity("voyage_done");
                if (Trip.Found.Count >= 10) App.State.Counters.SetMax("curio_10", 1);
                App.GrantXp(Voyage.Xp, XpSource.Achievement);
            });
            if (_boatGlow != null) _boatGlow.localScale = Vector3.zero;
            Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium();
            var root = Modal(820f, out var box, closeOutside: false); ModalTitle(box, T(got.Value.IsNew ? "voyage.new" : "voyage.again"));
            var rays = Ui.Rect(box, "Rays", new Vector2(0.5f, 0.62f), new Vector2(460f, 460f)); var ri = rays.gameObject.AddComponent<RawImage>(); ri.texture = LevelUpCelebration.RaysTex(); ri.color = new Color(1f, 0.85f, 0.4f, 0.55f); ri.raycastTarget = false;
            rays.gameObject.AddComponent<SpinPop>().Speed = 14f;
            var pic = Ui.IconImage(box, c.Id, new Vector2(0.5f, 0.62f), 270f); if (pic != null) pic.gameObject.AddComponent<SpinPop>().Pop = true;
            Ui.Label(box, c.Name, Th.Font(46), Th.Primary, new Vector2(0.5f, 0.38f), new Vector2(860f, 60f), FontStyle.Bold);
            var fact = Ui.Label(box, c.Fact, Th.Font(36), Th.Text, new Vector2(0.5f, 0.26f), new Vector2(820f, 110f));
            VoiceButton.Attach(fact.rectTransform, new Vector2(30f, 0f)).SetText(c.Fact); Audio.Voice.Say(c.Fact);
            StarSparkles.Around(App.Overlay.transform, new Vector2(0.5f, 0.6f), new Vector2(0.16f, 0.2f), 14, 3, 1.8f);
            Ui.Button(box, Th, T("voyage.keep"), new Vector2(0.5f, 0.1f), new Vector2(440f, 108f), () =>
            {
                Audio.Voice.StopIf(c.Fact); Destroy(root.gameObject);
                Toast.Post(App.Overlay.transform, Th, T("voyage.count", Trip.Found.Count, App.Data.Story.Curios.Count));
            }, true, default, 42, true, GoldKit.RibbonGreenBot);
        }

        /// <summary>Ayıklama: voyage | voyage back (tekneyi döndür) | voyage card | voyage tp.</summary>
        public string DebugVoyage(string arg)
        {
            if (_boat == null) return "tekne yok";
            if (arg == "back" && Voyage.Away(Trip)) { Trip.BackUtc = DateTime.UtcNow.Ticks; Trip.SentUtc = Math.Min(Trip.SentUtc, Trip.BackUtc); }
            if (arg == "card") VoyageCard();
            var p = _boat.parent.localPosition;
            if (arg == "tp" && _world.Walker != null) { var yaw = Mathf.Atan2(_boatSea.x, _boatSea.z) * Mathf.Rad2Deg; _world.Walker.Teleport(p.x, p.z, yaw); _camYaw = yaw; }
            return $"{p.x:0.0},{p.z:0.0} yolda={Voyage.Away(Trip)} yer={Trip.Place} bulunan={Trip.Found.Count}";
        }
    }

    /// <summary>Ödül görseli: dönen ışınlar ya da yaylanarak beliren simge (zaman ölçeğinden bağımsız).</summary>
    public sealed class SpinPop : MonoBehaviour
    {
        public float Speed; public bool Pop; private float _t;
        private void OnEnable() { if (Pop) transform.localScale = Vector3.zero; }
        private void Update()
        {
            _t += Time.unscaledDeltaTime; if (Speed != 0f) transform.localRotation = Quaternion.Euler(0f, 0f, _t * Speed);
            if (!Pop) return;
            var k = Mathf.Clamp01(_t / 0.55f); transform.localScale = Vector3.one * (k < 1f ? 1f + 1.7f * Mathf.Pow(k - 1f, 3f) + 0.7f * Mathf.Pow(k - 1f, 2f) : 1f + Mathf.Sin(_t * 2.4f) * 0.025f);
        }
    }
}
