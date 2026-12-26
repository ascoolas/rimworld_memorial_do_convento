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
    /// <summary>
    /// 第二集第一阶段的拍摄功能：灯亮度渐变、时间快进、扔东西、持续粒子、脚印、跳舞、绑上火刑柱、游行。
    /// 都只在本条剧本里有效，开拍时清空（Clear）。
    /// </summary>
    public static class E02
    {
        public static void Clear()
        {
            lights.Clear(); lapse = null; flying.Clear(); repeats.Clear(); prints.Clear(); dancers.Clear();
            Procession.Clear();
        }

        public static void Tick(Map map)
        {
            TickLights();
            TickLapse();
            TickFlying();
            TickRepeats();
            TickPrints();
            TickDance();
            Procession.Tick();
        }

        public static void Draw() => DrawFlying();

        static float F(Cue c, string key, float def) =>
            float.TryParse(c.Get(key) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;

        // ================= 灯亮度 =================
        class Dim { public CompGlower g; public float baseR; public ColorInt baseC; public float cur = 1f, target = 1f, perTick; public Building_Candelabro cand; }
        static readonly Dictionary<CompGlower, Dim> lights = new Dictionary<CompGlower, Dim>();

        /// <summary>灯、烛台、炉火：亮度 0（灭）到 1（正常），可以超过 1，渐变秒数。</summary>
        public static bool SetBrightness(Thing t, float b, float seconds)
        {
            if (t is Building_Fogueira f) { f.SetBrightness(b, seconds); return true; }
            var g = t.TryGetComp<CompGlower>();
            if (g == null) return false;
            var flick = t.TryGetComp<CompFlickable>();
            if (flick != null && b > 0f) flick.SwitchIsOn = true;
            var fuel = t.TryGetComp<CompRefuelable>();
            if (fuel != null && b > 0f && fuel.Fuel <= 0f) fuel.Refuel(fuel.Props.fuelCapacity);
            if (!lights.TryGetValue(g, out var d))
            {
                d = new Dim { g = g, baseR = g.Props.glowRadius, baseC = g.Props.glowColor, cand = t as Building_Candelabro };
                d.cur = (d.cand != null && !d.cand.lit) ? 0f : 1f;
                lights[g] = d;
            }
            d.target = Mathf.Clamp(b, 0f, 3f);
            if (d.cand != null && d.target > 0f && !d.cand.lit) d.cand.SetLit(true);
            if (seconds <= 0f) { d.cur = d.target; d.perTick = 0f; Apply(d); }
            else d.perTick = Mathf.Abs(d.target - d.cur) / (seconds * 60f);
            return true;
        }

        static void TickLights()
        {
            if (lights.Count == 0) return;
            foreach (var d in lights.Values)
            {
                if (d.perTick <= 0f || d.cur == d.target) continue;
                d.cur = Mathf.MoveTowards(d.cur, d.target, d.perTick);
                if (d.cur == d.target) d.perTick = 0f;
                if (d.cur == d.target || Find.TickManager.TicksGame % 6 == 0) Apply(d);
            }
        }

        static void Apply(Dim d)
        {
            var t = d.g.parent;
            if (t == null || !t.Spawned) return;
            var map = t.Map;
            float b = d.cur;
            d.g.GlowRadius = Mathf.Clamp(d.baseR * Mathf.Sqrt(Mathf.Max(b, 0.01f)), 0.5f, 40f);
            d.g.GlowColor = new ColorInt(Mathf.Min(255, Mathf.RoundToInt(d.baseC.r * Mathf.Min(b, 1.5f))),
                                         Mathf.Min(255, Mathf.RoundToInt(d.baseC.g * Mathf.Min(b, 1.5f))),
                                         Mathf.Min(255, Mathf.RoundToInt(d.baseC.b * Mathf.Min(b, 1.5f))), 0);
            try
            {
                map.glowGrid.DeRegisterGlower(d.g);
                if (b > 0.01f) map.glowGrid.RegisterGlower(d.g);
            }
            catch (Exception e) { Log.WarningOnce("[导演] 灯亮度更新失败：" + e.Message, 771302); }
            if (d.cand != null && b <= 0.01f && d.cand.lit && d.perTick == 0f) d.cand.SetLit(false);
        }

        // ================= 时间快进 =================
        class Lapse { public float perTick, acc; public int left; }
        static Lapse lapse;

        /// <summary>在 seconds 秒内把钟拨到 hour（只往后拨）。</summary>
        public static void StartLapse(Map map, float hour, float seconds)
        {
            float now = GenLocalDate.HourFloat(map);
            float diff = hour - now; if (diff < 0f) diff += 24f;
            int total = Mathf.RoundToInt(diff * GenDate.TicksPerHour);
            int ticks = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f));
            lapse = total > 0 ? new Lapse { perTick = total / (float)ticks, left = total } : null;
        }

        static void TickLapse()
        {
            if (lapse == null) return;
            lapse.acc += lapse.perTick;
            int n = Mathf.Min(lapse.left, Mathf.FloorToInt(lapse.acc));
            if (n > 0)
            {
                lapse.acc -= n; lapse.left -= n;
                // 只拨“日历”（gameStartAbsTick），不动 TicksGame：以前拨 TicksGame，快进时挂着的气泡、动作、滑上鞍都按跳过的 tick 提前结束
                Find.TickManager.gameStartAbsTick += n;
            }
            if (lapse.left <= 0) lapse = null;
        }

        // ================= 扔东西 =================
        class Flight { public Thing item; public Map map; public Vector3 from, to; public int start, ticks; public float height; public bool keep; public float spin; }
        static readonly List<Flight> flying = new List<Flight>();

        public static void Throw(Pawn p, Thing item, Vector3 to, float seconds, float height, bool keep)
        {
            if (p == null || !p.Spawned || item == null) return;
            var from = p.DrawPos + new Vector3(0f, 0f, 0.3f);
            flying.Add(new Flight { item = item, map = p.Map, from = from, to = to, start = Find.TickManager.TicksGame,
                                    ticks = Mathf.Max(6, Mathf.RoundToInt(seconds * 60f)), height = height, keep = keep, spin = Rand.Range(-720f, 720f) });
        }

        static void TickFlying()
        {
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var f = flying[i];
                if (Find.TickManager.TicksGame - f.start < f.ticks) continue;
                flying.RemoveAt(i);
                var cell = f.to.ToIntVec3();
                if (f.keep && cell.InBounds(f.map) && !f.item.Destroyed)
                {
                    var t = GenSpawn.Spawn(f.item, cell, f.map);
                    TempProps.Add(t);   // 重拍时收走，不越扔越多
                }
                FleckMaker.ThrowDustPuff(f.to, f.map, 0.5f);
            }
        }

        static void DrawFlying()
        {
            if (flying.Count == 0) return;
            foreach (var f in flying)
            {
                if (f.map != Find.CurrentMap) continue;
                float u = Mathf.Clamp01((Find.TickManager.TicksGame - f.start) / (float)f.ticks);
                var pos = Vector3.Lerp(f.from, f.to, u);
                pos.z += f.height * 4f * u * (1f - u);
                pos.y = Mathf.Max(AltitudeLayer.MoteOverhead.AltitudeFor(), f.from.y + 0.02f);   // 从屋顶上往下扔（E06 SH60）：人画在屋顶层之上，瓦片也得在屋顶上面飞
                var g = f.item.Graphic;
                if (g == null) continue;
                var size = f.item.def.graphicData?.drawSize ?? Vector2.one;
                var m = Matrix4x4.TRS(pos, Quaternion.AngleAxis(f.spin * u, Vector3.up), new Vector3(size.x, 1f, size.y));
                Graphics.DrawMesh(MeshPool.plane10, m, g.MatSingleFor(f.item), 0);
            }
        }

        // ================= 持续粒子 =================
        class Repeat { public Cue cue; public Map map; public Stage stage; public int next, every, until; }
        static readonly List<Repeat> repeats = new List<Repeat>();

        public static void StartRepeat(Cue once, Map map, Stage stage, float every, float seconds)
        {
            int now = Find.TickManager.TicksGame;
            repeats.Add(new Repeat { cue = once, map = map, stage = stage, every = Mathf.Max(3, Mathf.RoundToInt(every * 60f)),
                                     next = now + Mathf.Max(3, Mathf.RoundToInt(every * 60f)),
                                     until = seconds > 0f ? now + Mathf.RoundToInt(seconds * 60f) : int.MaxValue });
        }

        static void TickRepeats()
        {
            if (repeats.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            for (int i = repeats.Count - 1; i >= 0; i--)
            {
                var r = repeats[i];
                if (now > r.until) { repeats.RemoveAt(i); continue; }
                if (now < r.next) continue;
                r.next = now + r.every;
                try { ActionCommands.Execute(r.cue, r.map, r.stage); }
                catch (Exception e) { Log.WarningOnce("[导演] 持续粒子出错：" + e.Message, 771303); repeats.RemoveAt(i); }
            }
        }

        // ================= 脚印 =================
        class Print { public ThingDef filth; public IntVec3 last; public int until; }
        static readonly Dictionary<Pawn, Print> prints = new Dictionary<Pawn, Print>();

        public static void StartPrints(Pawn p, ThingDef filth, float seconds)
        {
            if (p == null || filth == null) return;
            prints[p] = new Print { filth = filth, last = p.Position, until = seconds > 0f ? Find.TickManager.TicksGame + Mathf.RoundToInt(seconds * 60f) : int.MaxValue };
        }

        static void TickPrints()
        {
            if (prints.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            foreach (var kv in prints.ToList())
            {
                var p = kv.Key; var pr = kv.Value;
                if (p == null || !p.Spawned || now > pr.until) { prints.Remove(p); continue; }
                if (p.Position == pr.last) continue;
                if (pr.last.InBounds(p.Map)) FilthMaker.TryMakeFilth(pr.last, p.Map, pr.filth, 1);
                pr.last = p.Position;
            }
        }

        // ================= 跳舞 =================
        class Dancer { public int next, until; public System.Random rnd; }
        static readonly Dictionary<Pawn, Dancer> dancers = new Dictionary<Pawn, Dancer>();

        public static void StartDance(Pawn p, float seconds)
        {
            if (p == null) return;
            if (seconds <= 0f) { dancers.Remove(p); return; }
            var rnd = new System.Random(p.thingIDNumber * 7919 + Find.TickManager.TicksGame);
            dancers[p] = new Dancer { rnd = rnd, next = Find.TickManager.TicksGame + rnd.Next(0, 30), until = Find.TickManager.TicksGame + Mathf.RoundToInt(seconds * 60f) };
        }

        static void TickDance()
        {
            if (dancers.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            var stage = Stage.Instance;
            foreach (var kv in dancers.ToList())
            {
                var p = kv.Key; var d = kv.Value;
                if (p == null || !p.Spawned || p.Dead || now > d.until) { dancers.Remove(p); continue; }
                if (now < d.next) continue;
                d.next = now + 18 + d.rnd.Next(0, 26);   // 随机节拍，各人不同步
                if (stage == null) continue;
                var st = stage.GetState(p);
                if (d.rnd.NextDouble() < 0.45)
                {
                    var rot = new Rot4(d.rnd.Next(0, 4));
                    st.ClearFacing(); st.faceDir = rot; p.Rotation = rot;
                }
                Performance.StartAnim(p, st, d.rnd.NextDouble() < 0.6 ? "跳" : "微动", 0f, Rot4.Invalid);
            }
        }
    }

    /// <summary>
    /// 游行：几组人按顺序排成队，沿一条路线（首尾相同就是闭合环线）一起走，保持间距，可以绕很多圈。
    /// 路边的围观者在队伍经过时转头看、冒嘘声和喊叫。
    /// </summary>
    public static class Procession
    {
        class Member { public Pawn p; public float back, side; }
        class Run
        {
            public string name; public List<Vector3> pts = new List<Vector3>(); public List<float> cum = new List<float>();
            public bool loop; public float len, head, speed; public List<Member> members = new List<Member>();
            public List<Pawn> watchers = new List<Pawn>(); public int nextReact;
        }
        static readonly List<Run> runs = new List<Run>();
        static readonly Dictionary<Pawn, Run> byPawn = new Dictionary<Pawn, Run>();
        static readonly Dictionary<Pawn, Member> memberOf = new Dictionary<Pawn, Member>();

        public static void Clear() { runs.Clear(); byPawn.Clear(); memberOf.Clear(); lastFaceCue.Clear(); corridor.Clear(); }

        // 游行路线两侧的通道：开走前把站在里面的围观者挪开，闲人溜达也不进来
        static readonly HashSet<IntVec3> corridor = new HashSet<IntVec3>();
        public static bool InCorridor(IntVec3 c) => corridor.Count > 0 && corridor.Contains(c);

        static void ClearCorridor(Map map, Run r, int cols, bool keepScripted)
        {
            float half = cols / 2f + 1.0f;
            var cells = new HashSet<IntVec3>();
            for (int i = 1; i < r.pts.Count; i++)
            {
                var a = r.pts[i - 1]; var b = r.pts[i];
                var lo = new IntVec3(Mathf.FloorToInt(Mathf.Min(a.x, b.x) - half - 1), 0, Mathf.FloorToInt(Mathf.Min(a.z, b.z) - half - 1));
                var hi = new IntVec3(Mathf.CeilToInt(Mathf.Max(a.x, b.x) + half + 1), 0, Mathf.CeilToInt(Mathf.Max(a.z, b.z) + half + 1));
                foreach (var c in CellRect.FromLimits(lo, hi))
                {
                    if (!c.InBounds(map)) continue;
                    var v = c.ToVector3Shifted(); var ab = b - a; ab.y = 0f;
                    float t = ab.sqrMagnitude < 0.001f ? 0f : Mathf.Clamp01(Vector3.Dot(v - a, ab) / ab.sqrMagnitude);
                    var d = v - (a + ab * t); d.y = 0f;
                    if (d.magnitude <= half) cells.Add(c);
                }
            }
            foreach (var c in cells) corridor.Add(c);
            var members = new HashSet<Pawn>(r.members.Select(m => m.p));
            foreach (var p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (members.Contains(p) || !cells.Contains(p.Position) || byPawn.ContainsKey(p) || Ride.IsRiding(p)) continue;
                // 排法=原地：剧本自己摆的人（路边的主角、观众）站哪儿就是哪儿，不能在镜头里被瞬间挪走；只清没点名的闲人
                if (keepScripted && Stage.IsActor(p)) continue;
                IntVec3 dest = IntVec3.Invalid;
                for (int i = 1; i < GenRadial.NumCellsInRadius(12f); i++)
                {
                    var c = p.Position + GenRadial.RadialPattern[i];
                    if (!c.InBounds(map) || cells.Contains(c) || !c.Standable(map) || c.GetFirstPawn(map) != null) continue;
                    dest = c; break;
                }
                if (!dest.IsValid) continue;
                p.pather?.StopDead();
                p.Position = dest;
                p.Notify_Teleported(false, true);
                p.Drawer?.tweener?.ResetTweenedPosToRoot();
            }
        }

        public static bool InProcession(Pawn p) => byPawn.ContainsKey(p);

        public static List<Pawn> ParseQueue(string text, Map map)
        {
            var list = new List<Pawn>();
            foreach (var part in (text ?? "").Split(new[] { ';', '；', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var n = part.Trim();
                if (Crowd.IsGroupRef(n)) list.AddRange(Crowd.Members(map, Crowd.GroupName(n)));
                else { var p = Commands.FindPawn(n, map, out _); if (p != null) list.Add(p); }
            }
            return list.Distinct().ToList();
        }

        public static bool TryParseRoute(string text, out List<Vector3> pts)
        {
            pts = new List<Vector3>();
            foreach (var part in (text ?? "").Split(new[] { ';', '；' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (Commands.TryParseFloatPair(part.Trim(), out var x, out var z)) pts.Add(new Vector3(x + 0.5f, 0f, z + 0.5f));
                else if (Commands.TryParseCell(part.Trim(), out var cell)) pts.Add(cell.ToVector3Shifted());
                else return false;
            }
            return pts.Count >= 2;
        }

        /// <summary>开始一支游行。start = 队首从路线起点往前走了多少格开始（队伍已经在半路上时用）。</summary>
        public static void Start(Map map, string name, List<Pawn> pawns, List<Vector3> route, float speed, float spacing, int cols, float start, List<Pawn> watchers, bool keepPlace = false)
        {
            Stop(name);
            var r = new Run { name = name, speed = speed, head = start, watchers = watchers ?? new List<Pawn>() };
            r.pts.AddRange(route);
            r.loop = (route[0] - route[route.Count - 1]).sqrMagnitude < 0.01f;
            r.cum.Add(0f);
            for (int i = 1; i < r.pts.Count; i++) r.cum.Add(r.cum[i - 1] + (r.pts[i] - r.pts[i - 1]).magnitude);
            r.len = r.cum[r.cum.Count - 1];
            cols = Mathf.Max(1, cols);
            for (int i = 0; i < pawns.Count; i++)
            {
                var p = pawns[i];
                if (p == null || !p.Spawned || p.Dead) continue;
                foreach (var other in runs) other.members.RemoveAll(m => m.p == p);
                int row = i / cols, col = i % cols;
                var mem = new Member { p = p, back = row * spacing, side = (col - (cols - 1) / 2f) * 1.0f };
                if (keepPlace)
                {
                    // 排法=原地（E05 起默认用这个）：大家开场站在哪儿就从哪儿走，队形就是剧本摆好的样子，绝不瞬间换位。
                    // 把每个人的位置投到路线上：沿路线走了多远 = s，偏离路线多远 = side（右正）。back 先记 -s，后面统一换算。
                    Project(r, p.DrawPos, out float s0, out float sd);
                    mem.back = -s0; mem.side = sd;
                }
                r.members.Add(mem);
                byPawn[p] = r; memberOf[p] = mem;
                p.pather?.StopDead();
                if (!Stage.TryStartHold(p) && p.jobs != null)
                {
                    var job = JobMaker.MakeJob(JobDefOf.Wait_MaintainPosture);
                    job.expiryInterval = 999999;
                    p.jobs.StartJob(job, JobCondition.InterruptForced);
                }
            }
            if (keepPlace && r.members.Count > 0)
            {
                float headS = r.members.Max(m => -m.back);
                r.head = headS + start;
                foreach (var m in r.members) m.back = headS + m.back;   // 队首 back=0，后面的人 back = 比队首落后多少格
                float maxSide = r.members.Max(m => Mathf.Abs(m.side));
                cols = Mathf.Max(1, Mathf.CeilToInt(maxSide * 2f) + 1);
            }
            runs.Add(r);
            ClearCorridor(map, r, cols, keepPlace);
            Place(r);
        }

        /// <summary>点 v 投到路线上：s = 沿路线的距离，side = 在前进方向右侧多远（左为负）。</summary>
        static void Project(Run r, Vector3 v, out float s, out float side)
        {
            s = 0f; side = 0f; float best = float.MaxValue;
            for (int i = 1; i < r.pts.Count; i++)
            {
                var a = r.pts[i - 1]; var ab = r.pts[i] - a; ab.y = 0f;
                float L = ab.magnitude; if (L < 0.001f) continue;
                var dir = ab / L;
                var av = v - a; av.y = 0f;
                float t = Vector3.Dot(av, dir);
                bool first = i == 1;
                float tc = first ? Mathf.Min(t, L) : Mathf.Clamp(t, 0f, L);   // 第一段往后延长：起点后面排队的人
                var foot = a + dir * tc;
                var d = v - foot; d.y = 0f;
                if (d.sqrMagnitude < best)
                {
                    best = d.sqrMagnitude; s = r.cum[i - 1] + tc;
                    var right = new Vector3(dir.z, 0f, -dir.x);
                    side = Vector3.Dot(d, right);
                }
            }
        }

        public static void Stop(string name)
        {
            foreach (var r in runs.Where(x => name == null || x.name == name).ToList())
            {
                foreach (var m in r.members)
                {
                    byPawn.Remove(m.p); memberOf.Remove(m.p);
                    if (m.p == null || !m.p.Spawned) continue;
                    m.p.pather?.StopDead();
                    m.p.Notify_Teleported(false, true);
                    m.p.Drawer?.tweener?.ResetTweenedPosToRoot();
                }
                runs.Remove(r);
            }
        }

        public static void SetSpeed(string name, float speed)
        {
            foreach (var r in runs.Where(x => x.name == name)) r.speed = speed;
        }

        // 路线上 s 格处的位置和前进方向
        static void At(Run r, float s, out Vector3 pos, out Vector3 dir)
        {
            if (r.loop) { s %= r.len; if (s < 0f) s += r.len; }
            if (s <= 0f)
            {
                dir = (r.pts[1] - r.pts[0]).normalized;
                pos = r.pts[0] + dir * s;   // 还没“上路”的人排在起点后面
                return;
            }
            if (s >= r.len)
            {
                int k = r.pts.Count - 1;
                dir = (r.pts[k] - r.pts[k - 1]).normalized;
                pos = r.pts[k];   // 开放路线：走到终点就停在那里（后面的人会挤上来，间距不变）
                return;
            }
            int i = 1;
            while (i < r.cum.Count - 1 && r.cum[i] < s) i++;
            float segLen = r.cum[i] - r.cum[i - 1];
            float u = segLen > 0f ? (s - r.cum[i - 1]) / segLen : 0f;
            dir = (r.pts[i] - r.pts[i - 1]).normalized;
            pos = Vector3.Lerp(r.pts[i - 1], r.pts[i], u);
        }

        static Vector3 MemberPos(Run r, Member m, out Vector3 dir)
        {
            float s = r.head - m.back;
            if (!r.loop && s > r.len) s = r.len - 0.01f;
            At(r, s, out var pos, out dir);
            if (Mathf.Abs(m.side) < 0.01f) return pos;
            // 拐角：侧边的人不能在拐点一下子横跳过去。用前后各 0.9 格的方向取平均，侧向在 1.8 格里慢慢转过来
            At(r, s - 0.9f, out _, out var d0); At(r, s + 0.9f, out _, out var d1);
            var avg = (d0 + d1); avg.y = 0f;
            if (avg.sqrMagnitude < 0.0001f) avg = dir; else avg.Normalize();
            var right = new Vector3(avg.z, 0f, -avg.x);
            return pos + right * m.side;
        }

        public static bool TryGetDrawPos(Pawn p, out Vector3 w)
        {
            w = default;
            if (byPawn.Count == 0 || !byPawn.TryGetValue(p, out var r) || !memberOf.TryGetValue(p, out var m)) return false;
            w = MemberPos(r, m, out _);
            return true;
        }

        public static void Tick()
        {
            if (runs.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            foreach (var r in runs.ToList())
            {
                r.members.RemoveAll(m => m.p == null || !m.p.Spawned || m.p.Dead);
                if (r.members.Count == 0) { runs.Remove(r); continue; }
                r.head += r.speed / 60f;
                if (!r.loop && r.head - r.members.Max(m => m.back) >= r.len) r.head = r.len + r.members.Max(m => m.back);
                Place(r);
                if (now >= r.nextReact) { r.nextReact = now + 20; React(r); }
            }
        }

        static void Place(Run r)
        {
            var stage = Stage.Instance;
            foreach (var m in r.members)
            {
                var p = m.p;
                if (!p.Spawned) continue;
                if (p.pather != null && p.pather.Moving) p.pather.StopDead();
                var pos = MemberPos(r, m, out var dir);
                var cell = pos.ToIntVec3();
                if (cell.InBounds(p.Map) && p.Position != cell) p.Position = cell;
                var rot = Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? (dir.x > 0 ? Rot4.East : Rot4.West) : (dir.z > 0 ? Rot4.North : Rot4.South);
                if (stage != null && Stage.IsActor(p))
                {
                    var st = stage.GetState(p);
                    // 剧本单独让这个人转头（<面向>）时，在 2 秒内不改他的朝向
                    if (st.faceDir != rot && Find.TickManager.TicksGame - (lastFaceCue.TryGetValue(p, out var lf) ? lf : -999) > 120) { st.ClearFacing(); st.faceDir = rot; }
                }
                else if (p.Rotation != rot) p.Rotation = rot;
            }
        }

        static readonly Dictionary<Pawn, int> lastFaceCue = new Dictionary<Pawn, int>();
        /// <summary>剧本里对游行中的人下了 &lt;面向&gt;：暂时让剧本说了算。</summary>
        public static void NoteFaceCue(Pawn p) { if (p != null && byPawn.ContainsKey(p)) lastFaceCue[p] = Find.TickManager.TicksGame; }

        static void React(Run r)
        {
            if (r.watchers.Count == 0) return;
            var stage = Stage.Instance;
            foreach (var w in r.watchers)
            {
                if (w == null || !w.Spawned || w.Dead || byPawn.ContainsKey(w)) continue;
                Pawn near = null; float best = 36f;   // 6 格以内
                foreach (var m in r.members)
                {
                    float d = (m.p.Position - w.Position).LengthHorizontalSquared;
                    if (d < best) { best = d; near = m.p; }
                }
                if (near == null) continue;
                var delta = near.Position - w.Position;
                var rot = Mathf.Abs(delta.x) > Mathf.Abs(delta.z) ? (delta.x > 0 ? Rot4.East : Rot4.West) : (delta.z > 0 ? Rot4.North : Rot4.South);
                if (stage != null && Stage.IsActor(w)) { var st = stage.GetState(w); st.ClearFacing(); st.faceDir = rot; }
                w.Rotation = rot;
                if (Rand.Chance(0.04f))
                    Performance.Bubble(w, Rand.Chance(0.6f) ? "骂" : "嚎叫", near);   // 原版头顶气泡：辱骂 / 尖叫
            }
        }
    }

    /// <summary>绑上火刑柱：人站在柱子前面不动，跟柱子画在一起；死后尸体留在柴堆上，柴堆烧成灰时一起烧掉。</summary>
    public static class Stake
    {
        public static readonly Dictionary<Pawn, Vector3> bound = new Dictionary<Pawn, Vector3>();

        public static void Clear() => bound.Clear();

        public static void Bind(Pawn p, Building_Pyre pyre)
        {
            if (p == null || pyre == null) return;
            var at = pyre.TrueCenter() + new Vector3(0f, 0f, -0.15f);   // 柱子前面一点，人挡住柱子下半截
            bound[p] = at;
            p.pather?.StopDead();
            if (!Stage.TryStartHold(p) && p.jobs != null)
            {
                var job = JobMaker.MakeJob(JobDefOf.Wait_MaintainPosture);
                job.expiryInterval = 999999;
                p.jobs.StartJob(job, JobCondition.InterruptForced);
            }
            var cell = at.ToIntVec3();
            if (cell.InBounds(p.Map)) p.Position = cell;
            var stage = Stage.Instance;
            if (stage != null && Stage.IsActor(p))
            {
                var st = stage.GetState(p);
                st.posture = PawnPosture.Standing; st.poseOffset = Vector3.zero;
                st.ClearFacing(); st.faceDir = Rot4.South;
            }
            p.Rotation = Rot4.South;
        }

        public static void Release(Pawn p)
        {
            if (p == null || !bound.Remove(p) || !p.Spawned) return;
            var map = p.Map; var cell = p.Position;
            if (!cell.Standable(map)) CellFinder.TryFindRandomCellNear(cell, map, 3, c => c.Standable(map), out cell);
            if (cell.IsValid) p.Position = cell;
            p.Notify_Teleported(false, true);
            p.Drawer?.tweener?.ResetTweenedPosToRoot();
        }

        public static void Tick()
        {
            if (bound.Count == 0) return;
            foreach (var kv in bound.ToList())
            {
                var p = kv.Key;
                if (p == null || !p.Spawned || p.Dead) { bound.Remove(p); continue; }
                if (p.pather != null && p.pather.Moving) p.pather.StopDead();
                var cell = kv.Value.ToIntVec3();
                if (p.Position != cell && cell.InBounds(p.Map)) p.Position = cell;
                if (p.Rotation != Rot4.South) p.Rotation = Rot4.South;
            }
        }

        public static bool TryGetDrawPos(Pawn p, out Vector3 w) => bound.TryGetValue(p, out w);

        /// <summary>柴堆烧成灰：柴堆上的尸体一起烧掉。</summary>
        public static void BurnCorpses(Building_Pyre pyre)
        {
            if (pyre == null || !pyre.Spawned) return;
            foreach (var cell in pyre.OccupiedRect())
                foreach (var corpse in cell.GetThingList(pyre.Map).OfType<Corpse>().ToList())
                {
                    FleckMaker.ThrowSmoke(corpse.DrawPos, pyre.Map, 1.5f);
                    corpse.Destroy(DestroyMode.Vanish);
                }
        }
    }
}
