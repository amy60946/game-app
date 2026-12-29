using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Profile;

namespace Pofi.Logic.MiniGames
{
    /// <summary>Mini oyun sonucu (FR-MINI-7): XP günlük sınıra tabidir (XpSystem); burada oyunun önerdiği XP hesaplanır.</summary>
    public sealed class MiniGameResult
    {
        public string GameId;
        public int Score;
        public int SuggestedXp;
        public List<string> Finds = new List<string>(); // yeni bulgular (koleksiyon vb.)
    }

    public static class MiniGameXp
    {
        /// <summary>Taban 5 XP (katılım), skora göre artar, oyun başına en fazla 40 XP.</summary>
        public static int For(int score, int perPoint, int max = 40) => Math.Min(max, 5 + Math.Max(0, score) * perPoint);
    }
}
