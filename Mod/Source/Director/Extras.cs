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
    /// 不再“听候导演安排”僵在原地，而是在自己站的地方附近（5 格内）慢慢溜达、停下、看看四周，像殖民者无事可做时那样。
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
            cache.Clear(); home.Clear(); frozen.Clear(); leaving.Clear(); allStill = false; stillRect = null;
            var passerGroups = new HashSet<string>();
            passerUntil.Clear();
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

        // 路人组：生成后先各自在原地待一会儿（东张西望、挪一两步），错开时间再走出画面，不会一起“逃散”
        static readonly Dictionary<Pawn, int> passerUntil = new Dictionary<Pawn, int>();
        public static void StartPassers(List<Pawn> pawns, int seed)
        {
            if (castNames == null || pawns == null) return;
            var rnd = new System.Random(seed * 31 + 7);
            int now = Find.TickManager.TicksGame;
            foreach (var p in pawns)
            {
                if (p == null || !p.Spawned || p.Dead) continue;
                cache[p] = true;
                p.Rotation = new Rot4(rnd.Next(4));
                passerUntil[p] = now + rnd.Next(30, 360);    // 0.5–6 秒后才动身
                Start(p);
            }
        }

        public static void End() { RestoreHidden(); castNames = null; castGroups = null; cache.Clear(); home.Clear(); frozen.Clear(); allStill = false; stillRect = null; }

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

        /// <summary>给闲人找下一件事：在附近走几步，或原地站一会儿。</summary>
        public static Job NextJob(Pawn p)
        {
            if (!home.TryGetValue(p, out var h)) { h = p.Position; home[p] = h; }
            if (passerUntil.TryGetValue(p, out var until))
            {
                int left = until - Find.TickManager.TicksGame;
                if (left > 0)
                {
                    var idle = JobMaker.MakeJob(JobDefOf.Wait_Wander);
                    idle.expiryInterval = left;
                    return idle;
                }
                passerUntil.Remove(p);
            }
            if (Still(p))
            {
                var hold = JobMaker.MakeJob(JobDefOf.Wait);
                hold.expiryInterval = 600;
                return hold;
            }
            var map = p.Map;
            var rnd = new System.Random(p.thingIDNumber * 7919 + Find.TickManager.TicksGame);
            // 2026-12-11 Arend：路人只能是路人。在画面里（或贴着画面边）就往离镜头远的方向走出去，越远越好；
            // 不在画面里就只在画面外溜达，不再走进来 → 每个闲人最多短暂入镜一次，不会来回闯镜头、长时间和主角同框。
            var view = View(map, 2);
            if (view.Contains(p.Position))
            {
                var away = AwayCell(p, map, rnd);
                if (away.IsValid)
                {
                    var go = JobMaker.MakeJob(JobDefOf.GotoWander, away);
                    go.locomotionUrgency = LocomotionUrgency.Walk;
                    leaving.Add(p);
                    return go;
                }
                leaving.Add(p);   // 实在找不到出路（四面墙的屋里）：原地站着，别每半秒重试
                var stay = JobMaker.MakeJob(JobDefOf.Wait);
                stay.expiryInterval = 600;
                return stay;
            }
            leaving.Remove(p);
            var keepOut = View(map, 4);
            if (rnd.NextDouble() < 0.55)
            {
                for (int i = 0; i < 12; i++)
                {
                    var c = h + new IntVec3(rnd.Next(-5, 6), 0, rnd.Next(-5, 6));
                    if (c == p.Position || !c.InBounds(map) || !c.Standable(map) || c.GetFirstPawn(map) != null) continue;
                    if (keepOut.Contains(c) || Procession.InCorridor(c)) continue;
                    if (!p.CanReach(c, PathEndMode.OnCell, Danger.None)) continue;
                    var go = JobMaker.MakeJob(JobDefOf.GotoWander, c);
                    go.locomotionUrgency = LocomotionUrgency.Walk;
                    return go;
                }
            }
            var wait = JobMaker.MakeJob(JobDefOf.Wait_Wander);
            wait.expiryInterval = rnd.Next(150, 480);
            return wait;
        }

        static readonly HashSet<Pawn> leaving = new HashSet<Pawn>();

        /// <summary>镜头看得到的格子（往外扩 pad 格）。</summary>
        static CellRect View(Map map, int pad)
        {
            var r = Find.CameraDriver.CurrentViewRect;
            return r.ExpandedBy(pad).ClipInsideMap(map);
        }

        /// <summary>从镜头中心朝这个人的方向一直往外，找画面外够远、走得到的格子。</summary>
        static IntVec3 AwayCell(Pawn p, Map map, System.Random rnd)
        {
            var view = Find.CameraDriver.CurrentViewRect;
            var ctr = view.CenterVector3;
            var d = p.DrawPos - ctr; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f);
            d.Normalize();
            float reach = Mathf.Max(view.Width, view.Height) * 0.5f + 12f;
            for (int k = 0; k < 24; k++)
            {
                // 先试正对外的方向，再左右偏开
                float ang = (k / 2) * 12f * (k % 2 == 0 ? 1f : -1f);
                var dir = Quaternion.AngleAxis(ang, Vector3.up) * d;
                for (float dist = reach + 10f; dist >= reach - 4f; dist -= 4f)
                {
                    var c = (ctr + dir * dist).ToIntVec3();
                    if (!c.InBounds(map) || !c.Standable(map) || view.ExpandedBy(3).Contains(c)) continue;
                    if (!p.CanReach(c, PathEndMode.OnCell, Danger.None)) continue;
                    return c;
                }
            }
            return IntVec3.Invalid;
        }

        /// <summary>每半秒查一次：画面里站着发呆/在画面里溜达的闲人，马上改成往画面外走。</summary>
        public static void Tick(Map map)
        {
            if (castNames == null || map == null || Find.TickManager.TicksGame % 30 != 0) return;
            var view = View(map, 1);
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (!p.RaceProps.Humanlike || p.Dead || p.Downed || leaving.Contains(p) || !view.Contains(p.Position)) continue;
                if (!IsExtra(p) || Still(p) || p.InMentalState || p.Faction == null || !p.Faction.IsPlayer) continue;
                if (passerUntil.TryGetValue(p, out var u) && u > Find.TickManager.TicksGame) continue;   // 路人还在原地待着
                Start(p);
            }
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
            home[p] = c;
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
