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
    /// 这里把身子靠过去，再画两条胳膊从肩膀绕过球、手合在球的另一面。用时不写 = 一直抱着。
    /// </summary>
    public static class Clasp
    {
        class C { public Pawn p; public Building_MDProp prop; public Vector2 ball; public int start, ticks; }
        static readonly List<C> list = new List<C>();
        const float R = 0.45f;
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

        public static void Draw()
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var c = list[i];
                if (c.p == null || !c.p.Spawned || c.prop == null || !c.prop.Spawned || (c.ticks > 0 && Find.TickManager.TicksGame - c.start > c.ticks)) { list.RemoveAt(i); continue; }
                if (c.prop.Map != Find.CurrentMap) continue;
                float k = K(c); if (k < 0.05f) continue;
                float s = c.prop.ScaleNow, y = c.prop.Airborne ? Building_MDProp.AirAltitude(AltitudeLayer.PawnState) + 0.02f : AltitudeLayer.PawnState.AltitudeFor() + 0.05f;
                var ball = c.prop.SeatWorld(c.ball); var body = c.p.DrawPos; var d = ball - body; d.y = 0f;
                if (d.sqrMagnitude < 0.0001f) continue;
                d.Normalize(); var side = new Vector3(-d.z, 0f, d.x);
                var sleeve = Rope.Tint("MemorialDirector/Props/Passarola/Manga", Rope.Sleeve(c.p)); var hand = Rope.Tint("MemorialDirector/Props/Passarola/Mao", Rope.Skin(c.p));
                foreach (float m in new[] { 1f, -1f })
                {
                    // 肩 → 沿球边一段一段绕过去 → 手
                    var prev = body + side * (m * 0.17f * s) + new Vector3(0f, 0f, -0.05f * s);
                    const int N = 5; Vector3 at = prev;
                    for (int n = 0; n <= N; n++)
                    {
                        float a = Mathf.Lerp(115f, 28f, n / (float)N) * k + 115f * (1f - k);
                        at = ball + (d * -Mathf.Cos((180f - a) * Mathf.Deg2Rad) + side * (m * Mathf.Sin(a * Mathf.Deg2Rad))) * R * s;
                        Rope.Bar(prev, at, 0.12f * s, sleeve, y + 0.001f * n);
                        prev = at;
                    }
                    at.y = y + 0.012f;
                    var dir = -side * m;
                    Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.AngleAxis(Mathf.Atan2(-dir.z, dir.x) * Mathf.Rad2Deg, Vector3.up), new Vector3(0.2f * s, 1f, 0.2f * s)), hand, 0);
                }
            }
        }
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
        class P { public Map map; public IntVec3 cell; public Building_MDProp prop; public List<Pawn> crowd; public float r, run, kneel, stone; public readonly Dictionary<Pawn, int> due = new Dictionary<Pawn, int>(); }
        static readonly List<P> list = new List<P>();
        public static void Clear() => list.Clear();

        public static void Start(Map map, IntVec3 cell, List<Pawn> crowd, float r, float run, float kneel, float stone)
            => list.Add(new P { map = map, cell = cell, prop = Ride.FindProp(map, cell), crowd = crowd, r = r, run = run, kneel = kneel, stone = stone });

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
                    React(stage, w, p, c, Rand.ValueSeeded(p.thingIDNumber + 11));
                }
            }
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
