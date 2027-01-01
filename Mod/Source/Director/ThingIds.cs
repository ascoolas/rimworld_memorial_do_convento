using System.Collections.Generic;
using System.Linq;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 名字以数字结尾的自制物件（壁毯 MD_Tapecaria_Tobias_1、脚手架 MD_Andaime_2……）：存档里写的是“名字+编号”，
    /// 原版读档时把末尾所有数字都当编号，名字里的那一位也被算进去，于是每存读一次编号就长一位，
    /// 最后超出整数范围、读档跳红字（2027-01-01 Arend，M1_王宫_E06）。这里按真正的名字把编号切出来；名字不能改，改了旧存档就认不出这些物件。
    /// </summary>
    public static class ThingIds
    {
        static List<string> names;

        public static bool IDNumber_Prefix(string thingID, ref int __result)
        {
            if (thingID == null || !thingID.StartsWith("MD_")) return true;
            if (names == null)
                names = DefDatabase<ThingDef>.AllDefs.Select(d => d.defName).Where(n => n.StartsWith("MD_") && char.IsDigit(n[n.Length - 1])).OrderByDescending(n => n.Length).ToList();
            foreach (var n in names)
                if (thingID.Length > n.Length && thingID.StartsWith(n, System.StringComparison.Ordinal)) { __result = NumberAfter(n, thingID.Substring(n.Length)); return false; }
            return true;
        }

        /// <summary>名字后面的编号。已经长过头的（旧存档），从前面去掉多长出来的位数，直到放得下；以前读坏过的（-1）给一个固定的编号。</summary>
        public static int NumberAfter(string name, string digits)
        {
            while (digits.Length > 0 && digits.All(char.IsDigit))
            {
                if (int.TryParse(digits, out var v) && v > 0) return v;
                digits = digits.Substring(1);
            }
            int h = 0;
            foreach (var c in name) h = (h * 31 + c) % 1000003;
            return 1900000000 + h;
        }
    }
}
