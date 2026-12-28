using System;
using System.Collections.Generic;
using System.Linq;

namespace Pofi.Logic.Home
{
    /// <summary>Etrafa dağılmış şeyin türü; her türün evde tek yeri var.</summary>
    public enum TidyKind { Toy, Cloth, Book }

    /// <summary>Yerde duran bir şey. <see cref="Size"/> kitapta boy sırasıdır (0 en kısa): kitap yalnız kendi boyundaki boşluğa girer.</summary>
    public sealed class TidyThing
    {
        public TidyKind Kind; public int Look, Size; public float X, Z, Yaw; public bool Placed;
    }

    public enum TidyDrop { None, WrongHome, WrongGap, Placed }

    /// <summary>
    /// "Evi topla" (23 Aralık 2026, kullanıcı: "çocuk becerisini kullansın"): dağılmış oyuncak, giysi ve kitaplar kendi yerine taşınır.
    /// Beceri: ayırt etme (tür → yer) ve boy sıralama (kitap → boyuna uyan boşluk). Süre, puan ve kaybetme yok: yanlış yere bırakılan şey
    /// yerine döner. Eşya sayısı yaş grubuna göre 5–9; her tur başka dağılır.
    /// </summary>
    public sealed class TidyRound
    {
        public readonly List<TidyThing> Things = new List<TidyThing>();
        public int Books => Things.Count(t => t.Kind == TidyKind.Book);
        public int Left { get { var n = 0; for (var i = 0; i < Things.Count; i++) if (!Things[i].Placed) n++; return n; } }      // her karede okunur
        public bool Done => Left == 0;

        /// <summary>Yaş grubuna göre (0 = 5 ve altı … 3 = 13 ve üstü) oyuncak, giysi, kitap sayısı.</summary>
        public static (int toys, int clothes, int books) Counts(int band) =>
            band <= 0 ? (2, 2, 1) : band == 1 ? (2, 2, 2) : band == 2 ? (3, 2, 3) : (3, 2, 4);

        public TidyRound(int seed, int band)
        {
            var rnd = new Random(seed);
            var (toys, clothes, books) = Counts(band);
            var looks = Enumerable.Range(0, 4).OrderBy(_ => rnd.Next()).ToArray();
            for (var i = 0; i < toys; i++) Things.Add(new TidyThing { Kind = TidyKind.Toy, Look = looks[i] });
            looks = Enumerable.Range(0, 3).OrderBy(_ => rnd.Next()).ToArray();
            for (var i = 0; i < clothes; i++) Things.Add(new TidyThing { Kind = TidyKind.Cloth, Look = looks[i] });
            for (var i = 0; i < books; i++) Things.Add(new TidyThing { Kind = TidyKind.Book, Look = i, Size = i });
            // yer: 5 × 2 göz, her göze en çok bir şey, göz içinde küçük kayma (üst üste binmez)
            var cells = Enumerable.Range(0, 10).OrderBy(_ => rnd.Next()).ToArray();
            for (var i = 0; i < Things.Count; i++)
            {
                var c = cells[i];
                Things[i].X = -1f + (c % 5) * 0.5f + (float)(rnd.NextDouble() - 0.5) * 0.16f;     // −1 … 1 (ekranın enine göre açılır)
                Things[i].Z = (c / 5) + (float)(rnd.NextDouble() - 0.5) * 0.24f;                    // 0 ön sıra, 1 arka sıra
                Things[i].Yaw = (float)rnd.NextDouble() * 70f - 35f;
            }
        }

        /// <param name="gap">Kitap rafında boşluğun sırası; öteki yerlerde önemsiz.</param>
        public TidyDrop Drop(TidyThing t, TidyKind? home, int gap = -1)
        {
            if (t == null || t.Placed || home == null) return TidyDrop.None;
            if (home.Value != t.Kind) return TidyDrop.WrongHome;
            if (t.Kind == TidyKind.Book && gap != t.Size) return TidyDrop.WrongGap;
            t.Placed = true;
            return TidyDrop.Placed;
        }

        /// <summary>Raftaki boşlukların soldan sağa boyu: sıra karışık, çocuk ölçerek bulur.</summary>
        public static int[] Gaps(int seed, int books)
        {
            var rnd = new Random(seed * 31 + 7);
            return Enumerable.Range(0, books).OrderBy(_ => rnd.Next()).ToArray();
        }
    }
}
