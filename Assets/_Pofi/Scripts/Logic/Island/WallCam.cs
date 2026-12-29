using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Sırtı kayaya dayalı arkadaş (28 Aralık 2026): kamera hep arkadan baktığı için yar dibinde kayanın içine giriyor, ekranın yarısını kaya
    /// ya da arazinin boş arkası kaplıyordu. Arkada yer yoksa kamera en az dönüşle açık yana kayar; yer açılınca kendiliğinden arkaya döner.
    /// </summary>
    public static class WallCam
    {
        /// <summary>Arkada bu kadar (m) açıklık yoksa yana kayılır; kayılmışken biraz daha geniş yer aranır (sınırda gidip gelmesin).</summary>
        public const float Near = 2.4f, Back = 3f;
        /// <summary>Bu kadar açıklık yeter; en az dönen yön seçilir.</summary>
        public const float Enough = 3.4f;
        /// <summary>Kayma hızı (derece/sn).</summary>
        public const float Speed = 110f;
        private static readonly float[] Turns = { 30f, 55f, 80f, 105f, 130f };

        /// <param name="clear">Kamera bu kadar derece yana dönünce arkadaşla arasındaki açıklık (m).</param>
        /// <param name="now">Şu anki kayma: aynı yan yeğlenir.</param>
        /// <returns>İstenen kayma (derece); 0 = tam arkadan.</returns>
        public static float Side(Func<float, float> clear, float now)
        {
            var behind = clear(0f); if (behind >= (Math.Abs(now) > 1f ? Back : Near)) return 0f;
            var side = now < 0f ? -1f : 1f; float best = 0f, room = behind + 0.4f;
            foreach (var t in Turns)
                for (var k = 0; k < 2; k++)
                {
                    var turn = t * (k == 0 ? side : -side); var c = clear(turn);
                    if (c >= Enough) return turn;
                    if (c > room) { room = c; best = turn; }
                }
            return best;
        }
    }
}
