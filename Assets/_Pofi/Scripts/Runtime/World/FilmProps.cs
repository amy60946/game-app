using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Hikâye filminin eşyaları (23 Aralık 2026): kodla örülür (<see cref="Craft"/>) ya da oyundaki modelden alınır. Ön yüz +Z, taban y = 0.
    /// Bekçi Nur'un modeli (Env/res_nur) gelene kadar burada geçici bir Akdeniz foku vardır.
    /// </summary>
    internal static class FilmProps
    {
        private static Vector2 Q(float r, float y) => new Vector2(r, y);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        private static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        public static float ResidentHeight(string who) => who == "pitir" ? 2.45f : who == "hisir" ? 2.05f : who == "nur" ? 1.3f : who == "mavi" ? 1.0f : 1.05f;

        /// <summary>Adalının modeli; Nur'da model yoksa geçici fok.</summary>
        public static Transform Resident(string who, Transform parent, float height)
        {
            var m = RealAssets.Env("res_" + who, parent, height);
            return m != null || who != "nur" ? m : Seal(parent);
        }

        public static float Height(string kind) => kind == "boat" ? 1.1f : kind.StartsWith("skiff") ? 2.2f : kind == "ceiling" ? 4.6f : kind == "bridge" || kind == "bridge1" ? 0.5f : kind == "pot" ? 0.7f : kind == "sign" ? 1.5f : kind == "lantern" ? 0.55f : kind == "crystal" ? 0.9f : kind == "rock" ? 0.9f : kind == "plank" ? 0.12f : kind == "butterfly" ? 0.2f : 0.4f;

        public static Transform Build(string kind, Transform parent)
        {
            switch (kind)
            {
                case "coconut": { var hold = new GameObject("film_nut").transform; hold.SetParent(parent, false); var t = GroveCraft.Fruit(0, hold); if (t != null) { t.localScale *= 0.72f; t.localPosition = V(0f, 0.14f, 0f); return hold; } return Craft.Put(parent, "film_coconut", c => c.With("#7A5030", Craft.Weave).Push(V(0f, 0.17f, 0f)).Ball(V(0.17f, 0.17f, 0.17f), 20, 12).Pop()); }
                case "log": { var t = RealAssets.Env("p_log_v6", parent, 0.4f); return t; }
                case "skiff": case "skiff2": case "skiff3": { var sea = new GameObject("film_skiff").transform; sea.SetParent(parent, false); var top = HullFoam.Float(sea, new Vector2(1.42f, 0.52f)); var t = RealAssets.EnvScaled(kind == "skiff" ? "fn_boat_a" : kind == "skiff2" ? "fn_boat_b" : "fn_boat_c", top, 1.25f); if (t != null) { t.localPosition += Vector3.down * 0.47f; var bob = t.gameObject.AddComponent<Screens.SwimBob>(); bob.Yaw = 3f; bob.Roll = 4f; bob.Rise = 0.05f; bob.Rate = 1.5f; bob.Phase = kind.Length * 1.7f + kind[kind.Length - 1]; } return sea; }      // denizde yüzen yelkenli (kıyıdaki kayık otu ve kumuyla gelir: suda havada duruyordu, 28 Aralık 2026)
                case "boat": { var t = RealAssets.EnvFootprint("p_boat", parent, 2.6f); return t; }
                case "rock": { var t = NatureMeshes.Stone(parent, Logic.Island.RockKind.Boulder, 1, 0.72f, 40f) ?? RealAssets.EnvFootprint("r_boulder", parent, 1.5f); if (t != null) t.localPosition += V(0f, -0.10f, 0f); return t; }      // adadaki kayanın aynısı, tabanı toprağa gömülü (28 Aralık 2026: düz tabanı yamaçta havada görünüyordu)
                case "mushroom": { var t = RealAssets.Env("kr_shroom", parent, 0.7f); return t; }
                case "crystal": { var t = RealAssets.Env("kr_cluster_a", parent, 0.9f); Halo(t, new Color(0.6f, 0.95f, 1f), 1.6f, 0.45f); return t; }
                case "smallcrystal": { var t = RealAssets.Env("kr_cluster_a", parent, 0.4f); Halo(t, new Color(0.45f, 0.85f, 0.95f), 0.8f, 0.2f); return t; }      // mağaranın kristallerinden bir parça; renksiz mercek gündüz ışığında bembeyaz kalıyordu (28 Aralık 2026)
                case "flower": return RealAssets.Env("p_flowers", parent, 0.4f);
                case "stone":
                {
                    var t = Craft.Put(parent, "film_stone", c => c.With("#F2921E", Craft.Shine, 1f, 0.18f).Push(V(0f, 0.08f, 0f), E(0f, 0f, 14f)).Ball(V(0.105f, 0.078f, 0.07f), 28, 16, d => 1f + 0.06f * Mathf.Sin(d.x * 5f + 1f) * Mathf.Cos(d.y * 4f)).Pop());
                    Halo(t, new Color(1f, 0.72f, 0.3f), 0.5f, 0.08f); return t;
                }
                case "lantern":
                {
                    var t = Craft.Put(parent, "film_lantern", c =>
                    {
                        c.With("#6B4A2F", Craft.Wood); c.Push(V(0f, 0.03f, 0f)).Box(V(0.26f, 0.05f, 0.26f), 0.015f).Pop(); c.Push(V(0f, 0.42f, 0f)).Box(V(0.28f, 0.05f, 0.28f), 0.015f).Pop();
                        foreach (var x in new[] { -0.1f, 0.1f }) foreach (var z in new[] { -0.1f, 0.1f }) c.Tube(V(x, 0.05f, z), V(x, 0.4f, z), 0.014f, 0.014f, 8);
                        c.With("#FFE0A0", Craft.Paint, 1f, 0.9f).Push(V(0f, 0.22f, 0f)).Ball(V(0.085f, 0.13f, 0.085f), 18, 12).Pop();
                        c.With("#8A6A44", Craft.Weave).Push(V(0f, 0.5f, 0f)).Ring(0.07f, 0.012f, 20, 8).Pop();      // kulp dik durur, kapağa değer
                    });
                    Halo(t, new Color(1f, 0.8f, 0.45f), 1.5f, 0.22f, true); return t;
                }
                case "pot":
                    return Craft.Put(parent, "film_pot", c =>
                    {
                        c.With("#C9523B", Craft.Shine).Lathe(new[] { Q(0.001f, 0.12f), Q(0.24f, 0.13f), Q(0.36f, 0.24f), Q(0.39f, 0.42f), Q(0.35f, 0.58f), Q(0.38f, 0.62f), Q(0.34f, 0.62f), Q(0.31f, 0.54f) }, 36);
                        c.With("#FFC36B", Craft.Shine, 1f, 0.12f).Lathe(new[] { Q(0.001f, 0.535f), Q(0.16f, 0.54f), Q(0.325f, 0.535f) }, 30);
                        c.With("#F4E3C2", Craft.Paint); foreach (var a in new[] { 0.4f, 2.3f, 4.4f }) c.Push(V(Mathf.Cos(a) * 0.17f, 0.545f, Mathf.Sin(a) * 0.17f)).Ball(V(0.06f, 0.025f, 0.05f), 12, 8).Pop();
                        c.With("#5B3B28", Craft.Wood); foreach (var s in new[] { -1f, 1f }) c.Push(V(s * 0.41f, 0.46f, 0f), E(0f, 90f, 0f)).Ring(0.07f, 0.022f, 18, 8).Pop();
                        for (var i = 0; i < 5; i++) { var a = i * 1.2566f; c.Tube(V(Mathf.Cos(a) * 0.34f, 0.05f, Mathf.Sin(a) * 0.34f), V(-Mathf.Cos(a) * 0.05f, 0.11f, -Mathf.Sin(a) * 0.05f), 0.05f, 0.04f, 10); }
                    });
                case "lid":
                    return Craft.Put(parent, "film_lid", c =>
                    {
                        // dövme teneke: koyu kıvrık kenar, iki kabarık halka, ortada pul ve ahşap topuz
                        c.With("#AEB6BC", Craft.Shine).Lathe(new[] { Q(0.545f, 0.02f), Q(0.51f, 0.075f), Q(0.485f, 0.088f), Q(0.462f, 0.118f), Q(0.438f, 0.118f), Q(0.415f, 0.112f), Q(0.31f, 0.158f), Q(0.288f, 0.182f), Q(0.264f, 0.182f), Q(0.242f, 0.172f), Q(0.12f, 0.203f), Q(0.001f, 0.212f) }, 56);
                        c.With("#767F86", Craft.Shine).Push(V(0f, 0.02f, 0f), E(90f, 0f, 0f)).Ring(0.555f, 0.026f, 56, 10).Pop();
                        c.With("#5F676E", Craft.Shine).Lathe(new[] { Q(0.125f, 0.196f), Q(0.125f, 0.216f), Q(0.105f, 0.226f), Q(0.001f, 0.228f) }, 32);
                        for (var i = 0; i < 4; i++) { var a = i * 1.5708f + 0.4f; c.Push(V(Mathf.Cos(a) * 0.088f, 0.229f, Mathf.Sin(a) * 0.088f)).Ball(V(0.013f, 0.008f, 0.013f), 10, 6).Pop(); }
                        c.With("#8C3B26", Craft.Wood).Lathe(new[] { Q(0.034f, 0.222f), Q(0.030f, 0.258f), Q(0.066f, 0.278f), Q(0.080f, 0.306f), Q(0.062f, 0.336f), Q(0.001f, 0.346f) }, 28);
                    });
                case "bucket":
                    return Craft.Put(parent, "film_bucket", c =>
                    {
                        c.With("#8A6A44", Craft.Wood).Lathe(new[] { Q(0.001f, 0f), Q(0.15f, 0f), Q(0.2f, 0.3f), Q(0.17f, 0.3f), Q(0.15f, 0.2f) }, 24);
                        c.With("#7DBE57", Craft.Paint); for (var i = 0; i < 26; i++) { var a = i * 2.4f; var r = 0.13f * Mathf.Sqrt(i / 26f); c.Tube(V(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r), V(Mathf.Cos(a) * r * 1.9f, 0.42f + 0.05f * Mathf.Sin(i * 3f), Mathf.Sin(a) * r * 1.9f), 0.012f, 0.004f, 5); }
                    });
                case "bell":
                    return Craft.Put(parent, "film_bell", c =>
                    {
                        c.With("#F2B63C", Craft.Shine).Lathe(new[] { Q(0.2f, 0f), Q(0.17f, 0.05f), Q(0.13f, 0.16f), Q(0.1f, 0.25f), Q(0.001f, 0.29f) }, 30);
                        c.With("#8A5A20", Craft.Shine).Push(V(0f, -0.01f, 0f)).Ball(V(0.045f, 0.045f, 0.045f), 14, 10).Pop();
                    });
                case "bellpost":      // çanın asıldığı direk: çan 1,25 m'de, tepesi 1,54
                    return Craft.Put(parent, "film_bellpost", c =>
                    {
                        c.With("#7A5636", Craft.Wood).Tube(V(0.42f, -0.1f, 0f), V(0.42f, 1.86f, 0f), 0.062f, 0.05f, 12); c.Tube(V(0.52f, 1.72f, 0f), V(-0.14f, 1.72f, 0f), 0.042f, 0.034f, 10); c.Tube(V(0.42f, 1.38f, 0f), V(0.12f, 1.70f, 0f), 0.028f, 0.026f, 8);
                        c.With("#C9A46A", Craft.Weave).Tube(V(0f, 1.71f, 0f), V(0f, 1.52f, 0f), 0.013f, 0.013f, 8); foreach (var y in new[] { 1.66f, 1.70f, 1.74f, 1.78f }) c.Push(V(0.42f, y, 0f)).Lathe(new[] { Q(0.052f, -0.018f), Q(0.072f, 0f), Q(0.052f, 0.018f) }, 16).Pop();
                        foreach (var x in new[] { -0.02f, 0.02f }) c.Push(V(x, 1.72f, 0f), E(0f, 0f, 90f)).Lathe(new[] { Q(0.034f, -0.014f), Q(0.052f, 0f), Q(0.034f, 0.014f) }, 14).Pop();
                        c.With("#8B8C88", Craft.Stone); for (var i = 0; i < 5; i++) { var a = i * 1.257f; c.Push(V(0.42f + Mathf.Cos(a) * 0.12f, 0.02f, Mathf.Sin(a) * 0.12f)).Ball(V(0.075f, 0.055f, 0.065f), 12, 8).Pop(); }
                    });
                case "plank":
                    return Craft.Put(parent, "film_plank", c =>
                    {
                        c.With("#B98552", Craft.Wood).Push(V(0f, 0.06f, 0f)).Box(V(1.7f, 0.1f, 0.42f), 0.025f).Pop();
                        c.With("#6E6A66", Craft.Shine); foreach (var x in new[] { -0.72f, 0.72f }) foreach (var z in new[] { -0.11f, 0.11f }) c.Push(V(x, 0.115f, z)).Ball(V(0.022f, 0.012f, 0.022f), 10, 6).Pop();
                    });
                case "parcel":
                    return Craft.Put(parent, "film_parcel", c =>
                    {
                        c.With("#D9B07A", Craft.Paint).Push(V(0f, 0.17f, 0f)).Box(V(0.44f, 0.32f, 0.34f), 0.03f).Pop();
                        c.With("#C9523B", Craft.Cloth).Push(V(0f, 0.17f, 0f)).Box(V(0.07f, 0.335f, 0.355f), 0.01f).Pop(); c.Push(V(0f, 0.17f, 0f)).Box(V(0.455f, 0.335f, 0.07f), 0.01f).Pop();
                        foreach (var s in new[] { -1f, 1f }) c.Push(V(s * 0.06f, 0.37f, 0f), E(0f, 0f, s * 50f)).Ball(V(0.085f, 0.03f, 0.05f), 14, 8).Pop();
                    });
                case "letter": case "page": case "list": case "list8":
                    return Craft.Put(parent, "film_" + kind, c =>
                    {
                        var wide = kind == "letter" ? 0.44f : 0.36f; var tall = kind == "letter" ? 0.3f : 0.5f;
                        c.With("#FFF4DC", Craft.Paint, 1f, 0.12f).Push(V(0f, tall * 0.5f, 0f)).Box(V(wide, tall, 0.02f), 0.008f).Pop();
                        if (kind == "letter")
                        {
                            c.With("#D9B07A", Craft.Paint).Tube(V(-0.2f, 0.28f, 0.012f), V(0f, 0.13f, 0.014f), 0.006f, 0.006f, 6); c.Tube(V(0.2f, 0.28f, 0.012f), V(0f, 0.13f, 0.014f), 0.006f, 0.006f, 6);
                            c.With("#E5484D", Craft.Shine).Push(V(0f, 0.13f, 0.016f)).Ball(V(0.04f, 0.04f, 0.012f), 16, 8).Pop();
                        }
                        else
                        {
                            var list = kind == "list" || kind == "list8"; var stars = kind == "list8" ? 8 : 2; var n = list ? 8 : 5;
                            for (var i = 0; i < n; i++)
                            {
                                var y = tall - 0.06f - i * (tall - 0.1f) / n; var done = list && i < stars; var len = kind == "page" && i == n - 1 ? 0.06f : 0.1f + 0.04f * ((i * 7) % 3);
                                c.With("#8C7456", Craft.Paint).Tube(V(-0.09f, y, 0.014f), V(-0.09f + len + 0.06f, y, 0.014f), 0.006f, 0.006f, 6);
                                if (!list) continue;
                                if (!done) { c.With("#D9C7A4", Craft.Shine).Push(V(-0.135f, y, 0.014f)).Ball(V(0.014f, 0.014f, 0.008f), 10, 6).Pop(); continue; }
                                c.With("#FFA91A", Craft.Shine, 1f, 0.45f); for (var k = 0; k < 5; k++) { var a = k * 72f; var r = E(0f, 0f, a); c.Push(V(-0.135f, y, 0.018f) + r * V(0f, 0.013f, 0f), r).Ball(V(0.0105f, 0.02f, 0.009f), 10, 6).Pop(); }
                            }
                        }
                    });
                case "butterfly":
                {
                    var t = Craft.Put(parent, "film_butterfly", c => { c.With("#4A3B52", Craft.Paint).Push(V(0f, 0.05f, 0f)).Ball(V(0.014f, 0.014f, 0.07f), 10, 8).Pop(); foreach (var s in new[] { -1f, 1f }) c.Tube(V(0f, 0.055f, 0.06f), V(s * 0.03f, 0.1f, 0.11f), 0.004f, 0.003f, 5); });
                    foreach (var s in new[] { -1f, 1f })
                    {
                        var w = Craft.Put(t, s < 0f ? "film_wing_a" : "film_wing_b", c => { c.With("#FF9A3D", Craft.Paint, 1f, 0.15f).Push(V(s * 0.085f, 0f, 0.035f), E(0f, s * -24f, 0f)).Ball(V(0.085f, 0.006f, 0.06f), 16, 8).Pop(); c.With("#FFD166", Craft.Paint, 1f, 0.15f).Push(V(s * 0.065f, 0f, -0.04f), E(0f, s * 30f, 0f)).Ball(V(0.06f, 0.006f, 0.045f), 14, 8).Pop(); });
                        w.localPosition = V(0f, 0.055f, 0f); w.gameObject.AddComponent<FilmFlutter>().Side = s;
                    }
                    t.localScale = Vector3.one * 1.5f; return t;
                }
                case "sign": return Craft.Put(parent, "film_sign", Duk);
                case "bridge": case "bridge1": return Craft.Put(parent, "film_" + kind, c => Bridge(c, kind == "bridge" ? 4 : 1));
                case "ceiling":
                {
                    var t = Craft.Put(parent, "film_ceiling", Ceiling);
                    for (var i = 0; i < 7; i++)   // ters duran kristal kümeleri: dipleri kayanın içinde, uçları aşağıda
                    {
                        var k = new GameObject("k").transform; k.SetParent(t, false); k.localPosition = V((i - 3f) * 0.78f + 0.12f * Mathf.Sin(i * 2.9f), 2.66f + 0.1f * Mathf.Cos(i * 2.1f), 0.24f); k.localRotation = E(0f, i * 57f, 180f + 9f * Mathf.Sin(i * 1.7f));
                        var m = RealAssets.Env("kr_cluster_a", k, 0.66f + 0.26f * Mathf.Abs(Mathf.Sin(i * 1.9f))); if (m != null) Halo(k, i % 2 == 0 ? new Color(0.42f, 0.72f, 0.76f) : new Color(0.66f, 0.5f, 0.78f), 0.85f, -0.3f);      // ters küme: uç kökte, gövde yukarıda (Fit dünya ölçüsüyle oturtur)
                    }
                    return t;
                }
                case "leaf": return Craft.Put(parent, "film_leaf", c => c.With("#6FB04A", Craft.Paint).Leaf(V(0f, 0.05f, -0.16f), Vector3.forward, Vector3.up, 0.34f, 0.15f, 0.4f, 6));
            }
            return null;
        }

        /// <summary>Tosbi'nin köprüsü (kameradan uzağa gider): iki kiriş, ip korkuluk; ortadaki tahtaların <paramref name="gaps"/> tanesi eksik.</summary>
        private static void Bridge(Craft c, int gaps)
        {
            c.With("#7A5636", Craft.Wood); foreach (var x in new[] { -0.68f, 0.68f })
            {
                c.Push(V(x, 0.36f, 0f)).Box(V(0.13f, 0.16f, 2.9f), 0.03f).Pop();
                foreach (var z in new[] { -1.36f, 0f, 1.36f }) c.Tube(V(x * 1.12f, -0.4f, z), V(x * 1.12f, 1.05f, z), 0.06f, 0.05f, 12);
            }
            c.With("#D9B98A", Craft.Weave); foreach (var x in new[] { -0.76f, 0.76f }) foreach (var z in new[] { -1.36f, 0f }) c.Tube(new[] { V(x, 0.98f, z), V(x, 0.86f, z + 0.45f), V(x, 0.86f, z + 0.9f), V(x, 0.98f, z + 1.36f) }, _ => 0.028f, 8);
            c.With("#B98552", Craft.Wood); for (var i = 0; i < 6; i++) { if (gaps == 1 ? i == 3 : i > 0 && i < 5) continue; c.Push(V(0f, 0.49f, (i - 2.5f) * 0.46f), E(0f, (i * 37 % 5 - 2) * 0.8f, 0f)).Box(V(1.7f, 0.1f, 0.42f), 0.025f).Pop(); }
        }

        /// <summary>Mağaranın tavanı: kaya kubbe ve aşağı sarkan ışıklı kristaller (yakın planda bütün kadrajı doldurur).</summary>
        private static void Ceiling(Craft c)
        {
            float Rough(Vector3 d) => 1f + 0.07f * Mathf.Sin(d.x * 9f + d.y * 4f) * Mathf.Cos(d.y * 7f - d.z * 5f) + 0.035f * Mathf.Sin(d.x * 21f - d.y * 17f);
            c.With("#5B5670", Craft.Stone); c.Push(V(0f, 1.7f, -1.3f)).Ball(V(6.6f, 4.2f, 0.75f), 72, 44, Rough).Pop();
            c.With("#6B6480", Craft.Stone); for (var i = 0; i < 9; i++) { var x = (i - 4f) * 0.92f; c.Push(V(x, 2.95f + 0.16f * Mathf.Cos(i * 2.1f), -0.35f), E(0f, i * 40f, 0f)).Ball(V(0.78f, 0.5f + 0.12f * Mathf.Sin(i * 1.7f), 0.42f), 22, 14, Rough).Pop(); }
        }

        /// <summary>Kıskaç'ın yarım tabelası: DÜK.</summary>
        private static void Duk(Craft c)
        {
            c.With("#7A5636", Craft.Wood); foreach (var x in new[] { -0.5f, 0.5f }) c.Tube(V(x, 0f, 0f), V(x, 1.42f, 0f), 0.05f, 0.045f, 12);
            c.With("#C99A62", Craft.Wood).Push(V(0f, 1.08f, 0.05f), E(0f, 0f, -2.5f)).Box(V(1.5f, 0.56f, 0.07f), 0.025f).Pop();
            c.With("#FFF4DC", Craft.Paint, 1f, 0.08f); c.Push(V(0f, 1.08f, 0.095f), E(0f, 180f, 2.5f));   // yazı +z yüzünden okunur (Unity sol elli: dönmezse ters yazılır)
            void T(float x0, float y0, float x1, float y1) => c.Tube(V(x0, y0, 0f), V(x1, y1, 0f), 0.028f, 0.028f, 8);
            // D
            T(-0.62f, -0.15f, -0.62f, 0.15f); var d = new Vector3[9]; for (var i = 0; i < 9; i++) { var a = Mathf.Lerp(Mathf.PI * 0.5f, -Mathf.PI * 0.5f, i / 8f); d[i] = V(-0.62f + 0.2f * Mathf.Cos(a), 0.15f * Mathf.Sin(a), 0f); } c.Tube(d, _ => 0.028f, 8);
            // Ü
            var u = new Vector3[11]; for (var i = 0; i < 11; i++) { var k = i / 10f; u[i] = k < 0.3f ? V(-0.27f, Mathf.Lerp(0.12f, -0.05f, k / 0.3f), 0f) : k > 0.7f ? V(-0.05f, Mathf.Lerp(-0.05f, 0.12f, (k - 0.7f) / 0.3f), 0f) : V(-0.16f - 0.11f * Mathf.Cos((k - 0.3f) / 0.4f * Mathf.PI), -0.05f - 0.1f * Mathf.Sin((k - 0.3f) / 0.4f * Mathf.PI), 0f); }
            c.Tube(u, _ => 0.028f, 8); foreach (var x in new[] { -0.22f, -0.1f }) c.Push(V(x, 0.2f, 0f)).Ball(V(0.032f, 0.032f, 0.02f), 12, 8).Pop();
            // K
            T(0.1f, -0.15f, 0.1f, 0.15f); T(0.12f, 0f, 0.27f, 0.15f); T(0.15f, 0.03f, 0.28f, -0.15f);
            c.Pop();
        }

        /// <summary>Geçici Nur: sarı yağmurluklu Akdeniz foku.</summary>
        private static Transform Seal(Transform parent)
        {
            var t = Craft.Put(parent, "film_nur", c =>
            {
                c.With("#F2B92E", Craft.Shine).Lathe(new[] { Q(0.001f, 0.02f), Q(0.34f, 0.03f), Q(0.37f, 0.2f), Q(0.33f, 0.45f), Q(0.25f, 0.68f), Q(0.17f, 0.8f), Q(0.001f, 0.83f) }, 36);
                c.With("#D99A1C", Craft.Shine).Push(V(0f, 0.775f, 0f), E(90f, 0f, 0f)).Ring(0.18f, 0.035f, 30, 10).Pop();
                c.With("#5B4230", Craft.Shine); foreach (var y in new[] { 0.3f, 0.45f, 0.6f }) c.Push(V(0f, y, 0.365f - (y - 0.2f) * 0.24f)).Ball(V(0.026f, 0.026f, 0.014f), 12, 8).Pop();
                c.With("#8D98A8", Craft.Paint).Push(V(0f, 0.98f, 0f)).Ball(V(0.25f, 0.235f, 0.245f), 32, 20).Pop();
                c.With("#DDE3EA", Craft.Paint); foreach (var x in new[] { -0.062f, 0.062f }) c.Push(V(x, 0.915f, 0.215f)).Ball(V(0.085f, 0.068f, 0.07f), 20, 12).Pop();
                c.With("#2A2F3A", Craft.Shine).Push(V(0f, 0.965f, 0.275f)).Ball(V(0.045f, 0.032f, 0.03f), 16, 10).Pop();
                foreach (var x in new[] { -0.105f, 0.105f }) { c.With("#1E222C", Craft.Shine).Push(V(x, 1.03f, 0.2f)).Ball(V(0.04f, 0.048f, 0.03f), 18, 12).Pop(); c.With("#FFFFFF", Craft.Paint, 1f, 0.4f).Push(V(x + 0.012f, 1.05f, 0.226f)).Ball(V(0.012f, 0.012f, 0.008f), 10, 6).Pop(); }
                c.With("#F0A4A0", Craft.Paint); foreach (var x in new[] { -0.17f, 0.17f }) c.Push(V(x, 0.955f, 0.17f)).Ball(V(0.036f, 0.024f, 0.02f), 12, 8).Pop();
                c.With("#5A6472", Craft.Paint); foreach (var s in new[] { -1f, 1f }) foreach (var a in new[] { -8f, 4f, 16f }) c.Tube(V(s * 0.12f, 0.915f, 0.25f), V(s * 0.27f, 0.915f + a * 0.003f, 0.235f), 0.004f, 0.002f, 5);
                c.With("#F2B92E", Craft.Shine).Lathe(new[] { Q(0.36f, 1.1f), Q(0.34f, 1.115f), Q(0.235f, 1.13f), Q(0.215f, 1.22f), Q(0.13f, 1.3f), Q(0.001f, 1.32f) }, 32);
                foreach (var s in new[] { -1f, 1f }) { c.With("#F2B92E", Craft.Shine).Tube(V(s * 0.2f, 0.7f, 0.04f), V(s * 0.4f, 0.47f, 0.17f), 0.085f, 0.075f, 14); c.With("#7E899A", Craft.Paint).Push(V(s * 0.42f, 0.44f, 0.19f), E(30f, s * 20f, s * 30f)).Ball(V(0.085f, 0.045f, 0.1f), 16, 10).Pop(); }
                c.With("#7E899A", Craft.Paint); foreach (var s in new[] { -1f, 1f }) c.Push(V(s * 0.17f, 0.035f, 0.26f), E(0f, s * 18f, 0f)).Ball(V(0.12f, 0.035f, 0.17f), 18, 10).Pop();
            });
            var lamp = Build("lantern", t); lamp.localPosition = V(0.45f, 0.02f, 0.24f); lamp.localScale = Vector3.one * 0.72f;
            return t;
        }

        private static void Halo(Transform t, Color c, float size, float y, bool ground = false)
        {
            if (t == null) return;
            var g = GainFx.Glow(t, c, 0.3f, false); g.localPosition = Vector3.up * y; g.localScale = Vector3.one * size; GainFx.Pull(g, size * 0.45f); if (ground) GainFx.Fade(g, y);
        }
    }

    /// <summary>Kelebek kanadı: çırpar, konunca yavaşlar.</summary>
    internal sealed class FilmFlutter : MonoBehaviour
    {
        public float Side = 1f;
        private float _t; private Vector3 _last;
        private void Update()
        {
            var moved = (transform.position - _last).sqrMagnitude > 1e-7f; _last = transform.position;
            _t += Time.deltaTime * (moved ? 26f : 4f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Side * (Mathf.Sin(_t) * 38f + 32f));
        }
    }
}
