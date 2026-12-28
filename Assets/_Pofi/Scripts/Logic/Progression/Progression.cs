using System;
using System.Collections.Generic;
using Pofi.Logic.Data;

namespace Pofi.Logic.Progression
{
    public enum GrowthStage { Yavru, Genc, Yetiskin }

    /// <summary>Seviye atlayınca yayınlanan olay: kutlama ekranı yeni açılanları listeler (FR-PROG-3).</summary>
    public sealed class LevelUp
    {
        public int From;
        public int To;
        public List<string> Unlocked = new List<string>();
        public GrowthStage? NewStage;
        /// <summary>Bu atlayışta envantere konan hediyeler; XP ile aynı kayıtta verilir, kutlama yalnız gösterir. Verilmediyse null.</summary>
        public List<Data.ItemDef> Gifts;

        /// <summary>Bekleyen kutlamanın üstüne yeni seviye gelirse ikisi tek kutlamada birleşir (hediye ve açılanlar kaybolmaz).</summary>
        public static LevelUp Merge(LevelUp first, LevelUp next)
        {
            if (first == null) return next; if (next == null) return first;
            var up = new LevelUp { From = System.Math.Min(first.From, next.From), To = System.Math.Max(first.To, next.To), NewStage = next.NewStage ?? first.NewStage };
            foreach (var id in first.Unlocked) up.Unlocked.Add(id);
            foreach (var id in next.Unlocked) if (!up.Unlocked.Contains(id)) up.Unlocked.Add(id);
            if (first.Gifts != null || next.Gifts != null) { up.Gifts = new List<Data.ItemDef>(); if (first.Gifts != null) up.Gifts.AddRange(first.Gifts); if (next.Gifts != null) up.Gifts.AddRange(next.Gifts); }
            return up;
        }
    }

    /// <summary>
    /// XP → seviye (1–15), açılış kapısı (UnlockGate) ve büyüme evresi. XP yalnızca oyun içi etkinliklerden gelir;
    /// coin ile alınamaz (FR-ECO-2) — bu sınıf XP'nin kaynağını bilmez, yalnızca toplamla çalışır.
    /// </summary>
    public sealed class LevelTable
    {
        private readonly LevelTableDef _def;
        private readonly int[] _cumulative; // _cumulative[L-1] = L seviyesine ulaşmak için toplam XP

        public LevelTable(LevelTableDef def)
        {
            _def = def;
            _cumulative = new int[def.MaxLevel];
            UseBand(null);
        }

        public LevelTable(LevelTableDef def, Profile.AgeBand band) : this(def) => UseBand(band);

        /// <summary>
        /// Seviye eşiklerini yaş grubuna göre seçer (S1, 22 Ekim 2026): küçük yaşta seviye daha az XP ister.
        /// Grup tablosu yoksa ya da null verilirse genel tablo (= B). Açılış seviyeleri gruptan bağımsızdır.
        /// </summary>
        public void UseBand(Profile.AgeBand? band)
        {
            var steps = _def.XpToNext;
            if (band.HasValue && _def.XpToNextByBand != null && _def.XpToNextByBand.TryGetValue(band.Value.ToString(), out var b)
                && b != null && b.Count >= _def.MaxLevel - 1) steps = b;
            Band = band;
            for (var i = 1; i < _def.MaxLevel; i++) _cumulative[i] = _cumulative[i - 1] + steps[i - 1];
        }

        public Profile.AgeBand? Band { get; private set; }

        public int MaxLevel => _def.MaxLevel;
        public int TotalXpFor(int level) => _cumulative[Math.Max(1, Math.Min(level, MaxLevel)) - 1];

        public int LevelFor(int totalXp)
        {
            var level = 1;
            while (level < MaxLevel && totalXp >= _cumulative[level]) level++;
            return level;
        }

        /// <summary>Mevcut seviyede ilerleme (0–1). Son seviyede 1.</summary>
        public float ProgressInLevel(int totalXp)
        {
            var lv = LevelFor(totalXp);
            if (lv >= MaxLevel) return 1f;
            var start = _cumulative[lv - 1];
            return (totalXp - start) / (float)(_cumulative[lv] - start);
        }

