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
    /// <summary>第一批新指令：锚点、群演、解散、闲逛、姿势、气泡、动作、放置。</summary>
    public static class PerformanceCommands
    {
        public static void Check(Cue c, Map map, Action<string> err)
        {
            if (c.kind >= CommandKind.Hold) { ActionCommands.Check(c, map, err); return; }
            switch (c.kind)
            {
                case CommandKind.Anchor:
                    if (!c.Has("名")) err("缺少 名。");
                    if (!Commands.IsYesPublic(c.Get("删除")))
                    {
                        if (!c.Has("到") || !Commands.TryParseNumbers(c.Get("到"), out var a)) err("锚点的 到 要写坐标 x,z。");
                        else if (!a.InBounds(map)) err($"坐标 {c.Get("到")} 在地图外。");
                    }
                    break;

                case CommandKind.Crowd:
                {
                    if (!c.Has("组")) err("缺少 组（这群人的名字，之后用 角色=\"组:名字\" 指挥他们）。");
                    var t = CrowdTemplate.Find(c.Get("模板"));
                    if (c.Has("动物")) { if (Crowd.AnimalDef(c.Get("动物")) == null) err($"找不到动物“{c.Get("动物")}”（写 马，或动物的英文 defName，如 Horse）。"); }
                    else if (t == null) err($"找不到群演模板“{c.Get("模板")}”。现有模板：{CrowdTemplate.Names}（在 Mod/Crowds 文件夹里）。");
                    else foreach (var e in t.Check()) err(e);
                    if (c.Has("密度"))
                    {
                        if (c.Has("数量")) err("数量 和 密度 只写一个。");
                        if (!float.TryParse(c.Get("密度"), NumberStyles.Float, CultureInfo.InvariantCulture, out var den) || den <= 0f || den > 1f)
                            err("密度 写 0 到 1 之间的小数：1 = 区域里每格站一人，0.3 = 三成格子有人。");
                    }
                    else if (!int.TryParse(c.Get("数量") ?? "", out int n) || n < 1 || n > 300) err("数量 写 1 到 300 的整数（或改写 密度）。");
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var rect)) err("区域 写 \"x1,z1,x2,z2\"。");
                    else if (!rect.InBounds(map)) err($"区域 {c.Get("区域")} 超出地图。");
                    if (c.Has("面向") && !Commands.TryDirection(c.Get("面向"), out _)) err($"面向 只能写 {Commands.DirectionNames}。");
                    KeepEmptyCells(c.Get("空出"), bad => err($"空出 里的 {bad} 不是坐标、锚点名或区域 x1,z1,x2,z2（多个用 ; 隔开）。"));
                    break;
                }

                case CommandKind.Dismiss:
                    if (!c.Has("组")) err("缺少 组。");
                    break;

                case CommandKind.Wander:
                    RequireWho(c, map, err);
                    if (!SetDressing.TryParseRect(c.Get("区域"), out _)) err("区域 写 \"x1,z1,x2,z2\"。");
                    if (c.Has("步态") && !Commands.TryGait(c.Get("步态"), out _)) err($"步态只能是：{Commands.GaitNames}。");
                    break;

                case CommandKind.Pose:
                    RequireWho(c, map, err);
                    if (!Performance.poseNames.ContainsKey(c.Get("类型") ?? "")) err($"类型 可以写：{string.Join("、", Performance.poseNames.Keys)}。");
                    if (c.Has("面向") && !Commands.TryDirection(c.Get("面向"), out _)) err($"面向 只能写 {Commands.DirectionNames}。");
                    if (c.Has("头向") && !Commands.TryDirection(c.Get("头向"), out _)) err($"头向 只能写 {Commands.DirectionNames}：躺在地上时头朝哪边，脸朝上。");
                    if (c.Has("活动") && c.Get("活动") != "路人" && c.Get("活动") != "围观") err("活动 写 路人（各忙各的、陆续走开）或 围观（站着看，默认）。");
                    if (c.Has("偏移") && !Commands.TryParseFloatPair(c.Get("偏移"), out _, out _)) err("偏移 写 \"dx,dz\"（格，可带小数），把人画得挪开一点，例如从车底露出头。");
                    break;

                case CommandKind.Bubble:
                    RequireWho(c, map, err);
                    if (!Performance.BubbleKnown(c.Get("类型"))) err($"类型 可以写：{Performance.BubbleNames}。");
                    if (c.Has("用时") && !float.TryParse(c.Get("用时"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)) err("用时 写秒数：气泡在头上挂多久（例如这句台词的长度）。");
                    break;

                case CommandKind.Anim:
                    RequireWho(c, map, err);
                    var type = c.Get("类型") ?? "";
                    if (type == "让路")
                    {
                        if (!c.Has("目标")) err("让路 要写 目标=\"谁经过时让开\"。");
                    }
                    else if (!Performance.animNames.ContainsKey(type)) err($"类型 可以写：{Performance.AnimNames}、让路。");
                    if (c.Has("方向") && !Commands.TryDirection(c.Get("方向"), out _)) err($"方向 只能写 {Commands.DirectionNames}。");
                    if (c.Has("白气") && type != "叹气") err("白气 只跟 类型=\"叹气\" 一起用。");
                    break;

                case CommandKind.Place:
                {
                    var def = ActorFactory.PickDef(c.Get("物品"));
                    if (def == null) err($"找不到物品“{c.Get("物品")}”（要写英文 defName，例如 Campfire、TorchLamp、Stool；可写 A|B，第一个存在的生效）。");
                    if (!c.Has("到") || !Commands.TryParseCell(c.Get("到"), out var at)) err("放置的 到 要写坐标 x,z 或锚点名。");
                    else if (!at.InBounds(map)) err($"坐标 {c.Get("到")} 在地图外。");
                    if (c.Has("材料") && ActorFactory.PickDef(c.Get("材料")) == null) err($"找不到材料 {c.Get("材料")}。");
                    if (c.Has("面向") && !Commands.TryDirection(c.Get("面向"), out _)) err($"面向 只能写 {Commands.DirectionNames}。");
                    if (c.Has("种") && SetDressing.FindPlant(c.Get("种")) == null) err($"找不到植物 {c.Get("种")}（可写 {SetDressing.PlantNames}，或英文 defName，可写 A|B）。");
                    if (c.Has("拴住") && def != null && def.race == null) err("拴住 只对动物有用。");
                    break;
                }

                case CommandKind.FireLight:
                {
                    if (!c.Has("目标")) err("缺少 目标：写篝火的中心坐标/锚点名，或 全部。");
                    else if (c.Get("目标").Trim() != "全部")
                    {
                        if (!Commands.TryParseCell(c.Get("目标"), out var at)) err($"目标 {c.Get("目标")} 不是坐标或锚点名（也可以写 全部）。");
                    }
                    if (!c.Has("亮度") && !c.Has("火星")) err("至少写 亮度 或 火星。");
                    if (c.Has("亮度") && (!float.TryParse(c.Get("亮度"), NumberStyles.Float, CultureInfo.InvariantCulture, out var b) || b < 0f || b > 3f))
                        err("亮度 写 0 到 3 的数：1 = 正常，1.4 = 更旺，0 = 熄灭。");
                    if (c.Has("火星") && !Commands.IsYesPublic(c.Get("火星")) && !int.TryParse(c.Get("火星"), out _)) err("火星 写 是，或火星颗数（例如 30）。");
                    break;
                }

                case CommandKind.Ambient:
                {
                    var v = c.Get("亮度")?.Trim();
                    if (v == null) err("缺少 亮度：0 到 1 的数（0.12 = 很暗的夜），或 原样（交还给游戏的昼夜）。");
                    else if (v != "原样" && (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var a) || a < 0f || a > 1f))
                        err("亮度 写 0 到 1 的数，或 原样。");
                    break;
                }
            }
        }

        /// <summary>“全部”= 地图上所有片场篝火；否则取离目标格最近（3 格内）的那一堆。</summary>
        static List<Building_Fogueira> FiresFor(string target, Map map)
        {
            var all = map.listerThings.AllThings.OfType<Building_Fogueira>().ToList();
            if (target == null || target.Trim() == "全部") return all;
            if (!Commands.TryParseCell(target, out var at)) return new List<Building_Fogueira>();
            var best = all.Where(f => f.OccupiedRect().ExpandedBy(2).Contains(at)).OrderBy(f => (f.Position - at).LengthHorizontalSquared).FirstOrDefault();
            return best != null ? new List<Building_Fogueira> { best } : new List<Building_Fogueira>();
        }

        static void RequireWho(Cue c, Map map, Action<string> err)
        {
            if (!c.Has("角色")) { err("缺少 角色（可以写 组:名字）。"); return; }
            Commands.FindPawn(c.Get("角色"), map, out var e);
            if (e != null) err(e);
        }

        /// <summary>在 at 放这件建筑会不会清掉别的建筑（不同种的，或多格的大件）。</summary>
        static bool WouldWipeSet(ThingDef def, IntVec3 at, Rot4 rot, Map map)
        {
            foreach (var cell in GenAdj.OccupiedRect(at, rot, def.size))
            {
                if (!cell.InBounds(map)) return true;
                foreach (var t in cell.GetThingList(map))
                    if (t.def != def && t.def.category == ThingCategory.Building && GenSpawn.SpawningWipes(def, t.def)) return true;
            }
            return false;
        }

        public static void ApplyPose(Pawn p, ActorState st, Cue c)
        {
            if (c.Has("面向") && Commands.TryDirection(c.Get("面向"), out var rot)) { st.ClearFacing(); st.faceDir = rot; p.Rotation = rot; }
            Performance.SetPose(p, st, c.Get("类型"));
            st.layFace = st.posture != PawnPosture.Standing && c.Has("面向") && Commands.TryDirection(c.Get("面向"), out var lf) ? (lf == Rot4.North ? Rot4.South : lf) : Rot4.Invalid;   // 躺：东/西＝侧身朝那边；南/北＝仰面
            st.layHead = st.posture != PawnPosture.Standing && c.Has("头向") && Commands.TryDirection(c.Get("头向"), out var hd) ? hd : Rot4.Invalid;
            if (st.pose == "lie") Performance.LieInPropBed(p, st);
            else st.inPropBed = false;
            if (c.Has("偏移") && Commands.TryParseFloatPair(c.Get("偏移"), out var px, out var pz)) st.poseOffset += new Vector3(px, 0f, pz);
        }

        public static void Execute(Cue c, Map map, Stage stage)
        {
            if (c.kind >= CommandKind.Hold) { ActionCommands.Execute(c, map, stage); return; }
            switch (c.kind)
            {
                case CommandKind.Anchor:
                    if (Commands.IsYesPublic(c.Get("删除"))) Anchors.Remove(map, c.Get("名"));
                    else if (Commands.TryParseNumbers(c.Get("到"), out var a)) Anchors.Set(map, c.Get("名"), a);
                    break;

                case CommandKind.Crowd:
                {
                    var t = CrowdTemplate.Find(c.Get("模板"));
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var rect)) return;
                    if (c.Has("动物"))
                    {
                        Rot4 af = Rot4.Invalid; if (c.Has("面向")) Commands.TryDirection(c.Get("面向"), out af);
                        Crowd.SpawnAnimals(map, c.Get("组"), Crowd.AnimalDef(c.Get("动物")), int.TryParse(c.Get("数量") ?? "", out var an) ? an : 1, rect,
                            int.TryParse(c.Get("种子") ?? "", out var asd) ? asd : c.Get("组").GetHashCode(), af, 1.5f, Commands.IsYesPublic(c.Get("追加")));
                        // 公牛：原版牛的身体，换本 Mod 的贴图
                        if (AnimalSkins.aliases.TryGetValue(c.Get("动物").Trim(), out var skin) && skin.path != null)
                            foreach (var ap in Crowd.Members(map, c.Get("组"))) AnimalSkins.Apply(ap, skin.path, skin.scale);
                        // 毛色="0"：原版动物的第几种毛色（马有好几种），整组统一；马衣="#8E1424"：画一层丝绒马衣（金边）
                        if (int.TryParse(c.Get("毛色") ?? "", out var coat))
                            foreach (var ap in Crowd.Members(map, c.Get("组"))) AnimalSkins.SetCoat(ap, coat);
                        if (Commands.IsYesPublic(c.Get("飞") ?? "否"))
                            foreach (var ap in Crowd.Members(map, c.Get("组"))) Birds.TakeOff(ap);
                        if (c.Has("马衣"))
                        {
                            var cs = c.Get("马衣").Trim();
                            if (cs == "是" || cs == "红") cs = "#8E1424";
                            if (ColorUtility.TryParseHtmlString(cs.StartsWith("#") ? cs : "#" + cs, out var capCol))
                                foreach (var ap in Crowd.Members(map, c.Get("组"))) AnimalSkins.ApplyCaparison(ap, capCol);
                        }
                        break;
                    }
                    if (t == null) return;
                    int seed = int.TryParse(c.Get("种子") ?? "", out var s) ? s : c.Get("组").GetHashCode();
                    bool dense = c.Has("密度");
                    float spacing = float.TryParse(c.Get("间距") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var sp) ? sp : (dense ? 0f : 1f);
                    int n;
                    if (dense)
                    {
                        float.TryParse(c.Get("密度"), NumberStyles.Float, CultureInfo.InvariantCulture, out var den);
                        int cells = rect.ClipInsideMap(map).Cells.Count(x => x.Standable(map)) - KeepEmptyCells(c.Get("空出"), null).Count;
                        n = Mathf.Clamp(Mathf.RoundToInt(cells * den), 1, 400);
                    }
                    else n = int.Parse(c.Get("数量"));
                    Commands.TryDirection(c.Get("面向"), out var face);
                    var keepEmpty = KeepEmptyCells(c.Get("空出"), null);
                    Crowd.Spawn(map, c.Get("组"), t, n, rect, seed, c.Has("面向") ? face : Rot4.Invalid, spacing, Commands.IsYesPublic(c.Get("追加")), keepEmpty);
                    // 活动="路人"：正常街上的人，各忙各的（先原地待一会儿、东张西望，再陆续走出画面），不盯着主角看
                    if (c.Get("活动") == "路人") Extras.StartPassers(Crowd.Members(map, c.Get("组")), seed);
                    break;
                }

                case CommandKind.Dismiss:
                    Crowd.Dismiss(map, c.Get("组"));
                    break;

                case CommandKind.Wander:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _);
                    if (p == null || !SetDressing.TryParseRect(c.Get("区域"), out var rect)) return;
                    var st = stage.GetState(p);
                    int seed = (int.TryParse(c.Get("种子") ?? "", out var s) ? s : 1) * 31 + c.index;
                    st.wanderRect = rect;
                    st.wanderRng = new System.Random(seed);
                    st.wanderNext = Find.TickManager.TicksGame + st.wanderRng.Next(0, 120);
                    float secs = Commands.SecondsOf(c, "用时");
                    st.wanderUntil = secs > 0f ? Find.TickManager.TicksGame + Mathf.RoundToInt(secs * 60f) : 0;
                    st.wanderUrgency = Commands.TryGait(c.Get("步态"), out var u) ? u : LocomotionUrgency.Amble;
                    st.ClearFacing();
                    break;
                }

                case CommandKind.Pose:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _);
                    if (p == null) return;
                    var st = stage.GetState(p);
                    // 还在走路：等走到了再换姿势（否则会打断走路，人从半路滑回起点）
                    if (p.pather != null && p.pather.Moving) { st.pendingPose = c; break; }
                    st.pendingPose = null;
                    ApplyPose(p, st, c);
                    break;
                }

                case CommandKind.Bubble:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _);
                    if (p == null) return;
                    var to = c.Has("对象") ? Commands.FindPawn(c.Get("对象"), map, out _) : null;
                    float secs = 0f;
                    if (c.Has("用时")) float.TryParse(c.Get("用时"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out secs);
                    Performance.Bubble(p, c.Get("类型"), to, secs);
                    break;
                }

                case CommandKind.Anim:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _);
                    if (p == null) return;
                    var st = stage.GetState(p);
                    if (c.Get("类型") == "让路")
                    {
                        st.yieldTo = Commands.FindPawn(c.Get("目标"), map, out _);
                        if (float.TryParse(c.Get("距离") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) st.yieldDist = d;
                        break;
                    }
                    Commands.TryDirection(c.Get("方向"), out var dir);
                    var animName = c.Get("类型");
                    // <动作 类型="弹琴" 速度="慢|中|快"/>
                    if ((animName == "弹琴" || animName == "空弹") && c.Has("速度")) animName = c.Get("速度") == "慢" ? "慢弹" : c.Get("速度") == "快" ? "快弹" : animName;
                    // <动作 类型="掐" 目标="狱卒"/>：先转向对方
                    if (c.Has("目标") && Commands.FindPawn(c.Get("目标"), map, out _) is Pawn tgt && tgt != p)
                    {
                        var dv = tgt.Position - p.Position;
                        if (dv.x != 0 || dv.z != 0) { var fr = Mathf.Abs(dv.x) >= Mathf.Abs(dv.z) ? (dv.x > 0 ? Rot4.East : Rot4.West) : (dv.z > 0 ? Rot4.North : Rot4.South); st.ClearFacing(); st.faceDir = fr; p.Rotation = fr; if (!c.Has("方向")) { dir = fr; } }
                    }
                    Performance.StartAnim(p, st, animName, Commands.SecondsOf(c, "用时"), c.Has("方向") || c.Has("目标") ? dir : Rot4.Invalid);
                    if (Commands.IsYesPublic(c.Get("白气"))) Breath.Start(p, Commands.SecondsOf(c, "用时"));
                    break;
                }

                case CommandKind.Place:
                {
                    var def = ActorFactory.PickDef(c.Get("物品"));
                    if (def == null || !Commands.TryParseCell(c.Get("到"), out var at)) return;
                    ThingDef stuff = null;
                    if (def.MadeFromStuff)
                    {
                        // 材料可写 A|B：第一个能用来做这件东西的生效
                        foreach (var sn in (c.Get("材料") ?? "").Split('|'))
                        {
                            var sd = DefDatabase<ThingDef>.GetNamedSilentFail(sn.Trim());
                            if (sd != null && sd.stuffProps != null && def.stuffCategories != null && sd.stuffProps.categories.Any(cat => def.stuffCategories.Contains(cat))) { stuff = sd; break; }
                        }
                        stuff = stuff ?? GenStuff.DefaultStuffFor(def);
                    }
                    if (def.race != null)
                    {
                        // 动物（猪、马……）：按种子生成，每次一样；尸体="是" 直接放一具尸体
                        var kind = DefDatabase<PawnKindDef>.AllDefs.FirstOrDefault(k => k.race == def);
                        if (kind == null) break;
                        int seed = int.TryParse(c.Get("种子") ?? "", out var sd) ? sd : c.line;
                        Rand.PushState(seed);
                        Pawn animal;
                        try { animal = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, null, PawnGenerationContext.NonPlayer)); }
                        finally { Rand.PopState(); }
                        Commands.TryDirection(c.Get("面向"), out var arot);
                        GenSpawn.Spawn(animal, at, map, c.Has("面向") ? arot : Rot4.South);
                        if (Commands.IsYesPublic(c.Get("尸体"))) animal.Kill(null);
                        else if (Commands.IsYesPublic(c.Get("拴住")) || Commands.IsYesPublic(c.Get("睡觉"))) Stage.Instance?.Tether(animal, Commands.IsYesPublic(c.Get("睡觉")));
                        break;
                    }
                    // 镜头剧本（不是布景）里放自制物件：先清掉前几条 take 留在旁边的同一件（断手、托盘被挤到隔壁格的情况）
                    if (def.defName.StartsWith("MD_") && def.size.x == 1 && def.size.z == 1 && stage?.runner != null && Recorder.ShotIdOf(stage.runner.script) != null)
                        foreach (var old in GenRadial.RadialDistinctThingsAround(at, map, 1.5f, true).Where(t => t.def == def && t.Position != at && !TempProps.Has(t)).ToList())   // 这一条自己刚放的（桌上并排两盏灯）不算
                            if (!old.Destroyed) old.Destroy(DestroyMode.Vanish);
                    int count = int.TryParse(c.Get("数量") ?? "", out var cnt) ? Mathf.Max(1, cnt) : 1;
                    if (def.category == ThingCategory.Item)
                    {
                        // 同一格已有同种物品：直接改数量（硬币越堆越多）
                        var existing = at.GetThingList(map).FirstOrDefault(x => x.def == def);
                        if (existing != null)
                        {
                            existing.stackCount = Mathf.Min(count, def.stackLimit);
                            existing.DirtyMapMesh(map);
                            break;
                        }
                    }
                    // 多层道具（船、车……）：先清掉上一镜留下的同一件，免得留下分身
                    if (def.thingClass != null && typeof(Building_MDProp).IsAssignableFrom(def.thingClass)) Ride.ClearOldCopies(map, def, at);
                    var thing = ThingMaker.MakeThing(def, stuff);
                    thing.stackCount = Mathf.Min(count, def.stackLimit);
                    if (def.category == ThingCategory.Item) thing.SetForbidden(true, false);
                    Commands.TryDirection(c.Get("面向"), out var rot);
                    if (!c.Has("面向")) rot = Rot4.North;
                    // 贴墙的东西（墙上火把等）：没写面向、或写的面向贴不上墙时，自动找贴得上墙的方向
                    if (def.building != null && def.building.isAttachment && GenConstruct.GetWallAttachedTo(at, rot, map) == null)
                        foreach (var r in new[] { Rot4.North, Rot4.East, Rot4.South, Rot4.West })
                            if (GenConstruct.GetWallAttachedTo(at, r, map) != null) { rot = r; break; }
                    if (SetDressing.KeepUpright(def) || (def.category == ThingCategory.Building && !def.rotatable)) rot = Rot4.North;   // 烛台、雕像、花盆……一律正着摆，不跟着 面向 转
                    if (thing.def.CanHaveFaction) thing.SetFaction(Faction.OfPlayer);
                    bool shotScript = stage?.runner != null && Recorder.ShotIdOf(stage.runner.script) != null;
                    // 镜头剧本里放的建筑类道具不许把布景大件（大鸟、马车、床……）挤掉：原版放建筑会清掉同格的东西，
                    // 大鸟骨架曾因此整个消失（SH83）。改放到旁边空格，再把画面挪到要的格子上（只动画面）。
                    IntVec3 drawAt = at;
                    if (shotScript && def.category == ThingCategory.Building && WouldWipeSet(def, at, rot, map))
                    {
                        var free = GenRadial.RadialCellsAround(at, 8f, false).FirstOrDefault(x => x.InBounds(map) && !WouldWipeSet(def, x, rot, map) && x.Standable(map));
                        if (free.IsValid) { Log.Message($"[导演] {def.defName} 放在 {at} 会挤掉布景大件，实际放在 {free}，画面摆回 {at}。"); at = free; }
                    }
                    GenSpawn.Spawn(thing, at, map, rot, WipeMode.Vanish);
                    if (drawAt != at && thing is Building_MDProp mdp) mdp.Teleport(drawAt);
                    // 只画了一面、车头固定的道具（矮车）：写了 面向 就让画面和座位都朝那边（西 = 东面贴图镜像）
                    if (thing is Building_MDProp fp && !def.rotatable && fp.Ext?.front != null && c.Has("面向") && Commands.TryDirection(c.Get("面向"), out var fr)) fp.SetFacing(fr);
                    if (shotScript && !Commands.IsNoPublic(c.Get("临时") ?? "是")) TempProps.Add(thing);
                    // 种：花盆、花槽里直接种上长成的植物
                    if (c.Has("种") && SetDressing.FindPlant(c.Get("种")) is ThingDef plantDef && at.GetPlant(map) == null)
                    {
                        var plant = (Plant)ThingMaker.MakeThing(plantDef);
                        plant.Growth = 1f;
                        GenSpawn.Spawn(plant, at, map);
                    }
                    var fuel = thing.TryGetComp<CompRefuelable>();
                    if (fuel != null && !Commands.IsNoPublic(c.Get("燃料"))) fuel.Refuel(fuel.Props.fuelCapacity);
                    // 颜色：圣像这类带 CompColorable 的道具可以着色（#RRGGBB）
                    if (c.Has("颜色") && thing.TryGetComp<CompColorable>() != null
                        && ActorFactory.TryColor(c.Get("颜色"), out var tint))
                        thing.SetColor(tint, false);
                    break;
                }

                case CommandKind.FireLight:
                {
                    var fires = FiresFor(c.Get("目标"), map);
                    float secs = Commands.SecondsOf(c, "渐变");
                    bool hasB = float.TryParse(c.Get("亮度") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var b);
                    int sparks = c.Has("火星") ? (int.TryParse(c.Get("火星"), out var k) ? k : (Commands.IsYesPublic(c.Get("火星")) ? 25 : 0)) : 0;
                    foreach (var f in fires)
                    {
                        if (hasB) f.SetBrightness(b, secs);
                        if (sparks > 0) f.Burst(sparks);
                    }
                    break;
                }

                case CommandKind.Ambient:
                {
                    var v = c.Get("亮度")?.Trim();
                    if (v == "原样") Lighting.Clear();
                    else if (float.TryParse(v ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var a)) Lighting.Set(a, Commands.SecondsOf(c, "渐变"));
                    break;
                }
            }
        }

        // 空出：单格 "x,z"、锚点名，或整块区域 "x1,z1,x2,z2"；多个用 ; 隔开
        static HashSet<IntVec3> KeepEmptyCells(string spec, Action<string> bad)
        {
            var set = new HashSet<IntVec3>();
            foreach (var part in (spec ?? "").Split(new[] { ';', '；', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.Split(',', '，').Length == 4 && SetDressing.TryParseRect(part, out var r))
                    foreach (var x in r.Cells) set.Add(x);
                else if (Commands.TryParseCell(part, out var e)) set.Add(e);
                else bad?.Invoke(part);
            }
            return set;
        }
    }
}
