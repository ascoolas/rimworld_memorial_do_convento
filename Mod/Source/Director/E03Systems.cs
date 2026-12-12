using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>&lt;尾随 角色="巴尔塔萨" 目标="布里蒙达" 距离="2"/&gt;：一直走在目标身后 N 步，踩目标走过的格子（E03 S04 散步：她在前，他在后）。
    /// &lt;尾随 角色="…" 停="是"/&gt; 停下。目标停下时他也停在身后，面向目标。目标用 速度/到达 走，他就用同样的每格用时。</summary>
    public static class Tail
    {
        class Run { public Pawn f, lead; public int dist; public List<IntVec3> trail = new List<IntVec3>(); public IntVec3 goal = IntVec3.Invalid; }
        static readonly List<Run> runs = new List<Run>();

        public static void Clear() => runs.Clear();
        public static void Stop(Pawn f) => runs.RemoveAll(r => r.f == f);
        public static bool IsTailing(Pawn p) => runs.Any(r => r.f == p);

        public static void Start(Pawn f, Pawn lead, int dist)
        {
            Stop(f);
            var r = new Run { f = f, lead = lead, dist = Mathf.Max(1, dist) };
            // 起始的“脚印”：从跟随者到目标的一条直线，这样一开始就有路可踩
            foreach (var c in GenSight.PointsOnLineOfSight(f.Position, lead.Position)) r.trail.Add(c);
            if (r.trail.Count == 0 || r.trail[0] != f.Position) r.trail.Insert(0, f.Position);
            if (r.trail[r.trail.Count - 1] != lead.Position) r.trail.Add(lead.Position);
            runs.Add(r);
        }

        public static void Tick(Stage stage)
        {
            if (runs.Count == 0 || stage == null || stage.runner == null) return;
            if (Find.TickManager.TicksGame % 6 != 0) return;
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                var r = runs[i];
                if (r.f == null || r.lead == null || !r.f.Spawned || !r.lead.Spawned || r.f.Dead) { runs.RemoveAt(i); continue; }
                var lp = r.lead.Position;
                if (r.trail[r.trail.Count - 1] != lp)
                {
                    // 目标一步可能跨过不止一格（瞬移、上道具）：补直线
                    var last = r.trail[r.trail.Count - 1];
                    foreach (var c in GenSight.PointsOnLineOfSight(last, lp)) if (c != last) r.trail.Add(c);
                    if (r.trail[r.trail.Count - 1] != lp) r.trail.Add(lp);
                    // 走回头路时把绕出去的那段剪掉（她转身往回走，他让开一步而不是跟着绕圈）
                    int idx = r.trail.IndexOf(lp);
                    if (idx >= 0 && idx < r.trail.Count - 1) r.trail.RemoveRange(idx + 1, r.trail.Count - idx - 1);
                    if (r.trail.Count > 400) r.trail.RemoveRange(0, r.trail.Count - 400);
                }
                int k = r.trail.Count - 1 - r.dist;
                if (k < 0) continue;
                var want = r.trail[k];
                var st = stage.GetState(r.f);
                if (want == r.f.Position)
                {
                    r.goal = want;
                    if (!r.f.pather.Moving) { st.faceTarget = r.lead; }
                    continue;
                }
                if (want == r.goal && r.f.pather.Moving) continue;
                if (!want.Standable(r.f.Map) || !r.f.CanReach(want, PathEndMode.OnCell, Danger.Deadly)) continue;
                r.goal = want;
                var ls = stage.GetState(r.lead);
                var job = JobMaker.MakeJob(JobDefOf.Goto, want);
                job.locomotionUrgency = LocomotionUrgency.Walk;
                float tpc = ls.ticksPerCell > 0f ? ls.ticksPerCell : 0f;
                // 落后太多就快一点追上
                int lag = (int)(r.f.Position - want).LengthHorizontal;
                if (tpc > 0f && lag > 2) tpc *= 0.75f;
                st.fixedTicksPerCell = tpc; st.ticksPerCell = tpc; st.arriveTick = 0;
                st.faceTarget = r.lead;
                stage.GiveDirectedJob(r.f, job);
            }
        }
    }
}

namespace MemorialDirector
{
    /// <summary>&lt;改名 角色="布里蒙达" 名="布里蒙达·七个月亮"/&gt;：名牌上显示的名字（昵称）当场改掉（E03 SH75 神父给她起名）。
    /// 默认只在这条剧本里有效，下一条剧本开拍时改回原名；写 保留="是" 就一直用新名字（演员卡不改）。</summary>
    public static class Rename
    {
        static readonly Dictionary<Pawn, string> original = new Dictionary<Pawn, string>();

        public static void Apply(Pawn p, string nick, bool keep)
        {
            if (!(p.Name is NameTriple t)) { p.Name = new NameSingle(nick); return; }
            if (!keep && !original.ContainsKey(p)) original[p] = t.Nick;
            if (keep) original.Remove(p);
            p.Name = new NameTriple(t.First, nick, t.Last);
        }

        /// <summary>开拍新剧本、停拍时调用：临时改的名字恢复。</summary>
        public static void Clear()
        {
            foreach (var kv in original)
                if (kv.Key != null && kv.Key.Name is NameTriple t) kv.Key.Name = new NameTriple(t.First, kv.Value, t.Last);
            original.Clear();
        }
    }
}
