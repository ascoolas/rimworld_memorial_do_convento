using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 牲口过门 + 走位失败要让人看见。
    /// 动物自己开不了门：骑骡走到关着的大门前会原地不动（2026-12-24 SH63）。走位前沿路把关着的门打开并保持开着。
    /// </summary>
    public static class WayClear
    {
        static readonly List<string> problems = new List<string>();

        public static void Clear() => problems.Clear();

        /// <summary>这一条里没做成的走位：先记日志，录完再弹出来（不挡画面）。</summary>
        public static void Problem(string text)
        {
            Log.Warning("[导演] " + text);
            if (!problems.Contains(text)) problems.Add(text);
        }

        /// <summary>每帧：拍完、录像也停了，才把问题显示出来。</summary>
        public static void Update(Stage stage)
        {
            if (problems.Count == 0 || stage.Busy) return;
            var text = "[导演] 这一条有走位没做成，录像先别用：\n\n" + string.Join("\n", problems);
            problems.Clear();
            Find.WindowStack.Add(new Dialog_MessageBox(text));
        }

        public static void SetHeldOpen(Building_Door door, bool open)
        {
            AccessTools.Field(typeof(Building_Door), "holdOpenInt")?.SetValue(door, open);
            if (open) AccessTools.Method(typeof(Building_Door), "DoorOpen")?.Invoke(door, new object[] { 60 });
            else AccessTools.Method(typeof(Building_Door), "DoorTryClose")?.Invoke(door, null);
            door.Map?.reachability.ClearCache();   // 门本来就开着、只是改成“保持开着”时，原版不会重算能不能走通
        }

        /// <summary>从 from 到 to 找一条能走的路，把路上关着的门（连同并排的另一扇）打开。找不到路就什么也不动。</summary>
        public static bool OpenDoors(IntVec3 from, IntVec3 to, Map map)
        {
            var prev = new Dictionary<IntVec3, IntVec3> { [from] = from };
            var queue = new Queue<IntVec3>();
            queue.Enqueue(from);
            while (queue.Count > 0 && !prev.ContainsKey(to))
            {
                var c = queue.Dequeue();
                foreach (var d in GenAdj.CardinalDirections)
                {
                    var n = c + d;
                    if (!n.InBounds(map) || prev.ContainsKey(n) || !n.Walkable(map)) continue;
                    prev[n] = c;
                    queue.Enqueue(n);
                }
            }
            if (!prev.ContainsKey(to)) return false;
            bool any = false;
            for (var c = to; ; c = prev[c])
            {
                if (c.GetEdifice(map) is Building_Door door)
                {
                    SetHeldOpen(door, true); any = true;
                    foreach (var d in GenAdj.CardinalDirections)
                        if ((c + d).InBounds(map) && (c + d).GetEdifice(map) is Building_Door twin) SetHeldOpen(twin, true);
                }
                if (c == from) break;
            }
            return any;
        }
    }
}
