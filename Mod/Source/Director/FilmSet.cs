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
            removed += FilmSet.Purge(map, false);
            removed += FilmSet.RemoveAncient(map);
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
        static readonly System.Text.RegularExpressions.Regex badDef = new System.Text.RegularExpressions.Regex(
            "Fleshmass|FleshSack|Fleshbeast|PitGate|PitBurrow|^Hive|MechCluster|Monolith|Noctol|Sightstealer|Gorehulk|Devourer|Chimera", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>片场不该有的活物：机械族、异象实体（血肉兽等）、虫族、敌对派系的人。演员和群演不算。</summary>
        public static bool Unwanted(Pawn p)
        {
            if (p == null || p.Destroyed) return false;
            if (p.Faction != null && p.Faction.IsPlayer && !p.RaceProps.IsAnomalyEntity) return false;
            if (Stage.IsActor(p)) return false;
            var r = p.RaceProps;
            if (r.IsMechanoid || r.IsAnomalyEntity || r.Insect || badDef.IsMatch(p.def.defName)) return true;
            var f = p.Faction;
            return f != null && !f.IsPlayer && (f == Faction.OfMechanoids || f == Faction.OfInsects || f == Faction.OfEntities || f.HostileTo(Faction.OfPlayer));
        }

        static bool UnwantedThing(Thing t)
        {
            if (t is Pawn || t.Destroyed) return false;
            if (t.def.defName.StartsWith("MD_")) return false;
            var f = t.Faction;
            if (f != null && !f.IsPlayer && (f == Faction.OfMechanoids || f == Faction.OfInsects || f == Faction.OfEntities)) return true;
            return f?.IsPlayer != true && badDef.IsMatch(t.def.defName);
        }

        /// <summary>片场开局的所有地图：清掉机械族、血肉兽、虫巢之类（开局一次，之后每 2 秒查一次）。</summary>
        public static void PurgeAll()
        {
            if (!ScenPart_FilmSet.Active) return;
            foreach (var m in Find.Maps.ToList()) Purge(m, true);
        }

        public static int Purge(Map map, bool tell)
        {
            if (map == null) return 0;
            var names = new List<string>();
            // 箱子、肉囊、冬眠舱里藏着的怪物：先把里面的销毁，免得清场时放出来
            foreach (var t in map.listerThings.AllThings.ToList())
            {
                if (t.Destroyed || t is Pawn || t.Faction?.IsPlayer == true) continue;
                if (t is IThingHolder holder && !(t is Building_MDProp))
                {
                    var owner = holder.GetDirectlyHeldThings();
                    if (owner == null) continue;
                    foreach (var inner in owner.ToList())
                        if (inner is Pawn ip && (Unwanted(ip) || ip.Faction?.IsPlayer != true) && !(ip.RaceProps.Animal && !ip.RaceProps.Insect))
                        { names.Add(ip.LabelShortCap); owner.Remove(ip); if (!ip.Destroyed) ip.Destroy(DestroyMode.Vanish); }
                }
            }
            foreach (var p in map.mapPawns.AllPawns.ToList())
                if (Unwanted(p)) { names.Add(p.LabelShortCap); try { p.lord?.RemovePawn(p); } catch { } if (!p.Destroyed) p.Destroy(DestroyMode.Vanish); }
            foreach (var t in map.listerThings.AllThings.ToList())
            {
                if (!UnwantedThing(t)) continue;
                names.Add(t.LabelShortCap);
                try { if (t.def.destroyable) t.Destroy(DestroyMode.Vanish); else if (t.Spawned) t.DeSpawn(); }
                catch (System.Exception e) { Log.Warning($"[导演] 移走 {t.LabelCap} 失败：{e.Message}"); }
            }
            if (names.Count > 0)
            {
                var summary = string.Join("、", names.GroupBy(n => n).Select(g => g.Count() > 1 ? $"{g.Key}×{g.Count()}" : g.Key));
                Log.Message($"[导演] 片场：清掉 {names.Count} 个机械族/血肉兽/虫巢之类：{summary}");
                if (tell) Messages.Message($"片场：清掉了 {summary}。", MessageTypeDefOf.NeutralEvent, false);
            }
            return names.Count;
        }

        /// <summary>地热喷泉、虚空巨石这类游戏不让“摧毁”的东西：直接从地图上拿走。返回拿走的数量。</summary>
        /// <summary>地图自带的“远古”遗物（远古围墙、远古重炮机兽躯体/腿、远古集装箱……）不该出现在片场：整张图找出来全部拿走。
        /// 按 defName 含 Ancient 或中文名含“远古”认；人（含机械体）不在这里管，导演自己的 MD_ 道具不动。</summary>
        public static int RemoveAncient(Map map)
        {
            if (map == null) return 0;
            int n = 0; var names = new Dictionary<string, int>();
            foreach (var t in map.listerThings.AllThings.ToList())
            {
                if (t == null || t.Destroyed || t is Pawn || t.def.defName.StartsWith("MD_")) continue;
                bool ancient = t.def.defName.IndexOf("Ancient", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || (t.def.label ?? "").Contains("远古");
                if (!ancient) continue;
                try
                {
                    if (t.def.destroyable) t.Destroy(DestroyMode.Vanish); else if (t.Spawned) t.DeSpawn();
                    n++; var k = t.def.label ?? t.def.defName; names[k] = names.TryGetValue(k, out var c) ? c + 1 : 1;
                }
                catch (System.Exception e) { Log.Warning($"[导演] 移走远古遗物 {t.def.defName} 失败：{e.Message}"); }
            }
            if (n > 0) Log.Message($"[导演] 片场：清掉 {n} 件远古遗物：" + string.Join("、", names.Select(kv => kv.Key + "×" + kv.Value)));
            return n;
        }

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
            // 火堆上不放东西：有人把麻袋等物品放进火里（或火放在了物品上），挪到旁边最近的空地
            if (Spawned && this.IsHashIntervalTick(10)) ClearItemsOnFire();
            // 平时偶尔飘几颗火星
            if (Spawned && this.IsHashIntervalTick(45) && brightness > 0.2f)
                FleckMaker.ThrowMicroSparks(DrawPos + new Vector3(Rand.Range(-0.8f, 0.8f), 0, Rand.Range(-0.3f, 0.8f)), Map);
        }

        void ClearItemsOnFire()
        {
            var rect = this.OccupiedRect();
            foreach (var cell in rect)
                foreach (var t in cell.GetThingList(Map).ToList())
                {
                    if (t.def.category != ThingCategory.Item || t.ParentHolder is Pawn_CarryTracker) continue;
                    var dest = IntVec3.Invalid;
                    for (int i = 1; i < GenRadial.NumCellsInRadius(6f); i++)
                    {
                        var c = Position + GenRadial.RadialPattern[i];
                        if (rect.Contains(c) || !c.InBounds(Map) || !c.Standable(Map)) continue;
                        if (c.GetThingList(Map).Any(x => x.def.category == ThingCategory.Item)) continue;
                        dest = c; break;
                    }
                    if (!dest.IsValid) continue;
                    t.Position = dest;
                }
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

        public static Graphic FireGraphic(float size) => Fire(size);
        public static Graphic[] Frames(Graphic_Collection col) => subGraphicsRef(col);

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
