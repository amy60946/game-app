using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pofi.Logic.Data;

namespace Pofi.Logic.Shop
{
    /// <summary>Sunucudaki eşya kataloğunu okur (ortak `game_items`; oturum açmış herkes okuyabilir).</summary>
    public interface IShelfService { Task<List<string>> ShelfAsync(CancellationToken ct = default); }

    /// <summary>
    /// Dükkân rafı. Yeni eklenen eşya (`fresh`) ancak sunucunun kataloğunda da varsa satışa çıkar: fiyatı sunucu bilmeden alışveriş
    /// "bilinmeyen eşya" diye geri dönerdi. Deneme sürümünde (sahte arka uç) hepsi raftadır.
    /// </summary>
    public static class Shelf
    {
        /// <summary>Sunucunun bildiği eşyalar; null: sahte arka uç, süzme yok.</summary>
        public static HashSet<string> Known;
        public static bool Has(ItemDef i) => !i.Fresh || Known == null || Known.Contains(i.Id);
        public static bool OnSale(ItemDef i) => i != null && !i.Premium && Has(i);
    }
}
