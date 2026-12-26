using System.Collections.Generic;
using System.Linq;

namespace Pofi.Logic.Shop
{
    /// <summary>
    /// Kıskaç'ın tepsisi (23 Aralık 2026): çocuk fiyatı 1'lik, 5'lik, 10'luk (ve pahalı eşyada 25'lik) incilerle kendisi denkleştirir. Fazla koyarsa
    /// Kıskaç üstünü geri verir: yanlış yok, kayıp yok. Cüzdandan yalnız fiyat düşer; tepsi hesap yaptırır, para saymaz.
    /// </summary>
    public sealed class PearlTray
    {
        public readonly int Price, Wallet; public readonly int[] Coins; private readonly List<int> _on = new List<int>();
        public PearlTray(int price, int wallet) { Price = price; Wallet = wallet; Coins = price >= 30 ? new[] { 1, 5, 10, 25 } : price >= 6 ? new[] { 1, 5, 10 } : new[] { 1, 5 }; }

        public IReadOnlyList<int> On => _on; public int Total => _on.Sum(); public bool Enough => Total >= Price; public int Change => System.Math.Max(0, Total - Price); public int Left => System.Math.Max(0, Price - Total);
        /// <summary>Para üstü en çok bu kadar olur: 25'lik inci yalnız kalan 16 ve üstündeyken konur (çocuk küçük bir çıkarma yapar, cümlenin sesi de vardır).</summary>
        public const int MaxChange = 9;
        /// <summary>Cüzdanda olmayan inci konmaz; fiyat tamamlandıysa yenisi de konmaz.</summary>
        public bool CanAdd(int coin) => !Enough && Total + coin <= Wallet && Total + coin - Price <= MaxChange; public bool Add(int coin) { if (!CanAdd(coin)) return false; _on.Add(coin); return true; }
        public bool Remove(int coin) => _on.Remove(coin);
        /// <summary>İpucu: kalana sığan en büyük inci (hiçbiri sığmıyorsa en küçüğü).</summary>
        public int Hint { get { foreach (var c in Coins.OrderByDescending(x => x)) if (c <= Left) return c; return Coins[0]; } }
    }
}
