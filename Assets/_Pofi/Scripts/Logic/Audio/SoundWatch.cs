namespace Pofi.Logic.Audio
{
    public enum SoundAction { None, Revive, Rebuild }

    /// <summary>
    /// Ses motoru durdu mu (26 Aralık 2026, Oguz: oyun açıkken telefon çaldı, kulaklıkla konuştu, kapatınca oyun sessiz kaldı). Ses motorunun
    /// saati ilerlemiyorsa ses gerçekten çıkmıyordur (kaynaklar "çalıyor" görünse de). Önce oturum uyandırılır; birkaç denemede dönmezse ses
    /// motoru baştan kurulur. Görüşme sürerken yalnız seyrek denenir: hattı bölmez, "bitti" haberi hiç gelmezse de ses geri gelir.
    /// </summary>
    public sealed class SoundWatch
    {
        public const double Stalled = 1.0, CallWait = 10.0, AfterRebuild = 30.0;
        public const int TriesBeforeRebuild = 4;
        private double _dsp, _moved, _next; private bool _known; private int _tries;

        public int Revived { get; private set; }
        public int Rebuilt { get; private set; }

        /// <summary>Uygulama arkadan döndü: aradaki süre "durdu" sayılmaz.</summary>
        public void Rest(double now) { _known = false; _tries = 0; _next = 0; _moved = now; }

        public SoundAction Step(double now, double dsp, bool inCall)
        {
            if (!_known || dsp != _dsp) { _known = _known || dsp > 0; _dsp = dsp; _moved = now; _tries = 0; _next = 0; return SoundAction.None; }      // saat hiç başlamadıysa beklenir
            if (now - _moved < Stalled || now < _next) return SoundAction.None;
            if (inCall) { _next = now + CallWait; Revived++; return SoundAction.Revive; }
            if (++_tries > TriesBeforeRebuild) { _tries = 0; _next = now + AfterRebuild; Rebuilt++; return SoundAction.Rebuild; }
            _next = now + 1.0 + _tries * 0.5; Revived++; return SoundAction.Revive;
        }
    }
}
