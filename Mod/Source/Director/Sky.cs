using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 天空（M11）：
    /// &lt;天空 状态="开"/&gt; 从高处看的大地：美术画的大底图（480×320 格，中心在地图中心），一直画到地图边界以外，去掉边缘黑框。
    /// &lt;云 层="下|上" 密度="0–1" 大小="1" 风="x,z" 白="0–1" 用时="…"/&gt; 云层：下 = 大鸟下面（在地上投影子），上 = 大鸟上面。
    ///   风 是每秒飘几格，0,0 = 全停；白 = 整个画面被云裹住的程度（穿云、云开）。每一项都在 用时 内慢慢变过去。
    /// 每条剧本开拍时清空。
    /// 远近：大鸟在高处，镜头推近大鸟时，脚下的大地离得远，只放大一点点（GroundK）；低云介于两者之间。这样推到甲板时地面仍是一大片城，也不会糊。
    /// </summary>
    public static class Sky
    {
        // 新底图 Solo：6×4 块，每块 80×80 格、4096 像素；没有新图时用旧的 Terra 3×2 块
        const float WorldW = 480f, WorldH = 320f;
        static int cols; static int rows; static string ground;
        static void FindGround()
        {
            if (ground != null) return;
            bool neu = ContentFinder<Texture2D>.Get("MemorialDirector/Sky/Solo_1_1", false) != null;
            ground = neu ? "Solo" : "Terra"; cols = neu ? 6 : 3; rows = neu ? 4 : 2;
            for (int c = 1; c <= cols; c++) for (int r = 1; r <= rows; r++)
            {
                var t = ContentFinder<Texture2D>.Get($"MemorialDirector/Sky/{ground}_{c}_{r}", false);
                if (t == null) Log.Warning($"[导演] 缺大地底图 {ground}_{c}_{r}。"); else t.wrapMode = TextureWrapMode.Clamp;   // 块与块之间不露缝
            }
        }

        /// <summary>大地相对画面中心缩小多少：缩放 60 时约 1（和地图格对齐），推到 4.5 约 0.27。大地看上去始终像在很远的下面。</summary>
        public static float GroundK
        {
            get
            {
                float z = Mathf.Max(1f, Find.CameraDriver.RootSize), u = Mathf.Log(z / 30f); const float p = 0.3f, w = 0.35f;
                return NearNow * z / (30f * Mathf.Exp(p * u + (1f - p) * w * Mathf.Log(1f + Mathf.Exp(u / w))));
            }
        }
        /// <summary>把贴在大地上的东西（烧荒的烟、海上的落日）跟着大地一起缩。</summary>
        public static Matrix4x4 OnGround(Matrix4x4 m)
        {
            var cam = CameraDirector.CurrentRootPos(); float k = GroundK;
            return Matrix4x4.TRS(new Vector3(cam.x * (1f - k), 0f, cam.z * (1f - k)), Quaternion.identity, new Vector3(k, 1f, k)) * m;
        }
        static bool on;
        public static bool Active => on;

        class Val { public float a, b; public int start, ticks; public string ease; public void To(float v, float secs) { a = Now; b = v; start = Find.TickManager.TicksGame; ticks = Mathf.RoundToInt(secs * 60f); } public float Now => ticks <= 0 ? b : Mathf.Lerp(a, b, Easing.K(ease, (Find.TickManager.TicksGame - start) / (float)ticks)); }
        class Deck { public readonly Val density = new Val(), size = new Val { a = 1f, b = 1f }, wx = new Val(), wz = new Val(), white = new Val(); public Vector2 drift; public int lastTick = -1; }
        static readonly Dictionary<string, Deck> decks = new Dictionary<string, Deck>();

        // 贴近：大地离得多近（1 = 平常）。往下坠时慢慢加大：地面迎面放大、影子追上船身。存的是对数，放大的快慢看着才均匀
        static Val near = new Val();
        public static void Near(float times, float secs, string ease) { near.To(Mathf.Log(Mathf.Clamp(times, 0.3f, 6f)), secs); near.ease = ease; }
        static float NearNow => Mathf.Exp(near.Now);

        public static void Clear() { on = false; decks.Clear(); near = new Val(); }
        public static void Set(bool v) => on = v;

        public static void Cloud(string layer, float? density, float? size, Vector2? wind, float? white, float secs)
        {
            if (!decks.TryGetValue(layer, out var d)) decks[layer] = d = new Deck();
            if (density.HasValue) d.density.To(density.Value, secs);
            if (size.HasValue) d.size.To(size.Value, secs);
            if (wind.HasValue) { d.wx.To(wind.Value.x, secs); d.wz.To(wind.Value.y, secs); }
            if (white.HasValue) d.white.To(white.Value, secs);
        }

        /// <summary>底图开着时不画地图边缘的黑框。</summary>
        public static bool Clippers_Prefix() => !on;

        public static void Patch(Harmony h)
        {
            try { h.Patch(AccessTools.Method(typeof(MapEdgeClipDrawer), "DrawClippers"), prefix: new HarmonyMethod(typeof(Sky), nameof(Clippers_Prefix))); }
            catch (Exception e) { Log.Error("[导演] 安装补丁 DrawClippers 失败：" + e); }
        }

        static float Layer(float n) { float step = AltitudeLayer.Item.AltitudeFor() - AltitudeLayer.BuildingOnTop.AltitudeFor(); return AltitudeLayer.Item.AltitudeFor() + (n - (int)AltitudeLayer.Item) * step; }

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Material Mat(string path, float alpha, Color c, bool cut = false)
        {
            int a = Mathf.Clamp(Mathf.RoundToInt(alpha * 40f), 0, 40);
            string key = path + "|" + a + "|" + ColorUtility.ToHtmlStringRGB(c);
            if (!mats.TryGetValue(key, out var m))
            {
                var tex = ContentFinder<Texture2D>.Get(path, false);
                mats[key] = m = tex == null ? null : MaterialPool.MatFrom(new MaterialRequest(tex, cut ? ShaderDatabase.Cutout : ShaderDatabase.Transparent, new Color(c.r, c.g, c.b, a / 40f)));
            }
            return m;
        }

        static void Quad(Material m, float x, float z, float y, float w, float h, float ang = 0f)
        { if (m != null) Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.AngleAxis(ang, Vector3.up), new Vector3(w, 1f, h)), m, 0); }

        // 地图外面没有光照层：补一圈，用原版同一种材质，黄昏时里外一样暗
        static Mesh frame; static IntVec3 frameFor;
        static Mesh Frame(Map map)
        {
            if (frame != null && frameFor == map.Size) return frame;
            frameFor = map.Size; float X = map.Size.x, Z = map.Size.z; const float M = 400f;
            var v = new List<Vector3>(); var t = new List<int>();
            void R(float x0, float z0, float x1, float z1)
            {
                int i = v.Count;
                v.Add(new Vector3(x0, 0, z0)); v.Add(new Vector3(x0, 0, z1)); v.Add(new Vector3(x1, 0, z1)); v.Add(new Vector3(x1, 0, z0));
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            R(-M, -M, 0, Z + M); R(X, -M, X + M, Z + M); R(0, -M, X, 0); R(0, Z, X, Z + M);
            frame = new Mesh { name = "MD_SkyFrame" };
            frame.SetVertices(v); frame.SetColors(v.Select(_ => new Color32(0, 0, 0, 0)).ToList()); frame.SetTriangles(t, 0); frame.RecalculateBounds();
            return frame;
        }

        static float R01(int i, int salt) { unchecked { uint h = (uint)(i * 374761393 + salt * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000; } }

        public static void Draw()
        {
            var map = Find.CurrentMap; if (map == null) return;
            if (on)
            {
                FindGround();
                var eye = CameraDirector.CurrentRootPos(); float k = GroundK, tw = WorldW / cols, th = WorldH / rows;
                float cx = map.Size.x / 2f, cz = map.Size.z / 2f;
                for (int c = 0; c < cols; c++) for (int r = 0; r < rows; r++)
                {
                    float gx = cx + (c - (cols - 1) / 2f) * tw, gz = cz + (r - (rows - 1) / 2f) * th;
                    Quad(Mat($"MemorialDirector/Sky/{ground}_{c + 1}_{r + 1}", 1f, Color.white, true), eye.x + (gx - eye.x) * k, eye.z + (gz - eye.z) * k, Layer(11.5f), tw * k, th * k);
                }
                Graphics.DrawMesh(Frame(map), new Vector3(0f, AltitudeLayer.LightingOverlay.AltitudeFor(), 0f), Quaternion.identity, MatBases.LightOverlay, 0);
            }
            if (decks.Count == 0) return;
            var cam = CameraDirector.CurrentRootPos(); float vh = Find.CameraDriver.RootSize * 2f, vw = vh * UI.screenWidth / Mathf.Max(1f, UI.screenHeight);
            int now = Find.TickManager.TicksGame;
            float gk = on ? GroundK : 1f, ck = Mathf.Sqrt(gk);     // 大地、低云各自按远近少放大
            foreach (var kv in decks)
            {
                bool up = kv.Key == "上"; var d = kv.Value;
                if (d.lastTick >= 0) d.drift += new Vector2(d.wx.Now, d.wz.Now) * ((now - d.lastTick) / 60f);
                d.lastTick = now;
                float dens = d.density.Now, size = d.size.Now;
                // 上层离镜头近：镜头平移时它走得更快（视差）
                float par = up ? 0.35f : -0.12f;
                const float DX = 300f, DZ = 200f; const int N = 44;
                float y = Layer(up ? 29.2f : 24.2f);
                if (dens > 0.001f)
                    for (int i = 0; i < N; i++)
                    {
                        int s = up ? 7 : 3;
                        float a = Mathf.Clamp01((dens - R01(i, s) * 0.95f) * 5f); if (a <= 0.02f) continue;
                        float px = R01(i, s + 1) * DX + d.drift.x - cam.x * par, pz = R01(i, s + 2) * DZ + d.drift.y - cam.z * par;
                        float w = (26f + 34f * R01(i, s + 3)) * size, h = w * 0.72f;
                        float x = cam.x + Mathf.Repeat(px - cam.x + DX / 2f, DX) - DX / 2f, z = cam.z + Mathf.Repeat(pz - cam.z + DZ / 2f, DZ) - DZ / 2f;
                        // 到循环边界附近淡出，绕回来时看不见跳
                        float edge = Mathf.Clamp01(Mathf.Min((DX / 2f - Mathf.Abs(x - cam.x)) / 20f, (DZ / 2f - Mathf.Abs(z - cam.z)) / 20f)); a *= edge;
                        float fx = x - cam.x, fz = z - cam.z, fw = w, fh = h;      // 相对画面中心
                        if (!up) { x = cam.x + fx * ck; z = cam.z + fz * ck; w *= ck; h *= ck; }
                        if (a <= 0.02f || Mathf.Abs(x - cam.x) > (vw + w) / 2f + 14f || Mathf.Abs(z - cam.z) > (vh + h) / 2f + 14f) continue;
                        int k = 1 + i % 6; float ang = (R01(i, s + 4) - 0.5f) * 30f;
                        if (!up)
                        {
                            var sh = Mat($"MemorialDirector/Sky/Nuvem_{k}_Sombra", 0.3f * a, Color.white) ?? Mat($"MemorialDirector/Sky/Nuvem_{k}", 0.2f * a, Color.black);
                            Quad(sh, cam.x + (fx + 7f) * gk, cam.z + (fz - 9f) * gk, Layer(14f), fw * gk, fh * gk, ang);
                        }
                        Quad(Mat($"MemorialDirector/Sky/Nuvem_{k}", (up ? 0.55f : 0.92f) * a, Color.white), x, z, y + i * 0.0005f, w, h, ang);
                    }
                float wh = d.white.Now;
                if (wh > 0.01f)
                {
                    // 裹进云里：一层白 + 几团大云从画面上翻过去，不是整屏淡白
                    float yy = Layer(up ? 30.2f : 24.8f), t = now / 60f;
                    Quad(BaseContentWhite(wh * wh), cam.x, cam.z, yy, vw * 1.1f, vh * 1.1f);
                    for (int i = 0; i < 7; i++)
                    {
                        float w = vw * (0.7f + 0.5f * R01(i, 21));
                        float px = (R01(i, 22) - 0.5f) * vw * 1.2f, pz = (0.5f - Mathf.Repeat(R01(i, 23) + t * (0.25f + 0.2f * R01(i, 24)), 1f)) * (vh * 2.4f);
                        Quad(Mat($"MemorialDirector/Sky/Nuvem_{1 + i % 6}", Mathf.Clamp01(wh * 1.3f), Color.white), cam.x + px, cam.z + pz, yy + 0.002f * (i + 1), w, w * 0.8f, R01(i, 25) * 40f - 20f);
                    }
                }
            }
        }

        static readonly Dictionary<int, Material> whites = new Dictionary<int, Material>();
        static Material BaseContentWhite(float a)
        {
            int k = Mathf.Clamp(Mathf.RoundToInt(a * 60f), 0, 60);
            if (!whites.TryGetValue(k, out var m)) whites[k] = m = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.95f, 0.96f, 0.98f, k / 60f));
            return m;
        }
    }
}
