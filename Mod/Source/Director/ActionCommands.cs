using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace MemorialDirector
{
    /// <summary>
    /// 第二批指令：物品（拿、给、收起、放下、吃）、打斗（攻击、伤害、致死、持械）、换装、门、灯、
    /// 拖尸体、镜头震动、粒子、效果器、搭墙。
    /// </summary>
    public static class ActionCommands
    {
        static readonly Dictionary<string, string> damageAlias = new Dictionary<string, string>
        {
            { "刺", "Stab" }, { "捅", "Stab" }, { "割", "Cut" }, { "砍", "Cut" }, { "钝", "Blunt" }, { "拳", "Blunt" }, { "打", "Blunt" },
            { "枪", "Bullet" }, { "枪伤", "Bullet" }, { "烧", "Burn" }, { "烧死", "Burn" }, { "火", "Burn" }, { "咬", "Bite" }, { "抓", "Scratch" },
        };

        static readonly Dictionary<string, string> fleckAlias = new Dictionary<string, string>
        {
            { "火星", "MicroSparks" }, { "烟", "Smoke" }, { "尘", "DustPuff" }, { "尘土", "DustPuffThick" }, { "火光", "FireGlow" },
            { "睡", "SleepZ" }, { "Zzz", "SleepZ" }, { "心", "Heart" }, { "闪光", "ShotFlash" }, { "水花", "WaterSplash" },
            { "白烟", "AirPuff" }, { "治疗", "HealingCross" },
            { "音符", "MD_Nota_1" }, { "唱", "MD_Nota_1" }, { "音符2", "MD_Nota_2" }, { "泪", "MD_Lagrima" }, { "眼泪", "MD_Lagrima" },
            { "合掌", "MD_Prece" }, { "祈祷", "MD_Prece" }, { "怒火", "MD_Ira" }, { "生气", "MD_Ira" },
            { "嘘声", "MD_Assobio" }, { "口哨", "MD_Assobio" }, { "嚎叫", "MD_Urro" }, { "吼", "MD_Urro" }, { "耳光", "MD_Bofetada" }, { "巴掌", "MD_Bofetada" },
            { "V", "MD_Num_V" }, { "大7", "MD_Num_7_Grande" }, { "1", "MD_Num_1" }, { "数字1", "MD_Num_1" }, { "2", "MD_Num_2" }, { "数字2", "MD_Num_2" }, { "3", "MD_Num_3" }, { "数字3", "MD_Num_3" }, { "4", "MD_Num_4" }, { "数字4", "MD_Num_4" }, { "5", "MD_Num_5" }, { "数字5", "MD_Num_5" }, { "6", "MD_Num_6" }, { "数字6", "MD_Num_6" }, { "7", "MD_Num_7" }, { "数字7", "MD_Num_7" }, { "8", "MD_Num_8" }, { "数字8", "MD_Num_8" }, { "9", "MD_Num_9" }, { "数字9", "MD_Num_9" }, 
            { "臭虫", "MD_Percevejo" }, { "虱子", "MD_Percevejo" }, { "念珠", "MD_Rosario" }, { "香气", "MD_Aroma" }, { "心形蜡烛", "MD_Vela_Coracao" },
            { "海豚", "MD_Golfinho" }, { "水光", "MD_Brilho_Agua" }, { "波光", "MD_Brilho_Agua" }, { "缆绳", "MD_Cabo" },
            { "十字", "MD_Cruz_Bencao" }, { "祝福", "MD_Cruz_Bencao" }, { "滴水", "MD_Gota" }, { "水滴", "MD_Gota" }, { "铃铛", "MD_Sino" },
            { "血十字", "MD_Cruz_Sangue" }, { "海鸥", "MD_Gaivota_a" }, { "蚊子", "MD_Mosquito" }, { "嗝", "MD_Arroto" }, { "打嗝", "MD_Arroto" },
            { "金太阳", "MD_Sol_Dourado" }, { "鸽子", "MD_Pomba_Voo" }, { "鸽群", "MD_Pomba_Voo" }, { "鞭炮", "MD_Foguete" }, { "爆竹", "MD_Foguete" }, { "小金太阳", "MD_Sol_Dourado" }, { "琥珀一闪", "MD_Brilho_Ambar" }, { "绿光", "MD_Olho_Verde" }, { "眼睛绿光", "MD_Olho_Verde" }, { "脓滴", "MD_Gota_Pus" }, { "滴脓", "MD_Gota_Pus" }, { "黄影子", "MD_Sombra_Amarela" }, { "虫影", "MD_Sombra_Amarela" },
            { "意志", "MD_Vontade" }, { "密云", "MD_Vontade" }, { "意志拖尾", "MD_Vontade_Rasto" },
        };

        static readonly Dictionary<string, string> effecterAlias = new Dictionary<string, string>
        {
            { "打铁", "Smith" }, { "锻造", "Smith" }, { "缝纫", "Tailor" }, { "做饭", "Cook" }, { "吃肉", "EatMeat" }, { "吃素", "EatVegetarian" },
            { "手术", "Surgery" }, { "挖", "Mine" }, { "埋", "BuryPawn" }, { "建造", "ConstructWood" }, { "打扫", "Clean" },
        };

        public static DamageDef FindDamage(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            if (damageAlias.TryGetValue(name, out var en)) name = en;
            return DefDatabase<DamageDef>.GetNamedSilentFail(name);
        }

        public static FleckDef FindFleck(string name)
        {
            name = name?.Trim() ?? "";
            if (fleckAlias.TryGetValue(name, out var en)) name = en;
            var def = DefDatabase<FleckDef>.GetNamedSilentFail(name);
            // 音符两张图随机换着用
            if (def != null && def.defName == "MD_Nota_1" && Rand.Bool) def = DefDatabase<FleckDef>.GetNamedSilentFail("MD_Nota_2") ?? def;
            return def;
        }

        static EffecterDef FindEffecter(string name)
        {
            name = name?.Trim() ?? "";
            if (effecterAlias.TryGetValue(name, out var en)) name = en;
            return DefDatabase<EffecterDef>.GetNamedSilentFail(name);
        }

        static ThingDef FindStuff(string name) => string.IsNullOrEmpty(name) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(name.Trim());

        /// <summary>坐标点：锚点名、整数格，或小数坐标（道具画面位置可以停在格子之间）。</summary>
        static bool Point(string text, out Vector2 v)
        {
            v = Vector2.zero;
            if (string.IsNullOrEmpty(text)) return false;
            if (Commands.TryParseFloatPair(text, out var x, out var z)) { v = new Vector2(x, z); return true; }
            if (Commands.TryParseCell(text, out var c)) { v = new Vector2(c.x, c.z); return true; }
            return false;
        }

        static Pawn MakeCarriedAnimal(string name, float age)
        {
            var race = Crowd.AnimalDef(name);
            var kind = race == null ? null : DefDatabase<PawnKindDef>.AllDefs.FirstOrDefault(k => k.race == race);
            if (kind == null) return null;
            var a = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null, PawnGenerationContext.NonPlayer,
                fixedBiologicalAge: Mathf.Max(0.01f, age), fixedChronologicalAge: Mathf.Max(0.01f, age)));
            // 倒地不动（像麻醉了），搬运时原版就画成被扛着、放下后躺着
            var an = HediffMaker.MakeHediff(HediffDefOf.Anesthetic, a);
            an.Severity = 1f;
            a.health.AddHediff(an);
            return a;
        }

        /// <summary>从多层道具里拿出一件（大木箱里的瓶子）：同一刻那一层变空、东西从那儿移到手里；瓶里有云，云跟着走。</summary>
        static void TakeFromProp(Pawn p, Cue c, Map map)
        {
            var prop = Commands.TryParseCell(c.Get("从道具"), out var cell) ? Ride.FindProp(map, cell) : null;
            var layer = prop?.Ext?.layers?.FirstOrDefault(l => l.name == c.Get("层"));
            if (layer == null) { Log.Warning($"[导演] {c.Get("从道具")} 没有图层 {c.Get("层")}，拿不出来。"); return; }
            var item = MakeItem(c.Get("物品"), c.Get("材料"), 1); if (item == null) return;
            p.carryTracker.DestroyCarriedThing();
            p.carryTracker.innerContainer.TryAdd(item);
            Held.Set(p, item);
            var at = prop.SeatWorld(new Vector2(layer.offset.x, layer.offset.z));
            HandOff.Begin(item, at, c.Has("用时") ? Commands.SecondsOf(c, "用时") : 0.45f);
            Will.NoteDrawn(item, at);   // 第一帧瓶里的云就从箱子里的位置出发
            prop.SetState(layer.name + "=空");
            Will.SetBottle(p, layer.will > 0 ? layer.will : -1);
        }

        static Thing PickUpExisting(Pawn p, Cue c)
        {
            var def = ActorFactory.PickDef(c.Get("物品")) as ThingDef;
            if (def == null || def.category != ThingCategory.Item || p.Map == null) return null;
            int count = Int(c, "数量", 1);
            Thing best = null; float bd = 999f;
            IEnumerable<IntVec3> cells;
            if (c.Has("从") && Commands.TryParseCell(c.Get("从"), out var from)) cells = GenRadial.RadialCellsAround(from, 0.5f, true);
            else cells = GenRadial.RadialCellsAround(p.Position, 2.3f, true);
            foreach (var cell in cells)
            {
                if (!cell.InBounds(p.Map)) continue;
                foreach (var t in cell.GetThingList(p.Map))
                {
                    if (t.def != def) continue;
                    float d = (t.Position - p.Position).LengthHorizontalSquared;
                    if (d < bd) { bd = d; best = t; }
                }
            }
            if (best == null) return null;
            var got = best.stackCount > count ? best.SplitOff(count) : best;
            if (got.Spawned) got.DeSpawn();
            return got;
        }

        public static Thing MakeItem(string defText, string stuffText, int count)
        {
            var def = ActorFactory.PickDef(defText);
            if (def == null) return null;
            ThingDef stuff = def.MadeFromStuff ? (FindStuff(stuffText) ?? GenStuff.DefaultStuffFor(def)) : null;
            var t = ThingMaker.MakeThing(def, stuff);
            t.stackCount = Mathf.Clamp(count, 1, def.stackLimit);
            return t;
        }

        static int Int(Cue c, string key, int def) => int.TryParse(c.Get(key) ?? "", out var v) ? v : def;
        static float Float(Cue c, string key, float def) =>
            float.TryParse(c.Get(key) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;

        /// <summary>找尸体：写死者的名字/卡名。</summary>
        public static Corpse FindCorpse(Map map, string name)
        {
            if (map == null || string.IsNullOrWhiteSpace(name)) return null;
            name = name.Trim();
            var stage = Stage.Instance;
            return map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>()
                .FirstOrDefault(c => c.InnerPawn != null && (string.Equals(stage?.CardOf(c.InnerPawn), name, StringComparison.OrdinalIgnoreCase)
                    || Commands.NameMatchesPublic(c.InnerPawn, name)));
        }

        // ======================= 检查 =======================

        public static void Check(Cue c, Map map, Action<string> err)
        {
            void Who(string key = "角色")
            {
                if (!c.Has(key)) { err($"缺少 {key}。"); return; }
                Commands.FindPawn(c.Get(key), map, out var e);
                if (e != null) err(e);
            }
            void Cell(string key, bool required)
            {
                if (!c.Has(key)) { if (required) err($"缺少 {key}（坐标或锚点名）。"); return; }
                if (!Commands.TryParseCell(c.Get(key), out var at)) err($"{key}=\"{c.Get(key)}\" 不是坐标或锚点名。");
                else if (!at.InBounds(map)) err($"{key} {c.Get(key)} 在地图外。");
            }
            void Item(string key, bool required)
            {
                if (!c.Has(key)) { if (required) err($"缺少 {key}（英文 defName，可以写 A|B 备选）。"); return; }
                if (ActorFactory.PickDef(c.Get(key)) == null) err($"找不到物品 {c.Get(key)}。");
            }
            switch (c.kind)
            {
                case CommandKind.Hold:
                    Who(); if (c.Has("动物")) { if (Crowd.AnimalDef(c.Get("动物")) == null) err($"找不到动物“{c.Get("动物")}”（猪、羊、兔子…或英文 defName）。"); }
                    else Item("物品", true);
                    Cell("从", false);
                    if (c.Has("从道具"))
                    {
                        Cell("从道具", true);
                        if (!c.Has("层")) err("从道具 要写 层（那件东西在道具里的图层名，例如 瓶一）。");
                        else if (Commands.TryParseCell(c.Get("从道具"), out var hc0) && Ride.FindProp(map, hc0) is Building_MDProp hp && !(hp.Ext?.layers?.Any(l => l.name == c.Get("层")) ?? false)) err($"{c.Get("从道具")} 的道具没有图层 {c.Get("层")}。");
                    }
                    if (c.Has("物品") && ActorFactory.PickDef(c.Get("物品")) is ThingDef hd && hd.category != ThingCategory.Item)
                        err($"{c.Get("物品")} 是建筑/布景，不能拿在手里（会让人报错卡住），请换成小物件。");
                    break;
                case CommandKind.Give: Who(); Who("对象"); break;
                case CommandKind.Stow: Who(); break;
                case CommandKind.Drop: Who(); Cell("到", false); break;
                case CommandKind.Eat: Who(); break;
                case CommandKind.Effect:
                    if (FindEffecter(c.Get("类型")) == null) err($"找不到效果“{c.Get("类型")}”。可以写：{string.Join("、", effecterAlias.Keys)}，或 EffecterDef 英文名。");
                    if (c.Has("角色")) Who(); else Cell("到", true);
                    break;
                case CommandKind.Fleck:
                    if (FindFleck(c.Get("类型")) == null) err($"找不到粒子“{c.Get("类型")}”。可以写：{string.Join("、", fleckAlias.Keys)}，或 FleckDef 英文名。");
                    if (c.Has("角色")) Who(); else if (!Commands.TryParseFloatPair(c.Get("到"), out _, out _)) Cell("到", true);
                    if (c.Has("间隔") && Float(c, "间隔", -1f) < 0.05f) err("间隔 写几秒冒一次，例如 0.8。");
                    if (c.Has("用时") && !c.Has("间隔")) err("持续粒子要写 间隔（几秒冒一次）和 用时（冒多久，不写就到这条剧本结束）。");
                    if (FindFleck(c.Get("类型"))?.defName == "MD_Brilho_Ambar")
                    {
                        if (!c.Has("角色")) err("琥珀一闪 要写 角色=（谁手里的东西闪），它只闪在这人手里拿着的东西上。");
                        else if (c.Has("间隔") || c.Has("数量")) err("琥珀一闪 每条只闪一次，不写 间隔/数量；要闪几次就写几条。");
                    }
                    break;
                case CommandKind.Shake:
                    if (!c.Has("强度")) err("缺少 强度（0.5 轻，2 重）。");
                    break;
                case CommandKind.Attack:
                    Who(); Who("目标");
                    if (c.Has("伤害类型") && FindDamage(c.Get("伤害类型")) == null) err($"找不到伤害类型 {c.Get("伤害类型")}（刺、割、钝、枪伤，或英文 DamageDef）。");
                    break;
                case CommandKind.Heal: Who(); break;
                case CommandKind.Shoot:
                    Who();
                    if (c.Has("目标")) Who("目标"); else Cell("对准", true);
                    if (c.Has("瞄准") && Float(c, "瞄准", -1f) < 0f) err("瞄准 写秒数（举枪瞄多久再响，默认 1）。");
                    break;
                case CommandKind.Damage:
                    Who();
                    if (FindDamage(c.Get("类型")) == null) err($"找不到伤害类型 {c.Get("类型")}（刺、割、钝、枪伤，或英文 DamageDef）。");
                    break;
                case CommandKind.Kill:
                    Who();
                    if (c.Has("类型") && !IsChoke(c.Get("类型")) && FindDamage(c.Get("类型")) == null) err($"找不到伤害类型 {c.Get("类型")}（窒息、烧死、刺、割、钝、枪伤，或英文 DamageDef）。");
                    break;
                case CommandKind.Arm:
                    Who();
                    if (c.Has("武器") && !Commands.IsNoPublic(c.Get("武器")))
                    {
                        Item("武器", true);
                        if (ActorFactory.PickDef(c.Get("武器")) is ThingDef wd && !wd.HasComp(typeof(CompEquippable))) err($"{wd.defName} 是普通物品，不是武器，不能 <持械>；用 <拿>。");
                    }
                    break;
                case CommandKind.Apparel:
                    Who();
                    if (!c.Has("穿") && !c.Has("脱")) err("至少写 穿 或 脱。");
                    if (c.Has("穿")) Item("穿", true);
                    if (c.Has("颜色") && !ActorFactory.TryColor(c.Get("颜色"), out _)) err($"颜色 {c.Get("颜色")} 看不懂。写 #RRGGBB 或 0.09,0.09,0.1。");
                    break;
                case CommandKind.Door: Cell("到", true); if (!c.Has("状态")) err("缺少 状态：开 或 关。"); break;
                case CommandKind.Light:
                    Cell("到", true);
                    if (!c.Has("状态") && !c.Has("亮度")) err("缺少 状态（开 / 关）或 亮度（0 = 灭，1 = 正常）。");
                    if (c.Has("亮度") && (Float(c, "亮度", -1f) < 0f || Float(c, "亮度", -1f) > 3f)) err("亮度 写 0 到 3 的数字：0 = 灭，1 = 正常，大于 1 更亮。");
                    break;
                case CommandKind.Drag:
                    Who();
                    if (!c.Has("尸体")) err("缺少 尸体（死者的名字或卡名）。");
                    else if (FindCorpse(map, c.Get("尸体")) == null && Commands.FindPawnRaw(c.Get("尸体"), map, out _) == null && !Commands.plannedEntrances.ContainsKey(c.Get("尸体").Trim()))
                        err($"地图上没有“{c.Get("尸体")}”（活人或尸体）。");
                    break;
                case CommandKind.Release: Who(); break;
                case CommandKind.PropState:
                    Cell("到", true);
                    if (!c.Has("状态") && !c.Has("缩放") && !c.Has("透明") && !c.Has("摆动") && !c.Has("倾斜") && !c.Has("层") && !c.Has("高度") && !c.Has("抖") && !c.Has("自转") && !c.Has("扇翅") && !c.Has("复位")) err("写 状态、缩放、透明、摆动、倾斜、自转、扇翅、复位、抖、层 或 高度 里的至少一个。");
                    if (c.Has("自转") && !c.Has("用时")) err("自转 写了几度，还要写 用时（几秒转完）。");
                    if (c.Has("扇翅") && !Commands.TryParseFloatPair(c.Get("扇翅"), out _, out _)) err("扇翅 写 \"幅度,周期\"，例如 扇翅=\"6,1.6\"；停下写 \"0,1\"。");
                    if (c.Has("缓动") && !Easing.Known(c.Get("缓动"))) err("缓动 写 两头、起、停、匀、慢快慢 或 棘轮。");
                    if (c.Has("抖") && !Commands.TryParseFloatPair(c.Get("抖"), out _, out _)) err("抖 写 \"角度,次数\"，例如 抖=\"2,3\"（来回晃 3 下，±2°）。");
                    if (c.Has("层") && !c.Has("角度") && !c.Has("偏移") && !c.Has("透明") && !c.Has("颜色") && !c.Has("缩放")) err("写了 层，还要写 角度、偏移、透明、缩放 或 颜色。");
                    break;
                case CommandKind.MoveProp:
                    Cell("到", true);
                    if (!c.Has("去") && !c.Has("朝向") && !c.Has("摇晃") && !c.Has("跟随")) err("写 去（目标格）、朝向、摇晃 或 跟随 里的至少一个。");
                    if (c.Has("跟随") && c.Get("跟随") != "无") { Who("跟随"); if (c.Has("方式") && c.Get("方式") != "钩" && c.Get("方式") != "扛" && c.Get("方式") != "推") err("方式 写 钩（挂在钩子/手上垂下来）、扛（横着扛在肩上）或 推（独轮车推在人前面）。"); }
                    if (c.Has("去") && !Point(c.Get("去"), out _)) err($"去=\"{c.Get("去")}\" 不是坐标或锚点名。");
                    foreach (var part in Split(c.Get("经过"))) if (!Point(part, out _)) err($"经过 里的 {part} 不是坐标或锚点名。");
                    if (c.Has("去") && !c.Has("速度") && !c.Has("用时") && !Commands.IsYesPublic(c.Get("瞬移"))) err("移动道具要写 速度（格/秒）或 用时；想直接摆过去写 瞬移=\"是\"。");
                    if (c.Has("朝向") && !Commands.TryDirection(c.Get("朝向"), out _)) err("朝向 写 东/南/西/北。");
                    break;
                case CommandKind.Board:
                    if (c.Has("道具")) Cell("道具", true); else Who();
                    Cell("到", true);
                    foreach (var part in Split(c.Get("座位"))) if (!Commands.TryParseFloatPair(part, out _, out _)) err($"座位 {part} 要写 \"dx,dz\"（相对道具中心，+z 是道具朝向的前方）。");
                    if (c.Has("面向") && !Commands.TryDirection(c.Get("面向"), out _)) err("面向 写 东/南/西/北。");
                    break;
                case CommandKind.Alight: Who(); Cell("到", false); break;
                case CommandKind.Raise: Who(); break;
                case CommandKind.Mount: Who(); Who("坐骑"); if (c.Has("用时") && Float(c, "用时", -1f) < 0f) err("用时 写秒数：多久滑上鞍（镜头里上马写 0.8）。"); break;
                case CommandKind.Snow:
                    if (!SetDressing.TryParseRect(c.Get("区域"), out _)) err("区域 写 \"x1,z1,x2,z2\"。");
                    break;
                case CommandKind.Orbit:
                    Who();
                    if (!Commands.IsYesPublic(c.Get("停") ?? "否"))
                    {
                        if (!(Commands.TryParseFloatPair(c.Get("目标"), out _, out _) || Commands.TryParseCell(c.Get("目标"), out _))) Who("目标");
                        if (c.Has("半径") && Float(c, "半径", -1f) <= 0f) err("半径 写格数，例如 3。");
                        if (c.Has("周期") && Float(c, "周期", -1f) <= 0f) err("周期 写转一圈要几秒，例如 4。");
                        if (c.Has("方向") && !new[] { "顺", "逆", "顺时针", "逆时针" }.Contains(c.Get("方向"))) err("方向 写 顺 或 逆。");
                    }
                    break;
                case CommandKind.Throw: case CommandKind.Prints: case CommandKind.Dance: case CommandKind.Bind: case CommandKind.Procession:
                    E02Commands.Check(c, map, err);
                    break;
                case CommandKind.Xray:
                    E03Commands.Check(c, map, err);
                    break;
                case CommandKind.Break:
                    Cell("到", true);
                    if (c.Has("出") && !new[] { "兔子", "野兔", "Hare", "鸽子", "鸽", "MD_Pomba", "无" }.Contains(c.Get("出").Trim()) && Birds.Race(c.Get("出")) == null) err("出 写 兔子、鸽子（原版会飞的鸟）、麻雀、乌鸦、蓝鸮 或 无。");
                    if (c.Has("出") && c.Get("出").Contains("鸽") && Birds.Race(c.Get("出")) == null) err("游戏里没有会飞的原版鸟（麻雀、乌鸦、蓝鸮），出=鸽子 只能退回飞鸽粒子。");
                    break;
                case CommandKind.Sprinkle:
                    Who();
                    break;
                case CommandKind.Blast:
                    if (!c.Has("区域") && !c.Has("到")) err("爆炸 要写 区域（x1,z1,x2,z2）或 到（一格）。");
                    if (Float(c, "震", 0f) > 0.1f) err("震 最多 0.1（短促一下，不整段晃）。");
                    break;
                case CommandKind.CarryPawn:
                    Who();
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) { if (c.Has("到")) Cell("到", false); }
                    else if (!c.Has("人")) err("搬运 要写 人（被抱起来的人）；放下写 停=\"是\"。");
                    else Who("人");
                    break;
                case CommandKind.Eyes:
                    Who();
                    if (c.Has("状态") && !new[] { "发白", "正常", "闭", "睁", "流泪" }.Contains(c.Get("状态"))) err("眼睛 的 状态 写 发白（默认）、正常、闭、睁 或 流泪。");
                    if (c.Has("强度") && !new[] { "弱", "中", "强" }.Contains(c.Get("强度")) && !float.TryParse(c.Get("强度"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)) err("强度 写 弱 / 中 / 强。");
                    break;
                case CommandKind.Faint:
                    Who(); if (c.Has("状态") && c.Get("状态") != "倒" && c.Get("状态") != "起") err("昏倒 的 状态 写 倒（默认）或 起。");
                    if (DefDatabase<HediffDef>.GetNamedSilentFail("MD_Desmaio") == null) err("Mod 里缺 MD_Desmaio（昏厥）定义，请更新 Mod。");
                    break;
                case CommandKind.Planks:
                    Who();
                    if (!Commands.IsYesPublic(c.Get("停") ?? "否"))
                    {
                        if (!c.Has("脚夫")) err("铺板 要写 脚夫（扛板的人，一般是 组:脚夫）。");
                        if (!c.Has("方向") || !Commands.TryDirection(c.Get("方向"), out _)) err("铺板 要写 方向（王后往哪边走：东/南/西/北）。");
                        if (c.Has("道具") && DefDatabase<ThingDef>.GetNamedSilentFail(c.Get("道具")) == null) err($"道具=\"{c.Get("道具")}\" 找不到。");
                    }
                    break;
                case CommandKind.CarryChain:
                    if (!c.Has("组")) err("搬运链 要写 组（哪组群演来回搬）。");
                    if (!Commands.IsYesPublic(c.Get("停") ?? "否"))
                    {
                        if (!c.Has("起") || !SetDressing.TryParseRect(c.Get("起"), out _)) err("搬运链 要写 起=\"x1,z1,x2,z2\"（装土的地方）。");
                        if (!c.Has("止") || !SetDressing.TryParseRect(c.Get("止"), out _)) err("搬运链 要写 止=\"x1,z1,x2,z2\"（倒土的地方）。");
                        if (c.Has("步态") && !Commands.TryGait(c.Get("步态"), out _)) err("步态 写 漫步/慢走/正常/跑。");
                        if (c.Has("开始") && c.Get("开始") != "空" && c.Get("开始") != "错开") err("开始 写 空（全都空手先去装）或 错开（默认）。");
                        foreach (var k in new[] { "筐", "空筐", "车型" })
                            if (c.Has(k) && DefDatabase<ThingDef>.GetNamedSilentFail(c.Get(k)) == null) err($"{k}=\"{c.Get(k)}\" 找不到这个物品。");
                    }
                    break;
                case CommandKind.KneelWave:
                    if (!c.Has("区域")) err("跪 要写 区域（哪片群众）。");
                    if (!c.Has("触发")) err("跪 要写 触发（游行队伍的组，如 组:游行）。");
                    break;
                case CommandKind.Hug:
                    if (c.Has("对象")) { Who(); Cell("对象", true); if (!Commands.TryParseFloatPair(c.Get("座位"), out _, out _)) err("抱住 对象 要写 座位（圆球在大鸟上的位置：左球 \"-1,0\"，右球 \"1,0\"）。"); break; }
                    Who(); if (c.Has("方式") && c.Get("方式") != "怀抱" && c.Get("方式") != "侧搂") err("抱住 的 方式 写 怀抱（面对面，默认）或 侧搂（并排搂腰，都朝前看）。");
                    if (!c.Has("目标")) err("抱住 要写 目标（被抱的人）。"); else if (Commands.FindPawn(c.Get("目标"), map, out var he) == null && he != null) err(he);
                    break;
                case CommandKind.HandHold:
                    Who(); if (!Commands.IsYesPublic(c.Get("停") ?? "否") && !c.Has("目标")) err("牵手 要写 目标（被牵着走的那个人，牵手的人跟在他身边）。");
                    if (c.Has("手") && c.Get("手") != "右" && c.Get("手") != "左") err("手 写 右 或 左（牵的是目标的哪只手）。");
                    break;
                case CommandKind.LiftChild:
                    Who(); if (!Commands.IsYesPublic(c.Get("停") ?? "否") && !c.Has("目标")) err("举起 要写 目标（被举起来的孩子）。");
                    break;
                case CommandKind.WillFly:
                    var ws = c.Get("状态") ?? "飞入";
                    if (!new[] { "飞入", "瓶", "离体", "缩回", "显形", "倒" }.Contains(ws)) err("意志 的 状态 写 飞入、离体（慢慢浮起来）、缩回（又回到身体里）、瓶（设瓶里已有几团）、显形（放着的瓶子里云显出来）或 倒（从瓶里倒进大鸟的圆球）。");
                    if (ws == "离体" || ws == "缩回") { Who("从"); if ((c.Get("从") ?? "").Contains("巴尔塔萨")) err("巴尔塔萨的意志不画（原著誓言）。"); }
                    if (ws == "显形") Cell("到", true);
                    if (ws == "倒") { Who("从"); Cell("到", true); if (!Commands.TryParseFloatPair(c.Get("座位"), out _, out _)) err("意志 倒 要写 座位（圆球在大鸟上的位置：左球 \"-1,0\"，右球 \"1,0\"）。"); }
                    if ((c.Get("状态") ?? "飞入") == "飞入")
                    {
                        if (!c.Has("从")) err("意志 飞入 要写 从（哪个人身上的云）。");
                        else if (Commands.FindPawn(c.Get("从"), map, out var fe) == null && fe != null) err(fe);
                        else if (c.Get("从").Contains("巴尔塔萨")) err("巴尔塔萨的意志不画（原著誓言）。");
                        if (!c.Has("到")) err("意志 飞入 要写 到（拿着瓶子的人，或瓶子所在的格子）。");
                    }
                    break;
                case CommandKind.Chain:
                    if (!c.Has("角色")) err("锁链 要写 角色（按前后顺序，用 | 隔开，至少两个人）。");
                    break;
                case CommandKind.Pole:
                    Cell("到", true);
                    if (!new[] { "抬", "放", "收" }.Contains(c.Get("状态") ?? "抬")) err("抬杠 的 状态 写 抬（离地）、放（落地，杠还在肩上）或 收（杠拿走）。");
                    break;
                case CommandKind.Rope:
                    Cell("到", true);
                    if (!new[] { "准备", "握", "拉", "松", "收" }.Contains(c.Get("阶段") ?? "准备")) err("拉绳 的 阶段 写 准备（绳子垂着）、握、拉、松 或 收（不画绳子）。");
                    foreach (var n in Split(c.Get("角色")?.Replace('|', ';'))) if (Commands.FindPawn(n, map, out var re) == null && re != null) err(re);
                    if (c.Get("阶段") == "握" && !c.Has("角色")) err("拉绳 握 要写 角色（谁在拉，几个人用 | 隔开）。");
                    break;
                case CommandKind.Sky:
                    if (c.Has("状态") && c.Get("状态") != "开" && c.Get("状态") != "关") err("天空 的 状态 写 开 或 关。");
                    if (c.Has("贴近") && (Float(c, "贴近", -1f) < 0.3f || Float(c, "贴近", -1f) > 6f)) err("天空 的 贴近 写 0.3 到 6（1 = 平常，越大地面越近）。");
                    if (c.Has("缓动") && !Easing.Known(c.Get("缓动"))) err("缓动 写 两头、起、停、匀 或 慢快慢。");
                    break;
                case CommandKind.Gust:
                    Cell("到", true);
                    break;
                case CommandKind.Cloud:
                    if (c.Get("层") != "上" && c.Get("层") != "下") err("云 的 层 写 下（大鸟下面）或 上（大鸟上面）。");
                    foreach (var k in new[] { "密度", "白" }) if (c.Has(k) && (Float(c, k, -1f) < 0f || Float(c, k, -1f) > 1f)) err($"{k} 写 0 到 1。");
                    if (c.Has("风") && !Commands.TryParseFloatPair(c.Get("风"), out _, out _)) err("风 写 \"x,z\"（每秒往东、往北飘几格）。");
                    break;
                case CommandKind.Wind:
                    if (!c.Has("强度")) err("风 要写 强度：0–3 的数字，或 无风/微风/风/大风/狂风/原样。");
                    else if (Wind.Parse(c.Get("强度")) == null && c.Get("强度").Trim() != "原样") err("风 强度 写 0–3 的数字，或 无风/微风/风/大风/狂风/原样。");
                    break;
                case CommandKind.Panic:
                    Cell("触发", true);
                    if (!c.Has("角色")) err("惊散 要写 角色（组，例如 组:工人）。");
                    foreach (var k in new[] { "跑", "跪", "扔", "气泡" }) if (c.Has(k) && (Float(c, k, -1f) < 0f || Float(c, k, -1f) > 1f)) err($"惊散 的 {k} 写 0–1（占几成人）。");
                    break;
                case CommandKind.Burn:
                    if (c.Has("道具")) { Cell("道具", true); if (!Commands.TryParseFloatPair(c.Get("座位"), out _, out _)) err("道具着火 要写 座位（相对道具中心的位置，例如 \"0.6,1.8\"）。"); }
                    else if (c.Has("到")) { Cell("到", true); if (c.Has("点火人")) { Commands.FindPawn(c.Get("点火人"), map, out var ie); if (ie != null) err(ie); } }
                    else Who();
                    if (c.Has("状态") && c.Get("状态") != "着" && c.Get("状态") != "灭") err("着火 的 状态 写 着 或 灭。");
                    if (c.Has("大小") && (Float(c, "大小", 1f) < 0.1f || Float(c, "大小", 1f) > 1.75f)) err("着火 大小 写 0.1–1.75（原版火的大小）。");
                    break;
                case CommandKind.CoverTwo:
                    Who(); Who("同");
                    if (c.Has("湿") && (Float(c, "湿", -1f) < 0f || Float(c, "湿", 0f) > 1f)) err("罩头 湿 写 0–1。");
                    break;
                case CommandKind.BeatFire:
                    Who(); Cell("到", true);
                    break;
                case CommandKind.Fly:
                    Who();
                    if (c.Has("状态") && c.Get("状态") != "起飞" && c.Get("状态") != "落地" && c.Get("状态") != "飞") err("飞 的 状态 写 起飞 或 落地。");
                    if (c.Has("去") && !Point(c.Get("去"), out _)) err($"去=\"{c.Get("去")}\" 不是坐标或锚点名。");
                    if (c.Has("去") && !c.Has("用时") && !c.Has("速度")) err("飞 去 要写 用时 或 速度（格/秒）。");
                    break;
                case CommandKind.Rename:
                    Who(); if (string.IsNullOrWhiteSpace(c.Get("名"))) err("改名 要写 名（名牌上显示的新名字）。");
                    break;
                case CommandKind.Label:
                    if (!c.Has("角色")) err("名牌 要写 角色（可以写几个，用 | 隔开）。");
                    else foreach (var n in Split(c.Get("角色").Replace('|', ';'))) { Commands.FindPawn(n, map, out var le); if (le != null) err(le); }
                    if (c.Get("状态") != "隐藏" && c.Get("状态") != "显示") err("名牌 的 状态 写 隐藏 或 显示。");
                    break;
                case CommandKind.Tail:
                    if (!Commands.IsYesPublic(c.Get("停") ?? "否"))
                    {
                        if (!c.Has("目标")) err("尾随 要写 目标（走在谁身后）。");
                        else { Commands.FindPawn(c.Get("目标"), map, out var te); if (te != null) err(te); }
                    }
                    break;
                case CommandKind.Idle:
                    if (!new[] { "走动", "定格", "离场" }.Contains(c.Get("状态") ?? "")) err("状态 写 走动、定格 或 离场。");
                    if (c.Has("区域") && !SetDressing.TryParseRect(c.Get("区域"), out _)) err("区域 写 \"x1,z1,x2,z2\"。");
                    break;
                case CommandKind.Scatter:
                    if (!SetDressing.TryParseRect(c.Get("区域"), out _)) err("区域 写 \"x1,z1,x2,z2\"。");
                    if (c.Has("动") && !new[] { "走", "站" }.Contains(c.Get("动"))) err("动 写 站（默认，定格）或 走（跳过去后在附近溜达）。");
                    if (c.Has("保留") && (Float(c, "保留", -1f) < 0f || Float(c, "保留", -1f) > 1f)) err("保留 写 0 到 1 之间的比例，例如 0.7 = 留下七成。");
                    break;
                case CommandKind.Rot:
                    if (!SetDressing.TryParseRect(c.Get("区域"), out _)) err("区域 写 \"x1,z1,x2,z2\"。");
                    if (!new[] { "新鲜", "腐烂", "白骨" }.Contains(c.Get("阶段") ?? "")) err("阶段 写 新鲜、腐烂 或 白骨。");
                    break;
                case CommandKind.Animals:
                    if (!SetDressing.TryParseRect(c.Get("区域"), out _)) err("区域 写 \"x1,z1,x2,z2\"。");
                    if (!new[] { "睡觉", "站着", "拴住", "放开" }.Contains(c.Get("状态") ?? "")) err("状态 写 睡觉、站着（拴住，同义）或 放开。");
                    break;
                case CommandKind.Pyre:
                    Cell("到", true);
                    if (c.Has("阶段") && !Building_Pyre.stageAlias.ContainsKey(c.Get("阶段").Trim().ToLowerInvariant()) && !Building_Pyre.stageAlias.ContainsKey(c.Get("阶段").Trim()))
                        err("阶段 写 无、a、b、c 或 灰。");
                    if (!c.Has("阶段") && !c.Has("柱")) err("写 阶段（无/a/b/c/灰）或 柱（新/烧黑）。");
                    break;
                case CommandKind.Wall:
                    if (!SetDressing.TryParseRect(c.Get("区域"), out _)) err("区域 写 \"x1,z1,x2,z2\"（墙沿着这个矩形的四条边）。");
                    if (c.Has("类型") && DefDatabase<ThingDef>.GetNamedSilentFail(c.Get("类型")) == null && ActorFactory.PickDef(c.Get("类型")) == null) err($"找不到墙 {c.Get("类型")}。");
                    if (c.Has("材料") && FindStuff(c.Get("材料")) == null) err($"找不到材料 {c.Get("材料")}。");
                    foreach (var part in Split(c.Get("门"))) if (!Commands.TryParseCell(part, out _)) err($"门 里的 {part} 不是坐标。");
                    foreach (var key in new[] { "涂色", "墙裙" })
                        if (c.Has(key) && FindPaint(c.Get(key)) == null) err($"{key} 可以写：{PaintNames}。");
                    if (c.Has("墙裙边") && c.Get("墙裙边").Split('|', '、', ',').Any(e => !"北南东西".Contains(e.Trim()) || e.Trim().Length != 1))
                        err("墙裙边 写 北、南、东、西（可写多个，如 北|南）。");
                    break;
            }
        }

        public static bool IsChoke(string t) { t = t?.Trim(); return t == "窒息" || t == "绞" || t == "绞死" || t == "勒死"; }

        static IEnumerable<string> Split(string s) => (s ?? "").Split(new[] { ';', '；', ' ' }, StringSplitOptions.RemoveEmptyEntries);

        // ======================= 执行 =======================

        public static void Execute(Cue c, Map map, Stage stage)
        {
            Pawn P(string key = "角色") => Commands.FindPawn(c.Get(key), map, out _);
            switch (c.kind)
            {
                case CommandKind.Hold:
                {
                    var p = P(); if (p == null) return;
                    // 抱/扛一只原版动物（像原版救人、搬运倒地动物那样画在身上）：生成一只倒地的动物
                    Thing item;
                    if (c.Has("动物")) item = MakeCarriedAnimal(c.Get("动物"), Float(c, "年龄", 0f));
                    // 场上已经有这件东西（从=格子，或身边两格内）：拿起的就是那一件，地上的随之消失，不凭空多变出一件
                    else if (c.Has("从道具")) { TakeFromProp(p, c, map); return; }
                    else item = PickUpExisting(p, c) ?? MakeItem(c.Get("物品"), c.Get("材料"), Int(c, "数量", 1));
                    if (item == null) return;
                    if (c.Has("颜色") && ActorFactory.TryColor(c.Get("颜色"), out var hc)
                        && item is ThingWithComps twc && twc.TryGetComp<CompColorable>() != null) twc.SetColor(hc, false);   // 拿着的头纱、布也能染色
                    p.carryTracker.DestroyCarriedThing();
                    p.carryTracker.innerContainer.TryAdd(item);
                    Held.Set(p, item);
                    break;
                }
                case CommandKind.Give:
                {
                    var a = P(); var b = P("对象");
                    if (a == null || b == null) return;
                    Held.Recover(a);
                    var t = a.carryTracker.CarriedThing;
                    if (t == null) return;
                    b.carryTracker.DestroyCarriedThing();
                    HandOff.BeginFromHand(t, 0.35f);
                    if (t.def.defName.StartsWith("MD_Frasco")) Will.HandOver(a, b);
                    a.carryTracker.innerContainer.TryTransferToContainer(t, b.carryTracker.innerContainer, t.stackCount);
                    Held.Forget(a); Held.Set(b, t);
                    var st = stage.GetState(a);
                    a.rotationTracker.FaceCell(b.Position);
                    Performance.StartAnim(a, st, "伸手", 0f, Rot4.Invalid);
                    break;
                }
                case CommandKind.Stow:
                {
                    var p = P(); if (p == null) return;
                    Held.Recover(p);
                    Held.Forget(p);
                    var had = p.carryTracker.CarriedThing;
                    if (had != null && IsIronPiece(had.def)) SwapBag(p, "MD_Alforge_Vazio", "MD_Alforge_Cheio");
                    p.carryTracker.DestroyCarriedThing();
                    break;
                }
                case CommandKind.Drop:
                {
                    var p = P(); if (p == null) return;
                    Held.Recover(p); Held.Forget(p);
                    if (p.carryTracker.CarriedThing == null) return;
                    var at = c.Has("到") && Commands.TryParseCell(c.Get("到"), out var cell) ? cell : p.Position;
                    if (p.carryTracker.TryDropCarriedThing(at, ThingPlaceMode.Near, out var dropped) && dropped != null)
                    {
                        // 放下后合并到同格同种物品上（例如硬币越堆越多）
                        dropped.SetForbidden(true, false);
                    }
                    Performance.StartAnim(p, stage.GetState(p), "放", 0f, Rot4.Invalid);
                    break;
                }
                case CommandKind.Eat:
                {
                    var p = P(); if (p == null) return;
                    float secs = Commands.SecondsOf(c, "用时"); if (secs <= 0f) secs = 3f;
                    var st = stage.GetState(p);
                    Performance.StartAnim(p, st, "吃", secs, Rot4.Invalid);
                    var def = FindEffecter(c.Get("效果") ?? "吃素") ?? EffecterDefOf.EatMeat;
                    Effects.Start(def, p, null, Mathf.RoundToInt(secs * 60f));
                    break;
                }
                case CommandKind.Effect:
                {
                    var def = FindEffecter(c.Get("类型")); if (def == null) return;
                    int ticks = Mathf.RoundToInt(Mathf.Max(0.1f, Commands.SecondsOf(c, "用时") > 0 ? Commands.SecondsOf(c, "用时") : 2f) * 60f);
                    if (c.Has("角色")) { var p = P(); if (p != null) Effects.Start(def, p, null, ticks); }
                    else if (Commands.TryParseCell(c.Get("到"), out var cell)) Effects.Start(def, null, new TargetInfo(cell, map), ticks);
                    break;
                }
                case CommandKind.Fleck:
                {
                    var def = FindFleck(c.Get("类型")); if (def == null) return;
                    // 琥珀一闪：不发粒子，光叠在这人手里那件东西被画出来的地方（Glint）；手里没东西就不闪
                    if (def.defName == "MD_Brilho_Ambar")
                    {
                        var gp = P(); if (gp == null) return;
                        Held.Recover(gp);
                        Glint.Start(gp.carryTracker?.CarriedThing);
                        break;
                    }
                    // 挂在人身上、会变成气泡的持续粒子（泪、祈祷……）：不再每隔几秒重冒（会闪），改成一个气泡一直挂到 用时 结束
                    if (c.Has("间隔") && c.Has("角色") && Performance.FleckAsBubble(c.Get("类型")) is string hold)
                    {
                        var hp = P(); if (hp == null) return;
                        float secs = c.Has("用时") ? Commands.SecondsOf(c, "用时") : 600f;
                        Performance.Bubble(hp, hold, null, secs);
                        break;
                    }
                    if (c.Has("间隔"))
                    {
                        // 持续粒子：现在冒一次，之后每隔 间隔 秒再冒，直到 用时 到（不写用时就到剧本结束）
                        var once = c.CloneWith("间隔", "");
                        Execute(once, map, stage);
                        E02.StartRepeat(once, map, stage, Float(c, "间隔", 1f), Commands.SecondsOf(c, "用时"));
                        break;
                    }
                    Vector3 pos;
                    // 挂在人头上的“心情”粒子（祈祷、心、嘘、嚎叫……）一律改成原版头顶气泡
                    if (c.Has("角色") && Performance.FleckAsBubble(c.Get("类型")) is string bt)
                    { var bp = P(); if (bp != null) Performance.Bubble(bp, bt, null); break; }
                    if (c.Has("角色"))
                    {
                        var p = P(); if (p == null) return;
                        pos = p.DrawPos + new Vector3(0, 0, 0.6f);
                    }
                    else if (Commands.TryParseFloatPair(c.Get("到"), out var fx, out var fz)) pos = new Vector3(fx + 0.5f, 0f, fz + 0.5f);
                    else if (Commands.TryParseCell(c.Get("到"), out var cell)) pos = cell.ToVector3Shifted();
                    else return;
                    int n = Mathf.Clamp(Int(c, "数量", 1), 1, 200);
                    float size = Float(c, "大小", 1f);
                    if (PropFlecks.Handles(def))
                    {
                        if (c.Has("角色")) { for (int i = 0; i < n; i++) PropFlecks.ForPawn(P(), FindFleck(c.Get("类型")), 1, size); }
                        else for (int i = 0; i < n; i++) PropFlecks.Throw(FindFleck(c.Get("类型")), pos + (n == 1 ? Vector3.zero : new Vector3(Rand.Range(-0.5f, 0.5f), 0, Rand.Range(-0.5f, 0.5f))), map, size);
                        break;
                    }
                    // 鸽子群：往 方向（北/东/南/西 或度数，0 = 北）飞，不写方向就四散
                    if (def.defName == "MD_Pomba_Voo")
                    {
                        float ang = -1f;
                        if (c.Has("方向"))
                        {
                            var d = c.Get("方向").Trim();
                            ang = d == "北" ? 0f : d == "东" ? 90f : d == "南" ? 180f : d == "西" ? 270f : Float(c, "方向", -1f);
                        }
                        Break.Doves(map, pos, def, c.Has("数量") ? n : 6, ang, new System.Random(Find.TickManager.TicksGame));
                        break;
                    }
                    // 第八批：眼里一闪绿光（眼睛高度）、脓滴（下腹往下落）、黄影子（一次撒一把小虫影，各自往随机方向慢爬）
                    if (def.defName == "MD_Olho_Verde" || def.defName == "MD_Gota_Pus" || def.defName == "MD_Sombra_Amarela")
                    {
                        Pawn who = c.Has("角色") ? P() : null;
                        Vector3 basePos = who != null ? who.DrawPos : pos;
                        if (def.defName == "MD_Olho_Verde")
                        {
                            var fd = FleckMaker.GetDataStatic(basePos + new Vector3(0f, 0f, who != null ? 0.30f : 0f), map, def, size);
                            map.flecks.CreateFleck(fd);
                        }
                        else if (def.defName == "MD_Gota_Pus")
                        {
                            for (int i = 0; i < n; i++)
                            {
                                var fd = FleckMaker.GetDataStatic(basePos + new Vector3(Rand.Range(-0.08f, 0.08f), 0f, who != null ? -0.18f : 0f), map, def, size);
                                fd.velocityAngle = 180f; fd.velocitySpeed = 0.25f;
                                map.flecks.CreateFleck(fd);
                            }
                        }
                        else
                        {
                            int k = c.Has("数量") ? n : 8;
                            const float rad = 2.2f;
                            for (int i = 0; i < k; i++)
                            {
                                var at = basePos + new Vector3(Rand.Range(-rad, rad), 0f, Rand.Range(-rad * 0.7f, rad * 0.7f));
                                var fd = FleckMaker.GetDataStatic(at, map, def, size * Rand.Range(0.85f, 1.15f));
                                fd.velocityAngle = Rand.Range(0f, 360f); fd.velocitySpeed = Rand.Range(0.18f, 0.32f);
                                fd.rotation = fd.velocityAngle; fd.rotationRate = Rand.Range(-25f, 25f);
                                map.flecks.CreateFleck(fd);
                            }
                        }
                        break;
                    }
                    for (int i = 0; i < n; i++)
                    {
                        var at = n == 1 ? pos : pos + new Vector3(Rand.Range(-0.5f, 0.5f), 0, Rand.Range(-0.5f, 0.5f));
                        if (def == FleckDefOf.MicroSparks) FleckMaker.ThrowMicroSparks(at, map);
                        else if (def == FleckDefOf.Smoke) FleckMaker.ThrowSmoke(at, map, size);
                        else if (def == FleckDefOf.FireGlow) FleckMaker.ThrowFireGlow(at, map, size);
                        else if (def == FleckDefOf.DustPuff) FleckMaker.ThrowDustPuff(at, map, size);
                        else if (def == FleckDefOf.SleepZ || def == FleckDefOf.Heart || def == FleckDefOf.HealingCross) FleckMaker.ThrowMetaIcon(at.ToIntVec3(), map, def, 0.42f);
                        else FleckMaker.Static(at, map, def, size);
                    }
                    break;
                }
                case CommandKind.Shake:
                {
                    float mag = Float(c, "强度", 0.5f);
                    float secs = Commands.SecondsOf(c, "用时");
                    if (secs > 0f) Find.CameraDriver.shaker.DoShake(mag, Mathf.RoundToInt(secs * 60f));
                    else Find.CameraDriver.shaker.DoShake(mag);
                    break;
                }
                case CommandKind.Attack:
                {
                    var a = P(); var b = P("目标");
                    if (a == null || b == null) return;
                    a.rotationTracker.FaceCell(b.Position);
                    var st = stage.GetState(a);
                    st.ClearFacing(); st.faceTarget = b;
                    a.Drawer.Notify_MeleeAttackOn(b);
                    Performance.StartAnim(a, st, "扑", 0f, Rot4.Invalid);
                    var snd = DefDatabase<SoundDef>.GetNamedSilentFail(c.Has("伤害类型") ? "Pawn_Melee_Knife_HitPawn" : "Pawn_Melee_Punch_HitPawn")
                              ?? DefDatabase<SoundDef>.GetNamedSilentFail("Pawn_Melee_Punch_HitPawn");
                    // 打中：被打的人后仰一下；写了伤害才真的受伤
                    if (!Commands.IsNoPublic(c.Get("命中")))
                    {
                        snd?.PlayOneShot(new TargetInfo(b.Position, map));
                        Performance.StartAnim(b, stage.GetState(b), "后仰", 0f, Rot4.Invalid);
                        if (c.Has("伤害类型")) ApplyDamage(b, FindDamage(c.Get("伤害类型")), Float(c, "数值", 6f), c.Get("部位"), Commands.IsYesPublic(c.Get("致死")), a);
                    }
                    else DefDatabase<SoundDef>.GetNamedSilentFail("Pawn_Melee_Punch_Miss")?.PlayOneShot(new TargetInfo(b.Position, map));
                    break;
                }
                case CommandKind.Heal:
                {
                    // 伤口全好（不出血、不疼）；断掉的部位留着，变成长好的旧伤
                    var p = P(); if (p == null || p.Dead) return;
                    foreach (var h in p.health.hediffSet.hediffs.ToList())
                    {
                        if (h is Hediff_Injury) p.health.RemoveHediff(h);
                        else if (h is Hediff_MissingPart mp) mp.IsFresh = false;
                    }
                    p.Drawer.renderer.SetAllGraphicsDirty();
                    break;
                }
                case CommandKind.Shoot:
                {
                    // 真的开一枪：原版的举枪瞄准、枪口火光、枪声、子弹飞出去
                    var p = P(); if (p == null) return;
                    var verb = p.equipment?.PrimaryEq?.PrimaryVerb;
                    if (verb == null || verb.IsMeleeAttack) { Log.Warning($"[导演] {p.LabelShort} 手里没有能开火的枪（先 <持械 武器=\"MD_Mosquete\"/>）。"); return; }
                    LocalTargetInfo targ;
                    if (c.Has("目标")) { var b = P("目标"); if (b == null) return; targ = b; }
                    else if (Commands.TryParseCell(c.Get("对准"), out var tc)) targ = tc;
                    else return;
                    var st = stage.GetState(p);
                    st.ClearFacing();
                    p.rotationTracker.FaceCell(targ.Cell);
                    st.faceDir = p.Rotation;
                    st.showWeapon = true;
                    p.pather?.StopDead();
                    if (!verb.TryStartCastOn(targ, false, false, true, false))
                    { Log.Warning($"[导演] {p.LabelShort} 打不到 {targ.Cell}（太远或挡住了）。"); return; }
                    if (p.stances?.curStance is Stance_Warmup w)
                        w.ticksLeft = Mathf.Max(1, Mathf.RoundToInt(Float(c, "瞄准", 1f) * 60f));
                    break;
                }
                case CommandKind.Damage:
                {
                    var p = P(); if (p == null) return;
                    ApplyDamage(p, FindDamage(c.Get("类型")), Float(c, "数值", 10f), c.Get("部位"), Commands.IsYesPublic(c.Get("致死")), c.Has("来自") ? P("来自") : null);
                    break;
                }
                case CommandKind.Kill:
                {
                    var p = P(); if (p == null) return;
                    if (IsChoke(c.Get("类型"))) { Stake.bound.Remove(p); p.Kill(null); break; }   // 绞死、窒息：不出血
                    var def = FindDamage(c.Get("类型")) ?? DamageDefOf.Cut;
                    ApplyDamage(p, def, 999f, c.Get("部位") ?? "Heart", true, null);
                    break;
                }
                case CommandKind.Arm:
                {
                    var p = P(); if (p == null || p.equipment == null) return;
                    var st = stage.GetState(p);
                    if (c.Has("武器"))
                    {
                        p.equipment.DestroyAllEquipment();
                        if (!Commands.IsNoPublic(c.Get("武器")) && MakeItem(c.Get("武器"), c.Get("材料"), 1) is ThingWithComps w && w.TryGetComp<CompEquippable>() != null)
                            p.equipment.AddEquipment(w);
                    }
                    st.showWeapon = !Commands.IsNoPublic(c.Get("显示")) && p.equipment.Primary != null;
                    p.Drawer.renderer.SetAllGraphicsDirty();
                    break;
                }
                case CommandKind.Apparel:
                {
                    var p = P(); if (p == null || p.apparel == null) return;
                    foreach (var name in (c.Get("脱") ?? "").Split('|', ';', '；'))
                    {
                        var n = name.Trim(); if (n.Length == 0) continue;
                        foreach (var ap in p.apparel.WornApparel.Where(x => n == "全部" || string.Equals(x.def.defName, n, StringComparison.OrdinalIgnoreCase)).ToList())
                        { p.apparel.Remove(ap); ap.Destroy(); }
                    }
                    ActorFactory.dressed.Add(p);
                    var wearDef = c.Has("穿") ? ActorFactory.PickDef(c.Get("穿")) : null;
                    // 没写颜色、身上已经穿着同一件（演员卡上就有）：保留卡上的那件，不换成默认色
                    if (wearDef != null && !c.Has("颜色") && !c.Has("材料") && p.apparel.WornApparel.Any(x => x.def == wearDef)) wearDef = null;
                    if (wearDef != null && ActorFactory.MakeSteady(wearDef, wearDef.MadeFromStuff ? (FindStuff(c.Get("材料")) ?? GenStuff.DefaultStuffFor(wearDef)) : null, GenText.StableStringHash(p.LabelShort)) is Apparel wear)
                    {
                        if (c.Has("颜色") && ActorFactory.TryColor(c.Get("颜色"), out var col)) wear.SetColor(col, false);
                        foreach (var old in p.apparel.WornApparel.Where(x => !ApparelUtility.CanWearTogether(x.def, wear.def, p.RaceProps.body)).ToList())
                        { p.apparel.Remove(old); old.Destroy(); }
                        p.apparel.Wear(wear, false, true);
                    }
                    p.Drawer.renderer.SetAllGraphicsDirty();
                    PortraitsCache.SetDirty(p);
                    break;
                }
                case CommandKind.Door:
                {
                    if (!Commands.TryParseCell(c.Get("到"), out var cell)) return;
                    if (!(cell.GetEdifice(map) is Building_Door door)) return;
                    bool open = c.Get("状态")?.Trim() == "开";
                    WayClear.SetHeldOpen(door, open);
                    break;
                }
                case CommandKind.Light:
                {
                    if (!Commands.TryParseCell(c.Get("到"), out var cell)) return;
                    if (c.Has("亮度"))
                    {
                        float b = Float(c, "亮度", 1f);
                        foreach (var t in cell.GetThingList(map).ToList()) E02.SetBrightness(t, b, Commands.SecondsOf(c, "渐变"));
                        break;
                    }
                    bool on = c.Get("状态")?.Trim() == "开";
                    foreach (var t in cell.GetThingList(map).ToList())
                    {
                        if (t is Building_Fogueira f) { f.SetBrightness(on ? 1f : 0f, Commands.SecondsOf(c, "渐变")); continue; }
                        if (t is Building_Candelabro cd) { cd.SetLit(on); continue; }
                        var flick = t.TryGetComp<CompFlickable>();
                        if (flick != null) { flick.SwitchIsOn = on; continue; }
                        var fuel = t.TryGetComp<CompRefuelable>();
                        if (fuel != null && !on) fuel.ConsumeFuel(fuel.Fuel);
                        else if (fuel != null && on) fuel.Refuel(fuel.Props.fuelCapacity);
                        var glow = t.TryGetComp<CompGlower>();
                        if (glow != null)
                        {
                            map.glowGrid.DeRegisterGlower(glow);
                            if (on) map.glowGrid.RegisterGlower(glow);
                        }
                    }
                    break;
                }
                case CommandKind.Drag:
                {
                    var p = P(); if (p == null) return;
                    var corpse = FindCorpse(map, c.Get("尸体"));
                    if (corpse == null) return;
                    Drag.Start(p, corpse);
                    break;
                }
                case CommandKind.Release:
                {
                    var p = P(); if (p == null) return;
                    Drag.Stop(p);
                    break;
                }
                case CommandKind.Wall:
                    BuildWalls(c, map);
                    break;
                case CommandKind.PropState:
                {
                    if (!Commands.TryParseCell(c.Get("到"), out var cell) || !cell.InBounds(map)) return;
                    // 先找画面上正好摆在这格的（新放的优先），再找占着这格的：免得把大件（大鸟）当成格子里的小道具
                    var prop = map.listerThings.AllThings.OfType<Building_MDProp>().Where(b => b.DrawPos.ToIntVec3() == cell).OrderByDescending(b => b.thingIDNumber).FirstOrDefault()
                        ?? cell.GetThingList(map).OfType<Building_MDProp>().FirstOrDefault() ?? Ride.FindProp(map, cell);
                    if (prop == null) { Log.Warning($"[导演] {c.Get("到")} 没有多层道具。"); return; }
                    if (Commands.IsYesPublic(c.Get("复位") ?? "否")) prop.ResetPose();
                    if (c.Has("状态")) prop.SetState(c.Get("状态"), Commands.SecondsOf(c, "用时"), c.Get("缓动"));
                    if (c.Has("自转")) prop.SpinBy(Float(c, "自转", 0f), Commands.SecondsOf(c, "用时"), c.Get("缓动"));
                    if (c.Has("扇翅") && Commands.TryParseFloatPair(c.Get("扇翅"), out var fa, out var fp)) prop.Flap(fa, fp);
                    if (c.Has("抖") && Commands.TryParseFloatPair(c.Get("抖"), out var sha, out var shn)) prop.Shake(sha, Mathf.RoundToInt(shn));
                    if (c.Has("倾斜")) { if (c.Has("用时")) prop.TiltTo(Float(c, "倾斜", 0f), Commands.SecondsOf(c, "用时")); else prop.SetTilt(Float(c, "倾斜", 0f)); }
                    if (c.Has("层"))
                    {
                        Vector3? off = null;
                        if (c.Has("偏移") && Commands.TryParseFloatPair(c.Get("偏移"), out var ox, out var oz)) off = new Vector3(ox, 0, oz);
                        foreach (var ln in c.Get("层").Split('|', ';', '；'))
                        {
                            prop.SetLayer(ln.Trim(), c.Has("角度") ? Float(c, "角度", 0f) : (float?)null, off, c.Has("透明") ? Float(c, "透明", 1f) : (float?)null, c.Has("缩放") ? Float(c, "缩放", 1f) : (float?)null, Commands.SecondsOf(c, "用时"), c.Get("缓动"));
                            if (c.Has("颜色") && ActorFactory.TryColor(c.Get("颜色"), out var lc)) prop.SetLayerColor(ln.Trim(), lc);
                        }
                    }
                    else if (c.Has("缩放") || c.Has("透明"))
                        prop.Tween(c.Has("缩放") ? Float(c, "缩放", 1f) : (float?)null, c.Has("透明") ? Float(c, "透明", 1f) : (float?)null, Commands.SecondsOf(c, "用时"), c.Get("缓动"));
                    if (c.Has("摆动")) prop.Swing(Float(c, "摆动", 0f), c.Get("持续")?.Trim() == "是");
                    if (c.Has("高度")) prop.Lift(Float(c, "高度", 0f), Commands.SecondsOf(c, "用时"), c.Get("缓动"));
                    break;
                }
                case CommandKind.MoveProp:
                {
                    if (!Commands.TryParseCell(c.Get("到"), out var cell)) return;
                    var prop = Ride.FindProp(map, cell);
                    if (prop == null) { Log.Warning($"[导演] {c.Get("到")} 没有多层道具，移动道具不起作用。"); return; }
                    if (c.Has("跟随"))
                    {
                        var who = c.Get("跟随") == "无" ? null : P("跟随");
                        prop.Bear(who, c.Get("方式") ?? "钩");
                        if (who == null && !c.Has("去")) break;
                    }
                    if (c.Has("朝向") && Commands.TryDirection(c.Get("朝向"), out var r)) prop.SetFacing(r);
                    if (c.Has("摇晃")) prop.SetRock(Float(c, "摇晃", 0f));
                    if (c.Has("去") && Point(c.Get("去"), out var to))
                    {
                        if (Commands.IsYesPublic(c.Get("瞬移"))) { prop.Teleport(to); break; }
                        var pts = new List<Vector2>();
                        foreach (var part in Split(c.Get("经过"))) if (Point(part, out var w)) pts.Add(w);
                        pts.Add(to);
                        string ez = c.Get("缓动") ?? "两头";
                        int ease = ez.Contains("否") || ez.Contains("匀") ? 0 : ez.Contains("起") ? 1 : ez.Contains("停") ? 2 : 3;
                        prop.MoveAlongPoints(pts, Float(c, "速度", 0f), Commands.SecondsOf(c, "用时"), ease, Commands.IsYesPublic(c.Get("转向")));
                    }
                    break;
                }
                case CommandKind.Board:
                {
                    if (!Commands.TryParseCell(c.Get("到"), out var cell)) return;
                    var prop = Ride.FindProp(map, cell);
                    if (prop == null) { Log.Warning($"[导演] {c.Get("到")} 没有多层道具，上道具不起作用。"); return; }
                    if (c.Has("道具"))
                    {
                        // 道具放到道具上：桨挂在船舷
                        var small = Commands.TryParseCell(c.Get("道具"), out var sc) ? Ride.FindProp(map, sc) : null;
                        if (small == null || small == prop) { Log.Warning($"[导演] {c.Get("道具")} 没有另一件多层道具。"); return; }
                        var sl = Split(c.Get("座位")).ToList();
                        small.MountOn(prop, sl.Count > 0 && Commands.TryParseFloatPair(sl[0], out var mx, out var mz) ? new Vector2(mx, mz) : Vector2.zero);
                        break;
                    }
                    var p = P(); if (p == null) return;
                    var list = Split(c.Get("座位")).ToList();
                    Vector2 seat = Vector2.zero;
                    if (list.Count > 0 && Commands.TryParseFloatPair(list[Math.Min(Math.Max(c.index, 0), list.Count - 1)], out var sx, out var sz)) seat = new Vector2(sx, sz);
                    Rot4 face = c.Has("面向") && Commands.TryDirection(c.Get("面向"), out var fr) ? fr : Rot4.Invalid;
                    float bsec = Commands.SecondsOf(c, "用时");
                    if (bsec <= 0f && c.Has("速度") && Ride.PropOf(p) == prop) bsec = Ride.SeatWalkSeconds(p, seat, Float(c, "速度", 1.8f));
                    Ride.Attach(p, prop, seat, face, bsec);
                    break;
                }
                case CommandKind.Alight:
                {
                    var p = P(); if (p == null) return;
                    Ride.Detach(p, Commands.TryParseCell(c.Get("到"), out var to) ? to : (IntVec3?)null);
                    break;
                }
                case CommandKind.Animals:
                {
                    // 区域里的动物：睡觉（趴下睡、不走动）/ 站着（拴在原地）/ 放开（恢复自由）
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var arect)) return;
                    var st = c.Get("状态");
                    foreach (var a in map.mapPawns.AllPawnsSpawned.ToList())
                    {
                        if (a.RaceProps.Humanlike || a.Dead || !arect.Contains(a.Position)) continue;
                        if (st == "放开") stage?.Untether(a);
                        else stage?.Tether(a, st == "睡觉");
                    }
                    break;
                }
                case CommandKind.Orbit:
                {
                    var p = P(); if (p == null) return;
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) { Ride.StopOrbit(p); return; }
                    bool ccw = c.Get("方向") == "逆" || c.Get("方向") == "逆时针";
                    if (Commands.TryParseFloatPair(c.Get("目标"), out var ox, out var oz))
                    {
                        Ride.OrbitPoint(p, new Vector3(ox + 0.5f, 0f, oz + 0.5f), Float(c, "半径", 3f), Float(c, "周期", 4f), ccw);
                        // 绕的是水车/磨这类会转的道具：拉杆跟着这头牲口转
                        var oc0 = new IntVec3(Mathf.FloorToInt(ox), 0, Mathf.FloorToInt(oz));
                        if (oc0.InBounds(map))
                            foreach (var th in oc0.GetThingList(map).OfType<Building_MDProp>().ToList())
                                if (th.HasSpinLayer) th.driver = p;
                        break;
                    }
                    if (Commands.FindPawn(c.Get("目标"), map, out _) == null && Commands.TryParseCell(c.Get("目标"), out var oc)) { Ride.OrbitPoint(p, oc.ToVector3Shifted(), Float(c, "半径", 3f), Float(c, "周期", 4f), ccw); break; }
                    var t = P("目标"); if (t == null) return;
                    Ride.Orbit(p, t, Float(c, "半径", 3f), Float(c, "周期", 4f), ccw);
                    break;
                }
                case CommandKind.Throw: case CommandKind.Prints: case CommandKind.Dance: case CommandKind.Bind: case CommandKind.Procession:
                    E02Commands.Execute(c, map, stage);
                    break;
                case CommandKind.Xray:
                    E03Commands.Execute(c, map, stage);
                    break;
                case CommandKind.Break:
                {
                    if (!Commands.TryParseCell(c.Get("到"), out var bc)) return;
                    Break.Execute(map, bc, c.Get("出"), Int(c, "数量", 10), c.Get("组"), Int(c, "种子", Find.TickManager.TicksGame));
                    break;
                }
                case CommandKind.Fly:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _); if (p == null) return;
                    if (c.Get("状态") == "落地") { Birds.Land(p); break; }
                    if (!Birds.TakeOff(p)) Log.Warning($"[导演] {p.LabelShort} 不会飞（只有原版会飞的鸟能飞）。");
                    if (c.Has("去") && Point(c.Get("去"), out var fto))
                    {
                        var pts = new List<Vector3>();
                        foreach (var part in Split(c.Get("经过"))) if (Point(part, out var w)) pts.Add(new Vector3(w.x + 0.5f, 0f, w.y + 0.5f));
                        pts.Add(new Vector3(fto.x + 0.5f, 0f, fto.y + 0.5f));
                        float secs = Commands.SecondsOf(c, "用时");
                        if (secs <= 0f)
                        {
                            float len = 0f; var prev = p.DrawPos; foreach (var q in pts) { len += (q - prev).magnitude; prev = q; }
                            secs = len / Mathf.Max(0.5f, Float(c, "速度", 4f));
                        }
                        // 写了 用时/速度：以镜头剧本里那一刻的位置为起点；在群演组里每只鸟各自错开一点
                        if (c.index > 0) for (int k = 0; k < pts.Count; k++) pts[k] += new Vector3(((c.index * 37) % 7 - 3) * 0.35f, 0f, ((c.index * 53) % 5 - 2) * 0.35f);
                        Ride.Glide(p, pts, secs, Commands.IsYesPublic(c.Get("消失") ?? "否"));
                    }
                    break;
                }
                case CommandKind.Sprinkle:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _); if (p == null) return;
                    float secs = Commands.SecondsOf(c, "用时"); if (secs <= 0f) secs = 5f;
                    Sprinkle.Start(p, secs, Float(c, "间隔", 0.6f), !Commands.IsNoPublic(c.Get("痕迹") ?? "是"));
                    break;
                }
                case CommandKind.Blast:
                {
                    CellRect br;
                    if (c.Has("区域")) { if (!SetDressing.TryParseRect(c.Get("区域"), out br)) return; }
                    else if (Commands.TryParseCell(c.Get("到"), out var bc)) br = CellRect.SingleCell(bc); else return;
                    Blasts.Start(map, br, Int(c, "次数", 1), Float(c, "间隔", 0.5f), Float(c, "大小", 1.5f), Commands.IsYesPublic(c.Get("只烟") ?? "否") ? 0f : Float(c, "震", 0.05f), Int(c, "种子", 4600), Commands.IsYesPublic(c.Get("只烟") ?? "否"));
                    break;
                }
                case CommandKind.CarryPawn:
                {
                    var p = P(); if (p == null) return;
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) CarryPawn.Put(p, Commands.TryParseCell(c.Get("到"), out var pc) ? pc : (IntVec3?)null);
                    else CarryPawn.Pick(p, P("人"));
                    break;
                }
                case CommandKind.Eyes:
                {
                    var p = P(); if (p == null) return;
                    string eye = c.Get("状态");
                    if (eye == "闭" || eye == "睁") { Eyes.SetLid(p, eye == "闭", c.Has("用时") ? Commands.SecondsOf(c, "用时") : 0.25f); break; }
                    if (eye == "流泪") { Eyes.Weep(p, Int(c, "数量", 2)); break; }
                    Eyes.Set(p, c.Get("状态") != "正常", Eyes.StrengthOf(c.Get("强度")), Float(c, "用时", 0f));
                    break;
                }
                case CommandKind.Faint:
                {
                    var p = P(); if (p == null) return;
                    if (c.Get("状态") == "起") Faint.Up(p); else Faint.Down(p);
                    break;
                }
                case CommandKind.Planks:
                {
                    var q = P(); if (q == null) return;
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) { Planks.Stop(q); return; }
                    var who = c.Get("脚夫");
                    var porters = Crowd.IsGroupRef(who) ? Crowd.Members(map, Crowd.GroupName(who)).ToList()
                                : Split(who).Select(n => Commands.FindPawn(n, map, out _)).Where(x => x != null).ToList();
                    Commands.TryDirection(c.Get("方向"), out var dr);
                    Planks.Start(map, q, porters, DefDatabase<ThingDef>.GetNamedSilentFail(c.Get("道具") ?? "MD_Tabua"), Int(c, "块数", 3), dr);
                    break;
                }
                case CommandKind.CarryChain:
                {
                    var g = Crowd.GroupName(Crowd.IsGroupRef(c.Get("组")) ? c.Get("组") : "组:" + c.Get("组"));
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) { CarryChain.Stop(g); return; }
                    if (!SetDressing.TryParseRect(c.Get("起"), out var fr) || !SetDressing.TryParseRect(c.Get("止"), out var tr)) return;
                    Commands.TryGait(c.Get("步态") ?? "正常", out var gu);
                    CarryChain.Start(map, stage, g, fr, tr, Float(c, "车", 0.3f), c.Get("筐"), c.Get("空筐"), c.Get("车型"), gu, Int(c, "种子", 4700), c.Get("开始") == "空");
                    break;
                }
                case CommandKind.KneelWave:
                {
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var kr)) return;
                    KneelWave.Start(map, kr, c.Get("触发"), Float(c, "半径", 3f), Mathf.Clamp01(Float(c, "比例", 1f)));
                    break;
                }
                case CommandKind.Hug:
                {
                    if (c.Has("对象"))
                    {
                        var hp = Commands.FindPawn(c.Get("角色"), map, out _); var hprop = Commands.TryParseCell(c.Get("对象"), out var hc) ? Ride.FindProp(map, hc) : null;
                        Commands.TryParseFloatPair(c.Get("座位"), out var hx, out var hz);
                        Clasp.Set(hp, hprop, new Vector2(hx, hz), Commands.SecondsOf(c, "用时"));
                        if (stage != null) stage.AnyPerformance = true;
                        break;
                    }
                    var a = Commands.FindPawn(c.Get("角色"), map, out _); var b = Commands.FindPawn(c.Get("目标"), map, out _);
                    if (a == null || b == null || stage == null) return;
                    Performance.Hug(a, stage.GetState(a), b, Stage.IsActor(b) || stage.TryGetState(b, out _) ? stage.GetState(b) : null, Commands.SecondsOf(c, "用时"), c.Get("方式") == "侧搂");
                    stage.AnyPerformance = true;
                    break;
                }
                case CommandKind.HandHold:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _); if (p == null) return;
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) { Ride.Detach(p, Commands.TryParseCell(c.Get("到"), out var hc) ? hc : (IntVec3?)null); break; }
                    var lead = Commands.FindPawn(c.Get("目标"), map, out _); if (lead == null) return;
                    Ride.HoldHand(p, lead, c.Get("手") != "左");
                    break;
                }
                case CommandKind.LiftChild:
                {
                    // 角色 = 举的人（巴尔塔萨），目标 = 孩子
                    var lifter = Commands.FindPawn(c.Get("角色"), map, out _);
                    var child = Commands.FindPawn(c.Get("目标"), map, out _);
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) { if (child != null) Ride.Detach(child, Commands.TryParseCell(c.Get("到"), out var lc) ? lc : (IntVec3?)null); break; }
                    if (lifter == null || child == null) return;
                    Ride.LiftUp(child, lifter, c.Get("用") == "抱");
                    break;
                }
                case CommandKind.WillFly:
                {
                    if (c.Get("状态") == "瓶") { var holder = Commands.FindPawn(c.Get("到"), map, out _); Will.SetBottle(holder, Int(c, "瓶", 0)); break; }
                    if (c.Get("状态") == "离体") { Will.Loosen(P("从"), Float(c, "高度", 0.35f), c.Has("用时") ? Commands.SecondsOf(c, "用时") : 1.5f); break; }
                    if (c.Get("状态") == "缩回") { Will.Loosen(P("从"), 0f, c.Has("用时") ? Commands.SecondsOf(c, "用时") : 0.6f); break; }
                    if (c.Get("状态") == "显形") { if (Commands.TryParseCell(c.Get("到"), out var jc)) Will.JarAt(jc.ToVector3Shifted(), Int(c, "瓶", 3), Float(c, "透明", 1f), Commands.SecondsOf(c, "用时")); break; }
                    if (c.Get("状态") == "倒")
                    {
                        var ball = Commands.TryParseCell(c.Get("到"), out var pc0) ? Ride.FindProp(map, pc0) : null;
                        Commands.TryParseFloatPair(c.Get("座位"), out var bx, out var bz);
                        Will.PourInto(P("从"), ball, new Vector2(bx, bz), Int(c, "数量", 12), c.Has("用时") ? Commands.SecondsOf(c, "用时") : 2f);
                        break;
                    }
                    var from = Commands.FindPawn(c.Get("从"), map, out _); if (from == null) return;
                    float secs = c.Has("用时") ? Commands.SecondsOf(c, "用时") : 1.5f;
                    var toP = Commands.FindPawn(c.Get("到"), map, out _);
                    if (toP != null) { Will.Fly(from, toP, null, secs); break; }
                    if (Commands.TryParseFloatPair(c.Get("到"), out var tx, out var tz)) Will.Fly(from, null, new Vector3(tx + 0.5f, 0f, tz + 0.5f), secs);
                    break;
                }
                case CommandKind.Chain:
                    Chain.Set(map, c.Get("角色"), c.Get("状态"));
                    if (stage != null) stage.AnyPerformance = true;
                    break;
                case CommandKind.Pole:
                {
                    var pp = Commands.TryParseCell(c.Get("到"), out var pc) ? Ride.FindProp(map, pc) : null;
                    if (pp == null) { Log.Warning($"[导演] {c.Get("到")} 没有多层道具，抬杠不起作用。"); return; }
                    Pole.Set(pp, c.Get("状态") ?? "抬", Commands.SecondsOf(c, "用时"));
                    if (stage != null) stage.AnyPerformance = true;
                    break;
                }
                case CommandKind.Rope:
                {
                    var rp = Commands.TryParseCell(c.Get("到"), out var rc) ? Ride.FindProp(map, rc) : null;
                    if (rp == null) { Log.Warning($"[导演] {c.Get("到")} 没有大鸟，拉绳不起作用。"); return; }
                    var who = Split(c.Get("角色")?.Replace('|', ';')).Select(n => Commands.FindPawn(n, map, out _)).Where(x => x != null).ToList();
                    Rope.Set(rp, who, c.Get("阶段") ?? "准备", Commands.SecondsOf(c, "用时"), Float(c, "抖", 0f));
                    if (stage != null) stage.AnyPerformance = true;
                    break;
                }
                case CommandKind.Sky:
                    if (c.Has("状态") || !c.Has("贴近")) Sky.Set(c.Get("状态") != "关");
                    if (c.Has("贴近")) Sky.Near(Float(c, "贴近", 1f), Commands.SecondsOf(c, "用时"), c.Get("缓动"));
                    break;
                case CommandKind.Gust:
                    if (Commands.TryParseCell(c.Get("到"), out var gc)) Gust.Blow(map, gc, Float(c, "半径", 9f), Float(c, "推", 1.5f), c.Has("用时") ? Commands.SecondsOf(c, "用时") : 2f);
                    break;
                case CommandKind.Cloud:
                {
                    float? Opt(string k) => c.Has(k) ? Float(c, k, 0f) : (float?)null;
                    Sky.Cloud(c.Get("层"), Opt("密度"), Opt("大小"), c.Has("风") && Commands.TryParseFloatPair(c.Get("风"), out var cwx, out var cwz) ? new Vector2(cwx, cwz) : (Vector2?)null, Opt("白"), Commands.SecondsOf(c, "用时"));
                    break;
                }
                case CommandKind.Wind:
                {
                    var w = c.Get("强度")?.Trim();
                    if (w == "原样") Wind.Clear(); else { var f = Wind.Parse(w); if (f.HasValue) Wind.Set(f.Value, Commands.SecondsOf(c, "渐变")); }
                    break;
                }
                case CommandKind.Panic:
                    if (Commands.TryParseCell(c.Get("触发"), out var trc))
                        Panic.Start(map, trc, Split(c.Get("角色")).SelectMany(g => Crowd.IsGroupRef(g) ? (IEnumerable<Pawn>)Crowd.Members(map, Crowd.GroupName(g)) : new[] { Commands.FindPawn(g, map, out _) }).Where(x => x != null).Distinct().ToList(),
                            Float(c, "半径", 7f), Float(c, "跑", 0.34f), Float(c, "跪", 0.33f), Float(c, "扔", 0.08f), Float(c, "气泡", 0f),
                            c.Has("气泡到") ? Find.TickManager.TicksGame + Mathf.RoundToInt(Float(c, "气泡到", 0f) * 60f) - c.tick : int.MaxValue, Commands.IsYesPublic(c.Get("只气泡")));
                    break;
                case CommandKind.CoverTwo:
                    SkirtCover.Set(P(), P("同"), Commands.SecondsOf(c, "用时"), Float(c, "湿", 0f));
                    break;
                case CommandKind.BeatFire:
                {
                    var p = P(); if (p != null && Commands.TryParseCell(c.Get("到"), out var fcell)) PropFire.Beat(p, fcell, Commands.SecondsOf(c, "用时"));
                    break;
                }
                case CommandKind.Burn:
                {
                    if (c.Has("道具"))
                    {
                        var bp = Commands.TryParseCell(c.Get("道具"), out var bcell) ? Ride.FindProp(map, bcell) : null;
                        Commands.TryParseFloatPair(c.Get("座位"), out var fx, out var fz);
                        PropFire.Set(bp, new Vector2(fx, fz), c.Get("状态") == "灭" ? 0f : Float(c, "大小", 1f), Commands.SecondsOf(c, "用时"));
                        break;
                    }
                    if (c.Has("到"))
                    {
                        if (Commands.TryParseCell(c.Get("到"), out var gcell)) PropFire.Set(map, gcell, c.Get("状态") == "灭" ? 0f : Float(c, "大小", 1f), Commands.SecondsOf(c, "用时"), c.Has("点火人") ? Commands.FindPawn(c.Get("点火人"), map, out _) : null);
                        break;
                    }
                    var p = Commands.FindPawn(c.Get("角色"), map, out _); if (p == null) return;
                    if (c.Get("状态") == "灭") { Burning.Extinguish(p); break; }
                    if (!Burning.Ignite(p, Float(c, "大小", 1f), !Commands.IsNoPublic(c.Get("不死") ?? "是")))
                        Log.Warning($"[导演] {p.LabelShort} 点不着（原版判定不能着火）。");
                    break;
                }
                case CommandKind.Label:
                    foreach (var n in Split(c.Get("角色")?.Replace('|', ';'))) { var lp = Commands.FindPawn(n, map, out _); if (lp != null) stage.GetState(lp).hideLabel = c.Get("状态") == "隐藏"; }
                    break;
                case CommandKind.Rename:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _); if (p == null) return;
                    Rename.Apply(p, c.Get("名").Trim(), Commands.IsYesPublic(c.Get("保留") ?? "否"));
                    break;
                }
                case CommandKind.Tail:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _); if (p == null) return;
                    if (Commands.IsYesPublic(c.Get("停") ?? "否")) { Tail.Stop(p); break; }
                    var lead = Commands.FindPawn(c.Get("目标"), map, out _); if (lead == null) return;
                    int d = int.TryParse(c.Get("距离") ?? "2", out var dd) ? dd : 2;
                    Tail.Start(p, lead, d);
                    break;
                }
                case CommandKind.Idle:
                {
                    CellRect? r = null;
                    if (c.Has("区域") && SetDressing.TryParseRect(c.Get("区域"), out var ir)) r = ir.ClipInsideMap(map);
                    Extras.SetMode(map, c.Get("状态"), r);
                    break;
                }
                case CommandKind.Scatter:
                {
                    // 蒙太奇跳切：区域里所有“闲人”（本剧本没点名的人）一下子换到区域里别的空位、换个朝向
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var srect)) return;
                    srect = srect.ClipInsideMap(map);
                    var rnd = new System.Random(c.Has("种子") ? (int)Float(c, "种子", 0) : Find.TickManager.TicksGame);
                    var people = map.mapPawns.AllPawnsSpawned.Where(x => x.RaceProps.Humanlike && !x.Dead && srect.Contains(x.Position) && Extras.IsExtra(x)).ToList();
                    var taken = new HashSet<IntVec3>(map.mapPawns.AllPawnsSpawned.Where(x => !people.Contains(x)).Select(x => x.Position));
                    var cells = srect.Cells.Where(x => x.Standable(map) && !taken.Contains(x)).OrderBy(_ => rnd.Next()).ToList();
                    bool stand = c.Get("动") != "走";
                    // 保留：只留下这么多比例的人，其余的“走了”（藏起来，停拍后放回）
                    people = people.OrderBy(_ => rnd.Next()).ToList();
                    if (c.Has("保留"))
                    {
                        int keep = Mathf.RoundToInt(people.Count * Mathf.Clamp01(Float(c, "保留", 1f)));
                        foreach (var gone in people.Skip(keep).ToList()) Extras.Hide(gone);
                        people = people.Take(keep).ToList();
                    }
                    int k = 0;
                    foreach (var p in people)
                    {
                        // 离原位至少 3 格，跳得明显
                        int pick = -1;
                        for (int i = k; i < cells.Count; i++) if (cells[i].DistanceTo(p.Position) >= 3f) { pick = i; break; }
                        if (pick < 0) break;
                        var to = cells[pick]; cells.RemoveAt(pick);
                        p.jobs?.StopAll();
                        p.pather?.StopDead();
                        p.Position = to;
                        p.Notify_Teleported(true, true);
                        p.Rotation = new Rot4(rnd.Next(4));
                        Extras.Rehome(p, to, stand);
                    }
                    break;
                }
                case CommandKind.Rot:
                {
                    // 区域里的尸体一下子变成 新鲜 / 腐烂 / 白骨
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var rrect)) return;
                    var st = c.Get("阶段");
                    foreach (var corpse in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>().ToList())
                    {
                        if (!rrect.Contains(corpse.Position)) continue;
                        var rot = corpse.GetComp<CompRottable>(); if (rot == null) continue;
                        var pr = rot.PropsRot;
                        rot.RotProgress = st == "白骨" ? pr.TicksToDessicated + 60 : st == "腐烂" ? pr.TicksToRotStart + 60 : 0;
                        corpse.DirtyMapMesh(map);
                    }
                    break;
                }
                case CommandKind.Snow:
                {
                    // 一下子铺上积雪（换季跳到冬天时用）；深度 0–1，0 = 化掉
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var rect)) return;
                    float depth = Mathf.Clamp01(Float(c, "深度", 0.6f));
                    foreach (var cell in rect.ClipInsideMap(map).Cells) map.snowGrid.SetDepth(cell, depth);
                    break;
                }
                case CommandKind.Mount:
                {
                    var p = P(); if (p == null) return;
                    Pawn horse;
                    if (Crowd.IsGroupRef(c.Get("坐骑")))
                    {
                        var herd = Crowd.Members(map, Crowd.GroupName(c.Get("坐骑")));
                        horse = herd.Count > 0 ? herd[Math.Min(Math.Max(c.index, 0), herd.Count - 1)] : null;
                    }
                    else horse = P("坐骑");
                    Ride.MountOn(p, horse, Float(c, "用时", 0f));
                    break;
                }
                case CommandKind.Raise:
                {
                    var p = P(); if (p == null) return;
                    Ride.Raise(p, Float(c, "高度", 0.7f), c.Has("高跷") ? Commands.IsYesPublic(c.Get("高跷")) : c.kind == CommandKind.Raise && c.tag == "高跷");
                    break;
                }
                case CommandKind.Pyre:
                {
                    if (!Commands.TryParseCell(c.Get("到"), out var cell)) return;
                    var pyre = FindPyre(map, cell); if (pyre == null) return;
                    string st = c.Has("阶段") && Building_Pyre.stageAlias.TryGetValue(c.Get("阶段").Trim().ToLowerInvariant(), out var s1) ? s1 : (c.Has("阶段") && Building_Pyre.stageAlias.TryGetValue(c.Get("阶段").Trim(), out var s2) ? s2 : null);
                    bool? burnt = c.Has("柱") ? c.Get("柱").Contains("黑") || c.Get("柱").Contains("烧") : (bool?)null;
                    pyre.Set(st, burnt);
                    if (st == "Cinzas") Stake.BurnCorpses(pyre);
                    break;
                }
            }
        }

        public static void ApplyDamage(Pawn p, DamageDef def, float amount, string part, bool lethal, Pawn instigator)
        {
            if (p == null || p.Dead || def == null) return;
            var rec = ActorFactory.FindPart(p, part);
            var dinfo = new DamageInfo(def, amount, 999f, -1f, instigator, rec);
            if (lethal)
            {
                // 先受伤（出血、伤口），再按剧本死去
                p.TakeDamage(dinfo);
                if (!p.Dead) p.Kill(dinfo);
            }
            else
            {
                p.TakeDamage(dinfo);
            }
        }

        static bool IsIronPiece(ThingDef d) => d.defName.StartsWith("MD_Item_");

        /// <summary>穿着 from 背袋就换成 to（收起铁器 → 满；拿出来 → 空）。</summary>
        static void SwapBag(Pawn p, string from, string to)
        {
            var worn = p.apparel?.WornApparel.FirstOrDefault(a => a.def.defName == from);
            var toDef = DefDatabase<ThingDef>.GetNamedSilentFail(to);
            if (worn == null || toDef == null) return;
            p.apparel.Remove(worn); worn.Destroy();
            p.apparel.Wear((Apparel)ThingMaker.MakeThing(toDef), false, true);
            p.Drawer.renderer.SetAllGraphicsDirty();
        }

        /// <summary>到= 可以写柴堆的任意一格（通常写中心格）。</summary>
        static Building_Pyre FindPyre(Map map, IntVec3 cell)
        {
            if (!cell.InBounds(map)) return null;
            return cell.GetThingList(map).OfType<Building_Pyre>().FirstOrDefault()
                ?? map.listerThings.AllThings.OfType<Building_Pyre>().Where(b => b.OccupiedRect().ExpandedBy(1).Contains(cell)).FirstOrDefault();
        }

        /// <summary>墙、门各自要的材料：不用材料的给 null；用材料的先用剧本写的（这个东西能用才用），否则木头/原版默认。
        /// （石头墙类型不用材料而门要材料时，原来把 null 传给门，游戏报红字 Door is madeFromStuff but stuff=null。）</summary>
        static ThingDef StuffFor(ThingDef def, string want)
        {
            if (!def.MadeFromStuff) return null;
            var s = FindStuff(want);
            if (s != null && GenStuff.AllowedStuffsFor(def).Contains(s)) return s;
            if (GenStuff.AllowedStuffsFor(def).Contains(ThingDefOf.WoodLog)) return ThingDefOf.WoodLog;
            return GenStuff.DefaultStuffFor(def);
        }

        static void BuildWalls(Cue c, Map map)
        {
            if (!SetDressing.TryParseRect(c.Get("区域"), out var rect)) return;
            var wallDef = ActorFactory.PickDef(c.Get("类型") ?? "Wall") ?? ThingDefOf.Wall;
            var doorDef = ActorFactory.PickDef(c.Get("门类型") ?? "Door") ?? ThingDefOf.Door;
            var doors = new HashSet<IntVec3>();
            foreach (var part in Split(c.Get("门"))) if (Commands.TryParseCell(part, out var d)) doors.Add(d);
            bool onlyLine = rect.Width == 1 || rect.Height == 1;
            var coat = FindPaint(c.Get("涂色"));
            var dado = FindPaint(c.Get("墙裙"));
            var dadoSides = c.Get("墙裙边") ?? "南";
            foreach (var cell in rect.ClipInsideMap(map))
            {
                bool edge = onlyLine || cell.x == rect.minX || cell.x == rect.maxX || cell.z == rect.minZ || cell.z == rect.maxZ;
                if (!edge) continue;
                var def = doors.Contains(cell) ? doorDef : wallDef;
                var thing = ThingMaker.MakeThing(def, StuffFor(def, c.Get("材料")));
                if (thing.def.CanHaveFaction) thing.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(thing, cell, map, Rot4.North, WipeMode.Vanish);
                // 涂色：整圈墙刷色；墙裙：只刷最下面（南边）那一排，镜头从上往下看时就是房子正面的墙脚
                bool dadoEdge = !onlyLine && dado != null &&
                    ((dadoSides.Contains("南") && cell.z == rect.minZ) || (dadoSides.Contains("北") && cell.z == rect.maxZ) ||
                     (dadoSides.Contains("东") && cell.x == rect.maxX) || (dadoSides.Contains("西") && cell.x == rect.minX));
                var paint = dadoEdge ? dado : coat;
                if (paint != null && def == wallDef && thing is Building b && def.building != null && def.building.paintable) b.ChangePaint(paint);
            }
        }

        static readonly Dictionary<string, string> paintAlias = new Dictionary<string, string>
        {
            { "白", "MD_Paint_White" }, { "石灰白", "MD_Paint_White" }, { "蓝", "MD_Paint_Blue" }, { "黄", "MD_Paint_Yellow" },
            { "赭", "MD_Paint_Ochre" }, { "灰", "MD_Paint_Grey" },
        };
        public static string PaintNames => string.Join("、", paintAlias.Keys) + "（或 ColorDef 英文名）";
        public static ColorDef FindPaint(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            foreach (var raw in text.Split('|'))
            {
                var n = raw.Trim();
                if (paintAlias.TryGetValue(n, out var d)) n = d;
                var def = DefDatabase<ColorDef>.GetNamedSilentFail(n);
                if (def != null) return def;
            }
            return null;
        }
    }

    /// <summary>效果器（打铁火花、吃东西、手术……）：按 tick 维持指定时长。</summary>
    public static class Effects
    {
        class Running { public Effecter eff; public Pawn pawn; public TargetInfo cell; public int until; }
        static readonly List<Running> running = new List<Running>();

        public static void Start(EffecterDef def, Pawn p, TargetInfo? cell, int ticks)
        {
            var e = def.Spawn();
            running.Add(new Running { eff = e, pawn = p, cell = cell ?? TargetInfo.Invalid, until = Find.TickManager.TicksGame + ticks });
        }

        public static void Tick()
        {
            int now = Find.TickManager.TicksGame;
            for (int i = running.Count - 1; i >= 0; i--)
            {
                var r = running[i];
                if (now >= r.until || (r.pawn != null && !r.pawn.Spawned))
                {
                    r.eff.Cleanup();
                    running.RemoveAt(i);
                    continue;
                }
                var a = r.pawn != null ? new TargetInfo(r.pawn) : r.cell;
                var b = r.pawn != null ? new TargetInfo(r.pawn.Position + r.pawn.Rotation.FacingCell, r.pawn.Map) : r.cell;
                r.eff.EffectTick(a, b);
            }
        }

        public static void Clear()
        {
            foreach (var r in running) r.eff.Cleanup();
            running.Clear();
        }
    }

    /// <summary>拖尸体：尸体画在拖的人身后约一格，跟着走。</summary>
    public static class Drag
    {
        static readonly Dictionary<Pawn, Corpse> dragging = new Dictionary<Pawn, Corpse>();
        static readonly Dictionary<Corpse, Vector3> visual = new Dictionary<Corpse, Vector3>();
        public static int Count => dragging.Count;

        public static void Start(Pawn p, Corpse c) { Stop(p); dragging[p] = c; }

        public static void Stop(Pawn p)
        {
            if (dragging.TryGetValue(p, out var c)) { visual.Remove(c); dragging.Remove(p); }
        }

        public static void Clear() { dragging.Clear(); visual.Clear(); }

        static Vector3 Behind(Pawn p)
        {
            var back = -p.Rotation.FacingCell.ToVector3();
            if (p.pather.Moving)
            {
                var dir = p.pather.nextCell.ToVector3Shifted() - p.DrawPos; dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) back = -dir.normalized;
            }
            return p.DrawPos + back * 1.0f;
        }

        public static void Tick()
        {
            if (dragging.Count == 0) return;
            foreach (var kv in dragging.ToList())
            {
                var p = kv.Key; var c = kv.Value;
                if (p == null || !p.Spawned || c == null || c.Destroyed) { Stop(p); continue; }
                var want = Behind(p);
                visual[c] = want;
                var cell = want.ToIntVec3();
                if (!c.Spawned || c.Position == cell || !cell.InBounds(p.Map)) continue;
                // 尸体的格子跟着移动（画面位置由下面的补丁平滑处理）
                var map = c.Map;
                c.DeSpawn();
                GenSpawn.Spawn(c, cell, map, WipeMode.Vanish);
            }
        }

        /// <summary>补丁：Thing.DrawPos —— 被拖的尸体画在平滑的位置上。</summary>
        public static void DrawPos_Postfix(Thing __instance, ref Vector3 __result)
        {
            if (visual.Count == 0 || !(__instance is Corpse c)) return;
            if (visual.TryGetValue(c, out var v)) { __result.x = v.x; __result.z = v.z; }
        }
    }

    /// <summary>
    /// 剧本让人拿着的东西：游戏换工作（走路、待命、坐下）时偶尔会把手里的东西放到地上。
    /// 这里记住每个人拿着什么，掉到地上就立刻捡回手里；收起/给/放下时才真正放手。
    /// </summary>
    public static class Held
    {
        static readonly Dictionary<Pawn, Thing> held = new Dictionary<Pawn, Thing>();
        public static void Set(Pawn p, Thing t) { if (p != null && t != null) held[p] = t; }
        public static void Forget(Pawn p) { if (p != null) held.Remove(p); }
        public static void Clear() => held.Clear();

        /// <summary>手里的东西掉到地上了：捡回来。</summary>
        public static void Recover(Pawn p)
        {
            if (p == null || !held.TryGetValue(p, out var t)) return;
            if (t == null || t.Destroyed) { held.Remove(p); return; }
            if (p.carryTracker.CarriedThing == t) return;
            if (t.Spawned && p.Spawned)
            {
                t.DeSpawn();
                p.carryTracker.DestroyCarriedThing();
                p.carryTracker.innerContainer.TryAdd(t);
            }
            else if (!t.Spawned && t.ParentHolder != p.carryTracker) held.Remove(p);   // 已经到别处（吃掉、给了人）
        }

        public static void Tick()
        {
            if (held.Count == 0) return;
            foreach (var p in held.Keys.ToList()) Recover(p);
        }
    }
}
