using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 透视图层贴合人物：按这个人真实的身体、脑袋贴图（体型、头型、年龄大小、朝向）算出人形轮廓，
    /// 把美术画的人体图层贴进轮廓里；另外做一张向外晕开的光晕，透视时整个人微微发光。
    /// 脑袋和身子分开贴（2027-01-01 Arend 审 E06 SH17b：整个人一起拉伸，头大身子小的孩子颅骨被压扁、肋骨被裁掉）：
    /// 颅骨对准真实的脑袋，胸腹一行一行对准真实的身子；位置和大小直接问原版的渲染树，不自己估。
    /// 每种“体型+头型+大小+朝向”只算一次（读贴图像素要绕一下 GPU：原版贴图不可读）。
    /// 画布：1.5×2 格，中心在 DrawPos 往北 0.2 格（和美术图层同一画布）。
    /// </summary>
    public static class XrayFit
    {
        public class Fit
        {
            public Texture2D body, halo, shine;
            public float[] mask, headMask, bodyMask; public int w, h;
            public RectInt head, srcHead;            // 脑袋：真实轮廓范围、美术图里脑袋的范围（像素，y 从下往上）
            public float[] rowL, rowR, srcL, srcR;   // 身子：每一行的左右边（真实轮廓、美术图）
            public float y0, y1, sy0, sy1;           // 身子：真实的下沿、锁骨那一行；美术图的下沿、上沿
            public Color veil;                       // 人体底色（肩膀被脑袋挡住那一段只铺底色）
            public readonly Dictionary<Texture2D, Texture2D> lesions = new Dictionary<Texture2D, Texture2D>();
        }

        const float CanvasW = 1.5f, CanvasH = 2f, CanvasUp = 0.2f;
        static readonly Dictionary<string, Fit> cache = new Dictionary<string, Fit>();
        static readonly Dictionary<Texture2D, Color32[]> pixels = new Dictionary<Texture2D, Color32[]>();
        static readonly HashSet<string> failed = new HashSet<string>();

        public static void ClearCache() { cache.Clear(); pixels.Clear(); failed.Clear(); geos.Clear(); }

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
            var g = GeoOf(p, rot, bw, hw);
            string key = p.story.bodyType.defName + "|" + (p.story.headType?.defName ?? "-") + "|" + face.AsInt + "|" + g + "|" + art.GetInstanceID();
            if (cache.TryGetValue(key, out var fit)) return fit;
            if (failed.Contains(key)) return null;
            try { fit = Build(p, face, art, g); }
            catch (System.Exception e) { Log.Warning("[导演] 透视贴合计算失败，按原图层画：" + e.Message); fit = null; }
            if (fit == null) failed.Add(key); else cache[key] = fit;
            return fit;
        }

        // ---------------- 真实的身子、脑袋画在哪、多大 ----------------

        /// <summary>相对身子根部（BodyPose 给的位置）、没转之前的坐标；朝西的已翻成朝东。</summary>
        class Geo
        {
            public Vector2 body, head; public float bw, hw; public bool measured;
            public override string ToString() => $"{body.x:0.00},{body.y:0.00},{bw:0.00}|{head.x:0.00},{head.y:0.00},{hw:0.00}";
        }
        static readonly Dictionary<string, Geo> geos = new Dictionary<string, Geo>();   // 每人每个朝向量一次：点头之类的小动作不重算
        static readonly MethodInfo mParms = AccessTools.Method(typeof(PawnRenderer), "GetDrawParms");

        /// <summary>原版这一刻画这个人用的参数（孩子的身子整体有偏移，也在里面）。</summary>
        internal static PawnDrawParms Parms(Pawn p, Vector3 at, float angle, Rot4 rot) =>
            (PawnDrawParms)mParms.Invoke(p.Drawer.renderer, new object[] { at, angle, rot, RotDrawMode.Fresh, PawnRenderFlags.None });

        static Geo GeoOf(Pawn p, Rot4 rot, float bw, float hw)
        {
            string id = p.thingIDNumber + "|" + rot.AsInt + "|" + (p.GetPosture() == PawnPosture.Standing ? 0 : 1) + "|" + bw.ToString("0.00") + "|" + hw.ToString("0.00");
            if (geos.TryGetValue(id, out var g)) return g;
            var off = p.Drawer.renderer.BaseHeadOffsetAt(rot);
            g = new Geo { bw = bw, hw = hw, head = new Vector2(off.x, off.z) };
            try
            {
                var tree = p.Drawer.renderer.renderTree;
                tree.EnsureInitialized(PawnRenderFlags.None);
                var parms = Parms(p, p.DrawPos, 0f, rot);
                if (Node(tree, PawnRenderNodeTagDefOf.Body, parms, out var b, out var bs) && Node(tree, PawnRenderNodeTagDefOf.Head, parms, out var h, out var hs)
                    && bs > 0.2f && bs < 4f && hs > 0.2f && hs < 4f && b.magnitude < 1f && h.magnitude < 1.2f)
                    g = new Geo { body = b, head = h, bw = bs, hw = hs, measured = true };
            }
            catch (System.Exception e) { Log.WarningOnce("[导演] 量不到真实的身子和脑袋，透视按估算的位置画：" + e.Message, 77120612); }
            if (rot == Rot4.West) { g.body.x = -g.body.x; g.head.x = -g.head.x; }
            geos[id] = g;
            Log.Message($"[导演] 透视 {p.LabelShort}：{(g.measured ? "量到" : "估算")} 身子 {g.body} 宽 {g.bw:0.00}，头 {g.head} 宽 {g.hw:0.00}（体型 {p.story.bodyType.defName}，{p.ageTracker.AgeBiologicalYears} 岁）。");
            return g;
        }

        static bool Node(PawnRenderTree tree, PawnRenderNodeTagDef tag, PawnDrawParms parms, out Vector2 off, out float size)
        {
            off = Vector2.zero; size = 0f;
            if (!tree.TryGetNodeByTag(tag, out var node) || node == null || !tree.TryGetMatrix(node, parms, out var m)) return false;
            var mesh = node.GetMesh(parms);
            if (mesh == null) return false;
            off = new Vector2(m.m03 - parms.matrix.m03, m.m23 - parms.matrix.m23);
            size = mesh.bounds.size.x * new Vector3(m.m00, m.m10, m.m20).magnitude;
            return true;
        }

        /// <summary>胸腹中间（意志云待的地方）相对身子根部的位置；还没算过轮廓返回 false。</summary>
        public static bool Chest(Fit f, bool west, out Vector2 at)
        {
            at = Vector2.zero;
            if (f == null) return false;
            float ppc = f.w / CanvasW, y = Mathf.Lerp(f.y0, f.y1, 0.6f); int r = Mathf.Clamp(Mathf.RoundToInt(y), 0, f.h - 1);
            float x = ((f.rowL[r] + f.rowR[r]) / 2f + 0.5f) / ppc - CanvasW / 2f;
            at = new Vector2(west ? -x : x, (y + 0.5f) / ppc + CanvasUp - CanvasH / 2f);
            return true;
        }

        static Fit Build(Pawn p, Rot4 face, Texture2D art, Geo g)
        {
            int W = art.width, H = art.height;
            float ppc = W / CanvasW;                              // 每格多少像素
            var bodyTex = ContentFinder<Texture2D>.Get(p.story.bodyType.bodyNakedGraphicPath + DirSuffix(face), false);
            if (bodyTex == null) return null;
            var f = new Fit { w = W, h = H, mask = new float[W * H], headMask = new float[W * H], bodyMask = new float[W * H] };
            Stamp(f.bodyMask, W, H, ppc, bodyTex, g.bw, g.body);
            var hp = p.story.headType?.graphicPath;
            var headTex = hp != null ? ContentFinder<Texture2D>.Get(hp + DirSuffix(face), false) : null;
            if (headTex != null) Stamp(f.headMask, W, H, ppc, headTex, g.hw, g.head);
            for (int i = 0; i < f.mask.Length; i++) f.mask[i] = Mathf.Max(f.bodyMask[i], f.headMask[i]);
            var body = Bounds(f.bodyMask, W, H, 0.3f);
            f.head = Bounds(f.headMask, W, H, 0.3f);
            if (body.width < 4 || body.height < 4) return null;

            var artPx = Read(art, W, H);
            var artA = new float[W * H];
            for (int i = 0; i < artA.Length; i++) artA[i] = artPx[i].a / 255f;
            var src = Bounds(artA, W, H, 0.12f);
            if (src.width < 4 || src.height < 4) return null;
            Rows(artA, W, H, 0.12f, out f.srcL, out f.srcR);
            // 脖子 = 中间一段里最窄的一行
            int neck = src.y + src.height / 2; float narrow = float.MaxValue;
            for (int y = src.y + (int)(src.height * 0.4f); y < src.y + (int)(src.height * 0.75f); y++)
                if (f.srcR[y] >= f.srcL[y] && f.srcR[y] - f.srcL[y] < narrow) { narrow = f.srcR[y] - f.srcL[y]; neck = y; }
            // 美术图的脑袋：外面有一圈底色，往里收一点，颅骨才撑满真实的脑袋
            float hl = W, hr = 0f;
            for (int y = neck + 1; y < src.yMax; y++) if (f.srcR[y] >= f.srcL[y]) { hl = Mathf.Min(hl, f.srcL[y]); hr = Mathf.Max(hr, f.srcR[y]); }
            int inX = Mathf.RoundToInt((hr - hl) * 0.05f), inY = Mathf.RoundToInt((src.yMax - neck) * 0.04f);
            f.srcHead = new RectInt((int)hl + inX, neck + inY, Mathf.Max(4, (int)(hr - hl) + 1 - 2 * inX), Mathf.Max(4, src.yMax - neck - 2 * inY));
            f.veil = (Color)artPx[Mathf.Clamp(neck + (src.yMax - neck) / 2, 0, H - 1) * W + Mathf.Clamp((int)(hl + (hr - hl) * 0.05f), 0, W - 1)];
            f.sy0 = src.y; f.sy1 = neck - 1;
            Widen(f.srcL, f.srcR, src.y, neck - 1, 0.8f);
            // 真实的身子：脑袋压住肩膀的那一段，锁骨往下让一点，别全藏在下巴后面
            Rows(f.bodyMask, W, H, 0.3f, out f.rowL, out f.rowR);
            Widen(f.rowL, f.rowR, body.y, body.yMax - 1, 0.7f);
            f.y0 = body.y; f.y1 = body.yMax - 1;
            if (f.head.height > 4 && f.head.y < f.y1) f.y1 = Mathf.Max(f.y0 + body.height * 0.5f, Mathf.Lerp(f.head.y, f.y1, 0.35f));

            f.body = Warp(artPx, f, true);
            f.shine = WhiteOf(f.body);
            f.halo = Halo(f.mask, W, H, Mathf.Max(3, Mathf.RoundToInt(ppc * 0.06f)));
            return f;
        }

        static void Rows(float[] a, int W, int H, float th, out float[] l, out float[] r)
        {
            l = new float[H]; r = new float[H];
            for (int y = 0; y < H; y++)
            {
                l[y] = W; r[y] = -1;
                for (int x = 0; x < W; x++) if (a[y * W + x] > th) { if (x < l[y]) l[y] = x; r[y] = x; }
            }
        }

        // 太窄的行（圆角的下摆、肩膀尖）按最宽处的 min 倍算，免得骨盆被挤成一条；再上下抹平一点
        static void Widen(float[] l, float[] r, int y0, int y1, float min)
        {
            float max = 0f;
            for (int y = y0; y <= y1; y++) max = Mathf.Max(max, r[y] - l[y]);
            var c = new float[l.Length]; var h = new float[l.Length];
            float lastC = -1f;
            for (int y = y0; y <= y1; y++) if (r[y] >= l[y]) { lastC = (l[y] + r[y]) / 2f; break; }
            for (int y = y0; y <= y1; y++)
            {
                if (r[y] >= l[y]) lastC = (l[y] + r[y]) / 2f;
                c[y] = lastC; h[y] = Mathf.Max(r[y] - l[y], max * min) / 2f;
            }
            for (int y = y0; y <= y1; y++)
            {
                float sc = 0f, sh = 0f; int n = 0;
                for (int k = -4; k <= 4; k++) { int yy = y + k; if (yy < y0 || yy > y1) continue; sc += c[yy]; sh += h[yy]; n++; }
                l[y] = sc / n - sh / n; r[y] = sc / n + sh / n;
            }
        }

        /// <summary>病灶层：用同一套对位和裁剪（脑袋归脑袋、身子归身子）。</summary>
        public static Texture2D Lesion(Fit fit, Texture2D les)
        {
            if (fit == null || les == null) return les;
            if (fit.lesions.TryGetValue(les, out var t)) return t;
            if (les.width != fit.w || les.height != fit.h) { fit.lesions[les] = les; return les; }
            t = Warp(Read(les, fit.w, fit.h), fit, false);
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

        // 美术图层：脑袋贴到真实的脑袋上，身子一行一行贴到真实的身子上，轮廓外面的裁掉（边缘柔一点）。
        // person=true 画人体（脑袋挡住后面的锁骨肋骨）；false 画病灶（不挡，喉咙里的瘤要看得见）
        static Texture2D Warp(Color32[] src, Fit f, bool person)
        {
            int W = f.w, H = f.h;
            var outPx = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    float mh = Mathf.Clamp01(f.headMask[i] * 1.4f), mb = Mathf.Clamp01(f.bodyMask[i] * 1.4f);
                    if (mh <= 0.02f && mb <= 0.02f) continue;
                    Color body = Color.clear, head = Color.clear;
                    if (mb > 0.02f)
                    {
                        if (y > f.y1) body = person ? f.veil : Color.clear;
                        else
                        {
                            float v = Mathf.Clamp01((y - f.y0) / Mathf.Max(1f, f.y1 - f.y0)), sy = Mathf.Lerp(f.sy0, f.sy1, v);
                            int ry = Mathf.Clamp(y, 0, H - 1), rs = Mathf.Clamp(Mathf.RoundToInt(sy), (int)f.sy0, (int)f.sy1);
                            float u = (x - f.rowL[ry]) / Mathf.Max(1f, f.rowR[ry] - f.rowL[ry]);
                            body = u < -0.02f || u > 1.02f ? (person ? f.veil : Color.clear) : Sample(src, W, H, Mathf.Lerp(f.srcL[rs], f.srcR[rs], Mathf.Clamp01(u)), sy);
                        }
                        body.a *= mb * (person ? 1f - mh : 1f);
                    }
                    if (mh > 0.02f)
                    {
                        float u = (x + 0.5f - f.head.x) / f.head.width, v = (y + 0.5f - f.head.y) / f.head.height;
                        head = Sample(src, W, H, f.srcHead.x + u * f.srcHead.width - 0.5f, f.srcHead.y + v * f.srcHead.height - 0.5f);
                        head.a *= mh;
                    }
                    float a = head.a + body.a * (1f - head.a);
                    if (a <= 0.004f) continue;
                    var c = (head * head.a + body * (body.a * (1f - head.a))) / a;
                    c.a = a;
                    outPx[i] = c;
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
