using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimWorld;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 布景指令：清场、地形、种植、季节。可以写成单独的“布景剧本”，在任意地图上一键把布景搭好，然后存档。
    /// </summary>
    public static class SetDressing
    {
        /// <summary>只有一张图（不分朝向）的 1×1 摆设：转了就会画成倒着、横着（例如烛台朝南会头朝下）。这些一律朝北摆。
        /// 窗、桨、贴墙的东西、分朝向的图（椅子等）照常按 面向 转。</summary>
        public static bool KeepUpright(ThingDef def)
        {
            if (def == null || def.building == null || def.building.isAttachment) return false;
            if (def.size.x != 1 || def.size.z != 1) return false;
            var gc = def.graphicData?.graphicClass;
            if (gc == null || typeof(Graphic_Multi).IsAssignableFrom(gc)) return false;
            if (def.graphicData.drawRotated == false) return false;
            var n = def.defName;
            if (n.Contains("Window") || n.Contains("Janela") || n.Contains("Remo") || n.Contains("Door") || n.Contains("Porta")) return false;
            return true;
        }

        /// <summary>已经存了档的布景：把转歪了的摆设扶正（每次开拍前跑一次，很快）。</summary>
        public static int FixUpright(Map map)
        {
            if (map == null) return 0;
            int n = 0;
            foreach (var b in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial).ToList())
            {
                if (b.Rotation == Rot4.North || !KeepUpright(b.def)) continue;
                b.Rotation = Rot4.North;
                map.mapDrawer.MapMeshDirty(b.Position, MapMeshFlagDefOf.Things | MapMeshFlagDefOf.Buildings);
                n++;
            }
            if (n > 0) Log.Message($"[导演] 扶正了 {n} 件转歪的摆设（烛台、雕像等）。");
            return n;
        }

        static readonly Dictionary<string, string> terrainAlias = new Dictionary<string, string>
        {
            { "土路", "PackedDirt" },
            { "泥土", "Soil" },
            { "沃土", "SoilRich" },
            { "沙地", "Sand" },
            { "砾石", "Gravel" },
            { "泥地", "Mud" },
            { "苔藓", "MossyTerrain" },
            { "石板", "FlagstoneLimestone" },
            { "石灰岩石板", "FlagstoneLimestone" },
            { "大理石石板", "FlagstoneMarble" },
            { "砂岩石板", "FlagstoneSandstone" },
            { "白瓷砖", "MD_Azulejo" }, { "木地板", "WoodPlankFloor" },
            { "砖地", "TileSandstone" },
            { "浅水", "WaterShallow" },
            { "深水", "WaterDeep" },
        };

        static readonly Dictionary<string, string> plantAlias = new Dictionary<string, string>
        {
            { "草", "Plant_Grass" },
            { "高草", "Plant_TallGrass" },
            { "灌木", "Plant_Bush" },
            { "荆棘", "Plant_Brambles" },
            { "蒲公英", "Plant_Dandelion" },
            { "橡树", "Plant_TreeOak" },
            { "松树", "Plant_TreePine" },
            { "杨树", "Plant_TreePoplar" },
            { "橄榄树", "Plant_TreeOlive" },
            { "玫瑰", "Plant_Rose" }, { "萱草", "Plant_Daylily" }, { "柏树", "Plant_TreeCypress" },
            { "桦树", "Plant_TreeBirch" }, { "玉米", "Plant_Corn" }, { "庄稼", "Plant_Corn" },
        };

        static readonly Dictionary<string, Season> seasons = new Dictionary<string, Season>
        {
            { "春", Season.Spring }, { "夏", Season.Summer }, { "秋", Season.Fall }, { "冬", Season.Winter },
        };

        public static string TerrainNames => string.Join("、", terrainAlias.Keys);
        public static string PlantNames => string.Join("、", plantAlias.Keys);

        // 区域写法：x1,z1,x2,z2（两个对角）
        public static bool TryParseRect(string text, out CellRect rect)
        {
            rect = CellRect.Empty;
            if (text == null) return false;
            var p = text.Replace('，', ',').Split(',');
            if (p.Length != 4) return false;
            var n = new int[4];
            for (int i = 0; i < 4; i++)
                if (!int.TryParse(p[i].Trim(), out n[i])) return false;
            rect = CellRect.FromLimits(Math.Min(n[0], n[2]), Math.Min(n[1], n[3]), Math.Max(n[0], n[2]), Math.Max(n[1], n[3]));
            return true;
        }

        public static TerrainDef FindTerrain(string name)
        {
            if (name == null) return null;
            // 可以写 A|B：第一个当前游戏里有的生效
            foreach (var raw in name.Split('|'))
            {
                var n = raw.Trim();
                if (terrainAlias.TryGetValue(n, out var d)) n = d;
                var def = DefDatabase<TerrainDef>.GetNamedSilentFail(n);
                if (def != null) return def;
            }
            return null;
        }

        public static ThingDef FindPlant(string name)
        {
            if (name == null) return null;
            // 可以写 A|B：第一个当前游戏里有的生效（例如 橄榄树|橡树，没装 Ideology 时用橡树）
            foreach (var raw in name.Split('|'))
            {
                var n = raw.Trim();
                if (plantAlias.TryGetValue(n, out var d)) n = d;
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(n);
                if (def != null && def.plant != null) return def;
            }
            return null;
        }

        public static bool TryParseSeason(string text, out Season s) => seasons.TryGetValue(text?.Trim() ?? "", out s);

        public static void CheckRect(Cue c, Map map, Action<string> err)
        {
            if (!c.Has("区域")) { err("缺少 区域=\"x1,z1,x2,z2\"（矩形的两个对角）。"); return; }
            if (!TryParseRect(c.Get("区域"), out var r)) { err($"区域 \"{c.Get("区域")}\" 写得不对，要写四个数：x1,z1,x2,z2。"); return; }
            if (!r.Overlaps(CellRect.WholeMap(map))) err($"区域 {c.Get("区域")} 完全在地图外。地图大小是 {map.Size.x}×{map.Size.z}。");
        }

        static CellRect Rect(Cue c, Map map)
        {
            TryParseRect(c.Get("区域"), out var r);
            return r.ClipInsideMap(map);
        }

        /// <summary>清场：清掉区域里的一切（树、石头、建筑、物品、污渍、屋顶、积雪、地热喷泉、巨石、野生动物），只留演员和群演。</summary>
        public static void Clear(Cue c, Map map)
        {
            bool keepPlants = c.Get("保留植物") == "是";
            bool keepRoof = c.Get("保留屋顶") == "是";
            var rect = Rect(c, map);
            if (c.Get("保持干净") == "是") Patches.keepClean.Add(rect);
            if (c.Get("只清") == "岩石") { ClearRocks(map, rect); return; }
            if (c.Get("只清") == "污渍" || c.Get("只清") == "高草") { ClearOnly(map, rect, c.Get("只清")); return; }
            if (IsDefList(c.Get("只清"))) { ClearDefs(map, rect, c.Get("只清")); return; }
            FilmSet.RemoveIndestructibles(map, rect); // 地热喷泉、虚空巨石等：直接拿走
            FilmSet.RemoveWildAnimals(map, rect);
            foreach (var cell in rect)
            {
                foreach (var t in cell.GetThingList(map).ToList())
                {
                    if (t is Pawn || t.Destroyed) continue;
                    if (keepPlants && t is Plant) continue;
                    if (!t.def.destroyable) { if (t.Spawned) t.DeSpawn(); continue; }
                    t.Destroy(DestroyMode.Vanish);
                }
                if (!keepRoof) map.roofGrid.SetRoof(cell, null);
                map.snowGrid.SetDepth(cell, 0f);
            }
        }

        /// <summary>只清岩石：地图种子自带的天然岩石、矿脉（大理石、砂岩、压埋的钢材……）和远古遗物（布景摆的石块 Chunk 不动），布景本身一件不动。
        /// 用在已经存好的布景存档上，把挡路的石头拿掉再另存。</summary>
        public static void ClearRocks(Map map, CellRect rect)
        {
            int n = 0; var seen = new HashSet<Thing>();
            foreach (var cell in rect)
                foreach (var t in cell.GetThingList(map).ToList())
                {
                    if (t is Pawn || t.Destroyed || !seen.Add(t) || t.def.defName.StartsWith("MD_")) continue;
                    var d = t.def;
                    bool rock = (d.building != null && (d.building.isNaturalRock || d.building.isResourceRock || d.mineable))
                        || d.mineable
                        || d.defName.IndexOf("Ancient", System.StringComparison.OrdinalIgnoreCase) >= 0 || (d.label ?? "").Contains("远古");
                    if (!rock) continue;
                    if (d.destroyable) t.Destroy(DestroyMode.Vanish); else if (t.Spawned) t.DeSpawn();
                    n++;
                }
            Log.Message($"[导演] 清掉天然岩石/矿脉/远古遗物 {n} 件（区域 {rect.minX},{rect.minZ}–{rect.maxX},{rect.maxZ}）。");
        }

        /// <summary>只清污渍（灰尘、碎石、血迹、煤灰……所有 filth）或只清高草（野草、高草、灌木丛；树、作物、布景植物不动）。E05 工坊：院子收拾干净。</summary>
        public static void ClearOnly(Map map, CellRect rect, string what)
        {
            int n = 0; var seen = new HashSet<Thing>();
            foreach (var cell in rect)
                foreach (var t in cell.GetThingList(map).ToList())
                {
                    if (t is Pawn || t.Destroyed || !seen.Add(t)) continue;
                    bool hit;
                    if (what == "污渍") hit = t is Filth;
                    else hit = t is Plant pl && !pl.def.plant.IsTree && !t.def.defName.StartsWith("MD_") && !(pl.def.plant.Sowable && pl.def.plant.harvestedThingDef != null && pl.def.plant.harvestedThingDef.IsNutritionGivingIngestible);
                    if (!hit) continue;
                    t.Destroy(DestroyMode.Vanish); n++;
                }
            Log.Message($"[导演] 只清{what}：{n} 件（区域 {rect.minX},{rect.minZ}–{rect.maxX},{rect.maxZ}）。");
        }

        /// <summary>只清 写的是物品 defName（A|B）：上一条 take 放下、还留在存档里的手持物。</summary>
        public static bool IsDefList(string s) => !string.IsNullOrWhiteSpace(s) && s.Split('|').All(x => DefDatabase<ThingDef>.GetNamedSilentFail(x.Trim())?.category == ThingCategory.Item);

        static void ClearDefs(Map map, CellRect rect, string what)
        {
            var defs = what.Split('|').Select(x => x.Trim()).ToList(); int n = 0;
            foreach (var cell in rect)
                foreach (var t in cell.GetThingList(map).ToList())
                    if (!t.Destroyed && defs.Contains(t.def.defName)) { t.Destroy(DestroyMode.Vanish); n++; }
            Log.Message($"[导演] 只清{what}：{n} 件。");
        }

        public static RoofDef RoofDefOf(string kind)
        {
            switch ((kind ?? "").Trim())
            {
                case "": case "薄": case "盖": case "普通": return RimWorld.RoofDefOf.RoofConstructed;
                case "厚": case "山": case "岩": return RimWorld.RoofDefOf.RoofRockThick;
                default: return DefDatabase<RoofDef>.GetNamedSilentFail(kind.Trim());
            }
        }

        /// <summary>屋顶：盖上（室内不进日光、不下雨雪）或拆掉（漏光、漏雨）。区域= 或 到= 一格。</summary>
        public static void Roof(Cue c, Map map)
        {
            CellRect rect;
            if (c.Has("区域")) rect = Rect(c, map);
            else if (Commands.TryParseCell(c.Get("到"), out var one)) rect = CellRect.SingleCell(one).ClipInsideMap(map);
            else return;
            RoofDef def = c.Get("状态") == "拆" ? null : RoofDefOf(c.Get("类型")) ?? RimWorld.RoofDefOf.RoofConstructed;
            foreach (var cell in rect) map.roofGrid.SetRoof(cell, def);
        }

        public static void Terrain(Cue c, Map map)
        {
            var def = FindTerrain(c.Get("类型"));
            if (def == null) return;
            foreach (var cell in Rect(c, map)) map.terrainGrid.SetTerrain(cell, def);
        }

        /// <summary>种植：按密度在区域里随机种上成熟的植物。同一个种子每次种出来一模一样。</summary>
        public static void Plant(Cue c, Map map)
        {
            var def = FindPlant(c.Get("植物"));
            if (def == null) return;
            float density = 0.3f;
            if (c.Has("密度")) float.TryParse(c.Get("密度"), NumberStyles.Float, CultureInfo.InvariantCulture, out density);
            int seed = c.Has("种子") && int.TryParse(c.Get("种子"), out var s) ? s : c.line;
            var rng = new Random(seed);
            foreach (var cell in Rect(c, map))
            {
                double roll = rng.NextDouble();
                float growth = 0.75f + (float)rng.NextDouble() * 0.25f;
                if (roll >= density) continue;
                if (cell.GetPlant(map) != null || cell.GetEdifice(map) != null) continue;
                if (cell.GetFirstPawn(map) != null) continue;
                if (!PlantUtility.CanEverPlantAt(def, cell, map, false, false)) continue;
                var plant = (Plant)ThingMaker.MakeThing(def);
                plant.Growth = growth;
                GenSpawn.Spawn(plant, cell, map);
            }
        }

        /// <summary>季节：把日期往后拨，直到地图所在地进入这个季节（不会倒回去）。</summary>
        public static void SetSeason(Cue c, Map map)
        {
            if (!TryParseSeason(c.Get("季节"), out var target)) return;
            var tm = Find.TickManager;
            for (int day = 0; day < 60 && GenLocalDate.Season(map) != target; day++)
                tm.DebugSetTicksGame(tm.TicksGame + GenDate.TicksPerDay);
        }
    }
}
