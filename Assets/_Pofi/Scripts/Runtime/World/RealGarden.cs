using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Bahçenin gerçek zemini (26 Aralık 2026, görsel yenileme): adanın çimeni, toprağı ve çimen telleri; yatakların çevresinde basılmış patika, çit dibinde
    /// kır çiçekleri, çitin ardında adanın ağaçları. Yatak, çit, seracık ve korkuluk <see cref="GardenSet"/>'te kalır.
    /// </summary>
    internal sealed class RealGarden : MonoBehaviour
    {
        private readonly List<Object> _own = new List<Object>();
        private static float H(int i) { var x = Mathf.Sin(i * 73.1f + 0.9f) * 43758.5f; return x - Mathf.Floor(x); }
        private static float N(float x, float z) => 0.5f + 0.25f * Mathf.Sin(x * 2.1f + Mathf.Sin(z * 1.7f) * 1.4f) + 0.25f * Mathf.Sin(z * 2.7f - x * 0.9f);

        /// <summary>Patikaya uzaklık (m): yatakların önünden, arasından ve iki yanından geçen toprak yol.</summary>
        private static float Path(float x, float z)
        {
            var cross = Mathf.Abs(x) < 3.2f ? Mathf.Abs(z - 0.32f) - 0.20f : 9f; var front = Mathf.Abs(z + 1.75f) - 0.38f; var lane = z > -2f && z < 3.4f ? Mathf.Abs(Mathf.Abs(x) - 1.01f) - 0.13f : 9f;
            return Mathf.Max(0f, Mathf.Min(cross, Mathf.Min(front, lane)) + 0.05f * Mathf.Sin(x * 5f + z * 3f));
        }
        private static bool Bed(float x, float z) => Mathf.Abs(x) < 3.05f && (Mathf.Abs(z + 0.55f) < 0.60f || Mathf.Abs(z - 1.15f) < 0.60f);
        /// <summary>Yapıların tabanı: seracık, kovan, fıçı ve kapıdaki taşlar (çimen içinden geçmesin).</summary>
        private static bool Built(float x, float z) => (Mathf.Abs(x + 3.7f) < 1.15f && Mathf.Abs(z - 3.6f) < 0.95f) || (x + 3.55f) * (x + 3.55f) + (z - 1f) * (z - 1f) < 0.16f;

        public void Make(Transform root)
        {
            Color grassA = UI.Theme.Hex("#66903F"), grassB = UI.Theme.Hex("#86AC55"), dirtA = UI.Theme.Hex("#B89D71"), dirtB = UI.Theme.Hex("#CDB489");
            SetGround.Lay(root, new Rect(-17f, -8f, 34f, 30f), 0.30f, GardenSet.GroundY, (x, z) => { var n = N(x, z); var c = Color.Lerp(Color.Lerp(grassA, grassB, n), Color.Lerp(dirtA, dirtB, n), Mathf.Clamp01(1.1f - Path(x, z) * 5f)); c.a = 0f; return c; },
                (x, z) => new Vector2(Path(x, z), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.8f, 7.5f, z)) * 0.9f), _own);
            SetGround.Blades(root, new Rect(-9.5f, -5.5f, 19f, 15f), ViewCare.Level >= Logic.App.ViewQuality.Full ? 0.27f : 0.34f, GardenSet.GroundY, (x, z) => Bed(x, z) || Built(x, z) ? 0f : Mathf.Clamp01((Path(x, z) - 0.06f) * 3.4f), 3.2f, _own);
            var plants = new List<Plant>();
            for (var i = 0; i < 150; i++)
            {
                // çit dibi ve köşeler: bahçenin ortası (yataklar, Okti, araç gereç) açık kalır
                var x = (H(i) - 0.5f) * 17f; var z = -4.4f + 12.5f * H(i + 300); var edge = Mathf.Abs(x) > 4.1f || z > 3.7f; if (!edge || Path(x, z) < 0.35f || Built(x, z)) continue; var k = H(i + 600);
                var kind = k < 0.26f ? PlantKind.Daisy : k < 0.42f ? PlantKind.Marigold : k < 0.56f ? PlantKind.Poppy : k < 0.68f ? PlantKind.Lupin : k < 0.80f ? PlantKind.Clover : k < 0.92f ? PlantKind.TallGrass : PlantKind.Fern;
                plants.Add(new Plant { Kind = kind, X = x, Z = z, Yaw = 360f * H(i + 900), Scale = 0.70f + 0.40f * H(i + 1200), Tone = H(i + 1500) });
            }
            SetGround.Plants(root, plants, GardenSet.GroundY, _own);
            for (var i = 0; i < 9; i++) { var x = (H(i + 70) - 0.5f) * 5.6f; var z = i % 3 == 0 ? 0.32f : -1.75f + 0.4f * (H(i + 90) - 0.5f); var s = NatureMeshes.Stone(root, RockKind.Slab, i, 0.15f + 0.07f * H(i + 110), i * 47f); if (s == null) continue; s.localPosition = new Vector3(x, GardenSet.GroundY(x, z) - 0.045f, z); s.localScale = new Vector3(1f, 0.5f, 1f); }
            string[] trees = { "t_round0", "t_pine0", "t_birch", "t_round2", "t_blossom", "t_cypress", "t_round1", "t_pine1", "t_birch" };
            for (var i = 0; i < 13; i++) { var x = -11.5f + 23f * i / 12f + 0.9f * (H(i + 20) - 0.5f); var z = 7.2f + 3.4f * H(i + 40); Tree(root, trees[i % trees.Length], x, z, 4.6f + 1.8f * H(i + 60), 360f * H(i + 80)); }
            foreach (var (x, z, s) in new[] { (-6.6f, 5.3f, 0.8f), (-1.2f, 5.6f, 0.7f), (2.6f, 5.4f, 0.75f), (6.4f, 5.0f, 0.9f), (-6.4f, 1.4f, 0.7f), (6.7f, 0.6f, 0.75f) }) Tree(root, "t_bush", x, z, s, x * 53f);
        }

        private static void Tree(Transform root, string id, float x, float z, float size, float yaw) { var t = RealAssets.EnvScaled(id, root, size, yaw); if (t != null) t.localPosition = new Vector3(x, GardenSet.GroundY(x, z) - 0.05f, z); }

        private void OnDestroy() { foreach (var o in _own) if (o != null) Destroy(o); }
    }
}
