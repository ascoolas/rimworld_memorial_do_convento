using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;

namespace MemorialDirector
{
    /// <summary>
    /// 开拍后的“闲人”：本条剧本没有点名的人（不在 角色/对象/目标… 里，也不在剧本用到的群演组里），
    /// 不再“听候导演安排”僵在原地，而是各忙各的：有人路过，有人站着聊，有人停下看摊子，有人歇一会儿再走（见 Mind）。
    /// 不干活、不吃饭、不碰布景（只走路和站着）。拍完、停下或读档后又回到待命。
    /// </summary>
    public static class Extras
    {
        static readonly string[] castKeys = { "角色", "对象", "目标", "坐骑", "尸体", "来自", "面向", "到", "去", "对准", "队列", "反应" };
        static HashSet<string> castNames;          // null = 没在拍
        static HashSet<string> castGroups;
        static readonly Dictionary<Pawn, bool> cache = new Dictionary<Pawn, bool>();
        static readonly Dictionary<Pawn, IntVec3> home = new Dictionary<Pawn, IntVec3>();

        public static bool Active => castNames != null;

        public static void Begin(Script script)
        {
            RestoreHidden();
            castNames = new HashSet<string>(); castGroups = new HashSet<string>();
            cache.Clear(); home.Clear(); frozen.Clear(); minds.Clear(); crowd = 0; beganAt = Find.TickManager.TicksGame; allStill = false; stillRect = null;
            var passerGroups = new HashSet<string>();
            foreach (var c in script.cues)
            {
                if (c.kind == CommandKind.Crowd && c.Has("组"))
                {
                    if (c.Get("活动") == "路人") passerGroups.Add(c.Get("组")); else castGroups.Add(c.Get("组"));
                }
                foreach (var k in castKeys)
                {
                    var v = c.Get(k);
                    if (string.IsNullOrEmpty(v)) continue;
                    foreach (var part in v.Split('|', '、', ';', '；'))
                    {
                        var n = part.Trim();
                        if (n.Length == 0) continue;
                        if (Crowd.IsGroupRef(n)) castGroups.Add(Crowd.GroupName(n));
                        else castNames.Add(n);
                    }
                }
            }
            castGroups.ExceptWith(passerGroups);   // 路人组：剧本里就算提到也按闲人处理（自由活动）
        }

        /// <summary>路人组生成后：每人按种子定好自己的打算（同一条剧本每次重拍打算都一样），朝向随机。</summary>
        public static void StartPassers(List<Pawn> pawns, int seed)
        {
            if (castNames == null || pawns == null) return;
            int i = 0;
            var fresh = new List<Pawn>();
            foreach (var p in pawns)
            {
                i++;
                if (p == null || !p.Spawned || p.Dead || minds.ContainsKey(p)) continue;   // 追加的群演会带着整组再来一遍：已经有打算的不重来
                cache[p] = true;
                var m = minds[p] = new Mind(seed * 31 + i * 7919, seed % 360 + i);
                p.Rotation = new Rot4(m.rnd.Next(4));
                fresh.Add(p);
            }
            foreach (var p in fresh) Start(p);
        }

        public static void End() { RestoreHidden(); castNames = null; castGroups = null; cache.Clear(); home.Clear(); minds.Clear(); frozen.Clear(); allStill = false; stillRect = null; }

        /// <summary>开拍中、而且这个人没被剧本点名。</summary>
        public static bool IsExtra(Pawn p)
        {
            if (castNames == null || p == null) return false;
            if (cache.TryGetValue(p, out var v)) return v;
            var stage = Stage.Instance;
            bool cast = false;
            var g = stage?.GroupOf(p);
            if (g != null && castGroups.Contains(g)) cast = true;
            else
            {
                var card = stage?.CardOf(p);
                foreach (var n in castNames)
                    if (n == p.ThingID || (card != null && string.Equals(card, n, StringComparison.OrdinalIgnoreCase)) || Commands.NameMatchesPublic(p, n)) { cast = true; break; }
            }
            cache[p] = !cast;
            return !cast;
        }

