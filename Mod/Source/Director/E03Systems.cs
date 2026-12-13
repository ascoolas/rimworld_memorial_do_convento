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

namespace MemorialDirector
{
    /// <summary>动物换外形：公牛用原版牛（Cow，公的）的身体和动作，只换贴图（MemorialDirector/Animals/Touro/Touro_east…，放大 10%）。
    /// &lt;群演 动物="公牛"/&gt; 自动换上。死了躺在地上也是这身贴图。</summary>
    public static class AnimalSkins
    {
        public class Skin { public string path; public float scale = 1f; }
        static readonly Dictionary<Pawn, Skin> skins = new Dictionary<Pawn, Skin>();
        static readonly Dictionary<string, Graphic> cache = new Dictionary<string, Graphic>();

        /// <summary>剧本里的动物名 → (原版种族 defName, 贴图路径, 缩放)。</summary>
        public static readonly Dictionary<string, (string race, string path, float scale)> aliases = new Dictionary<string, (string, string, float)>
        {
            { "公牛", ("Cow", "MemorialDirector/Animals/Touro/Touro", 1.1f) }, { "斗牛", ("Cow", "MemorialDirector/Animals/Touro/Touro", 1.1f) },
            { "MD_Touro", ("Cow", "MemorialDirector/Animals/Touro/Touro", 1.1f) },
            { "兔子", ("Hare", null, 1f) }, { "野兔", ("Hare", null, 1f) }, { "驴", ("Donkey", null, 1f) }, { "骡子", ("Donkey", null, 1f) },
            { "猪", ("Pig", null, 1f) }, { "乳猪", ("Pig", null, 1f) }, { "小猪", ("Pig", null, 1f) },
            { "羊", ("Sheep", null, 1f) }, { "绵羊", ("Sheep", null, 1f) }, { "羊羔", ("Sheep", null, 1f) },
        };

        public static void Apply(Pawn p, string path, float scale)
        {
            if (p == null || path == null) return;
            skins[p] = new Skin { path = path, scale = scale };
            p.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        public static Graphic GraphicFor(Pawn p, Graphic orig)
        {
            if (p == null || orig == null || !skins.TryGetValue(p, out var s)) return orig;
            if (p.Destroyed && !p.Dead) { skins.Remove(p); return orig; }
            string key = s.path + "|" + orig.drawSize.x;
            if (!cache.TryGetValue(key, out var g))
            {
                g = GraphicDatabase.Get<Graphic_Multi>(s.path, ShaderDatabase.Cutout, orig.drawSize * s.scale, Color.white);
                cache[key] = g;
            }
            return g;
        }
    }

    /// <summary>&lt;破碎 到="130,75" 出="兔子" 数量="12" 组="兔子"/&gt;：把那一格的泥人（或别的布景道具）打碎：
    /// 道具消失，地上一片陶片（MD_Filth_Barro）、一阵尘土；出="兔子" 从里面窜出一群野兔四散奔逃（归到 组 里），
    /// 出="鸽子" 飞出一群鸽子（MD_Pomba_Voo 粒子，往四面八方飞走）。</summary>
    public static class Break
    {
        public static void Execute(Map map, IntVec3 cell, string what, int count, string group, int seed)
        {
            var b = cell.GetThingList(map).OfType<Building>().FirstOrDefault() ??
                    map.listerThings.AllThings.OfType<Building_MDProp>().FirstOrDefault(x => x.OccupiedRect().Contains(cell));
            Vector3 center = b != null ? b.TrueCenter() : cell.ToVector3Shifted();
            if (b != null && !b.Destroyed) b.Destroy(DestroyMode.Vanish);
            var rnd = new System.Random(seed);
            var filth = DefDatabase<ThingDef>.GetNamedSilentFail("MD_Filth_Barro") ?? ThingDefOf.Filth_RubbleRock;
            foreach (var c in GenRadial.RadialCellsAround(cell, 2.2f, true).Where(x => x.InBounds(map) && x.Standable(map)).OrderBy(_ => rnd.Next()).Take(9))
                FilthMaker.TryMakeFilth(c, map, filth, 1);
            for (int i = 0; i < 6; i++) FleckMaker.ThrowDustPuffThick(center + new Vector3((float)rnd.NextDouble() * 1.6f - 0.8f, 0, (float)rnd.NextDouble() * 1.6f - 0.8f), map, 1.6f, new Color(0.72f, 0.45f, 0.30f));
            what = (what ?? "").Trim();
            if (what == "兔子" || what == "野兔" || what == "Hare")
            {
                var race = DefDatabase<ThingDef>.GetNamedSilentFail("Hare"); if (race == null) return;
                group = string.IsNullOrEmpty(group) ? "兔子" : group;
                var rect = CellRect.CenteredOn(cell, 2).ClipInsideMap(map);
                Crowd.SpawnAnimals(map, group, race, count, rect, seed, Rot4.South, 0f, append: false);
                foreach (var p in Crowd.Members(map, group)) Flee(p, cell, rnd);
            }
            else if (what == "鸽子" || what == "鸽" || what == "MD_Pomba")
            {
                var def = DefDatabase<FleckDef>.GetNamedSilentFail("MD_Pomba_Voo"); if (def == null) return;
                Doves(map, center, def, count, -1f, rnd);
            }
        }

        /// <summary>一群鸽子：angle &lt; 0 往四面八方，否则大致往这个方向（0 = 北，90 = 东）。</summary>
        public static void Doves(Map map, Vector3 at, FleckDef def, int count, float angle, System.Random rnd)
        {
            for (int i = 0; i < Mathf.Max(1, count); i++)
            {
                var fd = FleckMaker.GetDataStatic(at + new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f), map, def, 0.9f + (float)rnd.NextDouble() * 0.3f);
                fd.velocityAngle = angle < 0f ? (float)rnd.NextDouble() * 360f : angle + (float)rnd.NextDouble() * 36f - 18f;
                fd.velocitySpeed = 2.6f + (float)rnd.NextDouble() * 1.8f;
                fd.rotation = fd.velocityAngle;
                map.flecks.CreateFleck(fd);
            }
        }

        /// <summary>吓坏了的兔子：往离泥人远的方向冲 10–22 格。</summary>
        static void Flee(Pawn p, IntVec3 from, System.Random rnd)
        {
            var map = p.Map; if (map == null) return;
            float a = (float)(rnd.NextDouble() * Math.PI * 2);
            float d = 10f + (float)rnd.NextDouble() * 12f;
            var dest = (from + new IntVec3(Mathf.RoundToInt(Mathf.Cos(a) * d), 0, Mathf.RoundToInt(Mathf.Sin(a) * d))).ClampInsideMap(map);
            if (!dest.Standable(map)) dest = CellFinder.StandableCellNear(dest, map, 4f);
            if (!dest.IsValid) return;
            var job = JobMaker.MakeJob(JobDefOf.Goto, dest);
            job.locomotionUrgency = LocomotionUrgency.Sprint;
            p.jobs.StartJob(job, JobCondition.InterruptForced);
        }
    }
}
