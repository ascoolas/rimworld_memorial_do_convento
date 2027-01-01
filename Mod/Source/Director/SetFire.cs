using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MemorialDirector
{
    /// <summary>
    /// 片场的火（E06 SH101 放火）：烧在地上或道具上的都是原版的火（ThingDefOf.Fire），点火、扑火也用原版动作。
    /// &lt;着火 到="93,123" 大小="0.7" 用时="1" 点火人="…"/&gt;：点火人做原版“放火”（面朝目标约 3 秒，往前一探，火起来）；不写点火人，火自己起来。
    /// &lt;着火 道具="…" 座位="1,2" …/&gt;：同样一团原版的火，画在道具的那个位置上，跟着道具走。
    /// &lt;扑火 角色 到="93,123" 用时="2"/&gt;：原版“灭火”，一下一下往火上扑，每扑一下火小一截，扑完就灭。
    /// 火的大小由剧本管：不自己长、不蔓延、不伤人、不烧东西。
    /// </summary>
    public static class PropFire
    {
        class F
        {
            public Fire fire; public Map map; public IntVec3 home; public Building_MDProp prop; public Vector2 at;
            public float from, to; public int start, ticks;
            public float Now => ticks <= 0 ? to : Mathf.Lerp(from, to, (Find.TickManager.TicksGame - start) / (float)ticks);
            public void Go(float size, float seconds) { from = fire != null && !fire.Destroyed ? fire.fireSize : 0.1f; to = size; start = Find.TickManager.TicksGame; ticks = Mathf.RoundToInt(seconds * 60f); }
        }
        class Lighter { public Pawn who; public Thing target; public IntVec3 cell; public float size, seconds; public int due; }
        class Beater { public Pawn who; public F f; public int next, step, left; }

        const float PerBeat = 0.32f, Out = 0.1f;   // 原版：扑一下小 0.32，小于 0.1 就灭
        const int IgniteTicks = 185;               // 原版放火要对着目标 3 秒
        static readonly List<F> list = new List<F>();
        static readonly List<Lighter> lighters = new List<Lighter>();
        static readonly List<Beater> beaters = new List<Beater>();

        public static void Clear()
        {
            foreach (var l in lighters) Free(l.who);
            foreach (var b in beaters) Free(b.who);
            var fires = list.Select(f => f.fire).ToList();
            list.Clear(); lighters.Clear(); beaters.Clear();
            foreach (var x in fires) if (x != null && x.Spawned) x.Destroy();
        }

        static void Free(Pawn p) { if (p != null && p.Spawned) p.stances?.CancelBusyStanceHard(); }
        static F Of(Thing t) { if (t != null) foreach (var f in list) if (f.fire == t) return f; return null; }

        /// <summary>离这一格最近的一团片场火（道具上的火按画出来的位置算）。</summary>
        static F Near(Map map, IntVec3 c) => list.Where(f => f.map == map && f.fire != null && f.fire.Spawned && Seen(f).DistanceTo(c) < 1.6f)
            .OrderBy(f => Seen(f).DistanceToSquared(c)).FirstOrDefault();
        static IntVec3 Seen(F f) => f.prop != null && f.prop.Spawned ? f.prop.SeatWorld(f.at).ToIntVec3() : f.home;

        static Fire Spawn(Map map, IntVec3 c)
        {
            if (!c.InBounds(map)) return null;
            var fire = (Fire)ThingMaker.MakeThing(ThingDefOf.Fire);
            fire.fireSize = Out + 0.01f;
            return (Fire)GenSpawn.Spawn(fire, c, map);
        }

        /// <summary>道具上的火。</summary>
        public static void Set(Building_MDProp prop, Vector2 at, float size, float seconds)
        {
            if (prop == null || !prop.Spawned) { Log.Warning("[导演] 道具着火：那一格没有多层道具。"); return; }
            var f = list.FirstOrDefault(x => x.prop == prop && (x.at - at).sqrMagnitude < 0.05f);
            if (f == null)
            {
                if (size <= 0f) return;
                var c = prop.SeatWorld(at).ToIntVec3(); var fire = Spawn(prop.Map, c); if (fire == null) return;
                f = new F { fire = fire, map = prop.Map, home = c, prop = prop, at = at }; list.Add(f);
            }
            f.Go(size, seconds);
        }

        /// <summary>地上的火；写了点火人，由他做原版放火的动作点着。</summary>
        public static void Set(Map map, IntVec3 c, float size, float seconds, Pawn igniter)
        {
            if (igniter != null && igniter.Spawned && size > 0f)
            {
                var target = c.GetEdifice(map) ?? c.GetThingList(map).FirstOrDefault(t => !(t is Pawn));
                Face(igniter, c);
                Free(igniter);
                if (target != null) igniter.natives.TryStartIgnite(target);
                lighters.Add(new Lighter { who = igniter, target = target, cell = c, size = size, seconds = seconds, due = Find.TickManager.TicksGame + IgniteTicks });
                return;
            }
            var f = list.FirstOrDefault(x => x.prop == null && x.map == map && x.home == c);
            if (f == null)
            {
                if (size <= 0f) return;
                var fire = Spawn(map, c); if (fire == null) return;
                f = new F { fire = fire, map = map, home = c }; list.Add(f);
            }
            f.Go(size, seconds);
        }

        static void Face(Pawn p, IntVec3 c)
        {
            var st = Stage.Instance?.GetState(p); if (st == null) return;
            st.ClearFacing(); p.rotationTracker.FaceCell(c); st.faceDir = p.Rotation;
        }

        public static void Beat(Pawn p, IntVec3 c, float seconds)
        {
            var f = Near(p.Map, c);
            if (f == null) { Log.Warning($"[导演] 扑火：{c} 附近没有片场的火。"); return; }
            f.Go(f.fire.fireSize, 0f);   // 开始扑就不再长大
            int n = Mathf.Max(1, Mathf.CeilToInt((f.fire.fireSize - Out + 0.001f) / PerBeat));
            beaters.RemoveAll(b => b.who == p);
            beaters.Add(new Beater { who = p, f = f, left = n, step = Mathf.Max(18, Mathf.RoundToInt(Mathf.Max(0.6f * n, seconds) * 60f / n)), next = Find.TickManager.TicksGame + 1 });
            Face(p, Seen(f));
        }

        public static void Tick()
        {
            if (list.Count == 0 && lighters.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            foreach (var l in lighters.ToList())
            {
                if (l.who == null || !l.who.Spawned) { lighters.Remove(l); continue; }
                if (now < l.due) continue;
                lighters.Remove(l);
                var map = l.who.Map;
                bool waiting = l.target == null || l.who.stances.curStance is Stance_Warmup;
                Free(l.who);
                var lit = list.Any(x => x.prop == null && x.home == l.cell) ? null
                    : GenRadial.RadialCellsAround(l.cell, 1.5f, true).Where(x => x.InBounds(map)).SelectMany(x => x.GetThingList(map)).OfType<Fire>().FirstOrDefault(x => x.parent == null && Of(x) == null);
                if (lit != null) { var f = new F { fire = lit, map = map, home = lit.Position }; list.Add(f); f.Go(l.size, l.seconds); }
                else
                {
                    Set(map, l.cell, l.size, l.seconds, null);   // 道具本身不可燃，原版点不着：火由导演放上去，动作照旧
                    if (waiting && Near(map, l.cell) is F g) l.who.Drawer.Notify_MeleeAttackOn(g.fire);
                }
            }
            foreach (var f in list.ToList())
            {
                bool gone = f.fire == null || f.fire.Destroyed || !f.fire.Spawned || (f.prop != null && !f.prop.Spawned);
                if (!gone)
                {
                    float v = f.Now; f.fire.fireSize = Mathf.Max(v, Out + 0.001f);
                    if (f.to > 0f || v > Out) continue;
                }
                list.Remove(f);
                if (f.fire != null && f.fire.Spawned) f.fire.Destroy();
            }
            foreach (var b in beaters.ToList())
            {
                if (b.who == null || !b.who.Spawned || b.f.fire == null || b.f.fire.Destroyed) { beaters.Remove(b); continue; }
                if (now < b.next) continue;
                b.next = now + b.step; b.left--;
                Hit(b);
                if (b.left > 0) continue;
                beaters.Remove(b);
                if (!b.f.fire.Destroyed) b.f.fire.Destroy();
            }
        }

        /// <summary>扑一下：原版灭火动作。火画在道具上、够不着那一格时，把火的格子挪到手边（画面位置不变）。</summary>
        static void Hit(Beater b)
        {
            var fire = b.f.fire; var p = b.who; var at = Seen(b.f); var map = b.f.map; var pos = fire.DrawPos;
            Face(p, at);
            if (b.f.prop != null && !p.Position.AdjacentTo8WayOrInside(fire.Position))
                fire.Position = GenAdj.CellsAdjacent8Way(p).Where(c => c.InBounds(map)).OrderBy(c => c.DistanceToSquared(at)).First();
            float before = fire.fireSize;
            Free(p);
            p.natives.TryBeatFire(fire);
            if (!fire.Destroyed && fire.fireSize >= before - 0.01f)
            {
                fire.TakeDamage(new DamageInfo(DamageDefOf.Extinguish, PerBeat * 100f, 0f, -1f, p));   // 原版那一下没出手时，照它的做法补上
                p.Drawer.Notify_MeleeAttackOn(fire);
                SoundDefOf.Interact_BeatFire?.PlayOneShot(new TargetInfo(p.Position, map));
            }
            Free(p);   // 扑的节奏由剧本定，不等原版的收手时间
            b.f.Go(fire.Destroyed ? 0f : fire.fireSize, 0f);
            FleckMaker.ThrowMicroSparks(pos, map);
            if (fire.Destroyed) for (int i = 0; i < 3; i++) FleckMaker.ThrowSmoke(pos, map, 0.7f);
        }

        // ---- 补丁 ----
        /// <summary>片场的火：原版那段“没东西可烧就灭、越烧越大、烧伤旁边的人”的计算整段跳过。</summary>
        public static bool Mine(Thing fire) => list.Count > 0 && Of(fire) != null;
        public static bool DoComplexCalcs_Prefix(Fire __instance) => !Mine(__instance);
        /// <summary>道具上的火画在道具的那个位置（高过船身），跟着道具走。</summary>
        public static void DrawPos_Postfix(Thing __instance, ref Vector3 __result)
        {
            if (list.Count == 0) return;
            var f = Of(__instance); if (f?.prop == null || !f.prop.Spawned) return;
            __result = f.prop.SeatWorld(f.at); __result.z += 0.25f * f.fire.fireSize * f.prop.ScaleNow;
            __result.y = f.prop.Airborne ? Building_MDProp.AirAltitude(AltitudeLayer.MoteOverheadLow) + 0.01f : AltitudeLayer.MoteOverheadLow.AltitudeFor() + 0.01f;
        }
    }
}
