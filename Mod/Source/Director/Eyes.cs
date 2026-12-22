using System.Collections.Generic;
using UnityEngine;
using Verse;
using RimWorld;

namespace MemorialDirector
{
    /// <summary>
    /// &lt;眼睛 角色 状态="发白|正常" 强度="弱|中|强" 用时&gt;（E05 SH78）：布里蒙达的眼睛发白发亮——她“看进去”的那一刻。
    /// 两只眼睛的位置各叠一个冷白小光点，外面一圈很淡的光晕；随朝向换位置（侧面只剩一只），跟着身子（含表演偏移）走。
    /// 0.6 秒亮起、0.6 秒熄灭，中间极慢地呼吸（不闪）。躺着不画。下一镜开场自动清掉。
    /// </summary>
    public static class Eyes
    {
        class Glow { public float k; public int start, end; }
        static readonly Dictionary<Pawn, Glow> on = new Dictionary<Pawn, Glow>();
        static Material dot, halo;
        const int Fade = 36;

        public static void Clear() => on.Clear();

        public static void Set(Pawn p, bool white, float strength, float seconds)
        {
            if (p == null) return;
            int now = Find.TickManager.TicksGame;
            if (!white)
            {
                if (on.TryGetValue(p, out var g) && (g.end < 0 || g.end > now + Fade)) g.end = now + Fade;
                return;
            }
            on[p] = new Glow { k = Mathf.Clamp(strength, 0.2f, 1.5f), start = now, end = seconds > 0f ? now + Mathf.RoundToInt(seconds * 60f) : -1 };
        }

        public static float StrengthOf(string w)
        {
            switch ((w ?? "").Trim()) { case "弱": return 0.5f; case "强": return 1.2f; case "": case "中": return 0.85f; }
            return float.TryParse(w, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : 0.85f;
        }

        static Material Make(int n, float coreR, float soft)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Clamp01((coreR - r) / coreR);
                float g = Mathf.Clamp01(1f - r); g = g * g * soft;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(core + g)));
            }
            tex.Apply();
            return MaterialPool.MatFrom(new MaterialRequest(tex, ShaderDatabase.MoteGlow, Color.white));
        }

        public static void Draw()
        {
            if (on.Count == 0) return;
            var map = Find.CurrentMap; if (map == null) return;
            int now = Find.TickManager.TicksGame;
            if (dot == null) { dot = Make(32, 0.45f, 0.5f); halo = Make(64, 0.01f, 0.9f); }
            List<Pawn> dead = null;
            foreach (var kv in on)
            {
                var p = kv.Key; var g = kv.Value;
                if (p == null || !p.Spawned || p.Map != map) continue;
                float a;
                if (g.end >= 0 && now >= g.end + 0) { (dead ?? (dead = new List<Pawn>())).Add(p); continue; }
                a = Mathf.Clamp01((now - g.start) / (float)Fade);
                if (g.end >= 0) a = Mathf.Min(a, Mathf.Clamp01((g.end - now) / (float)Fade));
                a *= 0.88f + 0.12f * Mathf.Sin((now - g.start) / 60f * 1.3f);   // 极慢的呼吸，不闪
                if (a <= 0.01f || p.GetPosture() != PawnPosture.Standing) continue;
                var rot = p.Rotation;
                if (rot == Rot4.North) continue;   // 背对镜头看不到眼睛
                var head = p.DrawPos + p.Drawer.renderer.BaseHeadOffsetAt(rot);
                head.y = AltitudeLayer.MetaOverlays.AltitudeFor();
                float k = g.k;
                var eyes = new List<Vector3>();
                if (rot == Rot4.South) { eyes.Add(head + new Vector3(-0.095f, 0f, -0.03f)); eyes.Add(head + new Vector3(0.095f, 0f, -0.03f)); }
                else eyes.Add(head + new Vector3(rot == Rot4.East ? 0.17f : -0.17f, 0f, -0.03f));
                var mpb = new MaterialPropertyBlock();
                // 光晕：一圈很淡的冷白，罩住眼睛一带
                mpb.SetColor(ShaderPropertyIDs.Color, new Color(0.75f * a, 0.85f * a, 1f * a, 0.35f * a * k));
                var hc = (eyes[0] + eyes[eyes.Count - 1]) * 0.5f;
                float hs = 0.5f + 0.25f * k;
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(hc, Quaternion.identity, new Vector3(hs, 1f, hs * 0.7f)), halo, 0, null, 0, mpb);
                // 眼睛本身：小而亮
                var mpb2 = new MaterialPropertyBlock();
                mpb2.SetColor(ShaderPropertyIDs.Color, new Color(0.95f * a, 0.98f * a, 1f * a, a));
                float ds = 0.11f + 0.05f * k;
                foreach (var e in eyes)
                    Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(e + new Vector3(0f, 0.001f, 0f), Quaternion.identity, new Vector3(ds, 1f, ds)), dot, 0, null, 0, mpb2);
            }
            if (dead != null) foreach (var p in dead) on.Remove(p);
        }
    }
}
