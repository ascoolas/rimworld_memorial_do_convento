using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 开局剧本“修道院纪事·片场”的专用部件：地图生成后清干净，游戏开始后请走开局小人，
    /// 之后不刷野生动物/野草，没有殖民者也不算游戏结束。
    /// </summary>
    public class ScenPart_FilmSet : ScenPart
    {
        public static bool Active => Find.Scenario?.AllParts.Any(p => p is ScenPart_FilmSet) ?? false;

        public override void PostMapGenerate(Map map)
        {
            if (map == null) return;
            int removed = FilmSet.RemoveIndestructibles(map, map.BoundsRect());
            foreach (var p in map.mapPawns.AllPawnsSpawned.ToList())
                if (!p.IsColonist && p.Faction?.IsPlayer != true) { p.Destroy(DestroyMode.Vanish); removed++; }
            foreach (var t in map.listerThings.AllThings.Where(t => t.def.EverHaulable && !(t is Pawn)).ToList())
                if (!t.Destroyed) { t.Destroy(DestroyMode.Vanish); removed++; }
            Log.Message($"[导演] 片场：地图清理完毕，移走 {removed} 件东西。");
        }

        public override void PostGameStart()
        {
            var map = Find.CurrentMap ?? Find.Maps.FirstOrDefault();
            if (map == null) return;
            foreach (var p in map.mapPawns.AllPawnsSpawned.Where(p => p.Faction?.IsPlayer == true).ToList())
            {
                if (Stage.Instance?.CardOf(p) != null) continue;
                ActorFactory.Remove(p);
            }
            Messages.Message("片场已就绪：空地图，没有殖民者。打开“导演”面板，先跑布景剧本，然后存档。", MessageTypeDefOf.NeutralEvent, false);
        }
    }

    public static class FilmSet
    {
        /// <summary>地热喷泉、虚空巨石这类游戏不让“摧毁”的东西：直接从地图上拿走。返回拿走的数量。</summary>
        public static int RemoveIndestructibles(Map map, CellRect rect)
        {
            int n = 0;
            var seen = new HashSet<Thing>();
            foreach (var cell in rect)
                foreach (var t in cell.GetThingList(map).ToList())
                {
                    if (t is Pawn || t.Destroyed || !seen.Add(t)) continue;
                    if (t.def.destroyable) continue;
                    try { if (t.Spawned) t.DeSpawn(); n++; }
                    catch (System.Exception e) { Log.Warning($"[导演] 移走 {t.LabelCap} 失败：{e.Message}"); }
                }
            return n;
        }

        /// <summary>清场时连带赶走区域里的野生动物（不动演员和群演）。</summary>
        public static void RemoveWildAnimals(Map map, CellRect rect)
        {
            foreach (var p in map.mapPawns.AllPawnsSpawned.Where(p => rect.Contains(p.Position) && p.RaceProps.Animal && p.Faction == null).ToList())
                p.Destroy(DestroyMode.Vanish);
        }
    }

    /// <summary>
    /// 片场篝火：3×3，不蔓延，不耗燃料。亮度 1 = 正常，可用 &lt;火光&gt; 渐变到其他亮度（同时放大火焰和光照）。
    /// </summary>
    public class Building_Fogueira : Building
    {
        public float brightness = 1f;
        float target = 1f, perTick;
        CompGlower glower;

        static string firePath;
        static Shader fireShader;
        static readonly HarmonyLib.AccessTools.FieldRef<Graphic_Collection, Graphic[]> subGraphicsRef =
            HarmonyLib.AccessTools.FieldRefAccess<Graphic_Collection, Graphic[]>("subGraphics");
        static readonly Dictionary<int, Graphic> fireCache = new Dictionary<int, Graphic>();

        // 三团火：左、右、后中；再加一团大的在中间
        static readonly Vector3[] flameOffsets = { new Vector3(-0.55f, 0, -0.15f), new Vector3(0.55f, 0, -0.05f), new Vector3(0f, 0, 0.35f), new Vector3(0f, 0, 0.05f) };
        static readonly float[] flameSizes = { 1.5f, 1.4f, 1.6f, 2.3f };

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            glower = GetComp<CompGlower>();
            ApplyGlow();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref brightness, "brightness", 1f);
            Scribe_Values.Look(ref target, "target", 1f);
            Scribe_Values.Look(ref perTick, "perTick", 0f);
        }

        /// <summary>设亮度。seconds 为 0 时立刻变。</summary>
        public void SetBrightness(float b, float seconds)
        {
            target = Mathf.Clamp(b, 0f, 3f);
            if (seconds <= 0f) { brightness = target; perTick = 0f; ApplyGlow(); }
            else perTick = Mathf.Abs(target - brightness) / (seconds * 60f);
        }

        /// <summary>爆一团火星。</summary>
        public void Burst(int amount)
        {
            if (!Spawned) return;
            var c = DrawPos;
            FleckMaker.ThrowFireGlow(c, Map, 3f * brightness);
            for (int i = 0; i < amount; i++)
                FleckMaker.ThrowMicroSparks(c + new Vector3(Rand.Range(-1f, 1f), 0, Rand.Range(-0.6f, 1f)), Map);
        }

        protected override void Tick()
        {
            base.Tick();
            if (perTick > 0f && brightness != target)
            {
                brightness = Mathf.MoveTowards(brightness, target, perTick);
                if (brightness == target) perTick = 0f;
                if (brightness == target || this.IsHashIntervalTick(6)) ApplyGlow();
            }
            // 平时偶尔飘几颗火星
            if (Spawned && this.IsHashIntervalTick(45) && brightness > 0.2f)
                FleckMaker.ThrowMicroSparks(DrawPos + new Vector3(Rand.Range(-0.8f, 0.8f), 0, Rand.Range(-0.3f, 0.8f)), Map);
        }

        void ApplyGlow()
        {
            if (glower == null || Map == null) return;
            var baseColor = glower.Props.glowColor;
            float b = brightness;
            glower.GlowRadius = Mathf.Clamp(glower.Props.glowRadius * Mathf.Sqrt(Mathf.Max(b, 0.01f)), 1f, 40f);
            glower.GlowColor = new ColorInt(Mathf.Min(255, Mathf.RoundToInt(baseColor.r * b)), Mathf.Min(255, Mathf.RoundToInt(baseColor.g * b)), Mathf.Min(255, Mathf.RoundToInt(baseColor.b * b)), 0);
            try
            {
                Map.glowGrid.DeRegisterGlower(glower);
                if (b > 0.01f) Map.glowGrid.RegisterGlower(glower);
            }
            catch (System.Exception e) { Log.WarningOnce("[导演] 篝火更新光照失败：" + e.Message, 771301); }
        }

        static Graphic Fire(float size)
        {
            if (firePath == null)
            {
                var g = HarmonyLib.AccessTools.Field(typeof(CompFireOverlay), "FireGraphic")?.GetValue(null) as Graphic;
                firePath = g?.path ?? "Things/Special/Fire";
                fireShader = g?.Shader ?? ShaderDatabase.TransparentPostLight;
            }
            int key = Mathf.RoundToInt(size * 20f);
            if (!fireCache.TryGetValue(key, out var gr))
            {
                gr = GraphicDatabase.Get<Graphic_Flicker>(firePath, fireShader, new Vector2(key / 20f, key / 20f), Color.white);
                fireCache[key] = gr;
            }
            return gr;
        }

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);
            if (brightness <= 0.05f) return;
            var basePos = DrawPos;
            float scale = def.size.x / 3f; // 小篝火（1×1）按比例缩小
            int count = def.size.x >= 3 ? flameOffsets.Length : 2;
            for (int i = 0; i < count; i++)
            {
                int k = def.size.x >= 3 ? i : i + 2; // 小篝火只画后中和中间两团
                var pos = basePos + flameOffsets[k] * Mathf.Max(0.6f, brightness) * scale;
                pos.y = basePos.y + 0.04f + i * 0.002f;
                var fire = Fire(flameSizes[k] * brightness * Mathf.Max(scale, 0.45f));
                var frames = fire is Graphic_Collection col ? subGraphicsRef(col) : null;
                if (frames == null || frames.Length == 0) { fire.Draw(pos, Rot4.North, this); continue; }
                // 每团火错开帧，免得四团火一起闪
                int frame = (Find.TickManager.TicksGame / 15 + k * 3 + thingIDNumber) % frames.Length;
                frames[frame].Draw(pos, Rot4.North, this);
            }
        }
    }
}
