using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>天气按秒渐变：原版 TransitionLerpFactor = 天气年龄 / 4000 tick，这里每 tick 多加年龄，让过渡在给定秒数内走完。</summary>
    public static class WeatherFade
    {
        static Map map; static float perTick; static int until;
        public static void Start(Map m, float seconds) { map = m; perTick = 4000f / Mathf.Max(0.2f, seconds) / 60f; until = Find.TickManager.TicksGame + Mathf.CeilToInt(seconds * 60f) + 2; }
        public static void Clear() { map = null; }
        public static void Tick()
        {
            if (map == null) return;
            if (Find.TickManager.TicksGame > until || map.weatherManager == null) { map = null; return; }
            map.weatherManager.curWeatherAge += Mathf.Max(0, Mathf.RoundToInt(perTick) - 1);
        }
    }

    public enum CommandKind { Note, Chain, Camera, Follow, Unfollow, Walk, Face, Weather, Hour, End, Enter, Exit, Prosthetic, Clear, Terrain, Plant, Season, Anchor, Crowd, Dismiss, Wander, Pose, Bubble, Anim, Place, FireLight, Ambient, Hold, Give, Stow, Drop, Eat, Effect, Fleck, Shake, Attack, Damage, Kill, Arm, Apparel, Door, Light, Drag, Release, Wall, Pyre, PropState, MoveProp, Board, Alight, Raise, Mount, Snow, Animals, Shoot, Heal, Scatter, Rot, Orbit, Idle, Throw, Prints, Dance, Bind, Procession, Xray, Tail, Rename, Break, Roof, Sprinkle, Fly, Burn, Wind, WillFly, Hug, HandHold, LiftChild, Blast, KneelWave, CarryChain, Planks, Faint, Eyes, CarryPawn, Rope, Pole, Sky, Cloud, Gust, Panic, Label, BeatFire, CoverTwo }

    /// <summary>
    /// 所有剧本指令：每个指令都有“检查”（开拍前）和“执行”（到点时）两部分。
    /// 新增指令时在这里加一个 case 即可。
    /// </summary>
    public static class Commands
    {
        static readonly Dictionary<string, CommandKind> tags = new Dictionary<string, CommandKind>
        {
            { "镜头", CommandKind.Camera },
            { "跟随", CommandKind.Follow },
            { "停止跟随", CommandKind.Unfollow },
            { "走", CommandKind.Walk },
            { "面向", CommandKind.Face },
            { "天气", CommandKind.Weather },
            { "时刻", CommandKind.Hour },
            { "结束", CommandKind.End },
            { "注释", CommandKind.Note },
            { "登场", CommandKind.Enter },
            { "退场", CommandKind.Exit },
            { "换义肢", CommandKind.Prosthetic }, { "义肢", CommandKind.Prosthetic },
            { "清场", CommandKind.Clear },
            { "屋顶", CommandKind.Roof },
            { "地形", CommandKind.Terrain },
            { "种植", CommandKind.Plant },
            { "季节", CommandKind.Season },
            { "锚点", CommandKind.Anchor },
            { "群演", CommandKind.Crowd },
            { "解散", CommandKind.Dismiss },
            { "闲逛", CommandKind.Wander },
            { "姿势", CommandKind.Pose },
            { "气泡", CommandKind.Bubble },
            { "动作", CommandKind.Anim },
            { "放置", CommandKind.Place },
            { "火光", CommandKind.FireLight },
            { "环境光", CommandKind.Ambient },
            { "拿", CommandKind.Hold }, { "拿着", CommandKind.Hold },
            { "给", CommandKind.Give },
            { "收起", CommandKind.Stow },
            { "放下", CommandKind.Drop },
            { "吃", CommandKind.Eat },
            { "效果", CommandKind.Effect },
            { "粒子", CommandKind.Fleck },
            { "震动", CommandKind.Shake },
            { "攻击", CommandKind.Attack },
            { "射击", CommandKind.Shoot },
            { "痊愈", CommandKind.Heal },
            { "治好", CommandKind.Heal },
            { "开枪", CommandKind.Shoot },
            { "伤害", CommandKind.Damage },
            { "致死", CommandKind.Kill },
            { "持械", CommandKind.Arm },
            { "换装", CommandKind.Apparel },
            { "门", CommandKind.Door },
            { "灯", CommandKind.Light },
            { "拖", CommandKind.Drag },
            { "松手", CommandKind.Release },
            { "墙", CommandKind.Wall },
            { "柴堆", CommandKind.Pyre },
            { "火刑柱", CommandKind.Pyre },
            { "道具", CommandKind.PropState },
            { "移动道具", CommandKind.MoveProp },
            { "上道具", CommandKind.Board }, { "上船", CommandKind.Board }, { "上车", CommandKind.Board },
            { "下道具", CommandKind.Alight }, { "下船", CommandKind.Alight }, { "下车", CommandKind.Alight },
            { "锁链", CommandKind.Chain }, { "罩头", CommandKind.CoverTwo }, { "抬高", CommandKind.Raise }, { "骑", CommandKind.Mount }, { "积雪", CommandKind.Snow }, { "动物", CommandKind.Animals }, { "打散", CommandKind.Scatter }, { "跳位", CommandKind.Scatter }, { "腐烂", CommandKind.Rot }, { "绕", CommandKind.Orbit }, { "绕圈", CommandKind.Orbit }, { "闲人", CommandKind.Idle }, { "扔", CommandKind.Throw }, { "扔出", CommandKind.Throw }, { "脚印", CommandKind.Prints }, { "跳舞", CommandKind.Dance }, { "绑", CommandKind.Bind }, { "绑上", CommandKind.Bind }, { "游行", CommandKind.Procession }, { "透视", CommandKind.Xray }, { "尾随", CommandKind.Tail }, { "改名", CommandKind.Rename }, { "名牌", CommandKind.Label }, { "破碎", CommandKind.Break }, { "洒水", CommandKind.Sprinkle }, { "飞", CommandKind.Fly }, { "着火", CommandKind.Burn }, { "扑火", CommandKind.BeatFire }, { "风", CommandKind.Wind }, { "意志", CommandKind.WillFly }, { "抱住", CommandKind.Hug }, { "拥抱", CommandKind.Hug }, { "举起", CommandKind.LiftChild }, { "爆炸", CommandKind.Blast }, { "爆破", CommandKind.Blast }, { "跪拜", CommandKind.KneelWave }, { "依次下跪", CommandKind.KneelWave }, { "点火", CommandKind.Burn }, { "起飞", CommandKind.Fly }, { "泼水", CommandKind.Sprinkle }, { "打碎", CommandKind.Break }, { "骑马", CommandKind.Mount }, { "下马", CommandKind.Alight }, { "高跷", CommandKind.Raise }, { "搬运链", CommandKind.CarryChain }, { "铺板", CommandKind.Planks }, { "运土", CommandKind.CarryChain }, { "昏倒", CommandKind.Faint }, { "眼睛", CommandKind.Eyes }, { "搬运", CommandKind.CarryPawn }, { "抱起", CommandKind.CarryPawn }, { "登上", CommandKind.Board }, { "眼白", CommandKind.Eyes }, { "倒地不起", CommandKind.Faint }, { "抬杠", CommandKind.Pole }, { "拉绳", CommandKind.Rope }, { "帆绳", CommandKind.Rope }, { "天空", CommandKind.Sky }, { "云", CommandKind.Cloud }, { "气流", CommandKind.Gust }, { "惊散", CommandKind.Panic },
        };

        static readonly Dictionary<string, string> prosthetics = new Dictionary<string, string>
        {
            { "铁钩", "MD_IronHook" },
            { "长钉", "MD_IronSpike" },
            { "无", null },
        };

        static readonly Dictionary<CommandKind, string[]> attrs = new Dictionary<CommandKind, string[]>
        {
            { CommandKind.Note, new[] { "内容" } },
            { CommandKind.Camera, new[] { "对准", "缩放", "用时" } },
            { CommandKind.Follow, new[] { "角色", "道具", "缩放", "用时", "偏移", "偏移到" } },
            { CommandKind.Unfollow, new string[0] },
            { CommandKind.Walk, new[] { "角色", "到", "偏移", "步态", "面向", "到达", "速度", "范围" } },
            { CommandKind.Face, new[] { "角色", "目标", "范围" } },
            { CommandKind.Weather, new[] { "类型", "渐变" } },
            { CommandKind.Hour, new[] { "小时", "用时" } },
            { CommandKind.End, new string[0] },
            { CommandKind.Enter, new[] { "角色", "到", "面向", "名牌" } },
            { CommandKind.Exit, new[] { "角色" } },
            { CommandKind.Prosthetic, new[] { "角色", "类型", "部位", "给" } },
            { CommandKind.Clear, new[] { "区域", "保留植物", "保留屋顶", "保持干净", "只清" } },
            { CommandKind.Roof, new[] { "区域", "到", "状态", "类型" } },
            { CommandKind.Terrain, new[] { "区域", "类型" } },
            { CommandKind.Plant, new[] { "区域", "植物", "密度", "种子" } },
            { CommandKind.Season, new[] { "季节" } },
            { CommandKind.Anchor, new[] { "名", "到", "删除" } },
            { CommandKind.Crowd, new[] { "组", "模板", "动物", "数量", "密度", "追加", "空出", "区域", "面向", "种子", "间距", "活动", "毛色", "马衣", "飞" } },
            { CommandKind.Dismiss, new[] { "组" } },
            { CommandKind.Wander, new[] { "角色", "区域", "用时", "种子", "步态" } },
            { CommandKind.Pose, new[] { "角色", "类型", "面向", "头向", "偏移", "范围" } },
            { CommandKind.Bubble, new[] { "角色", "类型", "对象", "范围", "用时" } },
            { CommandKind.Anim, new[] { "角色", "类型", "用时", "方向", "目标", "距离", "范围", "速度", "白气" } },
            { CommandKind.Place, new[] { "物品", "到", "面向", "材料", "燃料", "数量", "尸体", "种子", "颜色", "拴住", "种", "睡觉", "临时" } },
            { CommandKind.FireLight, new[] { "目标", "亮度", "渐变", "火星" } },
            { CommandKind.Ambient, new[] { "亮度", "渐变" } },
            { CommandKind.Hold, new[] { "角色", "物品", "材料", "数量", "范围", "颜色", "从", "从道具", "层", "用时", "动物", "年龄" } },
            { CommandKind.Give, new[] { "角色", "对象" } },
            { CommandKind.Stow, new[] { "角色", "范围" } },
            { CommandKind.Drop, new[] { "角色", "到", "范围" } },
            { CommandKind.Eat, new[] { "角色", "用时", "效果", "范围" } },
            { CommandKind.Effect, new[] { "类型", "角色", "到", "用时" } },
            { CommandKind.Fleck, new[] { "类型", "角色", "到", "数量", "大小", "范围", "间隔", "用时", "方向" } },
            { CommandKind.Shake, new[] { "强度", "用时" } },
            { CommandKind.Attack, new[] { "角色", "目标", "命中", "伤害类型", "数值", "部位", "致死" } },
            { CommandKind.Heal, new[] { "角色" } },
            { CommandKind.Shoot, new[] { "角色", "目标", "对准", "瞄准" } },
            { CommandKind.Damage, new[] { "角色", "类型", "数值", "部位", "致死", "来自" } },
            { CommandKind.Kill, new[] { "角色", "类型", "部位" } },
            { CommandKind.Arm, new[] { "角色", "武器", "材料", "显示", "范围" } },
            { CommandKind.Apparel, new[] { "角色", "穿", "脱", "材料", "颜色", "范围" } },
            { CommandKind.Door, new[] { "到", "状态" } },
            { CommandKind.Light, new[] { "到", "状态", "渐变", "亮度" } },
            { CommandKind.Drag, new[] { "角色", "尸体" } },
            { CommandKind.Release, new[] { "角色" } },
            { CommandKind.Wall, new[] { "区域", "类型", "材料", "门", "门类型", "涂色", "墙裙", "墙裙边" } },
            { CommandKind.Pyre, new[] { "到", "阶段", "柱" } },
            { CommandKind.PropState, new[] { "到", "状态", "缩放", "透明", "用时", "摆动", "持续", "层", "角度", "偏移", "倾斜", "颜色", "高度", "抖", "自转", "扇翅", "缓动", "复位" } },
            { CommandKind.MoveProp, new[] { "到", "去", "经过", "速度", "用时", "缓动", "朝向", "摇晃", "瞬移", "跟随", "方式", "转向" } },
            { CommandKind.Board, new[] { "角色", "道具", "到", "座位", "面向", "用时", "速度", "范围" } },
            { CommandKind.Alight, new[] { "角色", "到", "范围" } },
            { CommandKind.Raise, new[] { "角色", "高度", "高跷", "范围" } },
            { CommandKind.Mount, new[] { "角色", "坐骑", "用时", "范围" } },
            { CommandKind.Snow, new[] { "区域", "深度" } },
            { CommandKind.Animals, new[] { "区域", "状态" } },
            { CommandKind.Scatter, new[] { "区域", "种子", "动", "保留" } },
            { CommandKind.Rot, new[] { "区域", "阶段" } },
            { CommandKind.Orbit, new[] { "角色", "目标", "半径", "周期", "方向", "停" } },
            { CommandKind.Idle, new[] { "状态", "区域" } },
            { CommandKind.Throw, new[] { "角色", "物品", "材料", "到", "目标", "用时", "高度", "留下", "范围" } },
            { CommandKind.Prints, new[] { "角色", "类型", "用时", "范围" } },
            { CommandKind.Dance, new[] { "角色", "用时", "范围" } },
            { CommandKind.Bind, new[] { "角色", "到", "松开" } },
            { CommandKind.Procession, new[] { "名", "队列", "路线", "速度", "间距", "列", "起点", "反应", "停", "排法" } },
            { CommandKind.Xray, new[] { "状态", "对象", "半径", "病灶", "地下", "到", "意志" } },
            { CommandKind.Tail, new[] { "角色", "目标", "距离", "停" } },
            { CommandKind.Label, new[] { "角色", "状态" } },
            { CommandKind.Rename, new[] { "角色", "名", "保留" } },
            { CommandKind.Break, new[] { "到", "出", "数量", "组", "种子" } },
            { CommandKind.Sprinkle, new[] { "角色", "用时", "间隔", "痕迹" } },
            { CommandKind.Blast, new[] { "区域", "到", "次数", "间隔", "大小", "震", "种子", "只烟" } },
            { CommandKind.KneelWave, new[] { "区域", "触发", "半径", "比例" } },
            { CommandKind.Planks, new[] { "角色", "脚夫", "道具", "块数", "方向", "停" } },
            { CommandKind.Faint, new[] { "角色", "状态", "范围" } },
            { CommandKind.Eyes, new[] { "角色", "状态", "强度", "用时", "数量" } },
            { CommandKind.CarryPawn, new[] { "角色", "人", "停", "到" } },
            { CommandKind.CarryChain, new[] { "组", "起", "止", "车", "筐", "空筐", "车型", "步态", "种子", "停", "开始" } },
            { CommandKind.Hug, new[] { "对象", "座位", "角色", "目标", "用时", "方式" } },
            { CommandKind.HandHold, new[] { "角色", "目标", "手", "停", "到" } },
            { CommandKind.LiftChild, new[] { "角色", "目标", "用", "停", "到" } },
            { CommandKind.WillFly, new[] { "状态", "从", "到", "用时", "瓶", "座位", "数量", "高度", "透明" } },
            { CommandKind.Chain, new[] { "角色", "状态" } },
            { CommandKind.Pole, new[] { "到", "状态", "用时" } },
            { CommandKind.Rope, new[] { "到", "角色", "阶段", "用时", "抖" } },
            { CommandKind.Sky, new[] { "状态", "贴近", "用时", "缓动" } },
            { CommandKind.Panic, new[] { "触发", "角色", "半径", "跑", "跪", "扔", "气泡", "气泡到", "只气泡" } },
            { CommandKind.Gust, new[] { "到", "半径", "推", "用时" } },
            { CommandKind.Cloud, new[] { "层", "密度", "大小", "风", "白", "用时" } },
            { CommandKind.Wind, new[] { "强度", "渐变" } },
            { CommandKind.Burn, new[] { "角色", "大小", "不死", "状态", "道具", "座位", "用时", "到", "点火人" } },
            { CommandKind.CoverTwo, new[] { "角色", "同", "用时", "湿" } },
            { CommandKind.BeatFire, new[] { "角色", "到", "用时" } },
            { CommandKind.Fly, new[] { "角色", "状态", "去", "经过", "用时", "速度", "消失" } },
        };

        /// <summary>当前检查/执行用的地图（坐标里写锚点名时用）。</summary>
        public static Map ctxMap;

        /// <summary>检查时用：剧本里每个 &lt;登场&gt; 的角色名 → 最早登场的时刻。</summary>
        public static Dictionary<string, int> plannedEntrances = new Dictionary<string, int>();
        /// <summary>检查时：本剧本里 <放置> 的物品 defName → 最早放置的时刻（后面的指令可以用它，不算“场上还没有”）。</summary>
        public static Dictionary<string, int> plannedPlacements = new Dictionary<string, int>();
        static int checkingTick = -1;
        public static void EndChecking() { checkingTick = -1; plannedEntrances.Clear(); plannedPlacements.Clear(); Anchors.planned.Clear(); Crowd.plannedGroups.Clear(); }

        public static bool TryDirection(string text, out Rot4 rot) => directions.TryGetValue(text?.Trim() ?? "", out rot);
        public static string DirectionNames => "北、南、东、西";
        public static bool TryGait(string text, out LocomotionUrgency u) => gaits.TryGetValue(text?.Trim() ?? "", out u);
        public static string GaitNames => string.Join("、", gaits.Keys);
        public static float SecondsOf(Cue c, string key) => Seconds(c, key);

        static readonly Dictionary<string, string> weatherAlias = new Dictionary<string, string>
        {
            { "晴", "Clear" },
            { "雾", "Fog" },
            { "雨", "Rain" },
            { "小雨", "Rain" },
            { "大雨", "RainyThunderstorm" },
            { "暴风", "RainyThunderstorm" },
            { "暴风雨", "RainyThunderstorm" },
            { "雾雨", "FoggyRain" },
            { "雷雨", "RainyThunderstorm" },
            { "干雷暴", "DryThunderstorm" },
            { "小雪", "SnowGentle" },
            { "大雪", "SnowHard" },
        };

        static readonly Dictionary<string, LocomotionUrgency> gaits = new Dictionary<string, LocomotionUrgency>
        {
            { "漫步", LocomotionUrgency.Amble },
            { "慢走", LocomotionUrgency.Walk },
            { "正常", LocomotionUrgency.Jog },
            { "跑", LocomotionUrgency.Sprint },
        };

        static readonly Dictionary<string, Rot4> directions = new Dictionary<string, Rot4>
        {
            { "北", Rot4.North }, { "上", Rot4.North },
            { "南", Rot4.South }, { "下", Rot4.South },
            { "东", Rot4.East }, { "右", Rot4.East },
            { "西", Rot4.West }, { "左", Rot4.West },
        };

        public static string KnownTags => string.Join("、", tags.Keys);

        public static bool TryGetKind(string tag, out CommandKind kind) => tags.TryGetValue(tag.Trim(), out kind);

        public static string[] AllowedAttrs(CommandKind kind) => attrs[kind];

        // ======================= 检查 =======================

        public static void Check(Cue c, Map map, List<string> errors)
        {
            void Err(string msg) => errors.Add($"{c.Where}：{msg}");
            checkingTick = c.tick;
            ctxMap = map;

            switch (c.kind)
            {
                case CommandKind.Camera:
                    if (!c.Has("对准") && !c.Has("缩放")) Err("至少要写 对准 或 缩放。");
                    if (c.Has("对准")) CheckSpot(c.Get("对准"), map, Err, allowDirection: false);
                    CheckZoom(c, Err);
                    CheckSeconds(c, "用时", Err);
                    break;

                case CommandKind.Follow:
                    if (c.Has("道具")) { if (!TryParseCell(c.Get("道具"), out _)) Err("跟随 的 道具 写它原来放在哪一格，例如 道具=\"58,50\"。"); }
                    else RequirePawn(c, "角色", map, Err);
                    CheckZoom(c, Err);
                    CheckSeconds(c, "用时", Err);
                    if (c.Has("偏移到") && !TryParseFloatPair(c.Get("偏移到"), out _, out _)) Err("偏移到 写 \"dx,dz\"：用时 内从 偏移 平滑变到这个偏移。");
                    if (c.Has("偏移") && !TryParseFloatPair(c.Get("偏移"), out _, out _)) Err("偏移 写 \"dx,dz\"，例如 偏移=\"0,4\"（画面中心在角色上方 4 格）。");
                    break;

                case CommandKind.Walk:
                    RequirePawn(c, "角色", map, Err);
                    if (c.Has("偏移") && !c.Has("到"))
                    {
                        if (!TryParseFloatPair(c.Get("偏移"), out _, out _)) Err("偏移 写 \"dx,dz\"：每个人从自己的位置走这么多格（整队前进、四散逃跑）。");
                    }
                    else if (!c.Has("到")) { Err("缺少 到=\"x,z\"（或 到=\"某个角色\"，或 偏移=\"dx,dz\"）。"); break; }
                    else if (TryParseCell(c.Get("到"), out var cell))
                    {
                        if (!cell.InBounds(map)) Err($"坐标 {c.Get("到")} 在地图外。地图大小是 {map.Size.x}×{map.Size.z}。");
                        else if (!CanStand(cell, map)) Err($"坐标 {c.Get("到")} 站不了人{Blocker(cell, map)}。");
                    }
                    else CheckSpot(c.Get("到"), map, Err, allowDirection: false);
                    if (c.Has("步态") && !gaits.ContainsKey(c.Get("步态")))
                        Err($"步态只能是：{string.Join("、", gaits.Keys)}。");
                    if (c.Has("面向")) CheckSpot(c.Get("面向"), map, Err, allowDirection: true);
                    break;

                case CommandKind.Face:
                    RequirePawn(c, "角色", map, Err);
                    if (!c.Has("目标")) Err("缺少 目标（坐标、角色名，或 北/南/东/西）。");
                    else CheckSpot(c.Get("目标"), map, Err, allowDirection: true);
                    break;

                case CommandKind.Weather:
                    if (!c.Has("类型")) Err($"缺少 类型。可以写：{string.Join("、", weatherAlias.Keys)}，或天气的英文 defName。");
                    else if (FindWeather(c.Get("类型")) == null)
                        Err($"找不到天气“{c.Get("类型")}”。可以写：{string.Join("、", weatherAlias.Keys)}，或天气的英文 defName。");
                    break;

                case CommandKind.Enter:
                {
                    if (!c.Has("角色")) { Err("缺少 角色。"); break; }
                    var card = ActorLibrary.Find(c.Get("角色"), out var cardErr);
                    if (card != null) foreach (var e in card.Check()) Err(e);
                    else if (FindPawnRaw(c.Get("角色"), map, out _) == null)
                        Err($"地图上没有“{c.Get("角色")}”。{cardErr}");
                    if (!c.Has("到")) { Err("缺少 到=\"x,z\"。"); break; }
                    if (!TryParseCell(c.Get("到"), out var at)) Err("登场的 到 只能写坐标 x,z。");
                    else if (!at.InBounds(map)) Err($"坐标 {c.Get("到")} 在地图外。");
                    else if (!CanStand(at, map)) Err($"坐标 {c.Get("到")} 站不了人{Blocker(at, map)}。");
                    if (c.Has("面向") && !directions.ContainsKey(c.Get("面向"))) Err("登场的 面向 只能写 北/南/东/西。");
                    break;
                }

                case CommandKind.Exit:
                    // 有演员卡的角色：不在地图上也不算错（退场=保证上一镜留下的人不在画面里）
                    if (!c.Has("角色") || ActorLibrary.Find(c.Get("角色"), out _) == null) RequirePawn(c, "角色", map, Err);
                    break;

                case CommandKind.Clear:
                    SetDressing.CheckRect(c, map, Err);
                    if (c.Has("只清") && c.Get("只清") != "岩石" && c.Get("只清") != "污渍" && c.Get("只清") != "高草" && !SetDressing.IsDefList(c.Get("只清"))) Err("只清 只能写 物品 defName（可用 | 隔开几个）、 岩石（天然岩石、矿脉、远古遗物）、污渍（灰尘碎石血迹等）或 高草（野草灌木，树和作物不动）。");
                    break;

                case CommandKind.Roof:
                    if (c.Has("区域")) SetDressing.CheckRect(c, map, Err);
                    else if (!TryParseCell(c.Get("到"), out _)) Err("屋顶 要写 区域=\"x1,z1,x2,z2\" 或 到=\"x,z\"。");
                    if (c.Has("状态") && c.Get("状态") != "盖" && c.Get("状态") != "拆") Err("屋顶 的 状态 写 盖 或 拆。");
                    if (c.Has("类型") && SetDressing.RoofDefOf(c.Get("类型")) == null) Err("屋顶 的 类型 写 薄（盖的屋顶）或 厚（山岩顶）。");
                    break;

                case CommandKind.Terrain:
                    SetDressing.CheckRect(c, map, Err);
                    if (SetDressing.FindTerrain(c.Get("类型")) == null)
                        Err($"找不到地形“{c.Get("类型")}”。可以写：{SetDressing.TerrainNames}，或地形的英文 defName。");
                    break;

                case CommandKind.Plant:
                    SetDressing.CheckRect(c, map, Err);
                    if (SetDressing.FindPlant(c.Get("植物")) == null)
                        Err($"找不到植物“{c.Get("植物")}”。可以写：{SetDressing.PlantNames}，或植物的英文 defName。");
                    if (c.Has("密度") && (!float.TryParse(c.Get("密度"), NumberStyles.Float, CultureInfo.InvariantCulture, out float d) || d < 0f || d > 1f))
                        Err("密度 要写 0 到 1 之间的小数，例如 0.3。");
                    break;

                case CommandKind.Season:
                    if (!SetDressing.TryParseSeason(c.Get("季节"), out _)) Err("季节 只能写：春、夏、秋、冬。");
                    break;

                case CommandKind.Prosthetic:
                    RequirePawn(c, "角色", map, Err);
                    if (!c.Has("类型") || !prosthetics.ContainsKey(c.Get("类型"))) Err("类型 只能写：铁钩、长钉、无（卸下）。");
                    if (c.Has("给")) { if (prosthetics.TryGetValue(c.Get("类型") ?? "", out var pk) && pk != null) Err("给 只在 类型=无（卸下）时用：卸下来的钩子/长钉到这个人手里。"); RequirePawn(c, "给", map, Err); }
                    break;

                case CommandKind.Hour:
                    if (!float.TryParse(c.Get("小时") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out float h) || h < 0f || h >= 24f)
                        Err("小时 要写 0 到 23 之间的数字，例如 小时=\"14\"。");
                    break;

                default:
                    PerformanceCommands.Check(c, map, Err);
                    break;
            }
            if (c.kind == CommandKind.Walk)
            {
                if (c.Has("到达") && !Script.TryParseSeconds(c.Get("到达"), out _)) Err("到达 写剧本里的秒数，例如 到达=\"12.5\"（在 12.5 秒时走到）。");
                if (c.Has("速度") && (!float.TryParse(c.Get("速度"), NumberStyles.Float, CultureInfo.InvariantCulture, out float sp) || sp <= 0f)) Err("速度 写每秒走几格，例如 速度=\"1.5\"。");
            }
        }

        static void CheckZoom(Cue c, System.Action<string> err)
        {
            if (!c.Has("缩放")) return;
            CameraDirector.ZoomFromWord(c.Get("缩放"), out bool ok);
            if (!ok) err("缩放 可以写：特写、近景、中景、全景、大全景、鸟瞰，或数字（2.5 最近，80 最远；数字＝画面半高多少格）。");
        }

        static void CheckSeconds(Cue c, string key, System.Action<string> err)
        {
            if (!c.Has(key)) return;
            if (!Script.TryParseSeconds(c.Get(key), out float s) || s < 0f) err($"{key}=\"{c.Get(key)}\" 不是有效的秒数。");
        }

        static void RequirePawn(Cue c, string key, Map map, System.Action<string> err)
        {
            if (!c.Has(key)) { err($"缺少 {key}。"); return; }
            FindPawn(c.Get(key), map, out string e);
            if (e != null) err(e);
        }

        static void CheckSpot(string text, Map map, System.Action<string> err, bool allowDirection)
        {
            if (!TryParseNumbers(text, out _) && TryParseFloatPair(text, out var fx, out var fz))
            {
                if (fx < 0 || fz < 0 || fx >= map.Size.x || fz >= map.Size.z) err($"坐标 {text} 在地图外。地图大小是 {map.Size.x}×{map.Size.z}。");
                return;
            }
            if (TryParseCell(text, out var cell))
            {
                if (!cell.InBounds(map)) err($"坐标 {text} 在地图外。地图大小是 {map.Size.x}×{map.Size.z}。");
                return;
            }
            if (allowDirection && directions.ContainsKey(text.Trim())) return;
            FindPawn(text, map, out string e);
            if (e != null) err(e);
        }

        // ======================= 执行 =======================

        public static void Execute(Cue c, Map map, Stage stage)
        {
            ctxMap = map;
            // 角色写“组:名字”：对组里每个人各执行一次
            if (c.kind != CommandKind.Enter && c.Has("角色") && Crowd.IsGroupRef(c.Get("角色")))
            {
                int i = 0;
                CellRect? only = c.Has("范围") && SetDressing.TryParseRect(c.Get("范围"), out var rr) ? rr : (CellRect?)null;
                foreach (var m in Crowd.Members(map, Crowd.GroupName(c.Get("角色"))))
                {
                    if (only.HasValue && !only.Value.Contains(m.Position)) continue;
                    var one = c.CloneWith("角色", m.ThingID);
                    one.index = i++;
                    Execute(one, map, stage);
                }
                return;
            }
            switch (c.kind)
            {
                case CommandKind.Camera:
                {
                    Vector3? pos = null;
                    if (c.Has("对准")) pos = SpotPosition(c.Get("对准"), map);
                    float? size = c.Has("缩放") ? CameraDirector.ZoomFromWord(c.Get("缩放"), out _) : (float?)null;
                    stage.camera.MoveTo(pos, size, Seconds(c, "用时"));
                    break;
                }

                case CommandKind.Follow:
                {
                    var p = c.Has("道具") ? null : FindPawn(c.Get("角色"), map, out _);
                    var fprop = c.Has("道具") && TryParseCell(c.Get("道具"), out var fc) ? Ride.FindProp(map, fc) : null;
                    if (p == null && fprop == null) return;
                    Vector2 off = Vector2.zero;
                    if (c.Has("偏移") && TryParseFloatPair(c.Get("偏移"), out var ox, out var oz)) off = new Vector2(ox, oz);
                    Vector2 offTo = off;
                    if (c.Has("偏移到") && TryParseFloatPair(c.Get("偏移到"), out var tx, out var tz)) offTo = new Vector2(tx, tz);
                    stage.camera.Follow(p, off, Seconds(c, "用时"), c.Has("偏移到") ? offTo : (Vector2?)null, fprop);
                    if (c.Has("缩放"))
                        stage.camera.MoveTo(null, CameraDirector.ZoomFromWord(c.Get("缩放"), out _), Seconds(c, "用时"));
                    break;
                }

                case CommandKind.Unfollow:
                    stage.camera.StopFollow();
                    break;

                case CommandKind.Walk:
                    DoWalk(c, map, stage);
                    break;

                case CommandKind.Face:
                {
                    var p = FindPawn(c.Get("角色"), map, out _);
                    if (p == null) return;
                    Procession.NoteFaceCue(p);
                    var st = stage.GetState(p);
                    SetFacing(st, c.Get("目标"), map);
                    if (!p.pather.Moving) FaceNow(p, st);
                    break;
                }

                case CommandKind.Weather:
                {
                    var def = FindWeather(c.Get("类型"));
                    var wm = map.weatherManager;
                    float fadeSecs = c.Has("渐变") && float.TryParse(c.Get("渐变"), NumberStyles.Float, CultureInfo.InvariantCulture, out var fs) ? fs : 0f;
                    if (fadeSecs > 0f)
                    {
                        // 渐变=秒数：原版过渡要 4000 tick（一分多钟），这里按秒数加速，雨慢慢下大，不一下子出现
                        wm.TransitionTo(def);
                        WeatherFade.Start(map, fadeSecs);
                    }
                    else if (IsYes(c.Get("渐变")))
                    {
                        wm.TransitionTo(def);
                    }
                    else
                    {
                        wm.curWeather = def;
                        wm.lastWeather = def;
                        wm.curWeatherAge = 100000;
                        wm.ResetSkyTargetLerpCache();
                    }
                    break;
                }

                case CommandKind.Hour:
                {
                    float target = float.Parse(c.Get("小时"), CultureInfo.InvariantCulture);
                    if (Seconds(c, "用时") > 0f) { E02.StartLapse(map, target, Seconds(c, "用时")); break; }   // 在镜头时长内匀速快进
                    float now = GenLocalDate.HourFloat(map);
                    float diff = target - now;
                    if (diff < 0f) diff += 24f;
                    int ticks = Mathf.RoundToInt(diff * GenDate.TicksPerHour);
                    if (ticks > 0) Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + ticks);
                    break;
                }

                case CommandKind.End:
                    stage.FinishScript();
                    break;

                case CommandKind.Enter:
                {
                    TryParseCell(c.Get("到"), out var at);
                    var rot = c.Has("面向") ? directions[c.Get("面向")] : Rot4.South;
                    // 有演员卡就按卡登场（同一角色的其他年龄版本会先下场）；没有卡就瞬移地图上已有的人
                    var card = ActorLibrary.Find(c.Get("角色"));
                    // 上一条拍完留下的这个人的尸体先收走（否则重拍会多出一具）
                    for (int guard = 0; guard < 10; guard++)
                    {
                        var old = ActionCommands.FindCorpse(map, c.Get("角色"));
                        if (old == null) break;
                        old.Destroy(DestroyMode.Vanish);
                    }
                    Pawn p = card != null ? ActorFactory.Place(card, map, at, rot) : FindPawnRaw(c.Get("角色"), map, out _);
                    if (p == null) return;
                    if (card == null) ActorFactory.Teleport(p, at, rot);
                    var st = stage.GetState(p);
                    st.ClearFacing();
                    st.faceDir = rot;
                    if (st.posture != PawnPosture.Standing) { st.posture = PawnPosture.Standing; st.poseOffset = Vector3.zero; }   // 上一镜的躺/坐不带进来
                    st.hideLabel = IsNoPublic(c.Get("名牌")) || c.Get("名牌") == "隐藏";
                    break;
                }

                case CommandKind.Exit:
                {
                    var p = FindPawn(c.Get("角色"), map, out _);
                    if (p != null) ActorFactory.Remove(p);
                    break;
                }

                case CommandKind.Clear: SetDressing.Clear(c, map); break;
                case CommandKind.Roof: SetDressing.Roof(c, map); break;
                case CommandKind.Terrain: SetDressing.Terrain(c, map); break;
                case CommandKind.Plant: SetDressing.Plant(c, map); break;
                case CommandKind.Season: SetDressing.SetSeason(c, map); break;

                case CommandKind.Prosthetic:
                {
                    var p = FindPawn(c.Get("角色"), map, out _);
                    if (p == null) return;
                    // 卸下 + 给=某人：原来装着的钩子/长钉变成那人手里的物品（E05 SH92 布里蒙达给巴尔塔萨解钩子），不凭空消失
                    Pawn to = c.Has("给") ? FindPawn(c.Get("给"), map, out _) : null;
                    string itemDef = null;
                    if (to != null && prosthetics[c.Get("类型")] == null)
                    {
                        var partP = ActorFactory.FindPart(p, c.Get("部位") ?? "左手");
                        var cur = partP == null ? null : p.health.hediffSet.hediffs.FirstOrDefault(h => h.Part == partP && h.def.defName.StartsWith("MD_Iron"));
                        if (cur != null) itemDef = cur.def.defName == "MD_IronSpike" ? "MD_Item_Espigao" : "MD_Item_Gancho";
                    }
                    SwapProsthetic(p, c.Get("部位") ?? "左手", prosthetics[c.Get("类型")]);
                    if (to != null && itemDef != null && DefDatabase<ThingDef>.GetNamedSilentFail(itemDef) is ThingDef idf)
                    {
                        Held.Recover(to); Held.Forget(to);
                        to.carryTracker.DestroyCarriedThing();
                        var it = ThingMaker.MakeThing(idf);
                        to.carryTracker.innerContainer.TryAdd(it);
                        Held.Set(to, it);
                        to.rotationTracker.FaceCell(p.Position);
                        if (stage != null) Performance.StartAnim(to, stage.GetState(to), "伸手", 0f, Rot4.Invalid);
                    }
                    break;
                }

                default:
                    PerformanceCommands.Execute(c, map, stage);
                    break;
            }
        }

        static void DoWalk(Cue c, Map map, Stage stage)
        {
            var p = FindPawn(c.Get("角色"), map, out _);
            if (p == null) return;
            Tail.Stop(p);   // 剧本单独让他走：不再尾随
            var st = stage.GetState(p);
            st.ClearFacing();

            IntVec3 dest;
            var toText = c.Get("到");
            if (toText == null && TryParseFloatPair(c.Get("偏移"), out var odx, out var odz))
            {
                // 相对自己走：找离目标最近的能站的格子
                dest = (p.Position + new IntVec3(Mathf.RoundToInt(odx), 0, Mathf.RoundToInt(odz))).ClampInsideMap(map);
                if (!dest.Standable(map)) CellFinder.TryFindRandomCellNear(dest, map, 3, x => x.Standable(map), out dest);
                if (!dest.IsValid) return;
            }
            else if (!TryParseCell(toText, out dest))
            {
                // 走到另一个角色身边，并面向他/她
                var other = FindPawn(toText, map, out _);
                if (other == null) return;
                dest = CellNextTo(other, p, map);
                st.faceTarget = other;
            }
            if (c.Has("面向")) SetFacing(st, c.Get("面向"), map);

            // 动物开不了门：沿路关着的门先替它打开（骑着人的骡子过大门）
            if (!p.RaceProps.Humanlike && !p.CanReach(dest, PathEndMode.OnCell, Danger.Deadly)) WayClear.OpenDoors(p.Position, dest, map);
            if (!p.CanReach(dest, PathEndMode.OnCell, Danger.Deadly))
            {
                WayClear.Problem($"{c.Where}：{p.LabelShort} 走不到 {dest.x},{dest.z}（路被挡住了），留在原地没动。");
                return;
            }

            var job = JobMaker.MakeJob(JobDefOf.Goto, dest);
            job.locomotionUrgency = c.Has("步态") ? gaits[c.Get("步态")] : LocomotionUrgency.Jog;
            // 速度：每秒几格（固定）；到达：在剧本第几秒走到（导演边走边调速）
            st.fixedTicksPerCell = c.Has("速度") && float.TryParse(c.Get("速度"), NumberStyles.Float, CultureInfo.InvariantCulture, out float cps) && cps > 0f ? 60f / cps : 0f;
            st.ticksPerCell = st.fixedTicksPerCell;
            st.arriveTick = 0; st.arriveBase = 0f;
            if (c.Has("到达") && Script.TryParseSeconds(c.Get("到达"), out float arrive) && stage.runner != null)
            {
                int arriveAt = Find.TickManager.TicksGame + Mathf.Max(1, Mathf.RoundToInt(arrive * 60f) - stage.runner.elapsed);
                st.arriveTick = arriveAt;
                float dist = (dest - p.Position).LengthHorizontal * 1.1f;
                st.ticksPerCell = Mathf.Clamp((arriveAt - Find.TickManager.TicksGame) / Mathf.Max(1f, dist), 3f, 600f);
            }
            stage.GiveDirectedJob(p, job);
        }

        /// <summary>换义肢：先摘掉这个部位上原有的铁钩/长钉，再装新的；“无”就是空着的断腕。</summary>
        static void SwapProsthetic(Pawn p, string partName, string hediffDefName)
        {
            var part = ActorFactory.FindPart(p, partName);
            if (part == null) { Log.Warning($"[导演] {p.LabelShort} 没有部位 {partName}"); return; }
            foreach (var h in p.health.hediffSet.hediffs.Where(h => h.Part == part && h.def.defName.StartsWith("MD_")).ToList())
                p.health.RemoveHediff(h);
            if (hediffDefName == null)
            {
                if (!p.health.hediffSet.PartIsMissing(part))
                {
                    var missing = (Hediff_MissingPart)HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart, p, part);
                    missing.IsFresh = false;
                    p.health.AddHediff(missing, part);
                }
            }
            else
            {
                // 断腕上不能直接加东西：先把这个部位“恢复”，再装义肢
                if (p.health.hediffSet.PartIsMissing(part)) p.health.RestorePart(part, null, true);
                p.health.AddHediff(DefDatabase<HediffDef>.GetNamed(hediffDefName), part);
            }
            p.Drawer.renderer.SetAllGraphicsDirty();
        }

        static IntVec3 CellNextTo(Pawn target, Pawn walker, Map map)
        {
            var best = target.Position;
            float bestDist = float.MaxValue;
            foreach (var cell in GenAdj.CellsAdjacent8Way(target))
            {
                if (!cell.InBounds(map) || !cell.Standable(map)) continue;
                if (cell.GetFirstPawn(map) is Pawn other && other != walker) continue;
                float d = cell.DistanceToSquared(walker.Position);
                // 优先站在正侧面（不站斜角），看起来更像在对话
                if (cell.x != target.Position.x && cell.z != target.Position.z) d += 2f;
                if (d < bestDist) { bestDist = d; best = cell; }
            }
            return best;
        }

        static void SetFacing(ActorState st, string text, Map map)
        {
            st.ClearFacing();
            text = text.Trim();
            if (TryParseCell(text, out var cell)) st.faceTarget = cell;
            else if (directions.TryGetValue(text, out var rot)) st.faceDir = rot;
            else
            {
                var p = FindPawn(text, map, out _);
                if (p != null) st.faceTarget = p;
            }
        }

        static void FaceNow(Pawn p, ActorState st)
        {
            if (st.faceTarget.IsValid && st.faceTarget.Cell != p.Position) p.rotationTracker.FaceTarget(st.faceTarget);
            else if (st.faceDir.IsValid) p.Rotation = st.faceDir;
        }

        static Vector3 SpotPosition(string text, Map map)
        {
            if (TryParseFloatPair(text, out var fx, out var fz)) return new Vector3(fx + 0.5f, 0f, fz + 0.5f);
            if (TryParseCell(text, out var cell)) return cell.ToVector3Shifted();
            var p = FindPawn(text, map, out _);
            return p != null ? p.DrawPos : CameraDirector.CurrentRootPos();
        }

        static float Seconds(Cue c, string key)
        {
            if (!c.Has(key)) return 0f;
            return Script.TryParseSeconds(c.Get(key), out float s) ? s : 0f;
        }

        static bool IsYes(string v) => v != null && (v.Trim() == "是" || v.Trim().ToLowerInvariant() == "true");
        public static bool IsYesPublic(string v) => IsYes(v);
        public static bool IsNoPublic(string v) => v != null && (v.Trim() == "否" || v.Trim() == "无" || v.Trim().ToLowerInvariant() == "false");

        // ======================= 工具 =======================

        /// <summary>坐标“x,z”，或锚点名（“名字”“名字+dx,dz”）。</summary>
        /// <summary>能站人，或者是床（躺上去的人登场、走到床上）。</summary>
        /// <summary>说清楚那格被什么占着，方便改坐标（如“（被 橄榄树 占着）”）。</summary>
        public static string Blocker(IntVec3 c, Map map)
        {
            if (!c.InBounds(map)) return "";
            var names = new List<string>();
            foreach (var t in c.GetThingList(map))
                if (t.def.passability != Traversability.Standable && !names.Contains(t.LabelNoCount)) names.Add(t.LabelNoCount);
            if (names.Count == 0 && c.GetTerrain(map)?.passability == Traversability.Impassable) names.Add(c.GetTerrain(map).label);
            return names.Count == 0 ? "" : $"（被 {string.Join("、", names)} 占着）";
        }

        public static bool CanStand(IntVec3 c, Map map) => c.InBounds(map) && (c.Standable(map) || c.GetEdifice(map) is Building_Bed || (c.GetEdifice(map) is Building sb && sb.def.building != null && sb.def.building.isSittable));   // 长凳、椅子上可以坐人

        public static bool TryParseCell(string text, out IntVec3 cell)
        {
            if (TryParseNumbers(text, out cell)) return true;
            return Anchors.TryResolve(ctxMap, text, out cell);
        }

        /// <summary>两个数（可带小数），如“75,76.5”。</summary>
        public static bool TryParseFloatPair(string text, out float x, out float z)
        {
            x = z = 0f;
            if (text == null) return false;
            var parts = text.Replace('，', ',').Split(',');
            return parts.Length == 2
                && float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                && float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out z);
        }

        public static bool TryParseNumbers(string text, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (text == null) return false;
            var parts = text.Replace('，', ',').Split(',');
            if (parts.Length != 2) return false;
            if (int.TryParse(parts[0].Trim(), out int x) && int.TryParse(parts[1].Trim(), out int z))
            {
                cell = new IntVec3(x, 0, z);
                return true;
            }
            return false;
        }

        static WeatherDef FindWeather(string name)
        {
            if (name == null) return null;
            name = name.Trim();
            if (weatherAlias.TryGetValue(name, out var defName)) name = defName;
            return DefDatabase<WeatherDef>.GetNamedSilentFail(name)
                ?? DefDatabase<WeatherDef>.AllDefs.FirstOrDefault(w => w.label == name);
        }

        /// <summary>按名字找地图上的角色：可以写昵称、名、姓或全名。</summary>
        public static Pawn FindPawn(string name, Map map, out string error)
        {
            if (Crowd.IsGroupRef(name))
            {
                // 检查时：组要么剧本前面会生成，要么地图上已经有
                var g = Crowd.GroupName(name);
                var members = Crowd.Members(map, g);
                error = Crowd.plannedGroups.Contains(g) || members.Count > 0 ? null
                    : $"没有叫“{g}”的群演组。先用 <群演 组=\"{g}\" …/> 生成。";
                // 目标、对象 写组时：取组里第一个人（单人组就是这个人）
                return members.FirstOrDefault();
            }
            var p = FindPawnRaw(name, map, out error);
            if (p == null && error != null && checkingTick >= 0 && name != null
                && plannedEntrances.TryGetValue(name.Trim(), out int enterTick))
            {
                if (enterTick <= checkingTick) error = null; // 剧本前面会让他/她登场
                else error = $"“{name}”在 {Script.FormatTime(enterTick)} 才登场，这里还用不了。";
            }
            return p;
        }

        public static Pawn FindPawnRaw(string name, Map map, out string error)
        {
            error = null;
            name = name?.Trim();
            if (string.IsNullOrEmpty(name)) { error = "角色名是空的。"; return null; }

            // “@x,z”：站在这一格（或旁边一格）的人或动物，布景里放的没名字的驴、马用它
            if (name.StartsWith("@") || name.StartsWith("＠"))
            {
                if (!TryParseCell(name.Substring(1), out var at)) { error = $"“{name}”：@ 后面写坐标，例如 @148,68。"; return null; }
                var near = map.mapPawns.AllPawnsSpawned.Where(p => p.Position.DistanceTo(at) <= 1.5f).OrderBy(p => p.Position.DistanceToSquared(at)).FirstOrDefault();
                if (near == null) error = $"{name.Substring(1)} 一带没有人或动物。";
                return near;
            }
            // 先按卡名找（例如“巴尔塔萨-39”），再按名字找
            var stage = Stage.Instance;
            var byId = map.mapPawns.AllPawnsSpawned.FirstOrDefault(p => p.ThingID == name);
            if (byId != null) return byId;
            var byCard = map.mapPawns.AllPawnsSpawned.Where(p => string.Equals(stage?.CardOf(p), name, System.StringComparison.OrdinalIgnoreCase)).ToList();
            if (byCard.Count == 1) return byCard[0];
            var matches = map.mapPawns.AllPawnsSpawned.Where(p => NameMatches(p, name)).ToList();
            if (matches.Count == 1) return matches[0];
            if (matches.Count > 1)
            {
                error = $"有 {matches.Count} 个角色都叫“{name}”，请写全名或改成不重名。";
                return null;
            }
            var known = map.mapPawns.AllPawnsSpawned.Where(p => p.RaceProps.Humanlike)
                .Select(p => p.Name?.ToStringShort ?? p.LabelShort).Take(30);
            error = $"地图上找不到角色“{name}”。地图上的人有：{string.Join("、", known)}。";
            return null;
        }

        public static bool NameMatchesPublic(Pawn p, string name) => !string.IsNullOrEmpty(name) && NameMatches(p, name.Trim());

        static bool NameMatches(Pawn p, string name)
        {
            bool Eq(string s) => !string.IsNullOrEmpty(s) && string.Equals(s.Trim(), name, System.StringComparison.OrdinalIgnoreCase);
            if (p.Name is NameTriple t)
                return Eq(t.Nick) || Eq(t.First) || Eq(t.Last) || Eq(t.ToStringFull) || Eq(t.ToStringShort);
            if (p.Name != null && (Eq(p.Name.ToStringShort) || Eq(p.Name.ToStringFull))) return true;
            return Eq(p.LabelShort);
        }
    }
}
