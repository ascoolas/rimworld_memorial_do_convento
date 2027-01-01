using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 读档 = 换了一整局游戏。Mod 里记着的人、物件、地图都是上一局的，必须整个忘掉：
    /// 拿着上一局的东西到新地图上去“收走”，原版会在新地图的清单里找它，找不到就报空引用，
    /// 而且每按一次开拍都再报一次（E06 拍完 SH45 读 M11 拍 SH70b）。
    /// 做法：凡是静态的清单里装着人、物件、地图（包括装在自己的小记录里的），读档时一律直接倒空，不去碰里面的东西。
    /// </summary>
    public static class NewGame
    {
        static List<FieldInfo> fields;

        public static void Forget()
        {
            try
            {
                fields = fields ?? Find();
                foreach (var f in fields)
                {
                    var o = f.GetValue(null);
                    o?.GetType().GetMethod("Clear", Type.EmptyTypes)?.Invoke(o, null);
                }
                // 清单倒空之后，剩下的开关（透视、天空、天光、变天、延时）也回到“没在拍”
                Extras.End(); E02.Clear(); Xray.Clear(); Sky.Clear(); Lighting.Clear(); WeatherFade.Clear(); Wind.Clear(); Breath.Clear(null);
            }
            catch (Exception e) { Log.Warning("[导演] 读档时清空上一局的记录没成功：" + e); }
        }

        static List<FieldInfo> Find() => typeof(NewGame).Assembly.GetTypes()
            .Where(t => !t.ContainsGenericParameters && !t.Name.StartsWith("<"))
            .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(f => f.FieldType.IsGenericType && typeof(IEnumerable).IsAssignableFrom(f.FieldType) && f.FieldType.GetGenericArguments().Any(a => OfGame(a, 0)))
            .ToList();

        /// <summary>这个类型是不是（或里面装着）某一局游戏里的东西。</summary>
        static bool OfGame(Type t, int depth)
        {
            if (typeof(Thing).IsAssignableFrom(t) || typeof(ThingComp).IsAssignableFrom(t) || t == typeof(Map)) return true;
            if (depth > 3) return false;
            if (t.IsGenericType) return t.GetGenericArguments().Any(a => OfGame(a, depth + 1));
            if (t.Assembly != typeof(NewGame).Assembly || t.IsEnum) return false;
            return t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(f => f.FieldType != t && OfGame(f.FieldType, depth + 1));
        }
    }
}
