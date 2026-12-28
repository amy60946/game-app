using System;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Öne dönüşte bekleme (28 Aralık 2026). Android'de uygulama öne gelirken ekran yüzeyi bir an yoktur; o karede ilk kez çizilen harfler
    /// yazı dokusuna hiç yazılmıyordu: telefonun kamerasıyla okutulan QR kodunun harfleri ve "Kod hazır!" boş görünüyor, aynı harfler
    /// oyun kapanana kadar başka yazılarda da eksik kalıyordu. Öne dönüşle gelen iş (bağlantı, QR sonucu, izin yanıtı, eşitleme) ekran oturunca çalışır.
    /// </summary>
    public sealed class Settle
    {
        /// <summary>Bu kadar süre (sn) ve kare geçmeden ekran oturmuş sayılmaz.</summary>
        public const float Wait = 0.5f; public const int Frames = 6;
        private readonly Queue<Action> _jobs = new Queue<Action>();
        private float _time = Wait; private int _frames = Frames; private bool _paused;

        public bool Ready => !_paused && _time >= Wait && _frames >= Frames;

        /// <summary>Uygulama arkaya gitti (true) ya da öne geldi (false).</summary>
        public void Pause(bool paused) { _paused = paused; Restart(); }

        /// <summary>Öne gelmenin haberi henüz gelmemiş olabilir (bağlantı ondan önce gelir): süre baştan sayılır.</summary>
        public void Restart() { _time = 0f; _frames = 0; }

        /// <summary>Ekran oturmuşsa hemen, değilse oturunca çalışır; sıra korunur.</summary>
        public void Run(Action job) { if (job == null) return; if (Ready && _jobs.Count == 0) job(); else _jobs.Enqueue(job); }

        /// <summary>Her karede. Uzun duraklamanın tek karesi bütün süreyi doldurmaz.</summary>
        public void Tick(float dt)
        {
            if (_paused) return;
            if (_frames < Frames) _frames++;
            if (_time < Wait) _time += Math.Min(Math.Max(0f, dt), 0.1f);
            while (Ready && _jobs.Count > 0) _jobs.Dequeue()();
        }
    }
}
