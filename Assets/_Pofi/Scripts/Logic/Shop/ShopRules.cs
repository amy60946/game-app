using Pofi.Logic.Cosmetics;
using Pofi.Logic.Data;
using Pofi.Logic.Economy;

namespace Pofi.Logic.Shop
{
    public enum BuyCheck { Ok, LevelLocked, NotEnoughCoins, AlreadyOwned, DoesNotFitPet }

    public sealed class ShopView
    {
        public ItemDef Item;
        public BuyCheck State;
        public FitResult Fit;          // giyilebilirlerde: gri + açıklama için
        public int LockedUntilLevel;   // havuç etkisi: "Seviye N'de açılır!"
        public int Qty = 1;            // yiyecek, temizlik ve tohumda kaç tane alınacağı (26 Aralık 2026)
        public int Total => Item.Price * Qty;
    }

    /// <summary>Dükkan kuralları (FR-SHOP-1/2). Fiyat burada yalnızca gösterim içindir; gerçek tutar sunucuda kontrol edilir.</summary>
    public static class ShopRules
    {
        public static ShopView View(ItemDef item, int level, Wallet wallet, Inventory inv, PetSpeciesDef pet, int qty = 1)
        {
            if (!item.IsConsumable) qty = 1;   // kalıcı eşya bir tanedir: fazlasının incisi boşa gitmesin
            var v = new ShopView { Item = item, Fit = CosmeticFit.Evaluate(pet, item), Qty = qty };
            if (level < item.Level) { v.State = BuyCheck.LevelLocked; v.LockedUntilLevel = item.Level; return v; }
            if (!item.IsConsumable && inv.Owns(item.Id)) { v.State = BuyCheck.AlreadyOwned; return v; }
            if (!v.Fit.Allowed) { v.State = BuyCheck.DoesNotFitPet; return v; }
            if (wallet.Available < item.Price * qty) { v.State = BuyCheck.NotEnoughCoins; return v; }
            v.State = BuyCheck.Ok;
            return v;
        }

        /// <summary>
        /// Bir seferde en çok kaç tane alınır (26 Aralık 2026, Oguz: "yemekleri hep birer birer ödemek gerekiyor"): yalnız tükenen eşyada birden
        /// çok; üst sınır eldeki inci ve sunucunun bir harcamada kabul ettiği adettir. İnci bir taneye bile yetmiyorsa 1 (düğme "yetmiyor" der).
        /// </summary>
        public static int MaxQuantity(ItemDef item, Wallet wallet) =>
            !item.IsConsumable || item.Price <= 0 ? 1 : System.Math.Max(1, System.Math.Min(Wallet.MaxQuantity, wallet.Available / item.Price));

        /// <summary>Satın al: cüzdanda bekleyen harcama + envantere ekleme. Sunucu reddederse Wallet.Reject + Inventory.Remove.</summary>
        public static BuyCheck Buy(ItemDef item, int qty, int level, Wallet wallet, Inventory inv, PetSpeciesDef pet,
            string txId, System.DateTime nowUtc, out PendingSpend spend)
        {
            spend = null;
            var v = View(item, level, wallet, inv, pet, qty);
            if (v.State != BuyCheck.Ok) return v.State;
            qty = v.Qty;
            if (wallet.TrySpend(item.Id, qty, item.Price, txId, nowUtc, out spend) != SpendResult.Ok) return BuyCheck.NotEnoughCoins;
            inv.Add(item, qty);
            return BuyCheck.Ok;
        }
    }
}