        // ---------------- 每个闲人自己的打算 ----------------
        // 2027-01-01 Arend（E06 SH38）：原来一入镜就朝“离镜头中心远”的方向走，左边的往左、右边的往右，一眼看出是被安排着散开。
        // 现在走哪边和镜头无关：每人有自己的方向，一路走下去（不来回折返）；有人先站一会儿，有人两三个一起走，有人聊天，有人看摊子。
        // 2026-12-11 的规矩还在：不撞、不贴着剧本里的人走，不在镜头里反复出入（出了画就不再回来），不在镜头里没完没了地站着。

        enum Doing { Fresh, Walking, Standing }

        class Mind
        {
            public readonly System.Random rnd;
            public Doing doing = Doing.Fresh;
            public float heading = float.NaN;       // 往哪边走（度，0 = 北），和镜头无关
            public readonly float first;            // 头一回往哪边：一人接一人错开 137.5 度，四面八方都有，不会碰巧一片人同向
            public readonly bool slow;              // 有人慢悠悠，有人赶路
            public int until;                       // 站到什么时候
            public Rot4 face = Rot4.Invalid;        // 站着时朝哪
            public IntVec3 then = IntVec3.Invalid;  // 走到这格以后要站着（聊天、看摊子）
            public int thenTicks; public Rot4 thenFace = Rot4.Invalid;
            public int talk;                        // 正和人聊到什么时候（别人别来插）
            public int seenAt = -1;                 // 第一次入镜的时刻
            public bool gone;                       // 入过镜、又走出去了
            public bool entering;                   // 正从画面外走进来
            public Mind(int seed, int n) { rnd = new System.Random(seed); first = Mathf.Repeat(n * 137.5f + ((float)rnd.NextDouble() - 0.5f) * 40f, 360f); slow = rnd.NextDouble() < 0.55; }
            public int Ticks(float a, float b) => Mathf.RoundToInt(60f * Mathf.Lerp(a, b, (float)rnd.NextDouble()));
            public bool Roll(double k) => rnd.NextDouble() < k;
        }

        static readonly Dictionary<Pawn, Mind> minds = new Dictionary<Pawn, Mind>();
        static int beganAt, crowd;                  // crowd：开场时画面里有多少闲人（后来的人不超过这个数，街上不会越来越挤）

        static Mind MindOf(Pawn p)
        {
            if (!minds.TryGetValue(p, out var m)) minds[p] = m = new Mind(p.thingIDNumber * 7919 + beganAt, minds.Count);
            return m;
        }

        /// <summary>给闲人找下一件事。</summary>
        public static Job NextJob(Pawn p)
        {
            if (!home.TryGetValue(p, out var h)) { h = p.Position; home[p] = h; }
            if (Still(p)) return Stand(600, Rot4.Invalid);
            var map = p.Map; var m = MindOf(p); int now = Find.TickManager.TicksGame;
            if (now - beganAt < 5) { var w = JobMaker.MakeJob(JobDefOf.Wait); w.expiryInterval = 6 + m.rnd.Next(20); return w; }   // 等这一条的机位先摆好，再看谁在画面里
            Look(p, m, map);

            // 走到摊子前、走到熟人跟前了：站下
            if (m.then.IsValid)
            {
                bool there = p.Position == m.then;
                m.then = IntVec3.Invalid;
                if (there) { m.doing = Doing.Standing; m.until = now + m.thenTicks; m.face = m.thenFace; }
            }
            if (m.until > now) return Stand(m.until - now, m.face);

            bool inView = m.seenAt >= 0 && !m.gone;
            bool longStay = inView && now - m.seenAt > 720;      // 在镜头里 12 秒了：别再站，接着走
            // 离镜头很远的人：看不见，在自己附近挪挪就行（省寻路）
            if (!inView && !View(map, 30).Contains(p.Position)) return Potter(p, m, h);

            if (m.doing == Doing.Fresh)
            {
                // 开场：有人已经在路上，有人过一会儿才动身，有人在聊，有人在看东西
                double r = m.rnd.NextDouble();
                if (r >= 0.42 && r < 0.62) return Pause(m, 0.6f, 6f);
                if (r >= 0.62 && r < 0.82) { var j = Chat(p, m, map); if (j != null) return j; return Pause(m, 1f, 7f); }
                if (r >= 0.82) { var j = Browse(p, m, map); if (j != null) return j; return Pause(m, 2f, 8f); }
            }
            else if (m.doing == Doing.Walking && !longStay)
            {
                // 走完一段：多半接着走；也会停一下、看看摊子、碰见熟人聊两句
                double r = m.rnd.NextDouble();
                if (r < 0.14) return Pause(m, 0.8f, 3f);
                if (r < 0.24) { var j = Browse(p, m, map); if (j != null) return j; }
                else if (r < 0.32) { var j = Chat(p, m, map); if (j != null) return j; }
            }
            return Walk(p, m, map) ?? Potter(p, m, p.Position);
        }

