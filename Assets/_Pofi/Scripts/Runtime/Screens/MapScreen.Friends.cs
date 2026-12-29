using System.Collections;
using Pofi.Core;
using Pofi.Logic.App;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Yeni arkadaşın adaya gelişi (24 Aralık 2026, kullanıcı; <see cref="FriendArrivals"/>): onaylanan maceralar sayıyı doldurunca, adada
    /// sakin bir anda arkadaş koşarak gelir, el sallar ve kendini tanıtır. "Onunla gez" hemen onunla sürdürür, "Daha sonra" bugünkü
    /// arkadaşla kalır; ikisinde de seçim ekranında açık kalır. Karşılama bir kez oynar, kaçırılırsa sonraki sakin anda gelir.
    /// </summary>
    public sealed partial class MapScreen
    {
        private float _friendT = 3f, _friendWait;
        private Transform _friendGuest;   // sahnedeki konuk; ekran sahne ortasında kapanırsa malzemeleri OnDisable bırakır

        private void UpdateFriendArrival(float dt)
        {
            if ((_friendT -= dt) > 0f) return;
            _friendT = 0.5f;
            if (!_built || App.State == null) return;
            var id = FriendArrivals.ToGreet(App.State);
            if (id == null) { _friendWait = 0f; return; }
            var w = _world != null ? _world.Walker : null;
            if (w == null || w.Gliding || w.Swimming || w.Under || w.Performing || w.Hop.Air || w.Moving || w.Steering) { _friendWait = 0f; return; }
            if (_tray != null || _cine || _overview || _tunnel || Root.Find("Modal") != null || _storyBusy || _play != null || _giftOpen || _pushCardOpen || StoryPlayer.Playing
                || LevelUpCelebration.Showing || GrowUpCard.Showing || ChestMoment.AnyMoment || DayPathStrip.Showing) { _friendWait = 0f; return; }
            _friendWait += 0.5f;
            if (_friendWait < (_coach != null ? 12f : 1.5f)) return;   // ipucu açıkken çocuğa önce onu yapacak süre
            PlayFriendArrival(id);
        }

        /// <summary>Karşılama sahnesini başlatır (ayıklama da buradan: <c>PofiDebug friend arrive</c>).</summary>
        public bool PlayFriendArrival(string id)
        {
            var def = App.Data.Pet(id);
            if (def == null) { FriendArrivals.MarkGreeted(App.State, id); App.Save(); return false; }
            if (!_built || _cine || _world == null || _world.Walker == null || !gameObject.activeInHierarchy) return false;
            _friendWait = 0f;
            StartCoroutine(SafeScene(_ => FriendArrival(def), () => { FriendArrivals.MarkGreeted(App.State, id); App.Save(); }));      // sahne hata verirse arkadaş yine geldi sayılır, aynı sahne durmadan yeniden denenmez
            return true;
        }

        private IEnumerator FriendArrival(Logic.Data.PetSpeciesDef def)
        {
            _cine = true;
            if (_hudGroup != null) _hudGroup.blocksRaycasts = false;
            HideCare();
            var w = _world.Walker; w.Steer(Vector2.zero); w.Stop();
            var bars = new[] { Bar(true), Bar(false) };
            var hgt = PetModels.RealHeight * PetModels.StageScale(App.Growth);
            var gap = Mathf.Max(1.3f, hgt * 0.85f); var far = Mathf.Max(5f, hgt * 3f);
            FriendStage(w.Position, gap, far, out var fwd, out var side);
            var run = Mathf.Max(0f, FriendReach(w.Position, side, gap) - gap);
            var stand = w.Position + side * gap; var from = stand + side * run;
            var mid = (_world.World(w.Position.x, w.Position.y) + _world.World(stand.x, stand.y)) * 0.5f;
            _cinePos = mid - new Vector3(fwd.x, 0f, fwd.y) * far + Vector3.up * (hgt * 0.95f);
            _cineLook = mid + Vector3.up * (hgt * 0.42f);
            var cam = _world.Local(_cinePos);
            _cinePos.y = Mathf.Max(_cinePos.y, _world.World(cam.x, cam.y).y + 1.1f);   // yamaçta kamera toprağa girmez

            var guest = new GameObject("FriendGuest").transform; guest.SetParent(_world.transform, false); _friendGuest = guest;
            var pet = PetModels.Build(def, guest, App.Growth);
            CosmeticModels.Apply(pet, def, null, App.Growth);
            guest.localScale = Vector3.one * PetModels.StageScale(App.Growth);
            Put(guest, from, stand - from + side * -0.01f);
            w.Face(from.x, from.y);
            if (_mavi != null) _mavi.KeepTo(-side, Mathf.Atan2(cam.x - w.Position.x, cam.y - w.Position.y) * Mathf.Rad2Deg);   // Mavi öbür yana geçer, gelenin arkasında kalmaz
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                if (_hudGroup != null) _hudGroup.alpha = 1f - t;
                foreach (var b in bars) b.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 96f, t));
                yield return null;
            }
            if (_hudGroup != null) _hudGroup.alpha = 0f;
            Audio.Sfx.Play(Audio.SfxKind.Chime);
            Audio.Voice.Say(T("friend.why"), true);

            if (run > 0.4f)
            {
                RealAssets.Play(pet, "run", false);
                var len = run / 3.4f;
                for (var t = 0f; t < 1f; t += Time.deltaTime / len) { Put(guest, Vector2.Lerp(from, stand, t), stand - from); yield return null; }
            }
            // kameraya döner, el sallar; yanındaki de sevinir
            var turn = guest.localRotation; var face = Quaternion.Euler(0f, Mathf.Atan2(cam.x - stand.x, cam.y - stand.y) * Mathf.Rad2Deg + 180f, 0f);
            RealAssets.Play(pet, "wave");
            w.Face(cam.x, cam.y);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { Put(guest, stand, Vector2.zero); guest.localRotation = Quaternion.Slerp(turn, face, t); yield return null; }
            guest.localRotation = face;
            if (!w.Show("happy")) w.Cheer();   // dans döndürüyor: yüzü çocuğa dönük kalsın
            Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium();

            FriendArrivals.MarkGreeted(App.State, def.Id); App.Save();   // karşılandı: kart kapanmadan çıkılsa da yeniden oynamaz
            var pick = 0;
            var card = FriendCard(def, n => pick = n);
            var said = false;
            for (var beat = 0f; pick == 0; beat += Time.deltaTime)
            {
                if (!said && !Audio.Voice.Speaking) { said = true; Audio.Voice.Say(def.Feature); }   // anlatıcı bitince arkadaş kendini tanıtır
                if (beat > 5f) { beat = 0f; RealAssets.Play(pet, Random.value < 0.5f ? "happy" : "wave"); }
                yield return null;
            }
            Audio.Voice.Stop();
            Destroy(card.gameObject);
            if (pick == 1 && App.State.PetId != def.Id)
            {
                PetChange.Choose(App.State, def.Id, App.Data, App.Starter); FriendArrivals.Sync(App.State, App.Data); App.Save();
                PetModels.Release(guest); _friendGuest = null;
                _cine = false;
                App.Open(AppPage.Map);   // ada yeni arkadaşla, kaldığı yerden kurulur
                yield break;
            }
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                foreach (var b in bars) b.sizeDelta = new Vector2(0f, Mathf.Lerp(96f, 0f, t));
                if (_hudGroup != null) _hudGroup.alpha = t;
                guest.localScale = Vector3.one * (PetModels.StageScale(App.Growth) * (1f - t));
                yield return null;
            }
            PetModels.Release(guest); Destroy(guest.gameObject); _friendGuest = null;
            foreach (var b in bars) Destroy(b.gameObject);
            if (_hudGroup != null) { _hudGroup.alpha = 1f; _hudGroup.blocksRaycasts = true; }
            _cine = false;
            if (_mavi != null) _mavi.GuestLeft();
        }

        /// <summary>
        /// Karşılamanın kadrajı: kameranın bakış yönü ve arkadaşın geleceği yan. Önünde direk, tünek, yapı ya da Mavi olmayan, bugünkü bakışa en
        /// yakın yön seçilir; gelen, yürünebilir yeri uzun olan yandan koşar.
        /// </summary>
        private void FriendStage(Vector2 at, float gap, float far, out Vector2 fwd, out Vector2 side)
        {
            fwd = Vector2.up; side = Vector2.right;
            var posts = Posts(at, far + gap + 2f, 0.5f); var h0 = _terrain.Height(at.x, at.y); var best = float.NegativeInfinity;
            for (var k = -8; k <= 8; k++)
            {
                var a = (_camYaw + k * 15f) * Mathf.Deg2Rad; var f = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                for (var sg = -1f; sg < 2f; sg += 2f)
                {
                    var s = new Vector2(f.y, -f.x) * sg; var stand = at + s * gap; var mid = at + s * gap * 0.5f;
                    var score = -Mathf.Abs(k) * 0.5f + Mathf.Min(FriendReach(at, s, gap), 5f) * 0.6f - Mathf.Abs(_terrain.Height(stand.x, stand.y) - h0) * 4f;
                    if (!_world.Walker.CanStand(stand.x, stand.y) || !Dry(stand)) score -= 12f;
                    for (var z = 1f; z <= far + 0.5f; z += 1f)
                    {
                        var q = mid - f * z;
                        if (_terrain.Height(q.x, q.y) - h0 > 0.7f) score -= 3f;
                        if (!_terrain.Walkable(q.x, q.y) && !_terrain.Swimmable(q.x, q.y)) score -= 2f;
                    }
                    foreach (var q in posts) if (InFront(q - mid, f, gap, far)) score -= 7f;
                    if (_mavi != null) { if (InFront(_world.Local(_mavi.transform.position) - mid, f, gap, far)) score -= 4f; }
                    if (score <= best) continue;
                    best = score; fwd = f; side = s;
                }
            }
        }

        private static bool InFront(Vector2 r, Vector2 fwd, float gap, float far)
        {
            var z = -Vector2.Dot(r, fwd); var x = Mathf.Abs(r.x * fwd.y - r.y * fwd.x);
            return z > -0.2f && z < far + 0.5f && x < gap * 0.5f + 0.8f;
        }

        /// <summary>Bu yönde kesintisiz yürünebilen uzaklık (en çok 5,5 m).</summary>
        private float FriendReach(Vector2 at, Vector2 dir, float gap)
        {
            var d = 0f;
            while (d < 5.5f) { var p = at + dir * (d + 0.4f); if (!_world.Walker.CanStand(p.x, p.y)) break; d += 0.4f; }
            return Mathf.Max(d, 0f);
        }

        private void Put(Transform t, Vector2 at, Vector2 dir)
        {
            t.localPosition = new Vector3(at.x, _world.Terrain.Height(at.x, at.y), at.y);
            if (dir.sqrMagnitude > 1e-6f) t.localRotation = Quaternion.Euler(0f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 180f, 0f);   // modelin önü -Z (PetWalker ile aynı)
        }

        /// <summary>Altta kâğıt: arkadaşın kendi sözü (sesli) ve iki düğme; üstte adıyla kurdele.</summary>
        private RectTransform FriendCard(Logic.Data.PetSpeciesDef def, System.Action<int> pick)
        {
            var root = Ui.Fill(Root, "FriendArrival");
            root.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            var veil = root.gameObject.AddComponent<Image>(); veil.color = Color.clear;   // dokunmayı tutar
            var page = Ui.FitLayer(root, "Page", 1920f);
            Candy.Ribbon(page, FriendText("friend.arrived", def.Name), new Vector2(0.5f, 1f), new Vector2(0f, -92f), 130f, 54);
            var sheet = Ui.Rect(page, "Sheet", new Vector2(0.5f, 0f), new Vector2(1180f, 214f), new Vector2(0f, 292f));
            Page.Sheet(sheet);
            var why = Ui.Label(sheet, T("friend.why"), 30, Page.InkSoft, new Vector2(0.5f, 0.78f), new Vector2(1060f, 44f), FontStyle.Bold); why.raycastTarget = false;
            var line = Ui.Label(sheet, def.Feature, 38, Page.Ink, new Vector2(0.5f, 0.38f), new Vector2(930f, 104f), FontStyle.Bold); line.raycastTarget = false;
            line.resizeTextForBestFit = true; line.resizeTextMinSize = 26; line.resizeTextMaxSize = 38; line.lineSpacing = 0.94f;
            VoiceButton.Attach(sheet, new Vector2(-62f, -92f)).SetText(def.Feature);   // yazının dışında, kâğıdın sağında
            Candy.Pill(page, Candy.Orange, T("friend.later"), new Vector2(0.5f, 0f), new Vector2(400f, 120f), new Vector2(-270f, 104f), () => pick(2), null, 44);
            Candy.Pill(page, Candy.Green, T("friend.go"), new Vector2(0.5f, 0f), new Vector2(480f, 132f), new Vector2(210f, 104f), () => pick(1), null, 52);
            sheet.gameObject.AddComponent<PopIn>();
            return root;
        }

        /// <summary>Metindeki {0} arkadaşın adı. Ad sonradan konur: "Okti" geçen metin çocuğun bugünkü arkadaşının adına çevrilir.</summary>
        private string FriendText(string key, string name) => T(key).Replace("{0}", name);
    }
}
