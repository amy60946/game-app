namespace Pofi.Logic.Audio
{
    public enum SoundAction { None, Revive, Rebuild }

    /// <summary>
    /// Ses motoru durdu mu (26 Aralık 2026, Oguz: oyun açıkken telefon çaldı, kulaklıkla konuştu, kapatınca oyun sessiz kaldı). Ses motorunun
    /// saati ilerlemiyorsa ses gerçekten çıkmıyordur (kaynaklar "çalıyor" görünse de). Önce oturum uyandırılır; birkaç denemede dönmezse ses
    /// motoru baştan kurulur. Görüşme sürerken yalnız seyrek denenir: hattı bölmez, "bitti" haberi hiç gelmezse de ses geri gelir.
    /// Saat açılışta hiç başlamadıysa da (oyun görüşme sırasında açıldı) aynı yol işler; işe yaramayan kurma giderek seyrekleşir.
    /// </summary>
    public sealed class SoundWatch
    {
        public const double Stalled = 1.0, NeverStarted = 5.0, CallWait = 5.0, AfterRebuild = 30.0, LongestWait = 480.0;
        public const int TriesBeforeRebuild = 4;
        private double _dsp, _moved, _next; private bool _known; private int _tries, _inVain;

        public int Revived { get; private set; }
        public int Rebuilt { get; private set; }

        /// <summary>Uygulama arkadan döndü: aradaki süre "durdu" sayılmaz.</summary>
        public void Rest(double now) { _known = false; _tries = 0; _next = 0; _moved = now; }

        public SoundAction Step(double now, double dsp, bool inCall)
        {
            if (!_known || dsp != _dsp) { if (_known) _inVain = 0; _known = true; _dsp = dsp; _moved = now; _tries = 0; _next = 0; return SoundAction.None; }
            if (now - _moved < (dsp > 0 ? Stalled : NeverStarted) || now < _next) return SoundAction.None;
            if (inCall) { _next = now + CallWait; Revived++; return SoundAction.Revive; }
            if (++_tries > TriesBeforeRebuild) { _tries = 0; _next = now + System.Math.Min(LongestWait, AfterRebuild * (1 << System.Math.Min(_inVain++, 4))); Rebuilt++; return SoundAction.Rebuild; }
            _next = now + 1.0 + _tries * 0.5; Revived++; return SoundAction.Revive;
        }
    }
}