        static Job Stand(int ticks, Rot4 face)
        {
            var j = JobMaker.MakeJob(JobDefOf.Wait);
            j.expiryInterval = Mathf.Max(30, ticks);
            if (face.IsValid) j.overrideFacing = face;
            return j;
        }

        static Job Pause(Mind m, float a, float b)
        {
            int t = m.Ticks(a, b);
            m.doing = Doing.Standing; m.until = Find.TickManager.TicksGame + t;
            m.face = m.Roll(0.5) ? new Rot4(m.rnd.Next(4)) : Rot4.Invalid;
            return Stand(t, m.face);
        }

        static Job Go(Mind m, IntVec3 c)
        {
            var go = JobMaker.MakeJob(JobDefOf.GotoWander, c);
            go.locomotionUrgency = m.slow ? LocomotionUrgency.Amble : LocomotionUrgency.Walk;
            m.doing = Doing.Walking; m.until = 0; m.face = Rot4.Invalid;
            return go;
        }

        /// <summary>沿自己的方向走一段。方向只由这个人自己定；前面是墙、会撞上剧本里的人时，才往旁边偏。</summary>
        static Job Walk(Pawn p, Mind m, Map map)
        {
            bool first = float.IsNaN(m.heading);
            float want = first ? m.first : m.heading + ((float)m.rnd.NextDouble() - 0.5f) * 40f;
            float side = m.Roll(0.5) ? 1f : -1f;
            bool inView = m.seenAt >= 0 && !m.gone;
            bool room = m.gone ? false : inView || CanEnter(map);
            for (int k = 0; k < 15; k++)
            {
                float ang = want + side * ((k + 1) / 2) * 25f * (k % 2 == 0 ? 1f : -1f);
                var c = Ahead(p, m, map, ang, room, out bool enters);
                if (!c.IsValid) continue;
                m.heading = Mathf.Repeat(ang, 360f);
                m.entering = enters;
                if (first && m.Roll(0.25)) Together(p, m, map);
                return Go(m, c);
            }
            return null;
        }

        static IntVec3 Ahead(Pawn p, Mind m, Map map, float ang, bool room, out bool enters)
        {
            enters = false;
            var dir = Quaternion.AngleAxis(ang, Vector3.up) * Vector3.forward;
            var from = p.Position.ToVector3Shifted();
            for (float d = m.rnd.Next(14, 34); d >= 6f; d -= 3f)
            {
                var c = (from + dir * d).ToIntVec3();
                if (!Free(p, c, map) || !SameOpenGround(p, c, map)) continue;
                if (NearCast(p, c, map, m.slow ? 1.4f : 2.1f)) continue;
                bool crosses = (m.seenAt < 0 || m.gone) && CrossesView(p.Position, c, map);
                if (crosses && !room) continue;
                enters = crosses;
                return c;
            }
            return IntVec3.Invalid;
        }

        static bool Free(Pawn p, IntVec3 c, Map map) =>
            c.InBounds(map) && c != p.Position && c.Standable(map) && c.GetFirstPawn(map) == null && !Procession.InCorridor(c);

        /// <summary>同一间屋子（或都在露天）、中间没有墙、走得到：不会为了走直线绕进屋里、开别人的门。</summary>
        static bool SameOpenGround(Pawn p, IntVec3 c, Map map) =>
            c.GetRoom(map) == p.GetRoom() && GenSight.LineOfSight(p.Position, c, map) && p.CanReach(c, PathEndMode.OnCell, Danger.None);

