using UnityEngine;

namespace Pofi.UI
{
    /// <summary>
    /// İnci kazanma haberi. 23 Aralık 2026'dan beri ekranın ortasında dev yazı yok (kullanıcı: "görev yapınca ekranda kocaman yazılar
    /// beliriyor"): Okti alt kenarda kutlar, inciler onun yanından sayaca uçar.
    /// </summary>
    public static class CoinBurst
    {
        public static void Play(Transform overlay, Theme th, string text, int coins = 0)
        {
            Audio.Sfx.Play(Audio.SfxKind.Coin);
            if (coins > 0) RewardFlight.Fly(overlay, "coin", "ui_coin", coins, new Vector2(Screen.width * 0.42f, Screen.height * 0.16f));
            Toast.Cheer(overlay, th, text, true);
        }
    }
}
