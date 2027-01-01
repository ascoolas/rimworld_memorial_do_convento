using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>
    /// 抱住圆球（E06 SH94、SH95）：&lt;抱住 角色 对象="58,50" 座位="-1,0" 用时&gt;。人先用 &lt;上道具&gt; 走到球边；
    /// 这里把整个身子贴到球上（RimWorld 的人没有手，不画胳膊）。用时不写 = 一直抱着。
    /// </summary>
    public static class Clasp
    {
        class C { public Pawn p; public Building_MDProp prop; public Vector2 ball; public int start, ticks; }
        static readonly List<C> list = new List<C>();
        public static void Clear() => list.Clear();

        public static void Set(Pawn p, Building_MDProp prop, Vector2 ball, float seconds)
        {
            if (p == null || prop == null) return;
            list.RemoveAll(c => c.p == p);
            list.Add(new C { p = p, prop = prop, ball = ball, start = Find.TickManager.TicksGame, ticks = Mathf.RoundToInt(seconds * 60f) });
        }

        static float K(C c)
        {
            float t = Find.TickManager.TicksGame - c.start, k = Mathf.Clamp01(t / 30f);
            if (c.ticks > 0) k = Mathf.Min(k, Mathf.Clamp01((c.ticks - t) / 24f));
            return Easing.K(null, k);
        }

        public static Vector3 BodyOffset(Pawn p)
        {
            if (list.Count == 0) return Vector3.zero;
            var c = list.FirstOrDefault(x => x.p == p); if (c == null || !c.prop.Spawned) return Vector3.zero;
            var seat = Ride.SeatOf(p); if (seat == null) return Vector3.zero;
            // 身子靠到离球心 0.42 格（按没缩放的船身坐标算，外面会乘缩放）
            var d = c.ball - seat.Value; float len = d.magnitude; if (len < 0.45f) return Vector3.zero;
            var v = d / len * Mathf.Min(0.35f, len - 0.42f) * K(c);
            return Quaternion.AngleAxis(c.prop.Heading, Vector3.up) * new Vector3(v.x, 0f, v.y);
        }

        /// <summary>到时间的收掉。</summary>
        public static void Tick() => list.RemoveAll(c => c.p == null || !c.p.Spawned || c.prop == null || !c.prop.Spawned || (c.ticks > 0 && Find.TickManager.TicksGame - c.start > c.ticks));
    }

    /// <summary>
    /// 道具上的一处着火（E06 SH102 顶棚一角）：&lt;着火 道具="…" 座位="0.6,1.8" 大小="1" 用时="1.5"/&gt; 用原版的火焰贴图，跟着道具走，
    /// 用时 = 火长到这么大要几秒；状态="灭" 用时="0.8" 慢慢扑灭。不伤东西、不蔓延；带烟和一闪一闪的火光。
    /// </summary>
    public static class PropFire
    {
        class F { public Building_MDProp prop; public Vector2 at; public float from, to; public int start, ticks, seed, lastFx = -1; }
        static readonly List<F> list = new List<F>();
        static List<Texture2D> frames;
        public static void Clear() => list.Clear();
        static float Now(F f) => f.ticks <= 0 ? f.to : Mathf.Lerp(f.from, f.to, (Find.TickManager.TicksGame - f.start) / (float)f.ticks);

        public static void Set(Building_MDProp prop, Vector2 at, float size, float seconds)
        {
            if (prop == null) { Log.Warning("[导演] 道具着火：那一格没有多层道具。"); return; }
            var f = list.FirstOrDefault(x => x.prop == prop && (x.at - at).sqrMagnitude < 0.05f);
            if (f == null) { if (size <= 0f) return; f = new F { prop = prop, at = at, seed = Mathf.Abs(Gen.HashCombineInt(prop.thingIDNumber, Mathf.RoundToInt(at.x * 100f))) % 997 }; list.Add(f); }
            f.from = Now(f); f.to = size; f.start = Find.TickManager.TicksGame; f.ticks = Mathf.RoundToInt(seconds * 60f);
        }

        public static void Draw()
        {
            if (list.Count == 0) return;
            if (frames == null) frames = ContentFinder<Texture2D>.GetAllInFolder(ThingDefOf.Fire.graphicData.texPath).OrderBy(t => t.name).ToList();
            if (frames.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            foreach (var f in list.ToList())
            {
                float v = Now(f);
                if (f.prop == null || !f.prop.Spawned || (f.to <= 0f && v <= 0.02f)) { list.Remove(f); continue; }
                if (f.prop.Map != Find.CurrentMap || v <= 0.02f) continue;
                float s = f.prop.ScaleNow;
                var tex = frames[Mathf.Abs(now / 15 + f.seed) % frames.Count];
                var pos = f.prop.SeatWorld(f.at); pos.z += 0.25f * v * s; pos.x += 0.03f * Mathf.Sin((now + f.seed) * 0.11f);
                pos.y = f.prop.Airborne ? Building_MDProp.AirAltitude(AltitudeLayer.MoteOverheadLow) + 0.01f : AltitudeLayer.MoteOverheadLow.AltitudeFor() + 0.01f;
                float size = v * s * (1f + 0.05f * Mathf.Sin((now + f.seed) * 0.17f));
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size, 1f, size)), MaterialPool.MatFrom(tex, ShaderDatabase.TransparentPostLight, Color.white), 0);
                if (now != f.lastFx && now % 24 == 0) { FleckMaker.ThrowSmoke(pos, f.prop.Map, 0.5f * v); FleckMaker.ThrowFireGlow(pos, f.prop.Map, 0.6f * v); }
                if (now != f.lastFx && now % 40 == 0) FleckMaker.ThrowMicroSparks(pos, f.prop.Map);
                f.lastFx = now;
            }
        }
    }

    /// <summary>
    /// 惊散（E06 SH89）：&lt;惊散 触发="大鸟原来的格子" 角色="组:工人" 半径="7" 跑="0.34" 跪="0.33" 扔="0.08"/&gt;：
    /// 大鸟的影子（地面位置）扫到谁，谁才反应：一部分人朝影子两侧跑开，一部分跪下，几个捡石头往上扔（又落回来），其余抬头愣住。
    /// 谁做什么按编号定，重拍一样。
    /// </summary>
    public static class Panic
    {
        class P { public Map map; public IntVec3 cell; public Building_MDProp prop; public List<Pawn> crowd; public float r, run, kneel, stone, talk; public int until; public bool onlyTalk; public readonly List<(Pawn p, int at, string first)> again = new List<(Pawn, int, string)>(); public readonly Dictionary<Pawn, int> due = new Dictionary<Pawn, int>(); }
        static readonly List<P> list = new List<P>();
        public static void Clear() => list.Clear();

        public static void Start(Map map, IntVec3 cell, List<Pawn> crowd, float r, float run, float kneel, float stone, float talk = 0f, int until = int.MaxValue, bool onlyTalk = false)
            => list.Add(new P { talk = talk, until = until, onlyTalk = onlyTalk, map = map, cell = cell, prop = Ride.FindProp(map, cell), crowd = crowd, r = r, run = run, kneel = kneel, stone = stone });

        public static void Tick(Stage stage)
        {
            if (list.Count == 0 || stage == null) return;
            int now = Find.TickManager.TicksGame; if (now % 3 != 0) return;
            foreach (var w in list)
            {
                if (w.prop == null) { w.prop = Ride.FindProp(w.map, w.cell); if (w.prop == null) continue; }
                var c = w.prop.DrawPos;
                for (int i = w.crowd.Count - 1; i >= 0; i--)
                {
                    var p = w.crowd[i];
                    if (p == null || !p.Spawned || p.Dead || p.Downed) { w.crowd.RemoveAt(i); continue; }
                    if (!w.due.TryGetValue(p, out int at))
                    {
                        if ((p.DrawPos - c).MagnitudeHorizontalSquared() <= w.r * w.r) w.due[p] = now + Mathf.RoundToInt(Rand.ValueSeeded(p.thingIDNumber) * 24f);
                        continue;
                    }
                    if (now < at) continue;
                    w.crowd.RemoveAt(i);
                    float roll = Rand.ValueSeeded(p.thingIDNumber + 11);
                    if (!w.onlyTalk) React(stage, w, p, c, roll);
                    if (w.talk > 0f) Cry(w, p, now, w.onlyTalk ? stunned : roll < w.run ? scared : roll < w.run + w.kneel ? begging : roll < w.run + w.kneel + w.stone ? cursing : stunned, null);
                }
                // 影子过去了还没缓过来：有人再冒一个别的（跪着的从求饶变成哭，愣着的骂起来）
                for (int i = w.again.Count - 1; i >= 0; i--)
                {
                    var (p, at, first) = w.again[i];
                    if (now < at) continue;
                    w.again.RemoveAt(i);
                    if (p != null && p.Spawned && !p.Dead) Cry(w, p, now, after, first);
                }
            }
        }

        // 惊散时头上冒什么（2027-01-01 Arend：只用现有图标，咒骂 = 原版“侮辱”）：跑的怕、跪的求、扔石头的骂、愣住的又惊又疑。<惊散 气泡="0.8"> = 八成人冒
        static readonly string[] scared = { "尖叫", "!", "尖叫", "?!", "哭", "尖叫", "骂" }, begging = { "祈祷", "十字", "祈祷", "哭", "十字" },
            cursing = { "骂", "怒火", "骂" }, stunned = { "?!", "骂", "!", "?", "十字", "骂" }, after = { "骂", "祈祷", "?", "哭", "骂", "十字", "?!", "怒火" };

        static void Cry(P w, Pawn p, int now, string[] kinds, string not)
        {
            float R(int salt) => Rand.ValueSeeded(Gen.HashCombineInt(p.thingIDNumber, salt + (not != null ? 50 : 0)));
            if (R(21) > w.talk || Performance.BubbleNear(p, 1.15f)) return;
            var kind = kinds[Mathf.Min(kinds.Length - 1, (int)(R(22) * kinds.Length))];
            if (kind == not) kind = kinds[(System.Array.IndexOf(kinds, kind) + 1) % kinds.Length];
            int ticks = Mathf.RoundToInt(Mathf.Lerp(1.8f, 3.4f, R(23)) * 60f);
            ticks = Mathf.Min(ticks, w.until - Mathf.RoundToInt(R(26) * 150f) - now); if (ticks < 50) return;   // 收尾时错开散掉，不一起消失；也不冒一闪就没的
            Performance.Bubble(p, kind, null, ticks / 60f);
            if (not == null && R(24) < 0.55f) w.again.Add((p, now + ticks + Mathf.RoundToInt(Mathf.Lerp(0.5f, 1.6f, R(25)) * 60f), kind));
        }

        static void React(Stage stage, P w, Pawn p, Vector3 c, float roll)
        {
            var st = stage.GetState(p); stage.AnyPerformance = true;
            var d = p.DrawPos - c; d.y = 0f; if (d.sqrMagnitude < 0.01f) d = Vector3.right;
            var toward = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? (d.x > 0 ? Rot4.West : Rot4.East) : (d.z > 0 ? Rot4.South : Rot4.North);
            if (roll < w.run)
            {
                // 朝影子外面跑 7–12 格；最近的方向走不通就换角度
                for (int k = 0; k < 10; k++)
                {
                    float ang = (k % 2 == 0 ? 1f : -1f) * (k / 2) * 25f + (Rand.ValueSeeded(p.thingIDNumber + 3) - 0.5f) * 40f;
                    var to = (p.DrawPos + Quaternion.AngleAxis(ang, Vector3.up) * d.normalized * (7f + 5f * Rand.ValueSeeded(p.thingIDNumber + 5))).ToIntVec3();
                    if (!to.InBounds(w.map) || !to.Standable(w.map) || !p.CanReach(to, PathEndMode.OnCell, Danger.Deadly)) continue;
                    Performance.SetPose(p, st, "站"); st.ClearFacing(); st.fixedTicksPerCell = 0f; st.ticksPerCell = 0f; st.arriveTick = 0;
                    var job = JobMaker.MakeJob(JobDefOf.Goto, to); job.locomotionUrgency = LocomotionUrgency.Sprint;
                    stage.GiveDirectedJob(p, job);
                    return;
                }
            }
            if (p.pather != null && p.pather.Moving) p.pather.StopDead();
            st.ClearFacing(); st.faceDir = toward; p.Rotation = toward;
            if (roll < w.run + w.kneel) { Performance.SetPose(p, st, "跪"); Performance.StartAnim(p, st, "抬臂", 4f, toward); return; }
            if (roll < w.run + w.kneel + w.stone)
            {
                var item = ActionCommands.MakeItem("MD_Pedra", null, 1); if (item == null) return;
                Performance.StartAnim(p, st, "伸手", 0.5f, toward);
                var back = p.DrawPos + new Vector3((Rand.ValueSeeded(p.thingIDNumber + 9) - 0.5f) * 2.4f, 0f, -0.8f);
                E02.Throw(p, item, back, 1.7f, 4.5f, true);
                return;
            }
            Performance.StartAnim(p, st, "抬头", 3f, toward);
        }
    }
}