        static bool CrossesView(IntVec3 a, IntVec3 b, Map map)
        {
            var v = View(map, 2);
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a).LengthHorizontal / 2f));
            for (int i = 0; i <= n; i++)
                if (v.Contains(Vector3.Lerp(a.ToVector3Shifted(), b.ToVector3Shifted(), i / (float)n).ToIntVec3())) return true;
            return false;
        }

        /// <summary>照这样走（speed = 0 就是站着）会不会从剧本里的人身边擦过：两边都按匀速往前推，近到 1.8 格以内算会。</summary>
        static bool NearCast(Pawn p, IntVec3 to, Map map, float speed)
        {
            var a = p.Position.ToVector3Shifted(); var b = to.ToVector3Shifted();
            float time = speed > 0f ? Mathf.Min(20f, (b - a).magnitude / speed) : 6f;
            foreach (var q in map.mapPawns.AllPawnsSpawned)
            {
                if (q == p || q.Dead || !q.RaceProps.Humanlike || IsExtra(q) || (q.Position - p.Position).LengthHorizontal > 60f) continue;
                var qa = q.DrawPos; qa.y = a.y;
                bool moves = q.pather != null && q.pather.Moving && q.pather.Destination.IsValid;
                var qb = moves ? q.pather.Destination.Cell.ToVector3Shifted() : qa; qb.y = a.y;
                float near = (a - qa).magnitude;
                for (float t = 0.5f; t <= time; t += 0.5f)
                {
                    float d = (Vector3.MoveTowards(a, b, t * speed) - Vector3.MoveTowards(qa, qb, t * 1.8f)).magnitude;
                    if (d < 1.8f && d < near) return true;      // 本来就挨着、正在走开的不算
                }
            }
            return false;
        }

        /// <summary>旁边还没动身的人跟着一起走（两三个同伴，同一个方向、同一个步速）。</summary>
        static void Together(Pawn p, Mind m, Map map)
        {
            foreach (var q in Others(p, map, 3f))
            {
                var n = MindOf(q);
                if (n.doing != Doing.Fresh || !float.IsNaN(n.heading) || n.slow != m.slow) continue;
                n.heading = m.heading; n.doing = Doing.Standing; n.until = Find.TickManager.TicksGame + n.rnd.Next(10, 50);
                n.face = Rot4.Invalid;
                Start(q);
                if (m.Roll(0.7)) return;
            }
        }

        static IEnumerable<Pawn> Others(Pawn p, Map map, float within) =>
            map.mapPawns.AllPawnsSpawned.Where(q => q != p && !q.Dead && !q.Downed && q.RaceProps.Humanlike && q.Faction != null && q.Faction.IsPlayer
                && (q.Position - p.Position).LengthHorizontal <= within && IsExtra(q) && !Still(q) && !q.InMentalState && q.GetRoom() == p.GetRoom())
               .OrderBy(q => (q.Position - p.Position).LengthHorizontalSquared).ToList();

        /// <summary>走到附近一个站着的人跟前，面对面聊一会儿。</summary>
        static Job Chat(Pawn p, Mind m, Map map)
        {
            int now = Find.TickManager.TicksGame;
            foreach (var q in Others(p, map, 7f))
            {
                var n = MindOf(q);
                if (n.doing == Doing.Walking || n.then.IsValid || n.talk > now || (n.doing == Doing.Standing && n.until <= now)) continue;
                foreach (var side in new[] { IntVec3.East, IntVec3.West }.OrderBy(d => (q.Position + d - p.Position).LengthHorizontalSquared))
                {
                    var c = q.Position + side;
                    bool here = c == p.Position;
                    if (!here && (!Free(p, c, map) || !SameOpenGround(p, c, map) || NearCast(p, c, map, 1.4f) || (m.gone && CrossesView(p.Position, c, map)))) continue;
                    int walk = Mathf.RoundToInt((c - p.Position).LengthHorizontal / 1.4f * 60f), talk = m.Ticks(5f, 11f);
                    n.doing = Doing.Standing; n.until = now + walk + talk + n.rnd.Next(-40, 90); n.face = side == IntVec3.East ? Rot4.East : Rot4.West;
                    n.talk = n.until; m.talk = now + walk + talk;
                    Start(q);
                    m.thenTicks = talk; m.thenFace = n.face.Opposite;
                    if (here) { m.doing = Doing.Standing; m.until = now + talk; m.face = m.thenFace; return Stand(talk, m.face); }
                    m.then = c;
                    return Go(m, c);
                }
            }
            return null;
        }

        /// <summary>走到附近的摊子、桌子、车子跟前看一会儿。</summary>
        static Job Browse(Pawn p, Mind m, Map map)
        {
            var spots = new List<(IntVec3 c, Rot4 face)>();
            foreach (var t in GenRadial.RadialDistinctThingsAround(p.Position, map, 9f, true))
            {
                if (t.def.category != ThingCategory.Building || t is Building_Door || t.def.Fillage == FillCategory.Full || t.def.building == null || t.def.building.isAttachment) continue;
                if (!t.def.hasInteractionCell && t.def.passability == Traversability.Standable && !(t is Building_MDProp)) continue;   // 地毯一类踩得上去的不算
                var r = t.OccupiedRect();
                foreach (var side in new[] { IntVec3.North, IntVec3.South, IntVec3.East, IntVec3.West })
                {
                    var c = new IntVec3(side.x > 0 ? r.maxX + 1 : side.x < 0 ? r.minX - 1 : m.rnd.Next(r.minX, r.maxX + 1), 0,
                                        side.z > 0 ? r.maxZ + 1 : side.z < 0 ? r.minZ - 1 : m.rnd.Next(r.minZ, r.maxZ + 1));
                    spots.Add((c, side == IntVec3.North ? Rot4.South : side == IntVec3.South ? Rot4.North : side == IntVec3.East ? Rot4.West : Rot4.East));
                }
            }
            for (int i = 0; i < 8 && spots.Count > 0; i++)
            {
                var (c, face) = spots[m.rnd.Next(spots.Count)];
                if (!Free(p, c, map) || !SameOpenGround(p, c, map) || NearCast(p, c, map, 1.4f) || (m.gone && CrossesView(p.Position, c, map))) continue;
                m.then = c; m.thenTicks = m.Ticks(3f, 8f); m.thenFace = face;
                return Go(m, c);
            }
            return null;
        }

        /// <summary>在原地附近挪一两步，或者站一会儿。</summary>
        static Job Potter(Pawn p, Mind m, IntVec3 around)
        {
            if (m.Roll(0.4))
                for (int i = 0; i < 8; i++)
                {
                    var c = around + new IntVec3(m.rnd.Next(-5, 6), 0, m.rnd.Next(-5, 6));
                    if (!Free(p, c, map: p.Map) || !SameOpenGround(p, c, p.Map) || ((m.seenAt < 0 || m.gone) && CrossesView(p.Position, c, p.Map))) continue;
                    return Go(m, c);
                }
            return Pause(m, 2.5f, 8f);
        }

        /// <summary>画面里的人还没超过开场时那么多，才放外面的人走进来；特写、近景（半高不到 6 格）不放人进来。</summary>
        static bool CanEnter(Map map)
        {
            var v = View(map, 0);
            if (v.Height < 12) return false;
            int n = minds.Count(x => x.Key.Spawned && (x.Value.entering || v.Contains(x.Key.Position)));
            return n < crowd + 2;
        }

        static void Look(Pawn p, Mind m, Map map)
        {
            bool inView = View(map, 1).Contains(p.Position);
            if (inView) { if (m.seenAt < 0) m.seenAt = Find.TickManager.TicksGame; m.entering = false; }
            else if (m.seenAt >= 0 && !View(map, 2).Contains(p.Position)) m.gone = true;
        }

        /// <summary>镜头看得到的格子（往外扩 pad 格）。</summary>
        static CellRect View(Map map, int pad)
        {
            var r = Find.CameraDriver.CurrentViewRect;
            return r.ExpandedBy(pad).ClipInsideMap(map);
        }

        /// <summary>每半秒查一次：记下谁入了镜、谁出了镜；剧本里的人朝站着的闲人走过来，闲人提前走开。</summary>
        public static void Tick(Map map)
        {
            if (castNames == null || map == null || Find.TickManager.TicksGame % 30 != 0 || Find.TickManager.TicksGame - beganAt < 5) return;
            int now = Find.TickManager.TicksGame;
            var view = View(map, 1);
            int inView = 0;
            foreach (var p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (!p.RaceProps.Humanlike || p.Dead || p.Downed || !p.Spawned || !IsExtra(p) || p.Faction == null || !p.Faction.IsPlayer) continue;
                if (view.Contains(p.Position)) inView++;
                if (!minds.TryGetValue(p, out var m)) continue;
                Look(p, m, map);
                if (m.doing != Doing.Standing || Still(p) || p.InMentalState || !view.Contains(p.Position) || !NearCast(p, p.Position, map, 0f)) continue;
                m.until = 0; m.then = IntVec3.Invalid;
                var job = Walk(p, m, map);
                if (job != null) { p.jobs.ClearQueuedJobs(); p.jobs.StartJob(job, JobCondition.InterruptForced); }
                else m.until = now + 120;
            }
            if (now - beganAt < 180) crowd = Mathf.Max(crowd, inView);
        }

        static readonly HashSet<Pawn> frozen = new HashSet<Pawn>();
        static bool allStill;
        static CellRect? stillRect;

        /// <summary>
        /// <闲人 状态="…">：这条戏里没点名的人怎么办。
        /// 走动（默认）：附近溜达；定格：原地站着不动、不开门、不出声；离场：先藏起来（停拍后放回原位）。写了 区域 就只管区域里的人。
        /// </summary>
        public static void SetMode(Map map, string mode, CellRect? rect)
        {
            if (castNames == null || map == null) return;
            var people = map.mapPawns.AllPawnsSpawned.Where(x => x.RaceProps.Humanlike && !x.Dead && IsExtra(x) && (rect == null || rect.Value.Contains(x.Position))).ToList();
            if (mode == "离场") { foreach (var p in people) Hide(p); return; }
            if (mode == "定格")
            {
                if (rect == null) { allStill = true; stillRect = null; }
                else if (!allStill) stillRect = rect;
                foreach (var p in people) { frozen.Add(p); p.pather?.StopDead(); Start(p); }
                return;
            }
            allStill = false; stillRect = null;
            foreach (var p in people) { frozen.Remove(p); Start(p); }
        }

        static bool Still(Pawn p) => frozen.Contains(p) || allStill || (stillRect != null && stillRect.Value.Contains(p.Position));
        static readonly List<(Pawn p, Map map, IntVec3 cell, Rot4 rot)> hidden = new List<(Pawn, Map, IntVec3, Rot4)>();

        /// <summary>打散时“过了很多年、人少了”：先藏起来（存进世界，不丢），停拍或下一条剧本开拍时放回原位。</summary>
        public static void Hide(Pawn p)
        {
            if (!p.Spawned) return;
            hidden.Add((p, p.Map, p.Position, p.Rotation));
            frozen.Remove(p);
            p.jobs?.StopAll();
            p.DeSpawn();
            if (!Find.WorldPawns.Contains(p)) Find.WorldPawns.PassToWorld(p, RimWorld.Planet.PawnDiscardDecideMode.KeepForever);
        }

        static void RestoreHidden()
        {
            foreach (var (p, map, cell, rot) in hidden)
            {
                if (p == null || p.Spawned || p.Dead || map == null || Find.Maps.IndexOf(map) < 0) continue;
                if (Find.WorldPawns.Contains(p)) Find.WorldPawns.RemovePawn(p);
                GenSpawn.Spawn(p, cell, map, rot);
            }
            hidden.Clear();
        }

        /// <summary>打散后：以新位置为家；stand = 原地站着直到下次打散。</summary>
        public static void Rehome(Pawn p, IntVec3 c, bool stand)
        {
            home[p] = c; minds.Remove(p);
            if (stand) frozen.Add(p); else frozen.Remove(p);
            Start(p);
        }

        public static void Start(Pawn p)
        {
            var job = NextJob(p);
            p.jobs.ClearQueuedJobs();
            p.jobs.StartJob(job, JobCondition.InterruptForced);
        }
    }
}
