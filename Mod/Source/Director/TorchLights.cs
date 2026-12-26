using System.Collections.Generic;
using System.Linq;
using Verse;

namespace MemorialDirector
{
    /// <summary>拿着火把（MD_Tocha）的人身上带一团暖光，人走到哪光跟到哪。</summary>
    public static class TorchLights
    {
        static readonly Dictionary<Pawn, Thing> lights = new Dictionary<Pawn, Thing>();
        static ThingDef torchDef, branchDef, lightDef;   // branchDef：燃烧的树枝（E06 SH102），和火把一样带光

        static bool HasTorch(Pawn p)
        {
            var arm = p.equipment?.Primary?.def;
            if (arm != null && (arm == torchDef || arm == branchDef)) return true;
            var held = p.carryTracker?.CarriedThing?.def;
            return held != null && (held == torchDef || held == branchDef);
        }

        public static void Tick(Map map)
        {
            if (map == null || Find.TickManager.TicksGame % 6 != 0) return;
            torchDef = torchDef ?? DefDatabase<ThingDef>.GetNamedSilentFail("MD_Tocha");
            branchDef = branchDef ?? DefDatabase<ThingDef>.GetNamedSilentFail("MD_Tocha_Ramo");
            lightDef = lightDef ?? DefDatabase<ThingDef>.GetNamedSilentFail("MD_Luz_Tocha");
            if (torchDef == null || lightDef == null) return;
            // 白天（天光 ≥ 0.6）火把照不亮地面：不放光。否则开拍那几帧光一冒出来，半边画面忽然变暖（E04 SH23）
            bool day = map.skyManager != null && map.skyManager.CurSkyGlow >= 0.6f;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (day || !p.RaceProps.Humanlike || p.Dead || !HasTorch(p)) continue;
                lights.TryGetValue(p, out var l);
                if (l != null && !l.Destroyed && l.Position == p.Position && l.Map == map) continue;
                // 格子上已有别的建筑（门、桌、道具）就先不挪，免得新放的光把它挤掉；走过去再跟上
                if (p.Position.GetThingList(map).Any(t => t is Building && t.def != lightDef)) continue;
                if (l != null && !l.Destroyed) l.Destroy(DestroyMode.Vanish);
                lights[p] = GenSpawn.Spawn(ThingMaker.MakeThing(lightDef), p.Position, map);
            }
            foreach (var kv in lights.ToList())
            {
                var p = kv.Key;
                if (!day && p != null && p.Spawned && p.Map == map && !p.Dead && HasTorch(p)) continue;
                if (kv.Value != null && !kv.Value.Destroyed) kv.Value.Destroy(DestroyMode.Vanish);
                lights.Remove(p);
            }
            // 读档后留在地图上的旧火把光（字典里没有）收走
            if (Find.TickManager.TicksGame % 120 == 0)
                foreach (var t in map.listerThings.ThingsOfDef(lightDef).ToList())
                    if (!lights.ContainsValue(t)) t.Destroy(DestroyMode.Vanish);
        }
    }
}
