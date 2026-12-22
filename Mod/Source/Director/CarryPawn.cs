using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// &lt;搬运 角色="巴尔塔萨" 人="布里蒙达"/&gt;（E05 SH95）：把睡着/昏倒的人抱起来，用原版“搬运倒地的人”的画法抱在身上，可以接着 &lt;走&gt;。
    /// 被抱的人先用原版倒地不起（同 &lt;昏倒&gt;），所以画出来是软软地横在怀里，不会自己挣扎走开。
    /// &lt;搬运 角色 停="是" 到="x,z"/&gt;：放下（到 不写就放在脚边），放下后仍躺着；要起来写 &lt;昏倒 状态=起&gt;。
    /// 下一镜开场：还抱着的人自动放回地上并恢复。
    /// </summary>
    public static class CarryPawn
    {
        static readonly List<Pawn> carriers = new List<Pawn>();

        public static void Pick(Pawn a, Pawn b)
        {
            if (a == null || b == null || a == b || !b.Spawned) return;
            if (a.carryTracker.CarriedThing != null) { Held.Recover(a); Held.Forget(a); a.carryTracker.DestroyCarriedThing(); }
            if (!b.Downed) Faint.Down(b);
            int n = a.carryTracker.TryStartCarry(b, 1, false);
            if (n <= 0 || a.carryTracker.CarriedThing != b) { Log.Warning($"[导演] 搬运：{a.LabelShort} 没能抱起 {b.LabelShort}。"); return; }
            if (!carriers.Contains(a)) carriers.Add(a);
            Log.Message($"[导演] 搬运：{a.LabelShort} 抱起 {b.LabelShort}。");
        }

        public static void Put(Pawn a, IntVec3? at)
        {
            if (a == null || !(a.carryTracker.CarriedThing is Pawn b)) return;
            var cell = at ?? a.Position;
            a.carryTracker.TryDropCarriedThing(cell, ThingPlaceMode.Near, out _);
            carriers.Remove(a);
            if (b.Spawned) b.Rotation = Rot4.South;
        }

        public static void Clear(Map map)
        {
            foreach (var a in carriers.ToArray())
                if (a != null && a.Spawned && a.carryTracker.CarriedThing is Pawn b) { Put(a, null); Faint.Up(b); }
            carriers.Clear();
        }
    }
}
