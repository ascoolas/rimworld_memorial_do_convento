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
    /// 状态="闭|睁"（E06 SH25/29/34）：眼皮合上：换头部贴图本身（ShutHead：把原版画的眼睛擦成肤色、画一道闭眼弧线），不往脸上叠东西，头发照样盖在上面。用时 = 过一半时换。
    /// 状态="流泪" 数量 用时：眼角各滑下几滴泪，顺着脸往下淌（躺着时往枕头那边淌不好看，仍按脸的下方走）。
    public static class Eyes
    {
        // ---------- 闭眼、流泪 ----------
        class Lid { public float a, b; public int start, ticks; public float Now => Mathf.Lerp(a, b, ticks <= 0 ? 1f : Mathf.Clamp01((Find.TickManager.TicksGame - start) / (float)ticks)); }
        class Tear { public int start, n; }
        static readonly Dictionary<Pawn, Lid> lids = new Dictionary<Pawn, Lid>();
        static readonly Dictionary<Pawn, Tear> tears = new Dictionary<Pawn, Tear>();
        static readonly HashSet<Pawn> shut = new HashSet<Pawn>();
        static Material tearMat;
        const float TearSec = 2.2f;

        public static void SetLid(Pawn p, bool shut, float seconds)
        {
            if (p == null) return;
            float from = lids.TryGetValue(p, out var l) ? l.Now : 0f;
            lids[p] = new Lid { a = from, b = shut ? 1f : 0f, start = Find.TickManager.TicksGame, ticks = Mathf.RoundToInt(seconds * 60f) };
        }
        public static bool IsShut(Pawn p) => p != null && shut.Contains(p);
        static void Swap(Pawn p, bool close)
        {
            if (close ? !shut.Add(p) : !shut.Remove(p)) return;
            if (!p.Destroyed) p.Drawer?.renderer?.SetAllGraphicsDirty();
        }
        public static void Weep(Pawn p, int n) { if (p != null) tears[p] = new Tear { start = Find.TickManager.TicksGame, n = Mathf.Clamp(n, 1, 12) }; }

        static Material Shape(System.Func<float, float, float> alpha)
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f))));
            tex.Apply();
            return MaterialPool.MatFrom(new MaterialRequest(tex, ShaderDatabase.Transparent, Color.white));
        }

        static void Quad(Vector3 at, Quaternion q, float w, float h, Material m, Color c)
        {
            var mpb = new MaterialPropertyBlock(); mpb.SetColor(ShaderPropertyIDs.Color, c);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, q, new Vector3(w, 1f, h)), m, 0, null, 0, mpb);
        }

        /// <summary>眼睛在画面上的位置（两只或一只）；背对镜头返回空。</summary>
        static List<Vector3> EyeSpots(Pawn p, out Quaternion q)
        {
            Xray.BodyPose(p, out var at, out var rot, out q);
            var r = new List<Vector3>();
            if (rot == Rot4.North) return r;
            var head = at + q * p.Drawer.renderer.BaseHeadOffsetAt(rot);
            head.y = AltitudeLayer.PawnState.AltitudeFor() + 0.03f;   // 在光照层下面：夜里眼皮不会自己发亮
            if (rot == Rot4.South) { r.Add(head + q * new Vector3(-0.095f, 0f, -0.03f)); r.Add(head + q * new Vector3(0.095f, 0f, -0.03f)); }
            else r.Add(head + q * new Vector3(rot == Rot4.East ? 0.17f : -0.17f, 0f, -0.03f));
            return r;
        }

        /// <summary>嘴在哪、往哪边呼气。背对镜头返回 false。</summary>
        public static bool Mouth(Pawn p, out Vector3 at, out Vector3 ahead)
        {
            Xray.BodyPose(p, out var body, out var rot, out var q);
            at = body + q * p.Drawer.renderer.BaseHeadOffsetAt(rot); ahead = Vector3.zero;
            if (rot == Rot4.North) return false;
            bool lying = p.GetPosture() != PawnPosture.Standing;
            at += q * (rot == Rot4.South ? new Vector3(0f, 0f, -0.17f) : new Vector3(rot == Rot4.East ? 0.2f : -0.2f, 0f, -0.14f));
            // 仰面躺着：气往上飘（画面上方偏一点）；站着、坐着：往脸朝的方向
            ahead = lying ? new Vector3(0.35f, 0f, 1f).normalized : rot == Rot4.South ? new Vector3(0.25f, 0f, -1f).normalized : new Vector3(rot == Rot4.East ? 1f : -1f, 0f, 0.15f).normalized;
            return true;
        }

        static void DrawLidsAndTears(Map map)
        {
            if (lids.Count == 0 && tears.Count == 0) return;
            if (tearMat == null)
                tearMat = Shape((x, y) => { float w = y > 0f ? 1f - y : Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); return (w * 0.75f - Mathf.Abs(x)) * 5f; });
            foreach (var kv in lids)
                if (kv.Key != null && kv.Key.Spawned) Swap(kv.Key, kv.Value.Now >= 0.5f);
            List<Pawn> done = null;
            foreach (var kv in tears)
            {
                var p = kv.Key; var t = kv.Value; float s = (Find.TickManager.TicksGame - t.start) / 60f;
                if (p == null || !p.Spawned || s > t.n * 0.9f + TearSec) { (done ?? (done = new List<Pawn>())).Add(p); continue; }
                if (p.Map != map) continue;
                var spots = EyeSpots(p, out var q);
                for (int i = 0; i < t.n; i++)
                {
                    float u = (s - i * 0.9f) / TearSec; if (u <= 0f || u >= 1f || spots.Count == 0) continue;
                    var e = spots[i % spots.Count]; float side = spots.Count == 2 ? (i % 2 == 0 ? -1f : 1f) : 0f;
                    // 先在眼角鼓起来，再顺着脸颊滑下去，最后淡掉
                    float grow = Mathf.Clamp01(u / 0.3f), slide = Mathf.Clamp01((u - 0.3f) / 0.6f); slide *= slide;
                    var at = e + q * new Vector3(side * (0.035f + 0.02f * slide), 0.002f, -0.045f - 0.17f * slide);
                    Quad(at, q, 0.05f * grow, 0.075f * grow, tearMat, new Color(0.72f, 0.88f, 1f, 0.95f * Mathf.Clamp01((1f - u) / 0.15f)));
                }
            }
            if (done != null) foreach (var p in done) tears.Remove(p);
        }

        class Glow { public float k; public int start, end; }
        static readonly Dictionary<Pawn, Glow> on = new Dictionary<Pawn, Glow>();
        static Material dot, halo;
        const int Fade = 36;

        public static void Clear() { on.Clear(); lids.Clear(); tears.Clear(); foreach (var p in new List<Pawn>(shut)) Swap(p, false); shut.Clear(); }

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
            var map = Find.CurrentMap; if (map == null) return;
            DrawLidsAndTears(map);
            if (on.Count == 0) return;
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
