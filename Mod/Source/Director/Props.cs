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
            if (newStage != null) stage = newStage;
            if (newBurnt.HasValue) burnt = newBurnt.Value;
            if (Spawned) DirtyMapMesh(Map);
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
