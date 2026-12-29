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

        public static bool IsFainted(Pawn p) => p != null && Def != null && p.health?.hediffSet != null && p.health.hediffSet.HasHediff(Def);

        public static void Down(Pawn p)
        {
            if (p == null || p.Dead || Def == null) { Log.Warning("[导演] 昏倒：没找到人或缺 MD_Desmaio。"); return; }
            if (!IsFainted(p))
            {
                var st = Stage.Instance != null && Stage.IsActor(p) ? Stage.Instance.GetState(p) : null;
                if (st != null) Performance.SetPose(p, st, "站");   // 先清掉导演的坐/跪姿，免得和原版倒地抢姿势
                p.pather?.StopDead();
                p.health.AddHediff(HediffMaker.MakeHediff(Def, p));
            }
            if (!p.Downed)
            {
                // 原版没自己判倒地：先让它重新检查一次，还不倒就直接调原版 MakeDowned
                try { AccessTools.Method(typeof(Pawn_HealthTracker), "CheckForStateChange")?.Invoke(p.health, new object[] { null, null }); }
                catch (System.Exception e) { Log.Warning("[导演] 昏倒 CheckForStateChange：" + e.Message); }
            }
            if (!p.Downed)
            {
                try { AccessTools.Method(typeof(Pawn_HealthTracker), "MakeDowned")?.Invoke(p.health, new object[] { null, p.health.hediffSet.GetFirstHediffOfDef(Def) }); }
                catch (System.Exception e) { Log.Warning("[导演] 昏倒 MakeDowned：" + e.Message); }
            }
            if (p.Downed) Log.Message($"[导演] 昏倒：{p.LabelShort} 倒地。");
            else Log.Warning($"[导演] 昏倒：{p.LabelShort} 加了昏厥但原版没让他倒地。");
        }

        public static void Up(Pawn p)
        {
            if (p == null || Def == null) return;
            var h = p.health?.hediffSet?.GetFirstHediffOfDef(Def);
            if (h == null) return;
            p.health.RemoveHediff(h);
            if (p.Downed)
                try { AccessTools.Method(typeof(Pawn_HealthTracker), "MakeUndowned")?.Invoke(p.health, new object[] { null }); } catch { }
            // 同一刻接着写的 <姿势 跪>、<上道具> 要有人接：马上回到待命，不让原版派活走开
            if (!p.Downed && p.Spawned) Stage.TryStartHold(p);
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
