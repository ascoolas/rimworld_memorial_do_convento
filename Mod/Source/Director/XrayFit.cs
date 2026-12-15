using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 透视图层贴合人物：按这个人真实的身体、脑袋贴图（体型、头型、年龄大小、朝向）算出人形轮廓，
    /// 把美术画的人体图层拉伸到轮廓的范围里、再裁掉轮廓外面的部分；另外做一张向外晕开的光晕，透视时整个人微微发光。
    /// 每种“体型+头型+大小+朝向”只算一次（读贴图像素要绕一下 GPU：原版贴图不可读）。
    /// 画布：1.5×2 格，中心在 DrawPos 往北 0.2 格（和美术图层同一画布）。
    /// </summary>
    public static class XrayFit
    {
        public class Fit
        {
            public Texture2D body, halo, shine;
            public RectInt sil, src;                 // 轮廓范围、美术图层原本的人形范围（像素）
            public float[] mask; public int w, h;
            public readonly Dictionary<Texture2D, Texture2D> lesions = new Dictionary<Texture2D, Texture2D>();
        }

        const float CanvasW = 1.5f, CanvasH = 2f, CanvasUp = 0.2f;
        static readonly Dictionary<string, Fit> cache = new Dictionary<string, Fit>();
        static readonly Dictionary<Texture2D, Color32[]> pixels = new Dictionary<Texture2D, Color32[]>();
        static readonly HashSet<string> failed = new HashSet<string>();

        public static void ClearCache() { cache.Clear(); pixels.Clear(); failed.Clear(); }

        /// <summary>读贴图像素（原版贴图不可读：先拷到 RenderTexture 再读回）。</summary>
        internal static Color32[] Read(Texture2D src, int w, int h)
        {
            if (src == null) return null;
            if (w == src.width && h == src.height && pixels.TryGetValue(src, out var got)) return got;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.ARGB32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels32();
            Object.Destroy(t);
            if (w == src.width && h == src.height) pixels[src] = px;
            return px;
        }

        static string DirSuffix(Rot4 r) => r == Rot4.North ? "_north" : r == Rot4.South ? "_south" : "_east";

        /// <summary>这个人这个朝向的贴合结果；算不出来（没体型、贴图找不到）返回 null，调用方按老办法画。</summary>
        public static Fit Get(Pawn p, Rot4 rot, Texture2D art)
        {
            if (p?.story?.bodyType == null || art == null) return null;
            var face = rot == Rot4.West ? Rot4.East : rot;        // 西 = 东的镜像（网格翻转）
            float bw = HumanlikeMeshPoolUtility.HumanlikeBodyWidthForPawn(p);
            float hw = HumanlikeMeshPoolUtility.HumanlikeHeadWidthForPawn(p);
            string key = p.story.bodyType.defName + "|" + (p.story.headType?.defName ?? "-") + "|" + face.AsInt + "|" + bw.ToString("0.00") + "|" + hw.ToString("0.00") + "|" + art.GetInstanceID();
            if (cache.TryGetValue(key, out var fit)) return fit;
            if (failed.Contains(key)) return null;
            try { fit = Build(p, face, art, bw, hw); }
            catch (System.Exception e) { Log.Warning("[导演] 透视贴合计算失败，按原图层画：" + e.Message); fit = null; }
            if (fit == null) failed.Add(key); else cache[key] = fit;
            return fit;
        }

        static Fit Build(Pawn p, Rot4 face, Texture2D art, float bw, float hw)
        {
            int W = art.width, H = art.height;
            float ppc = W / CanvasW;                              // 每格多少像素
            var mask = new float[W * H];
            // 身子：方形贴图，边长 bw 格，中心在 DrawPos
            var bodyTex = ContentFinder<Texture2D>.Get(p.story.bodyType.bodyNakedGraphicPath + DirSuffix(face), false);
            if (bodyTex == null) return null;
            Stamp(mask, W, H, ppc, bodyTex, bw, Vector2.zero);
            // 脑袋：边长 hw 格，中心在 DrawPos + 头的偏移
            var hp = p.story.headType?.graphicPath;
            var headTex = hp != null ? ContentFinder<Texture2D>.Get(hp + DirSuffix(face), false) : null;
            if (headTex != null)
            {
                var off = p.Drawer.renderer.BaseHeadOffsetAt(face);
                Stamp(mask, W, H, ppc, headTex, hw, new Vector2(off.x, off.z));
            }
            var sil = Bounds(mask, W, H, 0.3f);
            if (sil.width < 4 || sil.height < 4) return null;
            var artPx = Read(art, W, H);
            var artA = new float[W * H];
            for (int i = 0; i < artA.Length; i++) artA[i] = artPx[i].a / 255f;
            var src = Bounds(artA, W, H, 0.12f);
            if (src.width < 4 || src.height < 4) return null;

            var fit = new Fit { sil = sil, src = src, mask = mask, w = W, h = H };
            fit.body = Warp(artPx, fit, 1f);
            fit.shine = WhiteOf(fit.body);
            fit.halo = Halo(mask, W, H, Mathf.Max(3, Mathf.RoundToInt(ppc * 0.06f)));
            return fit;
        }

        /// <summary>病灶层：用同一套拉伸和裁剪（按人形范围对齐，不按病灶自己的范围）。</summary>
        public static Texture2D Lesion(Fit fit, Texture2D les)
        {
            if (fit == null || les == null) return les;
            if (fit.lesions.TryGetValue(les, out var t)) return t;
            if (les.width != fit.w || les.height != fit.h) { fit.lesions[les] = les; return les; }
            t = Warp(Read(les, fit.w, fit.h), fit, 1f);
            fit.lesions[les] = t;
            return t;
        }

        // 把一张方形贴图按 alpha 盖进轮廓（取最大值）
        static void Stamp(float[] mask, int W, int H, float ppc, Texture2D tex, float size, Vector2 offset)
        {
            int n = Mathf.Max(32, Mathf.Min(256, tex.width));
            var px = Read(tex, n, n);
            if (px == null) return;
            // 画布坐标：x 从 -0.75 到 0.75，z 从 (CanvasUp - 1) 到 (CanvasUp + 1)
            float x0 = (offset.x - size / 2f + CanvasW / 2f) * ppc;
            float y0 = (offset.y - size / 2f - (CanvasUp - CanvasH / 2f)) * ppc;
            float spp = size * ppc;                               // 这张贴图在画布上占多少像素
            int xa = Mathf.Max(0, Mathf.FloorToInt(x0)), xb = Mathf.Min(W - 1, Mathf.CeilToInt(x0 + spp));
            int ya = Mathf.Max(0, Mathf.FloorToInt(y0)), yb = Mathf.Min(H - 1, Mathf.CeilToInt(y0 + spp));
            for (int y = ya; y <= yb; y++)
                for (int x = xa; x <= xb; x++)
                {
                    float u = (x + 0.5f - x0) / spp, v = (y + 0.5f - y0) / spp;
                    if (u < 0f || u >= 1f || v < 0f || v >= 1f) continue;
                    float a = px[Mathf.Min(n - 1, (int)(v * n)) * n + Mathf.Min(n - 1, (int)(u * n))].a / 255f;
                    int i = y * W + x;
                    if (a > mask[i]) mask[i] = a;
                }
        }

        static RectInt Bounds(float[] a, int W, int H, float th)
        {
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (a[y * W + x] > th) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            return x1 < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        static Color32 Sample(Color32[] px, int W, int H, float x, float y)
        {
            x = Mathf.Clamp(x, 0f, W - 1.001f); y = Mathf.Clamp(y, 0f, H - 1.001f);
            int xi = (int)x, yi = (int)y; float fx = x - xi, fy = y - yi;
            var c00 = (Color)px[yi * W + xi]; var c10 = (Color)px[yi * W + xi + 1];
            var c01 = (Color)px[(yi + 1) * W + xi]; var c11 = (Color)px[(yi + 1) * W + xi + 1];
            return Color.Lerp(Color.Lerp(c00, c10, fx), Color.Lerp(c01, c11, fx), fy);
        }

        // 美术图层：人形范围拉伸到轮廓范围，轮廓外面的裁掉（边缘柔一点）
        static Texture2D Warp(Color32[] src, Fit f, float alphaMul)
        {
            int W = f.w, H = f.h;
            var outPx = new Color32[W * H];
            float sx = (float)f.src.width / f.sil.width, sy = (float)f.src.height / f.sil.height;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float m = f.mask[y * W + x];
                    if (m <= 0.02f) continue;
                    float ox = f.src.x + (x + 0.5f - f.sil.x) * sx - 0.5f;
                    float oy = f.src.y + (y + 0.5f - f.sil.y) * sy - 0.5f;
                    var c = Sample(src, W, H, ox, oy);
                    c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(m * 1.4f) * alphaMul);
                    outPx[y * W + x] = c;
                }
            return Make(outPx, W, H);
        }

        // 亮线：图层里的骨骼、器官提亮用（白色，按原图亮度和 alpha）
        static Texture2D WhiteOf(Texture2D t)
        {
            var px = t.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float lum = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;
                byte a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(0.35f + lum));
                px[i] = new Color32(255, 255, 255, a);
            }
            return Make(px, t.width, t.height);
        }

        // 光晕：轮廓往外晕开几个像素、越外越淡
        static Texture2D Halo(float[] mask, int W, int H, int r)
        {
            var a = (float[])mask.Clone();
            var tmp = new float[W * H];
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float s = 0f; int n = 0;
                        for (int k = -r; k <= r; k++) { int xx = x + k; if (xx < 0 || xx >= W) continue; s += a[y * W + xx]; n++; }
                        tmp[y * W + x] = s / n;
                    }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float s = 0f; int n = 0;
                        for (int k = -r; k <= r; k++) { int yy = y + k; if (yy < 0 || yy >= H) continue; s += tmp[yy * W + x]; n++; }
                        a[y * W + x] = s / n;
                    }
            }
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++)
            {
                float v = Mathf.Clamp01(Mathf.Max(a[i] * 1.8f, mask[i] * 0.55f));
                px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(v * 255f));
            }
            return Make(px, W, H);
        }

        static Texture2D Make(Color32[] px, int W, int H)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
