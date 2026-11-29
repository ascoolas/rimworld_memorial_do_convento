using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 锚点：地图上有名字的格子（如 M2_Crowd_Front），随存档保存。
    /// 剧本里所有写坐标的地方都可以写锚点名，或“锚点名+dx,dz”做偏移。布景微调后只改锚点，不用改剧本。
    /// </summary>
    public class MapComponent_Anchors : MapComponent
    {
        public Dictionary<string, IntVec3> anchors = new Dictionary<string, IntVec3>();

        public MapComponent_Anchors(Map map) : base(map) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref anchors, "anchors", LookMode.Value, LookMode.Value);
            if (anchors == null) anchors = new Dictionary<string, IntVec3>();
        }
    }

    public static class Anchors
    {
        /// <summary>检查剧本时：剧本前面会定义的锚点（名字 → 坐标文字）。</summary>
        public static readonly Dictionary<string, string> planned = new Dictionary<string, string>();

        public static MapComponent_Anchors Of(Map map) => map?.GetComponent<MapComponent_Anchors>();

        public static void Set(Map map, string name, IntVec3 cell)
        {
            var c = Of(map);
            if (c != null) c.anchors[name.Trim()] = cell;
        }

        public static bool Remove(Map map, string name) => Of(map)?.anchors.Remove(name.Trim()) ?? false;

        /// <summary>“名字”或“名字+dx,dz”/“名字-dx,dz”。</summary>
        public static bool TryResolve(Map map, string text, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null || string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim().Replace('，', ',').Replace('＋', '+');
            string name = text;
            IntVec3 offset = IntVec3.Zero;
            // “名字+dx,dz” 或 “名字-dx,dz”（- 是 dx 的负号）
            var m = System.Text.RegularExpressions.Regex.Match(text, @"^(.+?)\s*([+-])\s*(-?\d+)\s*,\s*(-?\d+)$");
            if (m.Success)
            {
                name = m.Groups[1].Value.Trim();
                int dx = int.Parse(m.Groups[3].Value), dz = int.Parse(m.Groups[4].Value);
                if (m.Groups[2].Value == "-") dx = -dx;
                offset = new IntVec3(dx, 0, dz);
            }
            var comp = Of(map);
            if (comp != null && comp.anchors.TryGetValue(name, out var c)) { cell = c + offset; return true; }
            if (planned.TryGetValue(name, out var t) && Commands.TryParseNumbers(t, out c)) { cell = c + offset; return true; }
            return false;
        }

        public static string ListText(Map map)
        {
            var comp = Of(map);
            if (comp == null || comp.anchors.Count == 0) return "";
            var sb = new StringBuilder();
            foreach (var kv in comp.anchors.OrderBy(k => k.Key))
                sb.AppendLine($"  <锚点 名=\"{kv.Key}\" 到=\"{kv.Value.x},{kv.Value.z}\"/>");
            return sb.ToString();
        }

        /// <summary>写剧本时在地图上显示锚点名（开拍后不显示）。</summary>
        public static void DrawLabels(Map map)
        {
            var comp = Of(map);
            if (comp == null || comp.anchors.Count == 0) return;
            Text.Font = GameFont.Tiny;
            foreach (var kv in comp.anchors)
            {
                var v = kv.Value.ToVector3Shifted().MapToUIPosition();
                var size = Text.CalcSize("◆ " + kv.Key);
                var rect = new Rect(v.x - size.x / 2f, v.y - size.y / 2f, size.x + 4f, size.y);
                Widgets.DrawBoxSolid(rect, new Color(0.1f, 0.2f, 0.4f, 0.7f));
                GUI.color = new Color(0.7f, 0.9f, 1f);
                Widgets.Label(rect.ContractedBy(2f, 0f), "◆ " + kv.Key);
                GUI.color = Color.white;
            }
            Text.Font = GameFont.Small;
        }
    }
}
