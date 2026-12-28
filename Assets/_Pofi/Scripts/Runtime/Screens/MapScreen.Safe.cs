using System;
using System.Collections;
using Pofi.Logic.App;
using Pofi.Logic.Story;
using Pofi.UI;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Ada sahnelerinin emniyeti (28 Aralık 2026): sis kalkışı, büyüme, gelen arkadaş, hikâye filmi. Sahne yarıda hata verirse ada dokunuşa
    /// kapalı kalmaz: bantlar ve perde kalkar, kamera döner, sahnenin sonucu (açılan yer, sıradaki adım) yine işlenir.
    /// </summary>
    public sealed partial class MapScreen
    {
        /// <summary>Sahneyi korur; <paramref name="done"/> sahne bitince ya da hata verince tam bir kez çalışır.</summary>
        private IEnumerator SafeScene(Func<Action, IEnumerator> scene, Action done)
        {
            var told = false; Action once = () => { if (told) return; told = true; done?.Invoke(); };
            return Guarded.Run(Break(scene(once)), e => { Debug.LogException(e); SceneOff(); once(); });
        }

        /// <summary>Deneme (<c>PofiDebug break n</c>): sıradaki sahne n adım sonra bilerek hata verir; ada kilitlenmemeli.</summary>
        public static int DebugBreak;

        private static IEnumerator Break(IEnumerator body) { if (DebugBreak <= 0) return body; var n = DebugBreak; DebugBreak = 0; return Broken(body, n); }

        private static IEnumerator Broken(IEnumerator body, int steps) { while (body.MoveNext()) { if (--steps < 0) throw new InvalidOperationException("deneme: sahne bilerek kırıldı"); yield return body.Current; } }

        /// <summary>Adanın kilidi (deneme): sahne sürüyor mu, düğmeler basılıyor mu.</summary>
        public string DebugLock => $"sahne {_cine} düğmeler {_hudGroup == null || _hudGroup.blocksRaycasts} film {_set != null} perde {App.Overlay.GetComponentsInChildren<FilmVeil>().Length}";

        private Transform _growGlow;      // büyüme sahnesinin ışığı ve kart açıkken gizlenen arkadaş: sahne yarıda kalırsa geri alınır
        private readonly System.Collections.Generic.List<Renderer> _growHidden = new System.Collections.Generic.List<Renderer>();

        private void SceneOff()
        {
            _cine = false; _cineFov = 48f; World.CameraClear.Focus = null; World.CameraClear.Faces.Clear();
            if (_hudGroup != null) { _hudGroup.alpha = 1f; _hudGroup.blocksRaycasts = true; }
            for (var i = App.Overlay.transform.childCount - 1; i >= 0; i--) if (App.Overlay.transform.GetChild(i).name == "GrowFlash") Destroy(App.Overlay.transform.GetChild(i).gameObject);      // tam ekran parlama dokunuşu tutuyordu
            if (_growGlow != null) Destroy(_growGlow.gameObject);
            foreach (var r in _growHidden) if (r != null) r.enabled = true;
            _growHidden.Clear();
            if (_friendGuest != null) { Audio.Voice.Stop(); World.PetModels.Release(_friendGuest); Destroy(_friendGuest.gameObject); _friendGuest = null; }
            foreach (var n in new[] { "BarTop", "BarBottom", "FriendArrival" }) for (var i = Root.childCount - 1; i >= 0; i--) if (Root.GetChild(i).name == n) Destroy(Root.GetChild(i).gameObject);
        }

        /// <summary>Hikâye filmi: kurulamazsa ya da başlamadan hata verirse <paramref name="ok"/> false alır (konuşma kutusu oynar); konuşma başladıysa hareketsiz sürer.</summary>
        private IEnumerator SafeFilm(StoryScene scene, FilmScript script, Action<bool> ok)
        {
            var broke = false;
            yield return Guarded.Run(Break(FilmRun(scene, script, ok)), e =>
            {
                broke = true; Debug.LogException(e);
                try { Strike(_set); } catch (Exception x) { Debug.LogException(x); }
                _set = null; SceneOff(); foreach (var v in App.Overlay.GetComponentsInChildren<FilmVeil>()) v.Clear(0.3f);
            });
            if (!broke) yield break;
            var talking = StoryPlayer.Playing; while (StoryPlayer.Playing) yield return null;
            ok(talking);
        }
    }
}
