using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>
    /// 上道具 / 下道具：人（或马）坐在移动道具的某个座位上，道具走到哪里人跟到哪里。
    /// 抬高：人画高几格（亲王的高跷），可以在脚下画高跷。
    /// 都只在本条剧本里有效，开拍时清空。
    /// </summary>
    public static class Ride
    {
        class Seat { public bool orbit; public Vector3 centre; public Pawn around; public float radius, period, angle0; public bool ccw; public Pawn mount; public Building_MDProp prop; public Vector2 local; public Rot4 face; public Vector3 from; public int start, ticks; public List<Vector3> path; public bool vanish; public Pawn hand; public bool handRight = true; public float handAng, handDist; public Pawn lifter; public bool hip; public bool keepFace, settle; public Vector2 fromLocal; public int walkStart, walkTicks; public int quarter; }

        static readonly Dictionary<Pawn, Seat> seats = new Dictionary<Pawn, Seat>();
        static readonly Dictionary<Pawn, float> raised = new Dictionary<Pawn, float>();
        static readonly HashSet<Pawn> stilts = new HashSet<Pawn>();
        static readonly AccessTools.FieldRef<Pawn_DrawTracker, Pawn> drawPawn = AccessTools.FieldRefAccess<Pawn_DrawTracker, Pawn>("pawn");

        public static void Clear() { seats.Clear(); raised.Clear(); stilts.Clear(); }

        public static Building_MDProp FindProp(Map map, IntVec3 cell)
        {
            if (map == null) return null;
            // 同一格有好几件时，用最新放的那件；放在别的道具上的（车上的棺罩、船上的桨）排最后，免得“移动道具 到=车”抓到车上的东西
            var all = map.listerThings.AllThings.OfType<Building_MDProp>().OrderBy(b => b.Carrier != null).ThenByDescending(b => b.thingIDNumber).ToList();
            return all.FirstOrDefault(b => b.DrawPos.ToIntVec3() == cell)
                ?? all.FirstOrDefault(b => b.VisualRect.Contains(cell))
                ?? all.FirstOrDefault(b => b.OccupiedRect().Contains(cell));
        }

        /// <summary>
        /// 重新放一件多层道具之前，清掉同种的旧件：原格或画面上就在这格的，以及上一镜开走了的（船），
        /// 连同挂在它们上面的东西（桨）。不清的话旧船会被移动指令拿走，新船留在原地像个分身。
        /// </summary>
        public static int ClearOldCopies(Map map, ThingDef def, IntVec3 at)
        {
            var all = map.listerThings.AllThings.OfType<Building_MDProp>().ToList();
            var old = all.Where(b => b.def == def && (b.Position == at || b.DrawPos.ToIntVec3() == at || b.HasTravelled)).ToList();
            int n = 0;
            foreach (var b in old)
            {
                foreach (var hang in all.Where(x => x.Carrier == b && !x.Destroyed).ToList()) { hang.Destroy(DestroyMode.Vanish); n++; }
                if (!b.Destroyed) { b.Destroy(DestroyMode.Vanish); n++; }
            }
            return n;
        }

        public static void Attach(Pawn p, Building_MDProp prop, Vector2 local, Rot4 face, float seconds = 0f)
        {
            if (p == null || prop == null) return;
            // 已经在这件道具上：在它自己的坐标里走到新座位（船在飞、在转都不影响），路上脸朝走的方向
            if (seats.TryGetValue(p, out var on) && on.prop == prop && seconds > 0f)
            {
                on.fromLocal = LocalNow(on); on.local = local; on.face = face; on.ticks = 0;
                on.walkStart = Find.TickManager.TicksGame; on.walkTicks = Mathf.RoundToInt(seconds * 60f);
                return;
            }
            seats[p] = new Seat { quarter = Quarter(prop, 0), prop = prop, local = local, face = face, from = p.DrawPos, start = Find.TickManager.TicksGame, ticks = Mathf.RoundToInt(seconds * 60f) };
            p.pather?.StopDead();
            if (!Stage.TryStartHold(p) && p.jobs != null)
            {
                var job = JobMaker.MakeJob(JobDefOf.Wait_MaintainPosture);
                job.expiryInterval = 999999;
                p.jobs.StartJob(job, JobCondition.InterruptForced);
            }
            Place(p, seats[p]);
            var stage = Stage.Instance;
            if (stage != null && Stage.IsActor(p))
            {
                var st = stage.GetState(p);
                st.ClearFacing(); st.faceDir = face.IsValid ? face : prop.Facing;
                p.Rotation = st.faceDir;
            }
        }

        static Vector2 LocalNow(Seat s)
        {
            if (s.walkTicks <= 0) return s.local;
            return Vector2.Lerp(s.fromLocal, s.local, Easing.Walk((Find.TickManager.TicksGame - s.walkStart) / (float)s.walkTicks));
        }
        /// <summary>在道具上走到新座位要几秒（按速度，格/秒）。</summary>
        public static float SeatWalkSeconds(Pawn p, Vector2 to, float speed) => p != null && seats.TryGetValue(p, out var s) && s.prop != null ? Mathf.Max(0.15f, (to - LocalNow(s)).magnitude / Mathf.Max(0.2f, speed)) : 0f;
        static int Quarter(Building_MDProp prop, int was)
        {
            float q = prop.Heading / 90f;
            return Mathf.Abs(q - was) > 0.6f ? Mathf.RoundToInt(q) : was;   // 过了 54° 才换朝向，免得在 45° 上来回跳
        }
        /// <summary>坐在道具上的人现在的座位（道具自己的坐标）；没坐着 = null。</summary>
        public static Vector2? SeatOf(Pawn p) => p != null && seats.TryGetValue(p, out var s) && s.prop != null ? LocalNow(s) : (Vector2?)null;
        public static Building_MDProp PropOf(Pawn p) => p != null && seats.Count > 0 && seats.TryGetValue(p, out var s) ? s.prop : null;
        /// <summary>坐在会飞的道具上的人：跟船身一起变大变小。1 = 原大小。</summary>
        public static float ScaleOf(Pawn p)
        {
            if (seats.Count == 0 || p == null || !seats.TryGetValue(p, out var s) || s.prop == null || !s.prop.Spawned || !(s.prop.Ext?.flies ?? false)) return 1f;
            return s.prop.ScaleNow;
        }

        const float MaxStepOff = 3f;   // 下马、松手、放下：最多一步滑这么远（格）

        public static void Detach(Pawn p, IntVec3? to)
        {
            if (p == null || !seats.TryGetValue(p, out var old) || !p.Spawned) { if (p != null) seats.Remove(p); return; }
            var map = p.Map;
            var here = Valid(old) ? SeatPos(old) : p.DrawPos;
            var cell = to ?? here.ToIntVec3();
            if (!cell.Standable(map)) CellFinder.TryFindRandomCellNear(cell, map, 4, c => c.Standable(map), out cell);
            p.pather?.StopDead();
            if (!cell.IsValid || !cell.InBounds(map)) { seats.Remove(p); Settle(p); return; }
            // 落脚格离得远（坐骑没走到位）：绝不从半路平移飘过去，就近下来（2026-12-24 SH63）
            if ((cell.ToVector3Shifted() - here).MagnitudeHorizontal() > MaxStepOff)
            {
                var near = here.ToIntVec3();
                var want = cell;
                var spots = GenRadial.RadialCellsAround(near, 1.9f, true).Where(c => c != near && c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map) == null).ToList();
                cell = spots.Count > 0 ? spots.OrderBy(c => c.DistanceToSquared(want)).First() : near;
                WayClear.Problem($"{p.LabelShort} 下来的地方离落脚格 {want.x},{want.z} 太远，改在旁边 {cell.x},{cell.z} 落地。");
            }
            // 2026-12-18：松手后从画面上现在的位置走到落脚格（按每秒 2 格，最少 0.25 秒），不瞬移；朝向保持不变
            var dest = cell.ToVector3Shifted(); dest.y = here.y;
            float dist = (dest - here).MagnitudeHorizontal();
            if (dist < 0.05f) { seats.Remove(p); p.Position = cell; Settle(p); return; }
            seats[p] = new Seat { path = new List<Vector3> { here, dest }, start = Find.TickManager.TicksGame, ticks = Mathf.Max(15, Mathf.RoundToInt(dist / 2f * 60f)), face = Rot4.Invalid, keepFace = true, settle = true };
        }

        static void Settle(Pawn p)
        {
            // 坐着时格子是一格一格硬改的，寻路器还记着上船前的位置（例如登场的广场）：
            // 不重置的话，下船后一走路，人会先“嗖”地画回那个旧位置（SH76 老夫妇、巴尔塔萨飞出画面）
            p.Notify_Teleported(false, true);
            p.Drawer?.tweener?.ResetTweenedPosToRoot();
        }

        static float HandAngle(Pawn lead, bool right)
        {
            var v = RightOf(lead.Rotation) * (right ? 1f : -1f);
            // 身边那格站不了人（过门、贴墙）：改成跟在身后半步
            var side = (lead.DrawPos + v * 0.6f).ToIntVec3();
            if (!side.InBounds(lead.Map) || !side.Standable(lead.Map)) v = -lead.Rotation.FacingCell.ToVector3();
            return Mathf.Atan2(v.z, v.x) * Mathf.Rad2Deg;
        }

        static void StepHand(Seat s)
        {
            // 每刻：角度朝目标转（最多 6°/刻，掉头时绕着对方走半圈），距离朝 0.55 靠
            s.handAng = Mathf.MoveTowardsAngle(s.handAng, HandAngle(s.hand, s.handRight), 6f);
            s.handDist = Mathf.MoveTowards(s.handDist, 0.55f, 0.04f);
        }

        public static bool IsRiding(Pawn p) => seats.ContainsKey(p);

        /// <summary>骑马：人坐在马背上，马走到哪人跟到哪，朝向跟马。</summary>
        public static void MountOn(Pawn rider, Pawn mount, float seconds = 0f)
        {
            if (rider == null || mount == null || rider == mount) return;
            // 用时>0：从站的地方滑上鞍（镜头里上马，不瞬移）；开场 秒=0 摆好的直接坐上
            seats[rider] = new Seat { mount = mount, from = rider.DrawPos, start = Find.TickManager.TicksGame, ticks = Mathf.RoundToInt(Mathf.Max(0f, seconds) * 60f) };
            rider.pather?.StopDead();
            Stage.TryStartHold(rider);
            Place(rider, seats[rider]);
        }

        /// <summary>绕圈：人一直绕着目标转（亲王踩着高跷绕王后），目标走到哪圈跟到哪。</summary>
        public static void Orbit(Pawn p, Pawn target, float radius, float period, bool ccw)
        {
            if (p == null || target == null || p == target) return;
            var d = p.DrawPos - target.DrawPos;
            float a0 = d.sqrMagnitude < 0.01f ? -Mathf.PI / 2f : Mathf.Atan2(d.z, d.x);
            seats[p] = new Seat { orbit = true, around = target, radius = Mathf.Max(0.5f, radius), period = Mathf.Max(0.5f, period), ccw = ccw, angle0 = a0,
                                  from = p.DrawPos, start = Find.TickManager.TicksGame, ticks = 30 };
            p.pather?.StopDead();
            Stage.TryStartHold(p);
            Place(p, seats[p]);
        }

        /// <summary>绕着地上的一个点转（驴拉水车）。</summary>
        public static void OrbitPoint(Pawn p, Vector3 centre, float radius, float period, bool ccw)
        {
            if (p == null) return;
            var d = p.DrawPos - centre;
            float a0 = d.sqrMagnitude < 0.01f ? -Mathf.PI / 2f : Mathf.Atan2(d.z, d.x);
            seats[p] = new Seat { orbit = true, centre = centre, radius = Mathf.Max(0.5f, radius), period = Mathf.Max(0.5f, period), ccw = ccw, angle0 = a0,
                                  from = p.DrawPos, start = Find.TickManager.TicksGame, ticks = 30 };
            p.pather?.StopDead();
            if (!Stage.TryStartHold(p) && p.jobs != null)
            {
                var job = JobMaker.MakeJob(JobDefOf.Wait_MaintainPosture);
                job.expiryInterval = 999999;
                p.jobs.StartJob(job, JobCondition.InterruptForced);
            }
            Place(p, seats[p]);
        }

        /// <summary>牵手：p 走在 lead 的右手（或左手）边，lead 走到哪跟到哪，朝向跟 lead。</summary>
        public static void HoldHand(Pawn p, Pawn lead, bool right)
        {
            if (p == null || lead == null || p == lead) return;
            // 2026-12-18 SH06/08：从跟随者此刻的位置开始，绕着牵的人慢慢转到身边（不再一下跳到另一侧）
            var rel = p.DrawPos - lead.DrawPos; rel.y = 0f;
            float ang = rel.sqrMagnitude > 0.0001f ? Mathf.Atan2(rel.z, rel.x) * Mathf.Rad2Deg : HandAngle(lead, right);
            seats[p] = new Seat { hand = lead, handRight = right, handAng = ang, handDist = Mathf.Min(rel.magnitude, 1.6f), from = p.DrawPos, start = Find.TickManager.TicksGame, ticks = 0 };
            p.pather?.StopDead();
            Stage.TryStartHold(p);
            Place(p, seats[p]);
        }

        /// <summary>举起：child 挂在 lifter 的钩子上举高，左右晃（SH18–19 外甥）。</summary>
        /// hip=抱在身侧（大人抱着走）；否则=举过头顶左右晃。2026-12-19：两岁小孩原版算婴儿=倒地，会躺着画、和大人穿模，
        /// 被举/被抱时一律按站姿画（GetPosture 补丁），并画在大人前面一层。
        public static void LiftUp(Pawn child, Pawn lifter, bool hip = false)
        {
            if (child == null || lifter == null || child == lifter) return;
            var from = seats.TryGetValue(child, out var old) && Valid(old) ? SeatPos(old) : child.DrawPos;   // 从别人手里接过来：从那人的位置滑过来，不跳
            seats[child] = new Seat { lifter = lifter, hip = hip, from = from, start = Find.TickManager.TicksGame, ticks = 30 };
            child.pather?.StopDead();
            Stage.TryStartHold(child);
            Place(child, seats[child]);
        }

        public static bool IsHolding(Pawn p) => p != null && seats.TryGetValue(p, out var s) && (s.hand != null || s.lifter != null);

        public static void StopOrbit(Pawn p) { if (p != null && seats.TryGetValue(p, out var s) && s.orbit) Detach(p, null); }

        static float OrbitAngle(Seat s) => s.angle0 + (s.ccw ? 1f : -1f) * 2f * Mathf.PI * (Find.TickManager.TicksGame - s.start) / (s.period * 60f);

        static bool Valid(Seat s) => s.hand != null ? s.hand.Spawned && !s.hand.Dead : s.lifter != null ? s.lifter.Spawned && !s.lifter.Dead : s.path != null ? true : s.orbit && s.around == null ? true : s.around != null ? s.around.Spawned && !s.around.Dead : s.mount != null ? s.mount.Spawned && !s.mount.Dead : s.prop != null && s.prop.Spawned;

        /// <summary>补丁：Pawn.Swimming —— 坐在船上的人在水面格子上也不算游泳（不画成游泳姿势）。</summary>
        /// <summary>补丁：PawnUtility.GetPosture —— 被举起/抱着的孩子（哪怕原版算倒地的婴儿）一律按站姿画，不躺。</summary>
        public static void GetPosture_Postfix(Pawn __0, ref PawnPosture __result)
        {
            var p = __0; if (seats.Count == 0 || p == null || __result == PawnPosture.Standing) return;
            if (seats.TryGetValue(p, out var s) && s.lifter != null && Valid(s)) __result = PawnPosture.Standing;
        }

        public static bool Swimming_Prefix(Pawn __instance, ref bool __result)
        {
            if (seats.Count == 0 || !seats.ContainsKey(__instance)) return true;
            __result = false; return false;
        }

        public static void Raise(Pawn p, float height, bool drawStilts)
        {
            if (p == null) return;
            if (height == 0f) { raised.Remove(p); stilts.Remove(p); return; }
            raised[p] = height;
            if (drawStilts) stilts.Add(p); else stilts.Remove(p);
        }

        /// <summary>沿折线直飞（鸟）：不走寻路，飞过墙和屋顶；seconds 秒飞完；vanish=飞到终点就消失（飞出画面）。</summary>
        public static void Glide(Pawn p, List<Vector3> points, float seconds, bool vanish)
        {
            if (p == null || points == null || points.Count == 0) return;
            var start = seats.TryGetValue(p, out var old) && Valid(old) ? SeatPos(old) : p.Position.ToVector3Shifted();   // 不含飞行抬高，免得起点一跳
            var path = new List<Vector3> { start };
            path.AddRange(points);
            seats[p] = new Seat { path = path, start = Find.TickManager.TicksGame, ticks = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f)), vanish = vanish, face = Rot4.Invalid };
            p.pather?.StopDead();
            Stage.TryStartHold(p);
            Place(p, seats[p]);
        }

        static float GlideT(Seat s) => Mathf.Clamp01((Find.TickManager.TicksGame - s.start) / (float)s.ticks);

        static Vector3 GlidePos(Seat s, out Vector3 dir)
        {
            float total = 0f; for (int i = 1; i < s.path.Count; i++) total += (s.path[i] - s.path[i - 1]).magnitude;
            float want = GlideT(s) * total; dir = s.path.Count > 1 ? s.path[1] - s.path[0] : Vector3.zero;
            for (int i = 1; i < s.path.Count; i++)
            {
                var seg = s.path[i] - s.path[i - 1]; float len = seg.magnitude;
                dir = seg;
                if (want <= len || i == s.path.Count - 1) return s.path[i - 1] + seg * (len > 0.001f ? Mathf.Clamp01(want / len) : 1f);
                want -= len;
            }
            return s.path[s.path.Count - 1];
        }

        // 人的右手在画面上的方向：面朝南（对着镜头）右手在画面左边
        static Vector3 RightOf(Rot4 r) => r == Rot4.South ? new Vector3(-1f, 0f, 0f) : r == Rot4.North ? new Vector3(1f, 0f, 0f) : r == Rot4.East ? new Vector3(0f, 0f, -1f) : new Vector3(0f, 0f, 1f);

        static Vector3 SeatPos(Seat s)
        {
            if (s.hand != null) { float r = s.handAng * Mathf.Deg2Rad; return s.hand.DrawPos + new Vector3(Mathf.Cos(r), 0f, Mathf.Sin(r)) * s.handDist; }
            if (s.lifter != null)
            {
                // 挂在钩子上（钩子在左腕）：举到头顶高度，左右轻轻晃
                var lp = s.lifter.DrawPos; var r = s.lifter.Rotation;
                if (s.hip)
                {
                    // 抱在身侧：腰的高度，稍微靠朝向前方；面朝北（背对镜头）时孩子被大人身子挡在后面
                    var fwd = r.FacingCell.ToVector3() * 0.16f;
                    return lp + new Vector3(fwd.x, r == Rot4.North ? -0.06f : 0.06f, 0.12f + fwd.z * 0.3f);
                }
                var side = -RightOf(r) * 0.22f;
                float sway = 0.07f * Mathf.Sin(Find.TickManager.TicksGame / 60f * Mathf.PI * 2f * 0.6f);
                return lp + side + new Vector3(sway, 0.05f, 0.6f);   // 举起来的孩子画在大人前面一层（不和大人互相穿插）
            }
            if (s.path != null) return GlidePos(s, out _);
            if (s.orbit)
            {
                float a = OrbitAngle(s); var c = s.around != null ? s.around.DrawPos : s.centre;
                return new Vector3(c.x + Mathf.Cos(a) * s.radius, c.y, c.z + Mathf.Sin(a) * s.radius);
            }
            if (s.mount != null) { var m = s.mount.DrawPos; m.z += 0.3f; return m; }   // 坐在马背上
            return s.prop.SeatWorld(LocalNow(s));
        }

        static void Place(Pawn p, Seat s)
        {
            if (!p.Spawned || !Valid(s)) return;
            // 骑着：格子就是坐骑的格子（不按画面位置算，免得人和坐骑一会儿同格一会儿不同格，触发原版“同格错开”来回抖）
            var cell = s.mount != null ? s.mount.Position : SeatPos(s).ToIntVec3();
            bool okCell = s.hand == null || (cell.InBounds(p.Map) && cell.Standable(p.Map) && cell != s.hand.Position);   // 牵手：不挪进墙里、不和对方同格（同格原版会错开抖）
            if (okCell && cell.InBounds(p.Map) && p.Position != cell) p.Position = cell;   // 格子跟上（镜头跟随、光照用）
            if (s.path != null)
            {
                GlidePos(s, out var d);
                if (s.keepFace) return;
                if (d.sqrMagnitude > 0.0001f) p.Rotation = Mathf.Abs(d.x) >= Mathf.Abs(d.z) * 0.8f ? (d.x > 0 ? Rot4.East : Rot4.West) : (d.z > 0 ? Rot4.North : Rot4.South);
                var stg1 = Stage.Instance;
                if (stg1 != null && Stage.IsActor(p)) { var sg = stg1.GetState(p); sg.ClearFacing(); sg.faceDir = p.Rotation; }
                return;
            }
            if (s.orbit)
            {
                // 朝着绕圈前进的方向
                float a = OrbitAngle(s); float tx = -Mathf.Sin(a), tz = Mathf.Cos(a);
                if (!s.ccw) { tx = -tx; tz = -tz; }
                var rot = Mathf.Abs(tx) > Mathf.Abs(tz) ? (tx > 0 ? Rot4.East : Rot4.West) : (tz > 0 ? Rot4.North : Rot4.South);
                p.Rotation = rot;
                var stg0 = Stage.Instance;
                if (stg0 != null && Stage.IsActor(p)) { var so = stg0.GetState(p); so.ClearFacing(); so.faceDir = rot; }
                return;
            }
            if (s.hand != null)
            {
                StepHand(s);
                p.Rotation = s.hand.Rotation;
                var stgH = Stage.Instance;
                if (stgH != null && Stage.IsActor(p)) { var sh = stgH.GetState(p); sh.ClearFacing(); sh.faceDir = p.Rotation; }
                return;
            }
            if (s.lifter != null)
            {
                p.Rotation = Rot4.South;
                var stgL = Stage.Instance;
                if (stgL != null && Stage.IsActor(p)) { var sl = stgL.GetState(p); sl.ClearFacing(); sl.faceDir = Rot4.South; }
                return;
            }
            if (s.mount != null)
            {
                p.Rotation = s.mount.Rotation;
                var stg = Stage.Instance;
                if (stg != null && Stage.IsActor(p)) { var st0 = stg.GetState(p); st0.ClearFacing(); st0.faceDir = s.mount.Rotation; }
                return;
            }
            if (s.walkTicks > 0)
            {
                bool arrived = Find.TickManager.TicksGame - s.walkStart >= s.walkTicks;
                var d = Quaternion.AngleAxis(s.prop.Facing.AsAngle + s.prop.Heading, Vector3.up) * new Vector3(s.local.x - s.fromLocal.x, 0f, s.local.y - s.fromLocal.y);
                var to = arrived && s.face.IsValid ? s.face : Mathf.Abs(d.x) >= Mathf.Abs(d.z) ? (d.x > 0 ? Rot4.East : Rot4.West) : (d.z > 0 ? Rot4.North : Rot4.South);
                if (d.sqrMagnitude > 0.0001f || arrived && s.face.IsValid) Turn(p, to);
                if (arrived) s.walkTicks = 0;
            }
            // 船转过 90°，站在上面的人也跟着转过去（人始终正着画，不倒过来）
            int nq = Quarter(s.prop, s.quarter);
            if (nq != s.quarter && !Performance.HoldsStill(p)) { Turn(p, new Rot4(((p.Rotation.AsInt + nq - s.quarter) % 4 + 4) % 4)); s.quarter = nq; }
            if (Stage.IsActor(p)) return;                     // 演员的朝向交给待命工作（之后还能 <面向>）
            var face = s.face.IsValid ? s.face : s.prop.Facing;
            if (p.Rotation != face) p.Rotation = face;
        }

        static void Turn(Pawn p, Rot4 r)
        {
            p.Rotation = r;
            var stg = Stage.Instance;
            if (stg != null && Stage.IsActor(p)) { var st = stg.GetState(p); st.ClearFacing(); st.faceDir = r; }
        }

        /// <summary>补丁：PawnCollisionTweenerUtility.PawnCollisionPosOffsetFor。骑手、坐骑、坐在道具上的人和马不做原版的同格错开（移动时会剧烈抖动）。</summary>
        public static bool CollisionOffset_Prefix(Pawn pawn, ref Vector3 __result)
        {
            if (seats.Count == 0 || pawn == null) return true;
            if (seats.ContainsKey(pawn)) { __result = Vector3.zero; return false; }   // 坐车、上道具、骑马的人和挂在车前的马
            foreach (var s in seats.Values) if (s.mount == pawn) { __result = Vector3.zero; return false; }
            return true;
        }

        public static void Tick()
        {
            if (seats.Count == 0) return;
            foreach (var kv in seats.ToList())
            {
                var p = kv.Key; var s = kv.Value;
                if (p == null || !p.Spawned || p.Dead || !Valid(s)) { seats.Remove(p); continue; }
                if (p.pather != null && p.pather.Moving) p.pather.StopDead();
                Place(p, s);
                if (s.path != null && GlideT(s) >= 1f)
                {
                    seats.Remove(p);
                    if (s.vanish) { Birds.Land(p); p.Destroy(DestroyMode.Vanish); }   // 飞出画面：不留在场上
                    else if (s.settle) Settle(p);
                }
            }
        }

        /// <summary>补丁：Pawn_DrawTracker.DrawPos（先于表演偏移执行）。</summary>
        public static void DrawPos_Postfix(Pawn_DrawTracker __instance, ref Vector3 __result)
        {
            var p = drawPawn(__instance);
            if (p == null) return;
            // 游行、绑在火刑柱上：位置由它们定
            if ((Procession.TryGetDrawPos(p, out var pw) || Stake.TryGetDrawPos(p, out pw)))
            { __result.x = pw.x; __result.z = pw.z; if (raised.TryGetValue(p, out var h0)) __result.z += h0; return; }
            if (seats.Count == 0 && raised.Count == 0) return;
            if (seats.TryGetValue(p, out var s) && Valid(s))
            {
                var w = SeatPos(s);
                if (s.path != null)
                {
                    // 原版飞行时往上抬的那一截：只有鸟才有。人下马时格子一换，这个差值会跳，人就往上弹一下（SH63）
                    float lift = p.RaceProps.Humanlike || s.settle ? 0f : Mathf.Clamp(__result.z - p.Position.ToVector3Shifted().z, 0f, 1.5f);
                    __result.x = w.x; __result.z = w.z + lift;
                    if (raised.TryGetValue(p, out var hg)) __result.z += hg;
                    return;
                }
                if (s.ticks > 0)
                {
                    float t = (Find.TickManager.TicksGame - s.start) / (float)s.ticks;
                    if (t < 1f) w = Vector3.Lerp(s.from, w, t * t * (3f - 2f * t)); else s.ticks = 0;   // 走上座位，不跳
                }
                __result.x = w.x; __result.z = w.z;
                if (s.prop != null) { float sy = s.prop.SeatAltitude; if (!float.IsNaN(sy)) __result.y = sy + Front(p, s, w) * 0.025f; }   // 在天上：画在船身之上、顶棚之下
                if (s.lifter != null) __result.y = w.y;   // 前/后层由 SeatPos 定
                if (s.mount != null) __result.y = s.mount.DrawPos.y + 0.04f;   // 画在马上面
            }
            if (raised.TryGetValue(p, out var h)) __result.z += h;
        }

        /// <summary>同一条船上有几个人该画在我后面：画面上靠下的人在前。原来全画在同一层，挨近了身子互相穿插、闪来闪去（SH93）。</summary>
        static int Front(Pawn p, Seat s, Vector3 at)
        {
            int n = 0;
            foreach (var kv in seats)
            {
                if (kv.Key == p || kv.Value.prop != s.prop || s.prop == null) continue;
                float dz = SeatPos(kv.Value).z - at.z;
                if (Mathf.Abs(dz) <= 0.05f || Performance.HoldsStill(p) && Performance.HoldsStill(kv.Key) ? kv.Key.thingIDNumber < p.thingIDNumber : dz > 0f) n++;
            }
            return Mathf.Min(n, 2);
        }

        /// <summary>每帧：画高跷（在人脚下，人的下一层）。</summary>
        public static void Draw()
        {
            if (stilts.Count == 0) return;
            foreach (var p in stilts)
            {
                if (p == null || !p.Spawned || !raised.TryGetValue(p, out var h) || p.Map != Find.CurrentMap) continue;
                var pos = p.DrawPos;
                string dir = p.Rotation == Rot4.East || p.Rotation == Rot4.West ? "east" : p.Rotation == Rot4.North ? "north" : "south";
                var g = GraphicDatabase.Get<Graphic_Single>("MemorialDirector/Apparel/Andas/Andas_" + dir, ShaderDatabase.Cutout, Vector2.one, Color.white);
                // 贴图顶端是脚底：人身体中心往下约 0.35 格是脚，杆长约 0.8 格
                float len = Mathf.Max(0.3f, h / 0.7f);                    // 抬得越高杆越长
                var at = new Vector3(pos.x, pos.y - 0.04f, pos.z - 0.35f - len / 2f);
                var mesh = p.Rotation == Rot4.West ? MeshPool.plane10Flip : MeshPool.plane10;
                Graphics.DrawMesh(mesh, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(1f, 1f, len)), g.MatSingle, 0);
            }
        }
    }
}
