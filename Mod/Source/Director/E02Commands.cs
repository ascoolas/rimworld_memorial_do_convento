using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>第二集新指令的检查和执行：扔、脚印、跳舞、绑、游行。</summary>
    public static class E02Commands
    {
        static float F(Cue c, string key, float def) =>
            float.TryParse(c.Get(key) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;

        static bool Point(string text, out Vector3 v)
        {
            v = default;
            if (Commands.TryParseFloatPair(text, out var x, out var z)) { v = new Vector3(x + 0.5f, 0f, z + 0.5f); return true; }
            if (Commands.TryParseCell(text, out var cell)) { v = cell.ToVector3Shifted(); return true; }
            return false;
        }

        public static ThingDef FilthDef(string name)
        {
            switch ((name ?? "").Trim())
            {
                case "": case "灰": case "黑灰": return ThingDefOf.Filth_Ash;
                case "泥": case "泥巴": return DefDatabase<ThingDef>.GetNamedSilentFail("Filth_Dirt");
                case "血": return ThingDefOf.Filth_Blood;
            }
            return DefDatabase<ThingDef>.GetNamedSilentFail(name.Trim());
        }

        public static void Check(Cue c, Map map, Action<string> err)
        {
            void Who(string key = "角色")
            {
                if (!c.Has(key)) { err($"缺少 {key}。"); return; }
                Commands.FindPawn(c.Get(key), map, out var e);
                if (e != null) err(e);
            }
            switch (c.kind)
            {
                case CommandKind.Throw:
                    Who();
                    if (!c.Has("物品")) err("缺少 物品（扔什么，例如 MD_Melancia_Fatia）。");
                    else if (ActorFactory.PickDef(c.Get("物品")) == null) err($"找不到物品 {c.Get("物品")}。");
                    if (c.Has("目标")) Who("目标");
                    else if (!Point(c.Get("到"), out _)) err("写 到（落点坐标）或 目标（扔向谁）。");
                    break;
                case CommandKind.Prints:
                    Who();
                    if (FilthDef(c.Get("类型")) == null) err($"类型 写 灰（默认）、泥、血，或污物英文 defName（找不到 {c.Get("类型")}）。");
                    break;
                case CommandKind.Dance:
                    Who();
                    break;
                case CommandKind.Bind:
                    Who();
                    if (!Commands.IsYesPublic(c.Get("松开")))
                    {
                        if (!Commands.TryParseCell(c.Get("到"), out var cell)) err("到 写火刑柱（柴堆）所在的任一格或锚点名。");
                        else if (!cell.InBounds(map)) err($"{c.Get("到")} 在地图外。");
                        // 柱子常常是同一个剧本开头 <放置> 的，检查时还不在地图上，所以这里不查；开拍时找不到柱子会在日志里说
                    }
                    break;
                case CommandKind.Procession:
                    if (Commands.IsYesPublic(c.Get("停"))) break;
                    if (!c.Has("队列")) err("缺少 队列：按先后写几组人或角色，用 ; 隔开，例如 队列=\"组:修士;组:法官;组:罪人\"。");
                    foreach (var part in (c.Get("队列") ?? "").Split(new[] { ';', '；', '|' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        Commands.FindPawn(part.Trim(), map, out var e);
                        if (e != null) err("队列：" + e);
                    }
                    if (!Procession.TryParseRoute(c.Get("路线"), out _)) err("路线 写至少两个点 \"x,z;x,z;…\"（可写锚点名）；首尾写同一个点就是闭合环线，可以一直绕。");
                    if (c.Has("速度") && F(c, "速度", -1f) <= 0f) err("速度 写每秒走几格，例如 0.8。");
                    if (c.Has("间距") && F(c, "间距", -1f) <= 0f) err("间距 写前后两排隔几格，例如 1.5。");
                    if (c.Has("列") && (F(c, "列", -1f) < 1f || F(c, "列", -1f) > 6f)) err("列 写一排几个人（1–6）。");
                    if (c.Has("排法") && c.Get("排法") != "原地") err("排法 只能写 原地（开场站哪儿就从哪儿走，不重排队形）。");
                    if (c.Get("排法") == "原地" && c.Has("列")) err("排法=原地 时不要写 列：队形就是开场摆好的样子。");
                    if (c.Has("反应"))
                        foreach (var part in c.Get("反应").Split(new[] { ';', '；', '|' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            Commands.FindPawn(part.Trim(), map, out var e);
                            if (e != null) err("反应：" + e);
                        }
                    break;
            }
        }

        public static void Execute(Cue c, Map map, Stage stage)
        {
            Pawn P(string key = "角色") => Commands.FindPawn(c.Get(key), map, out _);
            switch (c.kind)
            {
                case CommandKind.Throw:
                {
                    var p = P(); if (p == null) return;
                    Vector3 to;
                    if (c.Has("目标")) { var t = P("目标"); if (t == null) return; to = t.DrawPos + new Vector3(Rand.Range(-0.3f, 0.3f), 0f, Rand.Range(-0.3f, 0.3f)); }
                    else if (!Point(c.Get("到"), out to)) return;
                    var item = ActionCommands.MakeItem(c.Get("物品"), c.Get("材料"), 1);
                    if (item == null) return;
                    var st = stage.GetState(p);
                    var d = to - p.DrawPos;
                    var rot = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? (d.x > 0 ? Rot4.East : Rot4.West) : (d.z > 0 ? Rot4.North : Rot4.South);
                    st.ClearFacing(); st.faceDir = rot; p.Rotation = rot;
                    Performance.StartAnim(p, st, "伸手", 0.5f, rot);
                    float dist = d.MagnitudeHorizontal();
                    E02.Throw(p, item, to, c.Has("用时") ? Commands.SecondsOf(c, "用时") : Mathf.Clamp(dist / 8f, 0.35f, 1.5f),
                              F(c, "高度", Mathf.Clamp(dist * 0.25f, 0.5f, 3f)), !Commands.IsNoPublic(c.Get("留下")));
                    break;
                }
                case CommandKind.Prints:
                {
                    var p = P(); if (p == null) return;
                    E02.StartPrints(p, FilthDef(c.Get("类型")), Commands.SecondsOf(c, "用时"));
                    break;
                }
                case CommandKind.Dance:
                {
                    var p = P(); if (p == null) return;
                    E02.StartDance(p, c.Has("用时") ? Commands.SecondsOf(c, "用时") : 9999f);
                    break;
                }
                case CommandKind.Bind:
                {
                    var p = P(); if (p == null) return;
                    if (Commands.IsYesPublic(c.Get("松开"))) { Stake.Release(p); break; }
                    if (!Commands.TryParseCell(c.Get("到"), out var cell)) return;
                    var pyre = cell.InBounds(map) ? cell.GetThingList(map).OfType<Building_Pyre>().FirstOrDefault() : null;
                    if (pyre == null) { Log.Warning($"[导演] <绑>：{c.Get("到")} 上没有火刑柱 MD_Pyre（要先 <放置 物品=\"MD_Pyre\">）。"); return; }
                    Stake.Bind(p, pyre);
                    break;
                }
                case CommandKind.Procession:
                {
                    string name = c.Get("名") ?? "游行";
                    if (Commands.IsYesPublic(c.Get("停"))) { Procession.Stop(c.Has("名") ? name : null); break; }
                    if (!Procession.TryParseRoute(c.Get("路线"), out var route)) return;
                    var pawns = Procession.ParseQueue(c.Get("队列"), map);
                    var watchers = c.Has("反应") ? Procession.ParseQueue(c.Get("反应"), map) : new List<Pawn>();
                    Procession.Start(map, name, pawns, route, F(c, "速度", 0.8f), F(c, "间距", 1.5f), Mathf.RoundToInt(F(c, "列", 2f)), F(c, "起点", 0f), watchers, c.Get("排法") == "原地");
                    break;
                }
            }
        }
    }
}
