using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>车子：车身画在躺地的人上层（def 的 altitudeLayer），车下另印一层阴影压暗地面。</summary>
    public class Building_Carroca : Building
    {
        static Graphic shadow;

        public override void Print(SectionLayer layer)
        {
            base.Print(layer);
            if (shadow == null)
                shadow = GraphicDatabase.Get<Graphic_Single>("MemorialDirector/Props/Carroca_Sombra_east", ShaderDatabase.Transparent, def.graphicData.drawSize, Color.white);
            var pos = DrawPos; pos.y = AltitudeLayer.Shadows.AltitudeFor();
            Printer_Plane.PrintPlane(layer, pos, def.graphicData.drawSize, shadow.MatSingle);
        }
    }

    /// <summary>
    /// 火刑柱 + 柴堆（3×3）：柴堆后层 → 柱子（底部对齐中心格） → 柴堆前层（盖住柱脚和柱上的人）。
    /// stage：""=没柴，a/b/c=三档，Cinzas=灰堆；burnt=柱子烧黑。
    /// </summary>
    public class Building_Pyre : Building
    {
        public string stage = "";
        public bool burnt;
        static readonly Dictionary<string, Graphic> cache = new Dictionary<string, Graphic>();

        public static readonly Dictionary<string, string> stageAlias = new Dictionary<string, string>
        {
            { "无", "" }, { "空", "" }, { "0", "" }, { "", "" },
            { "a", "a" }, { "1", "a" }, { "稀", "a" },
            { "b", "b" }, { "2", "b" }, { "半", "b" },
            { "c", "c" }, { "3", "c" }, { "满", "c" },
            { "灰", "Cinzas" }, { "灰堆", "Cinzas" }, { "cinzas", "Cinzas" },
        };

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref stage, "stage", "");
            Scribe_Values.Look(ref burnt, "burnt", false);
        }

        public void Set(string newStage, bool? newBurnt)
        {
            string old = stage;
            if (newStage != null) stage = newStage;
            if (newBurnt.HasValue) burnt = newBurnt.Value;
            if (Spawned) DirtyMapMesh(Map);
            // 镜头一开始就设的火（刚放下的柴堆）：直接是这个火势，不用从小烧起来
            if (Spawned && Find.TickManager.TicksGame - spawnTick < 10) { fire = FireTarget(); ApplyGlow(true); }
            if (stage == "Cinzas" && old != "Cinzas" && Spawned)
            {
                ashTick = Find.TickManager.TicksGame;
                // 灰堆四周撒一圈黑灰，烧完的样子更清楚
                foreach (var c in this.OccupiedRect().ExpandedBy(1))
                    if (c.InBounds(Map) && Rand.Chance(0.55f) && c.GetFirstThing(Map, ThingDefOf.Filth_Ash) == null)
                    {
                        var ash = ThingMaker.MakeThing(ThingDefOf.Filth_Ash);
                        GenSpawn.Spawn(ash, c, Map);
                        if (Stage.Instance != null && Stage.Instance.Busy) TempProps.Add(ash);   // 镜头里撒的灰，停拍收走
                    }
                for (int i = 0; i < 6; i++) FleckMaker.ThrowSmoke(DrawPos + new Vector3(Rand.Range(-1f, 1f), 0, Rand.Range(-0.5f, 1.5f)), Map, 2f);
            }
        }

        // ================= 火：b 档中火、c 档大火、灰堆余烬 =================
        int ashTick = -99999, spawnTick;
        float fire;          // 0–1，当前火势
        CompGlower glower;
        float lastGlow = -1f;

        float FireTarget()
        {
            switch (stage)
            {
                case "b": return 0.6f;
                case "c": return 1f;
                case "Cinzas":
                    float t = (Find.TickManager.TicksGame - ashTick) / 60f;
                    return t < 0f ? 0f : Mathf.Lerp(0.22f, 0f, Mathf.Clamp01(t / 40f));   // 余烬 40 秒内慢慢熄
                default: return 0f;
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            glower = GetComp<CompGlower>();
            spawnTick = Find.TickManager.TicksGame;
            fire = FireTarget();
            ApplyGlow(true);
        }

        protected override void Tick()
        {
            base.Tick();
            if (!Spawned) return;
            float target = FireTarget();
            if (fire != target) fire = Mathf.MoveTowards(fire, target, target > fire ? 1f / 75f : 1f / 120f);   // 1.2 秒烧旺，2 秒回落
            if (this.IsHashIntervalTick(10)) ApplyGlow(false);
            if (fire < 0.03f) return;
            var c = DrawPos;
            // 火光晕：小而稀，叠多了画面会发白像火球（Arend 2026-12-12：c 档“像核爆”）
            if (this.IsHashIntervalTick(20)) FleckMaker.ThrowFireGlow(c + new Vector3(Rand.Range(-0.5f, 0.5f), 0, Rand.Range(0.2f, 1.0f)), Map, 0.9f + 0.9f * fire);
            if (Rand.Chance(0.35f * fire)) FleckMaker.ThrowMicroSparks(c + new Vector3(Rand.Range(-1.2f, 1.2f), 0, Rand.Range(-0.3f, 2f)), Map);
            if (this.IsHashIntervalTick(stage == "Cinzas" ? 40 : 16)) FleckMaker.ThrowSmoke(c + new Vector3(Rand.Range(-0.5f, 0.5f), 0, 1.2f + 1.5f * fire), Map, 1.2f + 2f * fire);
        }

        void ApplyGlow(bool force)
        {
            if (glower == null || Map == null) return;
            float b = fire;
            if (!force && Mathf.Abs(b - lastGlow) < 0.04f) return;
            lastGlow = b;
            glower.GlowRadius = Mathf.Clamp(glower.Props.glowRadius * 0.65f * Mathf.Sqrt(Mathf.Max(b, 0.01f)), 1f, 30f);
            var bc = glower.Props.glowColor;
            float k = Mathf.Clamp(0.4f + 0.5f * b, 0f, 0.9f);
            glower.GlowColor = new ColorInt(Mathf.Min(255, Mathf.RoundToInt(bc.r * k)), Mathf.Min(255, Mathf.RoundToInt(bc.g * k)), Mathf.Min(255, Mathf.RoundToInt(bc.b * k)), 0);
            try
            {
                Map.glowGrid.DeRegisterGlower(glower);
                if (b > 0.03f) Map.glowGrid.RegisterGlower(glower);
            }
            catch (System.Exception e) { Log.WarningOnce("[导演] 火刑柱更新光照失败：" + e.Message, 771302); }
        }

        // 火苗：后排（人后面）和前排（盖住人的腿和身子）；c 档中间一团最大，能把人整个吞进去
        static readonly Vector3[] backFlames = { new Vector3(-0.95f, 0, 0.35f), new Vector3(0.95f, 0, 0.4f), new Vector3(0f, 0, 0.75f), new Vector3(-0.4f, 0, 1.05f), new Vector3(0.45f, 0, 1.0f) };
        static readonly float[] backSizes = { 1.6f, 1.7f, 2.1f, 1.4f, 1.5f };
        static readonly Vector3[] frontFlames = { new Vector3(-0.7f, 0, -0.55f), new Vector3(0.7f, 0, -0.5f), new Vector3(0f, 0, -0.1f), new Vector3(-1.2f, 0, -0.9f), new Vector3(1.2f, 0, -0.85f), new Vector3(0f, 0, -0.8f) };
        static readonly float[] frontSizes = { 1.5f, 1.5f, 2.3f, 1.1f, 1.1f, 1.3f };

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            // 柴堆、柱子都在 Print 里画；这里只画火
            if (fire < 0.03f) return;
            var c = DrawPos;
            bool embers = stage == "Cinzas";
            float back = AltitudeLayer.Building.AltitudeFor() + 0.05f;
            float front = AltitudeLayer.PawnState.AltitudeFor();
            int nb = embers ? 2 : (fire > 0.8f ? backFlames.Length : 3);
            int nf = embers ? 2 : (fire > 0.8f ? frontFlames.Length : 3);
            for (int i = 0; i < nb; i++) DrawFlame(c + backFlames[i] * (embers ? 0.5f : 1f), back + i * 0.001f, backSizes[i] * Size(), i);
            for (int i = 0; i < nf; i++)
            {
                var off = frontFlames[i];
                if (embers) off = new Vector3(off.x * 0.6f, 0, -0.2f);
                DrawFlame(c + off, front + i * 0.001f, frontSizes[i] * Size() * (i == 2 ? Mathf.Lerp(0.55f, 1f, fire) : 1f), i + 7);
            }
        }

        float Size() => stage == "Cinzas" ? 0.35f + fire : 0.35f + 0.75f * fire;

        void DrawFlame(Vector3 pos, float y, float size, int k)
        {
            pos.y = y;
            pos.x += 0.06f * Mathf.Sin((Find.TickManager.TicksGame + k * 37) * 0.07f);
            var g = Building_Fogueira.FireGraphic(size);
            var frames = g is Graphic_Collection col ? Building_Fogueira.Frames(col) : null;
            if (frames == null || frames.Length == 0) { g.Draw(pos, Rot4.North, this); return; }
            int frame = (Find.TickManager.TicksGame / 12 + k * 3 + thingIDNumber) % frames.Length;
            frames[frame].Draw(pos, Rot4.North, this);
        }

        static Graphic G(string path, Vector2 size)
        {
            if (!cache.TryGetValue(path, out var g))
            {
                g = GraphicDatabase.Get<Graphic_Single>("MemorialDirector/Props/" + path, ShaderDatabase.Cutout, size, Color.white);
                cache[path] = g;
            }
            return g;
        }

        public override void Print(SectionLayer layer)
        {
            var c = DrawPos;
            var pile = new Vector2(3f, 3f);
            bool ash = stage == "Cinzas";
            if (ash) PrintAt(layer, G("WoodPile/WoodPile_Cinzas", pile), c, AltitudeLayer.Building, pile);
            else if (stage != "") PrintAt(layer, G("WoodPile/WoodPile_Tras_" + stage, pile), c, AltitudeLayer.Building, pile);
            // 柱子：画布 1×3，底边对齐中心格的底边 → 中心比格心高 1 格
            var stakeSize = new Vector2(1f, 3f);
            PrintAt(layer, G(burnt || ash ? "Stake_Queimado" : "Stake_Novo", stakeSize), c + new Vector3(0, 0, 1f), AltitudeLayer.BuildingOnTop, stakeSize);
            if (!ash && stage != "") PrintAt(layer, G("WoodPile/WoodPile_Frente_" + stage, pile), c, AltitudeLayer.PawnUnused, pile);
        }

        static void PrintAt(SectionLayer layer, Graphic g, Vector3 pos, AltitudeLayer alt, Vector2 size)
        {
            pos.y = alt.AltitudeFor();
            Printer_Plane.PrintPlane(layer, pos, size, g.MatSingle);
        }
    }

    /// <summary>自制粒子的飘法：音符上飘左右晃，泪往下掉，合掌慢慢上浮，怒火原地一跳。</summary>
    public static class PropFlecks
    {
        public static bool Handles(FleckDef def) => def != null && def.defName.StartsWith("MD_");
        static int gull;

        public static void Throw(FleckDef def, Vector3 at, Map map, float size)
        {
            var d = FleckMaker.GetDataStatic(at, map, def, 0.5f * size);
            switch (def.defName)
            {
                case "MD_Nota_1":
                case "MD_Nota_2":
                    d.velocityAngle = Rand.Range(-30f, 30f); d.velocitySpeed = Rand.Range(0.35f, 0.5f);
                    d.rotation = Rand.Range(-15f, 15f); d.rotationRate = Rand.Range(-25f, 25f);
                    break;
                case "MD_Lagrima":
                    d.scale = 0.22f * size; d.velocityAngle = 180f + Rand.Range(-8f, 8f); d.velocitySpeed = 0.35f;
                    break;
                case "MD_Prece":
                    d.velocityAngle = 0f; d.velocitySpeed = 0.18f;
                    break;
                case "MD_Ira":
                    d.velocityAngle = Rand.Range(-20f, 20f); d.velocitySpeed = 0.25f; d.rotationRate = Rand.Range(-40f, 40f);
                    break;
                case "MD_Assobio":
                case "MD_Cruz_Bencao":
                case "MD_Num_V":
                case "MD_Num_7_Grande":
                    d.velocityAngle = 0f; d.velocitySpeed = 0.15f;
                    if (def.defName == "MD_Num_7_Grande") d.scale = 1.5f * size;
                    break;
                case "MD_Aroma":
                    d.velocityAngle = Rand.Range(-15f, 15f); d.velocitySpeed = 0.25f; d.rotationRate = Rand.Range(-10f, 10f);
                    break;
                case "MD_Percevejo":
                    d.scale = 0.12f * size; d.velocityAngle = Rand.Range(0f, 360f); d.velocitySpeed = 0.12f;
                    d.rotation = d.velocityAngle;
                    break;
                case "MD_Cruz_Sangue":
                    d.scale = 1f * size; d.velocitySpeed = 0f;
                    break;
                case "MD_Arroto":
                    d.scale = 0.55f * size; d.velocityAngle = 20f; d.velocitySpeed = 0.25f;
                    break;
                case "MD_Gaivota_a":
                case "MD_Gaivota_b":
                    // 桅顶的海鸥：收翅站着，每 6 次（约 3 秒）张一下翅。剧本用 间隔="0.5"
                    gull = (gull + 1) % 6;
                    if (gull == 5 && DefDatabase<FleckDef>.GetNamedSilentFail("MD_Gaivota_b") is FleckDef gb) d = FleckMaker.GetDataStatic(at, map, gb, 0.45f * size);
                    d.scale = 0.45f * size; d.velocitySpeed = 0f;
                    break;
                case "MD_Rosario":
                    d.rotationRate = 90f;
                    break;
                case "MD_Golfinho":
                    // 从水里斜跳出去：向前上方，身子跟着翻
                    d.velocityAngle = Rand.Bool ? 70f : -70f; d.velocitySpeed = 1.6f;
                    d.rotation = d.velocityAngle > 0 ? -35f : 35f; d.rotationRate = d.velocityAngle > 0 ? 60f : -60f;
                    break;
                case "MD_Brilho_Agua":
                    d.scale = Rand.Range(0.15f, 0.3f) * size; d.rotationRate = Rand.Range(-30f, 30f);
                    break;
                case "MD_Cabo":
                    d.velocityAngle = Rand.Range(40f, 70f); d.velocitySpeed = 1.4f; d.rotationRate = 120f;
                    break;
                case "MD_Vontade":
                    d.velocityAngle = Rand.Range(-10f, 10f); d.velocitySpeed = 0.06f; d.rotationRate = Rand.Range(-15f, 15f);
                    break;
                case "MD_Gota":
                    d.scale = 0.18f * size; d.velocityAngle = 180f; d.velocitySpeed = 0.5f;
                    break;
                default:
                    if (def.defName.StartsWith("MD_Num_")) { d.velocityAngle = 0f; d.velocitySpeed = 0.15f; }
                    if (def.defName == "MD_Sino") d.rotationRate = Rand.Sign * 40f;
                    break;
            }
            map.flecks.CreateFleck(d);
        }

        /// <summary>按角色头顶位置放：音符/怒火/合掌在头顶，泪在脸侧。</summary>
        public static void ForPawn(Pawn p, FleckDef def, int count, float size)
        {
            if (p == null || !p.Spawned) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 at = def.defName == "MD_Lagrima"
                    ? p.DrawPos + new Vector3(Rand.Sign * 0.12f, 0, 0.25f)
                    : def.defName == "MD_Vontade" ? p.DrawPos + new Vector3(0, 0, 0.05f)
                    : def.defName == "MD_Cruz_Sangue" ? p.DrawPos + new Vector3(0, 0, 0.17f)   // SH51 两人躺着、头朝画面下方：胸口在脸的上方约 0.2 格
                    : def.defName == "MD_Arroto" ? p.DrawPos + new Vector3(0.12f, 0, 0.45f)
                    : p.DrawPos + new Vector3(Rand.Range(-0.25f, 0.25f), 0, 0.7f + i * 0.05f);
                Throw(def, at, p.Map, size);
            }
        }
    }
}

namespace MemorialDirector
{
    /// <summary>烛台：点着/熄灭两张图，跟着光一起换。&lt;灯 到="…" 状态="开|关"/&gt;。</summary>
    public class Building_Candelabro : Building
    {
        public bool lit = true;
        Graphic unlit;

        public override Graphic Graphic
        {
            get
            {
                if (lit) return base.Graphic;
                if (unlit == null)
                {
                    var gd = def.graphicData;
                    unlit = GraphicDatabase.Get<Graphic_Single>(gd.texPath.Replace("_Aceso", "_Apagado"), gd.shaderType?.Shader ?? ShaderDatabase.Cutout, gd.drawSize, Color.white);
                }
                return unlit;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lit, "lit", true);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (!lit) { var g = GetComp<CompGlower>(); if (g != null) map.glowGrid.DeRegisterGlower(g); }
        }

        public void SetLit(bool on)
        {
            lit = on;
            var g = GetComp<CompGlower>();
            if (g != null && Spawned) { Map.glowGrid.DeRegisterGlower(g); if (on) Map.glowGrid.RegisterGlower(g); }
            if (Spawned) DirtyMapMesh(Map);
        }
    }
}
