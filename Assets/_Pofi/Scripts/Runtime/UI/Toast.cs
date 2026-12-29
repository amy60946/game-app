using System.Collections.Generic;
using UnityEngine;

namespace Pofi.UI
{
    /// <summary>
    /// Kısa haberler. 23 Aralık 2026'dan beri ekranın üstünden kayan koyu kutu yok: hepsi alt kenardaki bilgi şeridinde
    /// (<see cref="InfoBar"/>), sırayla. Sevinçli haberde (<see cref="Cheer"/>) şeridin yanında Okti'nin canlı portresi sevinir ve
    /// çevresinde yapraklar döner: iş bitince ekranın ortasını kaplayan dev yazıların yerine. Dokunmayı engellemez.
    /// </summary>
    public sealed class Toast : MonoBehaviour
    {
        private struct Item { public string Text; public int Joy; }
        private static Toast _instance;
        private readonly Queue<Item> _queue = new Queue<Item>();
        private InfoBar _bar;
        private RectTransform _root;
        private float _gap, _shown;
        private Item _now;

        public static void Post(Transform overlay, Theme th, string text) => Push(overlay, th, text, 0);

        /// <summary>Ekranda ya da sırada haber var: üstüne soru açılmaz.</summary>
        public static bool Busy => _instance != null && (_instance._bar.Showing || _instance._queue.Count > 0);

        /// <summary>Sevinçli haber: Okti kutlar, yapraklar döner. <paramref name="big"/>: dans + daha çok yaprak (ailenin onayı).</summary>
        public static void Cheer(Transform overlay, Theme th, string text, bool big = false) => Push(overlay, th, text, big ? 2 : 1);

        /// <summary>Kutlama anı (adada Okti'nin kendisi de sevinir: MapScreen dinler).</summary>
        public static event System.Action<bool> Cheered;

        /// <summary>Oturum kapandı: ekrandaki ve sıradaki haberler sonraki çocuğa gösterilmez.</summary>
        public static void Clear()
        {
            if (_instance == null) return;
            _instance._queue.Clear(); if (_instance._bar.Showing) _instance._bar.Hide();
        }

        private static void Push(Transform overlay, Theme th, string text, int joy)
        {
            if (string.IsNullOrEmpty(text) || overlay == null) return;
            if (_instance == null)
            {
                var root = Ui.Fill(overlay, "Toast");
                _instance = root.gameObject.AddComponent<Toast>();
                _instance._root = root;
                _instance._bar = InfoBar.Create(root, th, 2);
            }
            // aynı haber üst üste gelirse bir kez
            foreach (var q in _instance._queue) if (q.Text == text) return;
            _instance._queue.Enqueue(new Item { Text = text, Joy = joy });
            _instance._root.SetAsLastSibling();
        }

        /// <summary>Sahne ya da ödül anı (sandık, seviye, büyüme kartı) sürerken haber bekler: "Harika!" düğmesinin üstüne biniyordu (27 Aralık 2026).</summary>
        private static bool Wait => StageView.Hidden || ChestMoment.OtherMoment;   // istiridyenin yazısı kendi haberidir, onunla birlikte görünür

        private void Update()
        {
            if (_bar.Showing)
            {
                _gap = 0.22f; _shown += Time.unscaledDeltaTime;
                if (!Wait) return;
                // haber ekrandayken sahne başladı: alt şeridin arkasında kalıyordu (iPad, 26 Aralık 2026). Çekilir; okunmaya vakit kalmadıysa sahneden sonra yeniden gelir
                _bar.Hide(); if (_shown < 1.5f) _queue.Enqueue(new Item { Text = _now.Text });
                return;
            }
            if (_gap > 0f) { _gap -= Time.unscaledDeltaTime; return; }
            if (_queue.Count == 0 || Wait) return;      // hikâye konuşurken haber bekler (yazının üstüne biniyordu)
            var it = _now = _queue.Dequeue(); _shown = 0f;
            var words = it.Text.Split(' ').Length;
            var secs = Mathf.Clamp(1.4f + words * 0.32f, 2.4f, 5f);           // okuyacak kadar; kuyruk uzunsa biraz kısalır
            if (_queue.Count > 2) secs = Mathf.Min(secs, 2.4f);
            _bar.Show(it.Text, secs + (it.Joy > 0 ? 0.6f : 0f), it.Joy > 0 ? "okti" : null);
            if (it.Joy == 0) return;
            _bar.Cheer(it.Joy > 1);
            LeafParty.Around(_root, _bar.FaceRect, 210f, it.Joy > 1 ? 34 : 20);
            Audio.Haptics.Light();
            Cheered?.Invoke(it.Joy > 1);
        }
    }
}
