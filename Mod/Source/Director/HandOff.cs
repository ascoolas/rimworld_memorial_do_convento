using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 东西换手、从箱子里拿出来：不是“这边没了、那边忽然有了”，而是从原来画出来的地方平滑移到新拿它的人手里（2026-12-31 Arend 审 E06 SH56）。
    /// 做法：物品当场就归新主人，只改它被画的位置（DrawNowAt 的前缀），所以走路、转身时照样跟手。
    /// </summary>
    public static class HandOff
    {
        class Move { public Vector3 from; public int start, ticks; public int frame; public Vector3 result; }
        static readonly Dictionary<Thing, Move> moves = new Dictionary<Thing, Move>();
        static readonly Dictionary<Thing, KeyValuePair<int, Vector3>> drawn = new Dictionary<Thing, KeyValuePair<int, Vector3>>();   // 手里的东西上一次画在哪
        public static void Clear() { moves.Clear(); drawn.Clear(); }

        public static void Begin(Thing t, Vector3 from, float seconds)
        {
            if (t == null || seconds <= 0f) return;
            moves[t] = new Move { from = from, start = Find.TickManager.TicksGame, ticks = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f)), frame = -1 };
        }

        /// <summary>递给别人：从刚才画着的地方出发。没画出来过（人在画外）就不做过渡。</summary>
        public static void BeginFromHand(Thing t, float seconds)
        {
            if (t != null && drawn.TryGetValue(t, out var d) && Time.frameCount - d.Key <= 3) Begin(t, d.Value, seconds);
        }

        public static void Draw_Prefix(Thing t, ref Vector3 loc)
        {
            if (moves.Count == 0 || t == null || !moves.TryGetValue(t, out var m)) return;
            if (m.frame == Time.frameCount && (loc - m.result).sqrMagnitude < 1e-8f) return;   // 子类调基类时同一帧会走到两次
            float u = (Find.TickManager.TicksGame - m.start) / (float)m.ticks;
            if (u >= 1f) { moves.Remove(t); return; }
            u = Mathf.Clamp01(u); float e = u * u * (3f - 2f * u);
            var p = Vector3.Lerp(m.from, loc, e); p.z += 0.12f * Mathf.Sin(Mathf.PI * e);
            p.y = Mathf.Max(loc.y, AltitudeLayer.PawnState.AltitudeFor());   // 过渡时画在人前面
            loc = p; m.frame = Time.frameCount; m.result = p;
        }

        /// <summary>手里这件东西刚才画在哪（3 帧以内）。</summary>
        public static bool SeenAt(Thing t, out Vector3 at) { at = default; if (t == null || !drawn.TryGetValue(t, out var d) || Time.frameCount - d.Key > 3) return false; at = d.Value; return true; }

        public static void Note(Thing t, Vector3 at) { if (t?.ParentHolder is Pawn_CarryTracker) drawn[t] = new KeyValuePair<int, Vector3>(Time.frameCount, at); }
    }
}
