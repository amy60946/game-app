namespace Pofi.Logic.Island
{
    /// <summary>Pus'un günün yeri (saklambaç ve yağmur): sabit köşeler sırayla. Hepsine yürüyerek varılır (StoryTests).</summary>
    public static class PusPlaces
    {
        public static readonly (float x, float z)[] All = { (44f, -20f), (-38f, -9f), (8f, -19f), (38f, 14f), (19f, -4f), (-14f, -26f), (28f, 8f) };

        public static (float x, float z) Today(IslandTerrain terrain, int day)
        {
            var p = All[((day % All.Length) + All.Length) % All.Length];
            return terrain.NearestWalkable(p.x, p.z, 8f);
        }
    }
}
