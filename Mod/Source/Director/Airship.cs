using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>缓动：两头（默认，慢起慢停）、起（越来越快）、停（越来越慢）、匀、慢快慢（两头更慢、中间更快）。</summary>
    public static class Easing
    {
        static readonly HashSet<string> names = new HashSet<string> { "两头", "起", "停", "匀", "否", "慢快慢", "棘轮" };
        public static bool Known(string s) => names.Contains(s?.Trim() ?? "");
        public static float K(string ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease?.Trim())
            {
                case "匀": case "否": return t;
                case "起": return t * t;
                case "停": return 1f - (1f - t) * (1f - t);
                case "棘轮": { float s = t * 10f, n = Mathf.Floor(s), u = Mathf.Clamp01((s - n) / 0.6f); return t >= 1f ? 1f : (n + u * u * (3f - 2f * u)) / 10f; }   // 绞盘：一格一格上，每格顿一下
                case "慢快慢": return t * t * t * (t * (6f * t - 15f) + 10f);
                default: return t * t * (3f - 2f * t);
            }
        }
        /// <summary>走路：起步、停下各缓 10%，中间匀速。</summary>
        public static float Walk(float t)
        {
            t = Mathf.Clamp01(t); const float a = 0.1f; const float v = 1f / (1f - a);
            if (t < a) return v * t * t / (2f * a);
            if (t > 1f - a) { float r = 1f - t; return 1f - v * r * r / (2f * a); }
            return v * (t - a / 2f);
        }
    }

    /// <summary>坐在大鸟上的人跟船身一起变大变小（冲天而去、从远处落下来），并画在船身之上。</summary>
    public static class AirPawns
    {
        static readonly AccessTools.FieldRef<PawnRenderer, Pawn> pawnOf = AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        public static void Patch(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(PawnRenderer), "GetDrawParms"), postfix: new HarmonyMethod(typeof(AirPawns), nameof(GetDrawParms_Postfix)));
                h.Patch(AccessTools.Method(typeof(PawnRenderer), "ParallelGetPreRenderResults"), prefix: new HarmonyMethod(typeof(AirPawns), nameof(NoCache_Prefix)));
                h.Patch(AccessTools.Method(typeof(PawnRenderer), "GetBodyPos"), postfix: new HarmonyMethod(typeof(AirPawns), nameof(GetBodyPos_Postfix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁（大鸟上的人）失败：" + e); }
        }

        static bool Scaled(PawnRenderer r, out float s) { s = Ride.ScaleOf(pawnOf(r)); return Mathf.Abs(s - 1f) > 0.005f; }

        static void GetDrawParms_Postfix(PawnRenderer __instance, ref PawnDrawParms __result)
        {
            if (Scaled(__instance, out var s)) __result.matrix *= Matrix4x4.Scale(new Vector3(s, 1f, s));
        }

        /// <summary>镜头拉远（缩放 18 以上）原版用缓存小图画人，不吃缩放：这几个人不用缓存。第 4 个参数是 disableCache。</summary>
        static void NoCache_Prefix(PawnRenderer __instance, ref bool __3) { if (!__3 && Scaled(__instance, out _)) __3 = true; }

        /// <summary>摔倒躺着的人：原版把高度钉在“躺着的人”那层，天上要跟船身走。</summary>
        static void GetBodyPos_Postfix(PawnRenderer __instance, ref Vector3 __result)
        {
            var prop = Ride.PropOf(pawnOf(__instance)); if (prop == null) return;
            float y = prop.SeatAltitude; if (!float.IsNaN(y) && __result.y < y) __result.y = y;
        }
    }

    /// <summary>
    /// 帆绳：从桅杆垂到手边的一根绳子。RimWorld 的人没有手，这里也不画手（Arend 2026-12-29）：靠站位、朝向和身子一沉来演。
    /// &lt;拉绳 到="58,50" 角色="巴尔塔萨-39|布里蒙达" 阶段="准备|握|拉|松"/&gt;
    /// 准备：绳子垂着；握：写到的人算在拉绳的人里；拉：绳子和这几个人的身子一起往下一沉；松：放开。
    /// </summary>
    public static class Rope
    {
        class Grip { public Pawn p; public int start; public bool leaving; }
        class Run { public Building_MDProp prop; public List<Grip> grips = new List<Grip>(); public int pullStart = -1, pullTicks = 30; public float tremble; }
        static readonly List<Run> runs = new List<Run>();
        static readonly Vector2 Top = new Vector2(0.45f, 0.95f), Hold = new Vector2(0.45f, -0.95f);
        const float PullBy = 0.34f, Tail = 0.55f;

        public static void Clear() => runs.Clear();
        public static bool Active => runs.Count > 0;

        public static void Set(Building_MDProp prop, List<Pawn> who, string stage, float seconds, float tremble)
        {
            var r = runs.FirstOrDefault(x => x.prop == prop);
            if (r == null) { r = new Run { prop = prop }; runs.Add(r); }
            int now = Find.TickManager.TicksGame;
            r.tremble = tremble;
            switch (stage)
            {
                case "收": runs.Remove(r); return;
                case "松": foreach (var g in r.grips) if ((who.Count == 0 || who.Contains(g.p)) && !g.leaving) { g.leaving = true; g.start = now; } return;
                case "拉": r.pullStart = now; r.pullTicks = Mathf.Max(6, Mathf.RoundToInt((seconds > 0f ? seconds : 0.5f) * 60f)); return;
                case "握":
                    for (int i = 0; i < who.Count; i++)
                    {
                        r.grips.RemoveAll(g => g.p == who[i]);
                        r.grips.Add(new Grip { p = who[i], start = now });
                    }
                    return;
            }
        }

        static float PullOf(Run r)
        {
            if (r.pullStart < 0) return 0f;
            float t = (Find.TickManager.TicksGame - r.pullStart) / (float)r.pullTicks;
            return t >= 1f ? 1f : Easing.K("停", t);
        }

        /// <summary>拉的人身子跟着往下沉一点（加在表演偏移上）。</summary>
        public static Vector3 BodyOffset(Pawn p)
        {
            if (runs.Count == 0) return Vector3.zero;
            foreach (var r in runs)
                foreach (var g in r.grips)
                    if (g.p == p && !g.leaving)
                    {
                        float k = PullOf(r); float after = r.pullStart < 0 ? 0f : Mathf.Clamp01((Find.TickManager.TicksGame - r.pullStart - r.pullTicks) / 60f);
                        return new Vector3(0f, 0f, -0.22f * k * (1f - 0.75f * after));
                    }
            return Vector3.zero;
        }

        static Material ropeMat;
        internal static Material RopeMat => ropeMat ?? (ropeMat = MaterialPool.MatFrom("MemorialDirector/Props/Passarola/Corda", ShaderDatabase.Cutout));

        static void Bar(Vector3 a, Vector3 b, float w, Material m, float y)
        {
            var d = b - a; d.y = 0f; float len = d.magnitude; if (len < 0.001f) return;
            var c = (a + b) / 2f; c.y = y;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(c, Quaternion.AngleAxis(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Vector3.up), new Vector3(w, 1f, len)), m, 0);
        }

        public static void Draw()
        {
            if (runs.Count == 0) return;
            foreach (var r in runs.ToList())
            {
                var prop = r.prop;
                if (prop == null || !prop.Spawned) { runs.Remove(r); continue; }
                if (prop.Map != Find.CurrentMap) continue;
                float s = prop.ScaleNow, now = Find.TickManager.TicksGame;
                // 画在帆的上面（帆还张着时盖住甲板，绳子是这个画面的主角）
                float y = prop.Airborne ? Building_MDProp.AirAltitude(AltitudeLayer.PawnState) + 0.02f : AltitudeLayer.MoteOverheadLow.AltitudeFor() + 0.05f;
                float pull = PullOf(r);
                float shake = r.tremble > 0f && r.pullStart < 0 ? 0.012f * r.tremble * Mathf.Sin(now * 1.9f) : 0f;
                var hold = Hold + new Vector2(shake, -PullBy * pull);
                Vector3 top = prop.SeatWorld(Top), hand = prop.SeatWorld(hold), end = prop.SeatWorld(hold + new Vector2(0.05f * Mathf.Sin(now / 60f * 1.3f), -Tail + PullBy * 0.5f * pull));
                // 绳子一段一段画，绞股的花纹不拉长
                Segments(top, hand, s, y); Segments(hand, end, s, y);
                r.grips.RemoveAll(g => g.p == null || !g.p.Spawned || (g.leaving && now - g.start > 24));
            }
        }

        internal static void Segments(Vector3 a, Vector3 b, float s, float y)
        {
            float len = (b - a).MagnitudeHorizontal(); int n = Mathf.Max(1, Mathf.RoundToInt(len / (0.3f * s)));
            for (int i = 0; i < n; i++) Bar(Vector3.Lerp(a, b, i / (float)n), Vector3.Lerp(a, b, (i + 1f) / n), 0.075f * s, RopeMat, y);
        }
    }
}
