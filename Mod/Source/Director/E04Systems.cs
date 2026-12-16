using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>
    /// &lt;爆炸 秒 区域|到 次数="20" 间隔="0.4" 大小="1.5" 震="0.05"&gt;：工地爆破（E04 SH46）。原版爆炸闪光、尘土、烟、碎石
    /// 和原版爆炸声，不伤人、不着火、不毁地形；地上留碎石（原版 Filth_RubbleRock，临时）。
    /// </summary>
    public static class Blasts
    {
        class Run { public Map map; public CellRect rect; public int left, every, next; public float size, shake; public System.Random rng; }
        static readonly List<Run> runs = new List<Run>();
        public static void Clear() => runs.Clear();

        public static void Start(Map map, CellRect rect, int count, float every, float size, float shake, int seed)
        {
            int now = Find.TickManager.TicksGame;
            runs.Add(new Run { map = map, rect = rect, left = Mathf.Max(1, count), every = Mathf.Max(1, Mathf.RoundToInt(every * 60f)), next = now, size = size, shake = Mathf.Min(shake, 0.1f), rng = new System.Random(seed) });
        }

        public static void Tick()
        {
            if (runs.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                var r = runs[i];
                if (now < r.next) continue;
                var c = new IntVec3(r.rect.minX + r.rng.Next(r.rect.Width), 0, r.rect.minZ + r.rng.Next(r.rect.Height));
                Boom(r.map, c, r.size * (0.8f + 0.4f * (float)r.rng.NextDouble()), r.shake);
                r.left--; r.next = now + Mathf.RoundToInt(r.every * (0.7f + 0.6f * (float)r.rng.NextDouble()));   // 不齐，像一声一声的放炮
                if (r.left <= 0) runs.RemoveAt(i);
            }
        }

        public static void Boom(Map map, IntVec3 c, float size, float shake)
        {
            if (map == null || !c.InBounds(map)) return;
            var v = c.ToVector3Shifted();
            FleckMaker.Static(v, map, FleckDefOf.ExplosionFlash, size * 5f);
            for (int k = 0; k < 4; k++) FleckMaker.ThrowDustPuffThick(v + new Vector3(Rand.Range(-0.6f, 0.6f) * size, 0f, Rand.Range(-0.6f, 0.6f) * size), map, Rand.Range(1.5f, 2.6f) * size, new Color(0.55f, 0.48f, 0.4f));
            for (int k = 0; k < 2; k++) FleckMaker.ThrowSmoke(v, map, Rand.Range(1.2f, 2f) * size);
            FleckMaker.ThrowMicroSparks(v, map);
            foreach (var cc in GenRadial.RadialCellsAround(c, Mathf.Max(1f, size), true))
                if (cc.InBounds(map) && cc.Standable(map) && Rand.Chance(0.35f)) FilthMaker.TryMakeFilth(cc, map, ThingDefOf.Filth_RubbleRock, 1);
            DamageDefOf.Bomb.soundExplosion?.PlayOneShot(new TargetInfo(c, map));
            if (shake > 0f) Find.CameraDriver.shaker.DoShake(shake * 10f, 18);   // 短促一下（≤0.3 秒）
        }
    }

    /// <summary>
    /// &lt;跪 秒 区域 触发="组:游行" 半径="3" 比例="1"&gt;：区域里的群众，队伍走到他身边（半径内）时一个个跪下，跪着不起（E04 SH82）。
    /// 比例 &lt; 1 时只有这么多人跪（按编号定，重拍一样）。
    /// </summary>
    public static class KneelWave
    {
        class W { public Map map; public HashSet<Pawn> crowd; public string trigger; public float r; }
        static readonly List<W> waves = new List<W>();
        public static void Clear() => waves.Clear();

        public static void Start(Map map, CellRect rect, string trigger, float radius, float ratio)
        {
            var crowd = new HashSet<Pawn>();
            foreach (var p in map.mapPawns.AllPawnsSpawned)
                if (p.RaceProps.Humanlike && rect.Contains(p.Position) && (Mathf.Abs(p.thingIDNumber * 2654435761L % 1000) / 1000f) < ratio) crowd.Add(p);
            waves.Add(new W { map = map, crowd = crowd, trigger = trigger, r = radius });
        }

        public static void Tick(Stage stage)
        {
            if (waves.Count == 0 || stage == null || Find.TickManager.TicksGame % 6 != 0) return;
            foreach (var w in waves)
            {
                var lead = Crowd.IsGroupRef(w.trigger) ? Crowd.Members(w.map, Crowd.GroupName(w.trigger)).ToList()
                         : new List<Pawn> { Commands.FindPawn(w.trigger, w.map, out _) }.Where(x => x != null).ToList();
                if (lead.Count == 0) continue;
                foreach (var p in w.crowd.ToList())
                {
                    if (!p.Spawned) { w.crowd.Remove(p); continue; }
                    if (!lead.Any(l => l.Spawned && (l.DrawPos - p.DrawPos).MagnitudeHorizontalSquared() <= w.r * w.r)) continue;
                    var st = stage.GetState(p);
                    var face = lead[0].DrawPos - p.DrawPos;
                    st.ClearFacing(); st.faceDir = Mathf.Abs(face.x) > Mathf.Abs(face.z) ? (face.x > 0 ? Rot4.East : Rot4.West) : (face.z > 0 ? Rot4.North : Rot4.South);
                    p.Rotation = st.faceDir;
                    Performance.SetPose(p, st, "跪");
                    stage.AnyPerformance = true;
                    w.crowd.Remove(p);
                }
            }
        }
    }

    /// <summary>
    /// &lt;搬运链 秒 组="挖土工" 起="x1,z1,x2,z2" 止="x1,z1,x2,z2" 车="0.3" 筐="MD_Cesto_Terra" 空筐="MD_Cesto" 车型="MD_Carrinho" 步态="正常"&gt;：
    /// 组里的人在“起”（坑里）装土、走到“止”（土堤）倒掉、空着回去，来回不停（E04 SH47–48）。
    /// 一部分人推独轮车（车连在人前面，空车/土车换状态），其余提筐（手里拿着，满筐/空筐换物品）。
    /// 开场一半人满载往外走、一半空手往回走，彼此错开（开始="空"：全都空手先去装土，号声后回来干活那种）；&lt;搬运链 组 停="是"&gt; 停下（人站住，东西还拿着）。
    /// 车是临时道具，剧本结束收走；东西都连在人身上，不各走各的。
    /// </summary>
    public static class CarryChain
    {
        class Wk { public Pawn p; public bool loaded, walking; public int until, began; public Building_MDProp cart; }
        class Run { public Map map; public string group; public CellRect from, to; public ThingDef full, empty; public LocomotionUrgency gait; public List<Wk> ws = new List<Wk>(); public System.Random rng; }
        static readonly List<Run> runs = new List<Run>();
        public static void Clear() => runs.Clear();
        public static void Stop(string group) => runs.RemoveAll(r => r.group == group);

        public static void Start(Map map, Stage stage, string group, CellRect from, CellRect to, float cartShare, string fullDef, string emptyDef, string cartDef, LocomotionUrgency gait, int seed, bool allEmpty = false)
        {
            Stop(group);
            var r = new Run { map = map, group = group, from = from, to = to, gait = gait, rng = new System.Random(seed),
                full = DefDatabase<ThingDef>.GetNamedSilentFail(fullDef ?? "MD_Cesto_Terra"), empty = DefDatabase<ThingDef>.GetNamedSilentFail(emptyDef ?? "MD_Cesto") };
            var cd = DefDatabase<ThingDef>.GetNamedSilentFail(cartDef ?? "MD_Carrinho");
            int now = Find.TickManager.TicksGame, i = 0;
            var members = Crowd.Members(map, group).ToList();
            int carts = Mathf.RoundToInt(members.Count * Mathf.Clamp01(cartShare));
            foreach (var p in members)
            {
                if (p == null || !p.Spawned) continue;
                var w = new Wk { p = p, loaded = !allEmpty && i % 2 == 0, until = now + r.rng.Next(0, 90) };
                bool cart = cd != null && (i * 7919 % members.Count) < carts;   // 按编号分，重拍一样
                if (cart)
                {
                    var t = ThingMaker.MakeThing(cd) as Building_MDProp;
                    if (t != null)
                    {
                        GenSpawn.Spawn(t, p.Position, map, p.Rotation, WipeMode.VanishOrMoveAside);
                        TempProps.Add(t);
                        t.SetState(w.loaded ? "土" : "空");
                        t.Bear(p, "推");
                        w.cart = t;
                    }
                }
                if (w.cart == null) Carry(r, w);
                stage?.GetState(p).ClearFacing();
                r.ws.Add(w); i++;
            }
            runs.Add(r);
        }

        static void Carry(Run r, Wk w)
        {
            var def = w.loaded ? r.full : r.empty;
            var p = w.p;
            p.carryTracker.DestroyCarriedThing();
            Held.Forget(p);
            if (def == null) return;
            var item = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            if (p.carryTracker.innerContainer.TryAdd(item)) Held.Set(p, item);
        }

        static IntVec3 Pick(Run r, CellRect rect)
        {
            for (int k = 0; k < 30; k++)
            {
                var c = new IntVec3(rect.minX + r.rng.Next(rect.Width), 0, rect.minZ + r.rng.Next(rect.Height));
                if (c.InBounds(r.map) && c.Standable(r.map)) return c;
            }
            return rect.CenterCell;
        }

        public static void Tick(Stage stage)
        {
            if (runs.Count == 0 || stage == null || Find.TickManager.TicksGame % 10 != 0) return;
            int now = Find.TickManager.TicksGame;
            foreach (var r in runs)
                foreach (var w in r.ws)
                {
                    var p = w.p;
                    if (p == null || !p.Spawned || p.Dead || p.Downed) continue;
                    if (w.cart == null) Held.Recover(p);
                    if (w.walking)
                    {
                        if (p.pather.Moving || now - w.began < 20) continue;
                        // 到了：倒土 / 装土，停一会儿
                        w.walking = false; w.loaded = !w.loaded;
                        if (w.cart != null) w.cart.SetState(w.loaded ? "土" : "空"); else Carry(r, w);
                        w.until = now + (w.loaded ? r.rng.Next(50, 110) : r.rng.Next(25, 60));
                        continue;
                    }
                    if (now < w.until) continue;
                    var dest = Pick(r, w.loaded ? r.to : r.from);
                    if (!p.CanReach(dest, PathEndMode.OnCell, Danger.Deadly)) { w.until = now + 60; continue; }
                    var st = stage.GetState(p);
                    st.ClearFacing(); st.fixedTicksPerCell = 0f; st.ticksPerCell = 0f; st.arriveTick = 0;
                    var job = JobMaker.MakeJob(JobDefOf.Goto, dest);
                    job.locomotionUrgency = r.gait;
                    stage.GiveDirectedJob(p, job);
                    w.walking = true; w.began = now;
                }
        }
    }
}
