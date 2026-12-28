using System;
using System.Collections.Generic;
using System.Linq;

namespace Pofi.Logic.Economy
{
    [Serializable]
    public sealed class PendingSpend
    {
        public string TxId;       // istemci üretir; sunucu aynı TxId'yi bir kez işler (çevrimdışı tekrar güvenli)
        public string ItemId;
        public int Quantity;
        public int Amount;        // toplam coin
        public long CreatedUtcTicks;
    }

    public enum SpendResult { Ok, NotEnoughCoins, InvalidAmount }

    /// <summary>
    /// Coin cüzdanı (FR-ECO-1, FR-ECO-3). Bakiye her zaman SUNUCUNUN bakiyesidir; istemci coin ekleyemez.
    /// Harcama önce yerelde "bekleyen" olarak düşülür, sunucu onaylayınca kesinleşir. Çakışmada sunucu kazanır.
    /// </summary>
    [Serializable]
    public sealed class Wallet
    {
        public int ServerCoins;
        public List<PendingSpend> Pending = new List<PendingSpend>();

        public int PendingTotal { get { var n = 0; for (var i = 0; i < Pending.Count; i++) n += Pending[i].Amount; return n; } }      // her karede okunur

        /// <summary>Arayüzde gösterilen harcanabilir bakiye.</summary>
        public int Available => Math.Max(0, ServerCoins - PendingTotal);

        /// <summary>Bir harcamadaki en fazla adet (sunucu spend_coins ile aynı: 1–20).</summary>
        public const int MaxQuantity = 20;

        public SpendResult TrySpend(string itemId, int quantity, int unitPrice, string txId, DateTime nowUtc, out PendingSpend spend)
        {
            spend = null;
            if (quantity <= 0 || quantity > MaxQuantity || unitPrice <= 0 || string.IsNullOrEmpty(txId)) return SpendResult.InvalidAmount;
            var amount = checked(quantity * unitPrice);
            if (amount > Available) return SpendResult.NotEnoughCoins;
            spend = new PendingSpend { TxId = txId, ItemId = itemId, Quantity = quantity, Amount = amount, CreatedUtcTicks = nowUtc.Ticks };
            Pending.Add(spend);
            return SpendResult.Ok;
        }

        /// <summary>
        /// Sunucu harcamayı işledi: bekleyen silinir, tutar kesinleşir. Sunucunun bakiyesi beklenenden yüksekse (o arada ebeveyn onayladı)
        /// fark burada yazılmaz, <see cref="ApplyServerSnapshot"/> onu kazanç olarak bildirir: inci kutlaması kaybolmaz (27 Aralık 2026).
        /// </summary>
        public void Acknowledge(string txId, int serverBalance)
        {
            var spent = Pending.Where(p => p.TxId == txId).Sum(p => p.Amount);
            Pending.RemoveAll(p => p.TxId == txId);
            ServerCoins = Math.Max(0, Math.Min(serverBalance, ServerCoins - spent));
        }

        /// <summary>Sunucu reddetti (ör. bakiye yetmedi). Çağıran, envantere eklenen eşyayı geri almalı.</summary>
        public PendingSpend Reject(string txId, int serverBalance)
        {
            var p = Pending.FirstOrDefault(x => x.TxId == txId);
            Pending.RemoveAll(x => x.TxId == txId);
            if (serverBalance >= 0) ServerCoins = Math.Min(serverBalance, ServerCoins);   // < 0: sunucu bakiye bildirmedi; yüksekse fark kazançtır, senkron bildirir
            return p;
        }

        /// <summary>Bakiyeyi eşitleme dışında değiştiren yanıt sayısı: o sırada yolda olan bakiye yanıtı eskimiştir, yeniden sorulur.</summary>
        [Newtonsoft.Json.JsonIgnore] public int Changes { get; private set; }

        /// <summary>
        /// Hoş geldin incisi: bakiye yalnız hediye kadar artar. Sunucunun fazladan bildirdiği (o sırada gelen onay) sonraki eşitlemede kazanç
        /// sayılır; eşitleme hediyeyi zaten getirdiyse 0 döner (aynı inci iki kez kutlanmaz, 28 Aralık 2026).
        /// </summary>
        public int Gift(int serverBalance, int coins)
        {
            var add = Math.Max(0, Math.Min(serverBalance - ServerCoins, coins));
            ServerCoins += add; Changes++;
            return add;
        }

        /// <summary>
        /// Senkron: sunucu bakiyesi esastır. Sunucunun zaten işlediği harcamalar bekleyenlerden düşülür.
        /// Coin artışı YALNIZCA bu yolla (ebeveyn onayı sunucuda) gelir.
        /// </summary>
        /// <returns>Sunucu tarafında kazanılan net coin (kutlama için; harcamalar hariç).</returns>
        public int ApplyServerSnapshot(int serverBalance, ICollection<string> processedTxIds)
        {
            var processed = Pending.Where(p => processedTxIds != null && processedTxIds.Contains(p.TxId)).ToList();
            var spentMeanwhile = processed.Sum(p => p.Amount);
            Pending.RemoveAll(p => processed.Contains(p));
            var earned = serverBalance - (ServerCoins - spentMeanwhile);
            ServerCoins = Math.Max(0, serverBalance);
            return Math.Max(0, earned);
        }
    }
}
