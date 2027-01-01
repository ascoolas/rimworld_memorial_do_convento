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
    /// <summary>&lt;洒水 角色="组:喷水工" 用时="9.5" 间隔="0.6"/&gt;：一边走一边朝前方挥手泼水——
    /// 手臂往前甩（伸手动作）、前方一片水花、地上留下深色湿痕（MD_Filth_Agua，镜头剧本的临时道具，下一镜自动清掉）。
    /// 2026-12-15 Arend：SH98 洒水既没动作也没水，地面没变化。</summary>
    public static class Sprinkle
    {
        class Run { public Pawn p; public int until, next, every; public bool marks; }
        static readonly List<Run> runs = new List<Run>();
        public static void Clear() => runs.Clear();

        public static void Start(Pawn p, float seconds, float interval, bool marks)
        {
            runs.RemoveAll(r => r.p == p);
            int now = Find.TickManager.TicksGame;
            int every = Mathf.Max(12, Mathf.RoundToInt(interval * 60f));
            runs.Add(new Run { p = p, until = now + Mathf.RoundToInt(seconds * 60f), next = now + (p.thingIDNumber % every), every = every, marks = marks });
        }

        public static void Tick(Stage stage)
        {
            if (runs.Count == 0 || stage == null) return;
            int now = Find.TickManager.TicksGame;
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                var r = runs[i];
                if (r.p == null || !r.p.Spawned || r.p.Dead || now > r.until) { runs.RemoveAt(i); continue; }
                if (now < r.next) continue;
                r.next = now + r.every;
                var p = r.p; var map = p.Map;
                var fwd = p.Rotation.FacingCell.ToVector3();
                var side = new Vector3(fwd.z, 0f, -fwd.x);
                Performance.StartAnim(p, stage.GetState(p), "伸手", 0f, Rot4.Invalid);
                // 一把水甩出去：前方扇形几朵水花
                for (int k = 0; k < 4; k++)
                {
                    float d = 0.9f + 0.35f * k, s = ((k * 37 + now / 7) % 5 - 2) * 0.22f;
                    var at = p.DrawPos + fwd * d + side * s;
                    if (at.ToIntVec3().InBounds(map)) FleckMaker.WaterSplash(at, map, 1.1f + 0.25f * k, 2.4f);
                }
                if (!r.marks) continue;
                var def = DefDatabase<ThingDef>.GetNamedSilentFail("MD_Filth_Agua");
                if (def == null) continue;
                foreach (var c in new[] { (p.DrawPos + fwd * 1.2f).ToIntVec3(), (p.DrawPos + fwd * 1.2f + side * 0.9f).ToIntVec3(), (p.DrawPos + fwd * 1.2f - side * 0.9f).ToIntVec3() })
                {
                    if (!c.InBounds(map) || !c.Standable(map) || c.GetThingList(map).Any(t => t.def == def)) continue;
                    var f = ThingMaker.MakeThing(def);
                    GenSpawn.Spawn(f, c, map);
                    TempProps.Add(f);
                }
            }
        }
    }

    /// <summary>原版会飞的鸟（1.6 起的飞行系统：Pawn_FlightTracker）。2026-12-15 Arend：不用自制贴图假鸽子，
    /// 用原版鸟（蓝鸮、乌鸦、麻雀）。“鸽子”按名字找：游戏里有叫鸽子的就用，没有就依次用麻雀、蓝鸮、乌鸦。
    /// 起飞后一直飞（不会飞到一半自己落地），&lt;飞 去=…&gt; 沿直线飞过去（飞过墙和屋顶），落地=“落地”。</summary>
    public static class Birds
    {
        static readonly Dictionary<Pawn, int> keep = new Dictionary<Pawn, int>();
        static readonly HarmonyLib.AccessTools.FieldRef<Pawn_FlightTracker, int> flyingTicks = HarmonyLib.AccessTools.FieldRefAccess<Pawn_FlightTracker, int>("flyingTicks");
        static readonly HarmonyLib.AccessTools.FieldRef<Pawn_FlightTracker, Pawn> ftPawn = HarmonyLib.AccessTools.FieldRefAccess<Pawn_FlightTracker, Pawn>("pawn");
        public static void Clear() => keep.Clear();

        static readonly string[] pigeonWords = { "鸽", "pigeon", "dove" };
        static readonly string[][] fallback = { new[] { "麻雀", "sparrow" }, new[] { "蓝鸮", "bluejay", "jay" }, new[] { "乌鸦", "crow", "raven" } };

        public static bool CanFly(ThingDef race)
        {
            if (race?.race == null || !race.race.Animal) return false;
            var kind = DefDatabase<PawnKindDef>.AllDefs.FirstOrDefault(k => k.race == race);
            return kind?.lifeStages != null && kind.lifeStages.Any(ls => ls.flyingAnimationEast != null);
        }

        static ThingDef ByWords(string[] words) => DefDatabase<ThingDef>.AllDefs
            .Where(d => d.race != null && d.race.Animal && CanFly(d))
            .FirstOrDefault(d => words.Any(w => (d.label ?? "").ToLowerInvariant().Contains(w) || d.defName.ToLowerInvariant().Contains(w)));

        /// <summary>“鸽子/鸽/鸟”找一种会飞的原版鸟；“麻雀/乌鸦/蓝鸮”或 defName 按名字找。</summary>
        public static ThingDef Race(string name)
        {
            name = (name ?? "").Trim();
            if (name == "鸽子" || name == "鸽" || name == "鸽群" || name == "鸟" || name == "MD_Pomba")
            {
                var d = ByWords(pigeonWords);
                foreach (var w in fallback) d = d ?? ByWords(w);
                return d ?? DefDatabase<ThingDef>.AllDefs.FirstOrDefault(x => CanFly(x));
            }
            return DefDatabase<ThingDef>.AllDefs.FirstOrDefault(d => d.race != null && d.race.Animal && (d.label == name || d.defName == name));
        }

        public static bool TakeOff(Pawn p)
        {
            if (p?.flight == null || !p.flight.CanEverFly) return false;
            if (!p.flight.Flying)
            {
                try { p.flight.StartFlying(); } catch { }
                if (!p.flight.Flying) try { HarmonyLib.AccessTools.Method(typeof(Pawn_FlightTracker), "StartFlyingInternal")?.Invoke(p.flight, null); } catch { }
            }
            if (p.flight.Flying) keep[p] = flyingTicks(p.flight);
            return p.flight.Flying;
        }

        public static void Land(Pawn p)
        {
            if (p == null) return;
            keep.Remove(p);
            if (p.flight != null && p.flight.Flying) try { p.flight.ForceLand(); } catch { }
        }

        public static bool Keeping(Pawn p) => p != null && keep.ContainsKey(p);

        /// <summary>补丁：飞行计时不往前走（导演让它飞着，它就一直飞）。</summary>
        public static void FlightTick_Prefix(Pawn_FlightTracker __instance)
        {
            if (keep.Count == 0) return;
            var p = ftPawn(__instance);
            if (p != null && keep.TryGetValue(p, out var t)) flyingTicks(__instance) = t;
        }

        /// <summary>补丁：导演让它飞着时，别的原因（换工作等）不许让它落地。</summary>
        public static bool ForceLand_Prefix(Pawn_FlightTracker __instance) => keep.Count == 0 || !keep.ContainsKey(ftPawn(__instance));
    }

    /// <summary>
    /// &lt;着火 角色 大小 不死="是" 状态="着|灭"&gt;：原版的火直接挂在人/动物身上（火焰、烟、火光都是原版的，跟着身子走）。
    /// 不死：火不伤身、不往四周蔓延、不烧地板（斗牛场的火衣公牛），最后要死用 &lt;致死 烧死&gt;。
    /// </summary>
    public static class Burning
    {
        static readonly HashSet<Thing> keep = new HashSet<Thing>();

        public static bool Ignite(Pawn p, float size, bool immortal)
        {
            if (p == null || !p.Spawned) return false;
            if (immortal) keep.Add(p);
            if (p.GetAttachment(ThingDefOf.Fire) is Fire f) { f.fireSize = Mathf.Max(f.fireSize, size); return true; }
            FireUtility.TryAttachFire(p, Mathf.Clamp(size, 0.1f, 1.75f), null);
            return p.GetAttachment(ThingDefOf.Fire) != null;
        }

        public static void Extinguish(Pawn p)
        {
            if (p == null) return;
            keep.Remove(p);
            if (p.Spawned && p.GetAttachment(ThingDefOf.Fire) is Fire f && !f.Destroyed) f.Destroy();
        }

        public static void Clear()
        {
            foreach (var t in keep.ToList()) if (t is Pawn p) Extinguish(p);
            keep.Clear();
        }

        static bool Kept(Fire f) => PropFire.Mine(f) || keep.Count > 0 && f?.parent != null && keep.Contains(f.parent);
        public static bool DoFireDamage_Prefix(Thing targ) => keep.Count == 0 || !keep.Contains(targ);
        public static bool TrySpread_Prefix(Fire __instance) => !Kept(__instance);
        public static bool TryBurnFloor_Prefix(Fire __instance) => !Kept(__instance);
    }

    /// <summary>
    /// &lt;风 强度="大风|0–3" 渐变="2"&gt;：压住原版风速（植物、灌木跟着摆）。原版风速到 1 植物就摆到头，
    /// 大于 1 时导演再把摆动加快（狂风里草木乱抖）。“原样”= 交还原版。
    /// </summary>
    public static class Wind
    {
        static float? target; static float from; static int start, ticks;
        static readonly HarmonyLib.AccessTools.FieldRef<WindManager, float> swayHead = HarmonyLib.AccessTools.FieldRefAccess<WindManager, float>("plantSwayHead");
        static readonly HarmonyLib.AccessTools.FieldRef<List<Material>> plantMats = HarmonyLib.AccessTools.StaticFieldRefAccess<List<Material>>(HarmonyLib.AccessTools.Field(typeof(WindManager), "plantMaterials"));

        public static float? Parse(string s)
        {
            switch (s?.Trim())
            {
                case "无风": return 0f;
                case "微风": return 0.4f;
                case "风": return 1f;
                case "大风": return 2f;
                case "狂风": return 3f;
            }
            return float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) && f >= 0f && f <= 3f ? f : (float?)null;
        }

        public static void Set(float to, float seconds)
        {
            from = Current ?? Find.CurrentMap?.windManager?.WindSpeed ?? 0.5f;
            target = to; start = Find.TickManager.TicksGame; ticks = Mathf.RoundToInt(seconds * 60f);
        }
        public static void Clear() { target = null; }

        static float? Current
        {
            get
            {
                if (!target.HasValue) return null;
                if (ticks <= 0) return target;
                float t = Mathf.Clamp01((Find.TickManager.TicksGame - start) / (float)ticks);
                return Mathf.Lerp(from, target.Value, t);
            }
        }

        public static void BaseWindSpeedAt_Postfix(ref float __result) { var c = Current; if (c.HasValue) __result = c.Value; }

        public static void WindManagerTick_Postfix(WindManager __instance)
        {
            var c = Current; if (!c.HasValue || c.Value <= 1f) return;
            ref float head = ref swayHead(__instance);
            head += (c.Value - 1f) * 0.8f;
            var mats = plantMats(); if (mats == null) return;
            foreach (var m in mats) if (m != null) m.SetFloat(ShaderPropertyIDs.SwayHead, head);
        }
    }

    public static class AnimalSkins
    {
        public class Skin { public string path; public float scale = 1f; public Color? caparison; }
        static readonly Dictionary<Pawn, Skin> skins = new Dictionary<Pawn, Skin>();
        static readonly Dictionary<string, Graphic> cache = new Dictionary<string, Graphic>();

        /// <summary>剧本里的动物名 → (原版种族 defName, 贴图路径, 缩放)。</summary>
        public static readonly Dictionary<string, (string race, string path, float scale)> aliases = new Dictionary<string, (string, string, float)>
        {
            // 2026-12-15 Arend：能用原版的就用原版 → 公牛直接用原版野牛（没有就麝牛、牛），不换贴图
            { "公牛", ("Bison|Muffalo|Cow", null, 1f) }, { "斗牛", ("Bison|Muffalo|Cow", null, 1f) }, { "野牛", ("Bison|Muffalo|Cow", null, 1f) },
            { "MD_Touro", ("Bison|Muffalo|Cow", null, 1f) }, { "牛", ("Cow", null, 1f) }, { "麝牛", ("Muffalo", null, 1f) },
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

        /// <summary>马衣：在原版马身上直接画一层红丝绒马衣（金边），贴合原版马的轮廓，不换马。</summary>
        /// <summary>毛色：0 = 原版基本毛色，1..N = 原版 alternateGraphics 第 N 种。整组统一（不靠 overrideGraphicIndex，原版按编号随机会混色）。</summary>
        static readonly Dictionary<Pawn, int> coats = new Dictionary<Pawn, int>();
        public static void SetCoat(Pawn p, int coat)
        {
            if (p == null) return;
            coats[p] = Mathf.Max(0, coat);
            p.Drawer?.renderer?.SetAllGraphicsDirty();
        }
        /// <summary>补丁：PawnGraphicUtils.TryGetAlternate —— 导演定了毛色的动物照定的来。</summary>
        public static bool TryGetAlternate_Prefix(Pawn pawn, ref AlternateGraphic ag, ref int index, ref bool __result)
        {
            if (pawn == null || coats.Count == 0 || !coats.TryGetValue(pawn, out var n)) return true;
            var list = pawn.kindDef?.alternateGraphics;
            if (n <= 0 || list == null || list.Count == 0) { ag = null; index = 0; __result = false; return false; }
            n = Mathf.Min(n, list.Count);
            ag = list[n - 1]; index = n; __result = true; return false;
        }

        public static void ApplyCaparison(Pawn p, Color color)
        {
            if (p == null) return;
            skins[p] = new Skin { caparison = color };
            p.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        static readonly Dictionary<(Graphic, Color), Graphic> capCache = new Dictionary<(Graphic, Color), Graphic>();
        internal static readonly HarmonyLib.AccessTools.FieldRef<Graphic_Multi, Material[]> multiMats = HarmonyLib.AccessTools.FieldRefAccess<Graphic_Multi, Material[]>("mats");

        static Graphic CaparisonFor(Graphic orig, Color col)
        {
            if (!(orig is Graphic_Multi gm)) return orig;
            if (capCache.TryGetValue((orig, col), out var got)) return got;
            Graphic result = orig;
            try
            {
                var copy = (Graphic_Multi)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(gm, null);
                var src = multiMats(gm);
                var mats = new Material[src.Length];
                var done = new Dictionary<Texture, Material>();
                for (int i = 0; i < src.Length; i++)
                {
                    var m = src[i];
                    if (m == null || !(m.mainTexture is Texture2D tex)) { mats[i] = m; continue; }
                    if (!done.TryGetValue(tex, out var nm))
                    {
                        // i：0 北 1 东 2 南 3 西（西若用东图翻转，贴图同一张，直接复用）
                        var comp = PaintCaparison(tex, i, col);
                        nm = comp == null ? m : new Material(m) { mainTexture = comp };
                        done[tex] = nm;
                    }
                    mats[i] = nm;
                }
                multiMats(copy) = mats;
                result = copy;
            }
            catch (System.Exception e) { Log.Warning("[导演] 马衣贴图生成失败：" + e.Message); }
            capCache[(orig, col)] = result;
            return result;
        }

        /// <summary>按马自己的轮廓画马衣：只改躯干部分的非描边像素（保留原版黑描边和明暗），下摆一道金边、前沿一道金边。</summary>
        static Texture2D PaintCaparison(Texture2D tex, int dir, Color col)
        {
            int W = tex.width, H = tex.height;
            var px = XrayFit.Read(tex, W, H);
            if (px == null) return null;
            int minX = W, maxX = -1, minY = H, maxY = -1;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                if (px[y * W + x].a > 128) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
            if (maxX < 0) return null;
            float bw = maxX - minX + 1, bh = maxY - minY + 1;
            // 每列最低的不透明像素（马肚子/下摆），用来画金边
            var bottom = new int[W];
            for (int x = 0; x < W; x++) { bottom[x] = -1; for (int y = minY; y <= maxY; y++) if (px[y * W + x].a > 128) { bottom[x] = y; break; } }
            bool east = dir == 1 || dir == 3;
            var gold = new Color(0.86f, 0.68f, 0.24f);
            var outp = (Color32[])px.Clone();
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    var c = px[y * W + x];
                    if (c.a <= 128) continue;
                    float u = (x - minX) / bw, v = (y - minY) / bh;     // v：0 在下（贴图 y 朝上）
                    bool inside;
                    float frontEdge = -1f;
                    if (east) { inside = u > 0.11f && u < 0.63f && v < 0.78f; frontEdge = 0.63f - u; }   // 东：尾巴在左、头在右
                    else if (dir == 2) inside = v < 0.56f;                                                   // 南：头在上方中间，盖住下半身
                    else inside = v < 0.80f && Mathf.Abs(u - 0.5f) > 0.07f;                                  // 北：屁股朝镜头，中间留出尾巴
                    if (!inside) continue;
                    float lum = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;
                    if (lum < 0.22f) continue;                                                              // 黑描边、深色尾巴不动
                    float shade = Mathf.Clamp(0.55f + lum * 0.6f, 0.7f, 1.15f);
                    Color nc = col * shade;
                    if (bottom[x] >= 0 && y - bottom[x] < bh * 0.07f) nc = gold * shade;                   // 下摆金边
                    else if (east && frontEdge >= 0f && frontEdge < 0.035f) nc = gold * shade;              // 前沿金边
                    outp[y * W + x] = new Color32((byte)Mathf.Clamp(nc.r * 255f, 0, 255), (byte)Mathf.Clamp(nc.g * 255f, 0, 255), (byte)Mathf.Clamp(nc.b * 255f, 0, 255), c.a);
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = tex.filterMode, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(outp);
            t.Apply(false, false);
            return t;
        }

        public static Graphic GraphicFor(Pawn p, Graphic orig)
        {
            if (p == null || orig == null || !skins.TryGetValue(p, out var s)) return orig;
            if (p.Destroyed && !p.Dead) { skins.Remove(p); return orig; }
            if (s.caparison.HasValue) return CaparisonFor(orig, s.caparison.Value);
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
            // 2026-12-19 SH29：原版石块（ChunkGranite 等，是物品不是建筑）也能砸；石块碎成原版灰色碎石 + 灰色尘土，不出陶片
            Thing chunk = cell.GetThingList(map).FirstOrDefault(x => x.def.thingCategories != null && x.def.thingCategories.Contains(ThingCategoryDefOf.StoneChunks));
            Thing b = (Thing)cell.GetThingList(map).OfType<Building>().FirstOrDefault() ?? chunk ??
                    map.listerThings.AllThings.OfType<Building_MDProp>().FirstOrDefault(x => x.OccupiedRect().Contains(cell));
            bool stone = b != null && b == chunk;
            Vector3 center = b != null ? b.TrueCenter() : cell.ToVector3Shifted();
            if (b != null && !b.Destroyed) b.Destroy(DestroyMode.Vanish);
            var rnd = new System.Random(seed);
            var filth = stone ? ThingDefOf.Filth_RubbleRock : DefDatabase<ThingDef>.GetNamedSilentFail("MD_Filth_Barro") ?? ThingDefOf.Filth_RubbleRock;
            var dust = stone ? new Color(0.42f, 0.39f, 0.44f) : new Color(0.72f, 0.45f, 0.30f);
            foreach (var c in GenRadial.RadialCellsAround(cell, 2.2f, true).Where(x => x.InBounds(map) && x.Standable(map)).OrderBy(_ => rnd.Next()).Take(9))
                FilthMaker.TryMakeFilth(c, map, filth, 1);
            for (int i = 0; i < 6; i++) FleckMaker.ThrowDustPuffThick(center + new Vector3((float)rnd.NextDouble() * 1.6f - 0.8f, 0, (float)rnd.NextDouble() * 1.6f - 0.8f), map, 1.6f, dust);
            what = (what ?? "").Trim();
            if (what == "兔子" || what == "野兔" || what == "Hare")
            {
                var race = DefDatabase<ThingDef>.GetNamedSilentFail("Hare"); if (race == null) return;
                group = string.IsNullOrEmpty(group) ? "兔子" : group;
                var rect = CellRect.CenteredOn(cell, 2).ClipInsideMap(map);
                Crowd.SpawnAnimals(map, group, race, count, rect, seed, Rot4.South, 0f, append: false);
                foreach (var p in Crowd.Members(map, group)) Flee(p, cell, rnd);
            }
            else if (what == "鸽子" || what == "鸽" || what == "MD_Pomba" || Birds.Race(what) != null)
            {
                // 原版会飞的鸟：从碎泥人里一下子扑出来，往四面八方飞走（飞出画面后消失）
                var race = Birds.Race(what);
                if (race == null)
                {
                    Log.Warning("[导演] 游戏里没有会飞的原版鸟，破碎 出=鸽子 改用飞鸽粒子。");
                    var def = DefDatabase<FleckDef>.GetNamedSilentFail("MD_Pomba_Voo"); if (def == null) return;
                    Doves(map, center, def, count, -1f, rnd);
                    return;
                }
                group = string.IsNullOrEmpty(group) ? "鸽子" : group;
                var rect = CellRect.CenteredOn(cell, 1).ClipInsideMap(map);
                Crowd.SpawnAnimals(map, group, race, count, rect, seed, Rot4.South, 0f, append: false);
                foreach (var p in Crowd.Members(map, group))
                {
                    Birds.TakeOff(p);
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = 16f + (float)rnd.NextDouble() * 10f;
                    var to = center + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                    Ride.Glide(p, new List<Vector3> { to }, 2.6f + (float)rnd.NextDouble() * 1.6f, true);
                }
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
