using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Mock;
using Pofi.Logic.State;
using Pofi.Logic.Tasks;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Bozuk ağda uzun kullanım (25 Aralık 2026 taraması): istekler rastgele gitmez ya da işlenip yanıtı kaybolur, oyun rastgele anda kapanıp
    /// kayıttan açılır. Ağ düzelince coin sunucuyla eşit, hiçbir satın alma iki kez düşmemiş, hiçbir eşya kaybolmamış olmalı.
    /// </summary>
    public class SyncStressTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc);

        /// <summary>Gerçek sahte sunucunun önünde kötü bağlantı: istek hiç gitmez ya da işlenir ama yanıtı gelmez.</summary>
        private sealed class BadNet : IWalletService, ITaskService
        {
            public MockBackend B; public Random R; public bool Good; public int Lost;
            private bool Drop() => !Good && R.NextDouble() < 0.2;
            private bool LoseReply() { var l = !Good && R.NextDouble() < 0.2; if (l) Lost++; return l; }
            public Task<int> GetBalanceAsync(CancellationToken ct = default) => B.GetBalanceAsync(ct);
            public Task<BalanceSnapshot> GetBalancesAsync(CancellationToken ct = default) => B.GetBalancesAsync(ct);
            public async Task<SpendResponse> SpendAsync(string txId, string itemId, int quantity, CancellationToken ct = default)
            {
                if (Drop()) return new SpendResponse { Error = ServiceError.Network };
                var r = await B.SpendAsync(txId, itemId, quantity, ct);
                return LoseReply() ? new SpendResponse { Error = ServiceError.Network } : r;
            }
            public Task<List<ChildTask>> FetchAsync(string from, string to, CancellationToken ct = default) => B.FetchAsync(from, to, ct);
            public async Task<ServiceError> SetStatusAsync(string key, ChildTaskStatus to, CancellationToken ct = default)
            {
                if (Drop()) return ServiceError.Network;
                var e = await B.SetStatusAsync(key, to, ct);
                return LoseReply() ? ServiceError.Network : e;
            }
            public Task<ServiceError> SetDeclineReasonAsync(string key, string reason, CancellationToken ct = default) => B.SetDeclineReasonAsync(key, reason, ct);
        }

        [Test]
        public async Task Bozuk_agda_uzun_kullanimda_coin_ve_esya_sasmaz([Range(1, 25)] int seed)
        {
            var data = TestData.Load(); var rnd = new Random(seed);
            var server = new MockBackend(data, 400);
            var net = new BadNet { B = server, R = rnd };
            var sync = new SyncCoordinator(net, net, server, data);
            var s = GameState.NewFor("child-a", Start);
            var food = data.Items.Where(i => i.IsConsumable && i.Price > 0 && i.Price <= 40).ToList();
            var bought = new Dictionary<string, int>(); var refunded = new Dictionary<string, int>(); var start = food.ToDictionary(i => i.Id, i => s.Inventory.CountOf(i.Id));
            var now = Start; var tx = 0; var tasks = 0;
            async Task Sync() { var r = await sync.SyncAsync(s, now.AddHours(3), now); foreach (var x in r.RejectedSpends) refunded[x.ItemId] = (refunded.TryGetValue(x.ItemId, out var q) ? q : 0) + x.Quantity; }
            await Sync();
            for (var step = 0; step < 200; step++)
            {
                now = now.AddMinutes(rnd.Next(1, 40));
                switch (rnd.Next(6))
                {
                    case 0: case 1:
                        var item = food[rnd.Next(food.Count)]; var n = rnd.Next(1, 4);
                        if (s.Wallet.TrySpend(item.Id, n, item.Price, "tx" + seed + "-" + tx++, now, out _) == Pofi.Logic.Economy.SpendResult.Ok)
                        { s.Inventory.Add(item, n); bought[item.Id] = (bought.TryGetValue(item.Id, out var had) ? had : 0) + n; }
                        break;
                    case 2: if (tasks < 40) { var t = server.ParentAssign("g" + tasks++, now.AddHours(3).ToString("yyyy-MM-dd"), "Görev", 5); await server.SetStatusAsync(t.Key, ChildTaskStatus.ChildDone); server.ParentApprove(t.Key); } break;
                    case 3: s = SaveCodec.Deserialize(SaveCodec.Serialize(s, now)); break;      // oyun kapandı, kayıttan açıldı
                    default: await Sync(); break;
                }
                Assert.GreaterOrEqual(s.Wallet.Available, 0);
            }
            net.Good = true; for (var i = 0; i < 3; i++) { now = now.AddMinutes(5); await Sync(); }
            Assert.AreEqual(0, s.Wallet.Pending.Count, "bekleyen harcama kalmamalı");
            Assert.AreEqual(server.Coins, s.Wallet.ServerCoins, "coin sunucuyla eşit olmalı");
            foreach (var i in food)
                Assert.AreEqual(start[i.Id] + (bought.TryGetValue(i.Id, out var b) ? b : 0) - (refunded.TryGetValue(i.Id, out var g) ? g : 0), s.Inventory.CountOf(i.Id), i.Id);
            Assert.Greater(net.Lost, 0, "deneme gerçekten yanıt kaybetti");
        }
    }
}
