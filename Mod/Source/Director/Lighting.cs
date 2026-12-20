using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 环境光：&lt;环境光 亮度="0.12"/&gt; 把天光压到指定亮度（0 黑，1 白天），篝火等光源照常发光，形成明暗。
    /// 每条剧本开拍时恢复游戏自己的昼夜，所以每条都要自己写。
    /// </summary>
    public static class Lighting
    {
        static bool active;
        static float from, to, cur;
        static int startTick, durTicks;

        public static void Clear() => active = false;

        public static void Set(float value, float seconds)
        {
            // 2026-12-19 SH30：第一次设亮度时也要从画面现在的亮度渐变过去（原来直接跳到目标值，像硬切）
            from = active ? cur : Mathf.Clamp01(Find.CurrentMap?.skyManager?.CurSkyGlow ?? value);
            to = Mathf.Clamp01(value);
            startTick = Find.TickManager.TicksGame;
            durTicks = Mathf.RoundToInt(seconds * 60f);
            cur = from;
            if (durTicks <= 0) cur = to;
            active = true;
        }

        public static void Tick()
        {
            if (!active || durTicks <= 0) return;
            float k = Mathf.Clamp01((Find.TickManager.TicksGame - startTick) / (float)durTicks);
            cur = Mathf.Lerp(from, to, k);
            if (k >= 1f) durTicks = 0;
        }

        /// <summary>补丁：SkyManager.CurrentSkyTarget 的结果按设定的亮度改写。</summary>
        public static void SkyTarget_Postfix(ref SkyTarget __result)
        {
            if (!active) return;
            __result.glow = cur;
            // 0 = 很深的蓝黑夜色（不是全黑），1 = 白天
            var night = new Color(0.08f, 0.09f, 0.14f, 1f);
            __result.colors.sky = Color.Lerp(night, Color.white, cur);
        }
    }
}
