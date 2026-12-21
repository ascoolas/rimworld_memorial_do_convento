using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// &lt;昏倒 角色="…" 状态="倒|起"/&gt;：原版“倒地不起”（像心脏病发作）。加一个只让人倒地、不让爬的 hediff（MD_Desmaio），
    /// 原版就会让他侧倒在原格、隔一会儿挣扎扭动一下（PawnDownedWiggler），不会自己站起来；状态=起 或下一镜开拍时拿掉。
    /// 原版倒地头上隔几秒冒一个“倒地”小图标，片场不要：每 tick 把计时往后推。
    /// </summary>
    public static class Faint
    {
        static HediffDef def;
        static HediffDef Def => def ?? (def = DefDatabase<HediffDef>.GetNamedSilentFail("MD_Desmaio"));
        static readonly AccessTools.FieldRef<PawnDownedWiggler, int> iconTicks = AccessTools.FieldRefAccess<PawnDownedWiggler, int>("ticksToIncapIcon");

        public static void Down(Pawn p)
        {
            if (p == null || p.Dead || Def == null || p.health.hediffSet.HasHediff(Def)) return;
            var st = Stage.Instance != null && Stage.IsActor(p) ? Stage.Instance.GetState(p) : null;
            if (st != null) Performance.SetPose(p, st, "站");   // 先清掉导演的坐/跪姿，免得和原版倒地抢姿势
            p.pather?.StopDead();
            p.health.AddHediff(HediffMaker.MakeHediff(Def, p));
        }

        public static void Up(Pawn p)
        {
            if (p == null || Def == null) return;
            var h = p.health?.hediffSet?.GetFirstHediffOfDef(Def);
            if (h != null) p.health.RemoveHediff(h);
        }

        public static void Tick(Map map)
        {
            if (map == null || Def == null) return;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (!p.Downed || !p.health.hediffSet.HasHediff(Def)) continue;
                var w = p.Drawer?.renderer?.wiggler;
                if (w != null) iconTicks(w) = 9999;
            }
        }

        public static void Clear(Map map)
        {
            if (map == null || Def == null) return;
            foreach (var p in map.mapPawns.AllPawnsSpawned.ToList()) Up(p);
        }
    }
}
