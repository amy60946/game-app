using Pofi.Logic.Island;
using Pofi.World;
using UnityEngine;

namespace Pofi.Screens
{
    public sealed partial class MapScreen
    {
        /// <summary>Gerçekçi hayvanlar: fauna 0|1 (ada yeniden açılınca) | tortoise [i] | gull [i] | state</summary>
        public string DebugFauna(string arg)
        {
            var a = (arg ?? "").Split(' '); var i = a.Length > 1 && int.TryParse(a[1], out var n) ? n : 0; var k = _world.GetComponentInChildren<Tortoises>(true); var d = _world.GetComponentInChildren<Delights>(true);
            if (a[0] == "0" || a[0] == "1") { Fauna.On = a[0] == "1"; return Fauna.On ? "açık" : "kapalı"; }
            if (a[0] == "tortoise" && k != null && k.Count > 0) { var p = k.At(i); var w = _terrain.NearestWalkable(p.x, p.y - 2.4f); DebugTeleport(w.x, w.z, 0f); }
            if (a[0] == "gull" && d != null) { var p = d.At(i); var w = _terrain.NearestWalkable(p.x, p.y - 4.6f); DebugTeleport(w.x, w.z, 0f); }
            return (Fauna.On ? "açık" : "kapalı") + " · kaplumbağa " + (k != null ? k.Debug(arg) : "yok") + " · martı " + (d != null ? d.Describe() : "yok");
        }
    }
}
