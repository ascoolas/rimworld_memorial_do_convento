using System;
using System.Collections.Generic;
using System.Globalization;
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
                    if (t == null) err($"找不到群演模板“{c.Get("模板")}”。现有模板：{CrowdTemplate.Names}（在 Mod/Crowds 文件夹里）。");
                    else foreach (var e in t.Check()) err(e);
                    if (!int.TryParse(c.Get("数量") ?? "", out int n) || n < 1 || n > 300) err("数量 写 1 到 300 的整数。");
                    if (!SetDressing.TryParseRect(c.Get("区域"), out var rect)) err("区域 写 \"x1,z1,x2,z2\"。");
                    else if (!rect.InBounds(map)) err($"区域 {c.Get("区域")} 超出地图。");
                    if (c.Has("面向") && !Commands.TryDirection(c.Get("面向"), out _)) err($"面向 只能写 {Commands.DirectionNames}。");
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
                    break;

                case CommandKind.Bubble:
                    RequireWho(c, map, err);
                    if (!Performance.BubbleKnown(c.Get("类型"))) err($"类型 可以写：{Performance.BubbleNames}。");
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
                    break;

                case CommandKind.Place:
                {
                    var def = DefDatabase<ThingDef>.GetNamedSilentFail(c.Get("物品") ?? "");
                    if (def == null) err($"找不到物品“{c.Get("物品")}”（要写英文 defName，例如 Campfire、TorchLamp、Stool）。");
                    if (!c.Has("到") || !Commands.TryParseCell(c.Get("到"), out var at)) err("放置的 到 要写坐标 x,z 或锚点名。");
                    else if (!at.InBounds(map)) err($"坐标 {c.Get("到")} 在地图外。");
                    if (c.Has("材料") && DefDatabase<ThingDef>.GetNamedSilentFail(c.Get("材料")) == null) err($"找不到材料 {c.Get("材料")}。");
                    if (c.Has("面向") && !Commands.TryDirection(c.Get("面向"), out _)) err($"面向 只能写 {Commands.DirectionNames}。");
                    break;
                }
            }
        }

        static void RequireWho(Cue c, Map map, Action<string> err)
        {
            if (!c.Has("角色")) { err("缺少 角色（可以写 组:名字）。"); return; }
            Commands.FindPawn(c.Get("角色"), map, out var e);
            if (e != null) err(e);
        }

        public static void Execute(Cue c, Map map, Stage stage)
        {
            switch (c.kind)
            {
                case CommandKind.Anchor:
                    if (Commands.IsYesPublic(c.Get("删除"))) Anchors.Remove(map, c.Get("名"));
                    else if (Commands.TryParseNumbers(c.Get("到"), out var a)) Anchors.Set(map, c.Get("名"), a);
                    break;

                case CommandKind.Crowd:
                {
                    var t = CrowdTemplate.Find(c.Get("模板"));
                    if (t == null || !SetDressing.TryParseRect(c.Get("区域"), out var rect)) return;
                    int n = int.Parse(c.Get("数量"));
                    int seed = int.TryParse(c.Get("种子") ?? "", out var s) ? s : c.Get("组").GetHashCode();
                    float spacing = float.TryParse(c.Get("间距") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var sp) ? sp : 1f;
                    Commands.TryDirection(c.Get("面向"), out var face);
                    Crowd.Spawn(map, c.Get("组"), t, n, rect, seed, c.Has("面向") ? face : Rot4.Invalid, spacing);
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
                    if (c.Has("面向") && Commands.TryDirection(c.Get("面向"), out var rot)) { st.ClearFacing(); st.faceDir = rot; p.Rotation = rot; }
                    Performance.SetPose(p, st, c.Get("类型"));
                    break;
                }

                case CommandKind.Bubble:
                {
                    var p = Commands.FindPawn(c.Get("角色"), map, out _);
                    if (p == null) return;
                    var to = c.Has("对象") ? Commands.FindPawn(c.Get("对象"), map, out _) : null;
                    Performance.Bubble(p, c.Get("类型"), to);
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
                    Performance.StartAnim(p, st, c.Get("类型"), Commands.SecondsOf(c, "用时"), c.Has("方向") ? dir : Rot4.Invalid);
                    break;
                }

                case CommandKind.Place:
                {
                    var def = DefDatabase<ThingDef>.GetNamedSilentFail(c.Get("物品"));
                    if (def == null || !Commands.TryParseCell(c.Get("到"), out var at)) return;
                    ThingDef stuff = def.MadeFromStuff ? (DefDatabase<ThingDef>.GetNamedSilentFail(c.Get("材料") ?? "") ?? GenStuff.DefaultStuffFor(def)) : null;
                    var thing = ThingMaker.MakeThing(def, stuff);
                    Commands.TryDirection(c.Get("面向"), out var rot);
                    if (thing.def.CanHaveFaction) thing.SetFaction(Faction.OfPlayer);
                    GenSpawn.Spawn(thing, at, map, c.Has("面向") ? rot : Rot4.North, WipeMode.Vanish);
                    var fuel = thing.TryGetComp<CompRefuelable>();
                    if (fuel != null && !Commands.IsNoPublic(c.Get("燃料"))) fuel.Refuel(fuel.Props.fuelCapacity);
                    break;
                }
            }
        }
    }
}
