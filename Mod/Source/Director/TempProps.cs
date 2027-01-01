using System.Collections.Generic;
using System.Linq;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 镜头剧本里 <放置> 的东西只属于这条戏：下一条剧本开拍、或按“停止”时收走，不留在布景上
    /// （SH31 的修道院蓝图、SH39a 的宴桌、补光……）。布景剧本放的不受影响；要留下就写 临时="否"。
    /// </summary>
    public static class TempProps
    {
        static readonly List<Thing> things = new List<Thing>();

        public static void Add(Thing t)
        {
            if (t == null) return;
            things.Add(t);
            if (t is Building_MDProp b) b.scriptOnly = true;
        }

        /// <summary>这一条剧本自己放的东西。</summary>
        public static bool Has(Thing t) => t != null && things.Contains(t);

        public static void Clear(Map map)
        {
            var mine = things.ToList(); things.Clear();   // 先倒空再收：收的途中万一出错，也不会每次开拍都卡在同一件上
            foreach (var t in mine) if (t != null && !t.Destroyed) t.Destroy(DestroyMode.Vanish);
            if (map == null) return;
            // 读档后列表没了：多层道具身上带着记号，照样收走（连同挂在上面的桨）
            var all = map.listerThings.AllThings.OfType<Building_MDProp>().ToList();
            foreach (var b in all.Where(x => x.scriptOnly && !x.Destroyed).ToList())
            {
                foreach (var hang in all.Where(x => x.Carrier == b && !x.Destroyed).ToList()) hang.Destroy(DestroyMode.Vanish);
                if (!b.Destroyed) b.Destroy(DestroyMode.Vanish);
            }
        }
    }
}