        /// <summary>
        /// İlerleme çubuğu. Eşikleri daha yüksek yaş grubuna geçen çocuğun seviyesi düşmez ama XP'si o seviyenin eşiğinin altındadır: çubuk
        /// o zaman baştan sonraki seviyeye kadar olan yolu gösterir (28 Aralık 2026: üstte 6. seviye yazarken çubuk 4.'yü gösteriyordu).
        /// </summary>
        /// <param name="shown">Ekranda sayılan XP (uçan küreler inene kadar geride kalır).</param>
        /// <param name="real">Kayıttaki XP.</param>
        public (int have, int need, float part) Bar(int shown, int real, int level)
        {
            var lv = LevelFor(shown);
            if (level > LevelFor(real) && level < MaxLevel) { var all = _cumulative[level]; return (shown, all, Math.Min(1f, shown / (float)all)); }
            if (lv >= MaxLevel || level >= MaxLevel) return (0, 0, 1f);
            return (shown - _cumulative[lv - 1], _cumulative[lv] - _cumulative[lv - 1], ProgressInLevel(shown));
        }

        public int UnlockLevel(string featureId)
        {
            foreach (var kv in _def.Unlocks)
                if (kv.Value.Contains(featureId)) return int.Parse(kv.Key);
            return -1; // tabloda yoksa kilitsiz değil: bilinmeyen içerik
        }

        /// <summary>FR-PROG-2 kapısı. Tabloda olmayan kimlik kilitli sayılır (yanlış yazım içeriği açmasın).</summary>
        public bool IsUnlocked(string featureId, int level)
        {
            var need = UnlockLevel(featureId);
            return need > 0 && level >= need;
        }

        public IReadOnlyList<string> UnlocksAt(int level) =>
            _def.Unlocks.TryGetValue(level.ToString(), out var list) ? list : (IReadOnlyList<string>)Array.Empty<string>();

        public GrowthStage StageFor(int level)
        {
            if (level >= _def.Growth["yetiskin"]) return GrowthStage.Yetiskin;
            if (level >= _def.Growth["genc"]) return GrowthStage.Genc;
            return GrowthStage.Yavru;
        }

        /// <summary>XP değişince seviye atlama bilgisi (birden fazla seviye birden atlanabilir). Atlama yoksa null.</summary>
        /// <summary>Etkin seviye: XP'nin bugünkü gruba göre verdiği seviye ya da ulaşılan en yüksek seviye (büyüğü).</summary>
        public int Level(Economy.XpSystem xp) => xp == null ? 1 : Math.Max(LevelFor(xp.TotalXp), Math.Max(1, Math.Min(xp.BestLevel, MaxLevel)));

        /// <summary>Ulaşılan seviyeyi kaydeder (grup değişmeden önce ve her XP artışında).</summary>
        public void Remember(Economy.XpSystem xp)
        {
            if (xp != null) xp.BestLevel = Level(xp);
        }

        /// <summary>XP arttıktan sonra seviye atlandı mı: en yüksek seviyenin üstüne çıkıldıysa kutlama (aynı seviye ikinci kez kutlanmaz).</summary>
        public LevelUp Check(Economy.XpSystem xp, int oldXp)
        {
            var from = Math.Max(LevelFor(oldXp), Math.Max(1, Math.Min(xp.BestLevel, MaxLevel)));
            var up = Check(LevelTotal(from), xp.TotalXp);
            Remember(xp);
            return up;
        }

        private int LevelTotal(int level) => TotalXpFor(level);

        public LevelUp Check(int oldXp, int newXp)
        {
            int from = LevelFor(oldXp), to = LevelFor(newXp);
            if (to <= from) return null;
            var up = new LevelUp { From = from, To = to };
            for (var l = from + 1; l <= to; l++) up.Unlocked.AddRange(UnlocksAt(l));
            if (StageFor(to) != StageFor(from)) up.NewStage = StageFor(to);
            return up;
        }
    }
}
