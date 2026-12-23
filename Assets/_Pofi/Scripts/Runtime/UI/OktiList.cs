using System.Linq;
using Pofi.Logic.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Bölüm bitince Okti'nin listesi: sekiz iş, bitenlerin yanında yıldız. Kâğıt yukarıdan iner, biten işin yıldızı uçup yerine basılır, kâğıt kalkar.
    /// Henüz gelmemiş işler yalnız çizgi olarak durur (hikâye önceden anlatılmaz). Dokunmayı almaz; sırasını <see cref="PartyQueue"/> bekler.
    /// </summary>
    public sealed class OktiList : MonoBehaviour
    {
        private const float W = 1040f, H = 760f, Hold = 3.4f;
        private RectTransform _root, _paper, _star; private Vector2 _slot; private float _t, _was, _speed; private bool _said; private string _say;

        public static void Show(Transform overlay, Theme th, StoryBook book, StoryState st, int justDone, string title, string say)
        {
            if (!Ready(overlay, th, book, st)) return;
            var done = Done(book, st);
            PartyQueue.Add(overlay, r => r.gameObject.AddComponent<OktiList>().Build(r, th, book, done, justDone, title, say));
        }

        /// <summary>
        /// Listeyi sıraya koyar ve kapanana kadar bekler (sonraki sahne üstüne açılmaz). Sıra doluyken istek düşerse bir kez daha ister;
        /// önceki istek de sonradan gelirse ikincisi hemen kalkar. En çok bir dakika bekler: hikâye hiçbir zaman burada takılmaz.
        /// </summary>
        public static System.Collections.IEnumerator ShowAndWait(Transform overlay, Theme th, StoryBook book, StoryState st, int justDone, string title, string say)
        {
            if (!Ready(overlay, th, book, st)) yield break;
            var done = Done(book, st); var started = false; OktiList list = null;
            void Ask() => PartyQueue.Add(overlay, r =>
            {
                if (started) { Destroy(r.gameObject); return; }
                started = true; list = r.gameObject.AddComponent<OktiList>(); list.Build(r, th, book, done, justDone, title, say);
            });
            Ask();
            var asked = false;
            for (var t = 0f; !started && t < 60f; t += Time.unscaledDeltaTime)
            {
                if (!asked && t > 20f) { asked = true; Ask(); }   // yalnız bir kez: bekleyen istekler sırayı doldurmasın
                yield return null;
            }
            while (list != null) yield return null;
        }

        private static bool Ready(Transform overlay, Theme th, StoryBook book, StoryState st) => overlay != null && th != null && book != null && st != null && book.Chapters.Count > 0;
        private static bool[] Done(StoryBook book, StoryState st) => book.Chapters.Select(c => book.ChapterDone(st, c.Number)).ToArray();

        private void Build(RectTransform root, Theme th, StoryBook book, bool[] done, int justDone, string title, string say)
        {
            _root = root; _say = say; _speed = 1f;
            _paper = Ui.Rect(root, "OktiList", new Vector2(0.5f, 1f), new Vector2(W, H), new Vector2(0f, H)); Page.Sheet(_paper).raycastTarget = false;
            Ui.Label(_paper, title, th.Font(46), Page.Ink, new Vector2(0.5f, 0.905f), new Vector2(W - 160f, 70f), FontStyle.Bold);
            var n = book.Chapters.Count; var step = (H - 200f) / n;
            for (var i = 0; i < n; i++)
            {
                var c = book.Chapters[i]; var y = H * 0.5f - 140f - step * (i + 0.5f); var known = done[i] || c.Number == justDone;
                var row = Ui.Rect(_paper, "Row" + c.Number, new Vector2(0.5f, 0.5f), new Vector2(W - 150f, step), new Vector2(0f, y));
                var ring = Party.Put(row, "yildiz", new Vector2(0f, 0.5f), Vector2.one * step * 0.86f, new Vector2(step * 0.5f, 0f));
                if (known && c.Number != justDone) ring.color = Color.white; else ring.color = new Color(0.45f, 0.30f, 0.14f, 0.20f);
                if (c.Number == justDone) { _star = Party.Put(_paper, "yildiz", new Vector2(0.5f, 0.5f), Vector2.one * step * 0.94f).rectTransform; _slot = new Vector2(-(W - 150f) * 0.5f + step * 0.5f, y); }
                if (known) Ui.Label(row, c.Job ?? c.Title, th.Font(34), c.Number == justDone ? Page.Ink : Page.InkSoft, new Vector2(0.55f, 0.5f), new Vector2(W - 290f, step), c.Number == justDone ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleLeft);
                else { var line = Ui.Rect(row, "Line", new Vector2(0.37f, 0.42f), new Vector2(330f - 24f * (i % 3), 6f)).gameObject.AddComponent<Image>(); line.color = new Color(0.45f, 0.30f, 0.14f, 0.24f); line.raycastTarget = false; }
            }
            if (_star != null) { _star.SetAsLastSibling(); _star.gameObject.SetActive(false); }
            Audio.Sfx.Play(Audio.SfxKind.Whoosh);
        }

        private bool At(float s) => _was < s && _t >= s;

        private void Update()
        {
            if (_root == null) return;
            _was = _t; _t += Mathf.Min(0.05f, Time.unscaledDeltaTime) * _speed;
            var outK = Party.K(_t, 1.6f + Hold, 0.45f);
            _paper.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(H, -H * 0.5f - 60f, Party.Spring(Party.K(_t, 0f, 0.55f), 0.04f)) + (H * 1.4f) * outK * outK);
            _paper.localRotation = Quaternion.Euler(0f, 0f, Theme.ReduceMotion ? 0f : 1.6f * Mathf.Exp(-3f * _t) * Mathf.Cos(_t * 7f));
            if (_star != null)
            {
                // yıldız ekranın altından yayla gelir, yerine basılır
                var k = Party.K(_t, 0.75f, 0.6f); _star.gameObject.SetActive(k > 0f); var e = Party.Out(k);
                var from = new Vector2(W * 0.32f, -H * 0.62f); var p = Vector2.Lerp(from, _slot, e); p.y += Mathf.Sin(e * Mathf.PI) * 150f;
                _star.anchoredPosition = p; _star.localRotation = Quaternion.Euler(0f, 0f, Theme.ReduceMotion ? 0f : (1f - e) * -360f);
                _star.localScale = Vector3.one * (_t < 1.35f ? Mathf.Lerp(2.1f, 1f, e) : Party.Punch(_t - 1.35f, 0.35f));
                if (At(1.35f))
                {
                    Audio.Sfx.Harp(0); Audio.Haptics.Medium(); Party.Ring(_star, new Color(1f, 0.85f, 0.45f), 150f, 0.5f);
                    PartyBits.Burst(_root, RectTransformUtility.WorldToScreenPoint(null, _star.position), PartyBits.Sea, 14, new Vector2(0f, 240f), 520f, 2f);
                }
            }
            if (At(1.47f)) Audio.Sfx.Harp(2); if (At(1.59f)) Audio.Sfx.Harp(4);
            if (!_said && _t >= 1.8f) { _said = true; if (!string.IsNullOrEmpty(_say)) Audio.Voice.Say(_say); }
            if (outK >= 1f) Destroy(gameObject);
        }
    }
}
