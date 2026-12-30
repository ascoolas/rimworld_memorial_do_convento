using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 闭着眼的头（&lt;眼睛 状态="闭"&gt;）。原版没有闭眼的头，眼睛是画死在头部贴图里的：
    /// 在贴图里找出眼睛（不挨着外轮廓的黑块），用周围的肤色补平，再画一道往下弯的弧线，颜色粗细跟原版描边一致。
    /// 头发、胡子、帽子照原来的层次盖在上面，光照、肤色都不变。
    /// </summary>
    public static class ShutHead
    {
        static readonly Dictionary<(Graphic, float), Graphic> cache = new Dictionary<(Graphic, float), Graphic>();

        public static Graphic For(Pawn p, Graphic orig)
        {
            if (!Eyes.IsShut(p) || !(orig is Graphic_Multi gm)) return orig;
            float width = HumanlikeMeshPoolUtility.HumanlikeHeadWidthForPawn(p);
            if (cache.TryGetValue((orig, width), out var got)) return got;
            Graphic result = orig;
            try
            {
                var copy = (Graphic_Multi)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gm, null);
                var src = AnimalSkins.multiMats(gm);
                var mats = (Material[])src.Clone();
                var done = new Dictionary<Texture, Material>();
                for (int i = 1; i < src.Length; i++)   // 0 北 1 东 2 南 3 西；背面没有眼睛
                {
                    var m = src[i];
                    if (m == null || !(m.mainTexture is Texture2D tex)) continue;
                    if (!done.TryGetValue(tex, out var nm))
                    {
                        var px = XrayFit.Read(tex, tex.width, tex.height);
                        var outp = px == null ? null : Close(px, tex.width, tex.height, width, i);
                        if (outp == null) { Log.Warning($"[导演] 闭眼：{gm.path} 朝向 {i} 没找到眼睛，这一面保持原样。"); nm = m; }
                        else
                        {
                            var t = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, true) { filterMode = tex.filterMode, wrapMode = TextureWrapMode.Clamp, anisoLevel = tex.anisoLevel };
                            t.SetPixels32(outp); t.Apply(true, false);
                            nm = new Material(m) { mainTexture = t };
                        }
                        done[tex] = nm;
                    }
                    mats[i] = nm;
                }
                AnimalSkins.multiMats(copy) = mats;
                result = copy;
            }
            catch (System.Exception e) { Log.Warning("[导演] 闭眼贴图生成失败，保持睁眼：" + e.Message); }
            cache[(orig, width)] = result;
            return result;
        }

        static float Lum(Color32 c) => (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;

        /// <summary>贴图 y 朝上。width = 头在画面上宽几格（换算眼睛该在哪）。找不到眼睛返回 null。</summary>
        public static Color32[] Close(Color32[] px, int W, int H, float width, int dir)
        {
            float cell = W / width;   // 一格多少像素
            float ey = H * 0.5f - 0.03f * cell;
            var guess = dir == 2 ? new[] { W * 0.5f - 0.095f * cell, W * 0.5f + 0.095f * cell } : new[] { W * 0.5f + (dir == 1 ? 0.17f : -0.17f) * cell };
            // 肤色亮度：脸上不透明像素的中位数
            var lums = new List<float>();
            for (int i = 0; i < px.Length; i++) if (px[i].a > 200) lums.Add(Lum(px[i]));
            if (lums.Count == 0) return null;
            lums.Sort(); float skin = lums[lums.Count * 6 / 10];
            // 黑块分组；挨着透明边的是外轮廓
            var group = new int[px.Length]; var edge = new List<bool> { false }; var sets = new List<List<int>> { null };
            var stack = new Stack<int>();
            bool Dark(int i) => px[i].a > 128 && Lum(px[i]) < skin * 0.5f;
            for (int s = 0; s < px.Length; s++)
            {
                if (group[s] != 0 || !Dark(s)) continue;
                int id = sets.Count; var set = new List<int>(); bool rim = false;
                group[s] = id; stack.Push(s);
                while (stack.Count > 0)
                {
                    int i = stack.Pop(); set.Add(i); int x = i % W, y = i / W;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) { rim = true; continue; }
                        int n = ny * W + nx;
                        if (px[n].a <= 128) { rim = true; continue; }
                        if (group[n] == 0 && Dark(n)) { group[n] = id; stack.Push(n); }
                    }
                }
                sets.Add(set); edge.Add(rim);
            }
            var outp = (Color32[])px.Clone(); var hole = new bool[px.Length]; var arcs = new List<Vector2>();
            foreach (float gx in guess)
            {
                float reach = 0.085f * cell; int best = 0, hit = 0;
                for (int id = 1; id < sets.Count; id++)
                {
                    if (edge[id]) continue;
                    int n = 0; foreach (int i in sets[id]) if (Near(i, W, gx, ey, reach)) n++;
                    if (n > hit) { hit = n; best = id; }
                }
                var eye = best > 0 ? sets[best] : null;
                if (eye == null)
                {
                    // 眼睛跟外轮廓连在一起：只取该有眼睛的那一小圈
                    eye = new List<int>();
                    for (int i = 0; i < px.Length; i++) if (group[i] != 0 && Near(i, W, gx, ey, 0.065f * cell)) eye.Add(i);
                }
                if (eye.Count < 3) continue;
                float cx = 0f, cy = 0f; foreach (int i in eye) { cx += i % W; cy += i / W; }
                arcs.Add(new Vector2(cx / eye.Count, cy / eye.Count));
                // 连同边上的过渡像素一起挖掉（不碰外轮廓）
                var own = new HashSet<int>(eye); int d = Mathf.Max(2, Mathf.RoundToInt(W / 128f * 2.5f));
                foreach (int i in eye)
                    for (int dy = -d; dy <= d; dy++) for (int dx = -d; dx <= d; dx++)
                    {
                        int x = i % W + dx, y = i / W + dy; if (x < 0 || y < 0 || x >= W || y >= H || dx * dx + dy * dy > d * d) continue;
                        int n = y * W + x; if (px[n].a > 128 && (group[n] == 0 || own.Contains(n))) hole[n] = true;
                    }
            }
            if (arcs.Count == 0) return null;
            int far = Mathf.CeilToInt(0.14f * cell);
            for (int i = 0; i < px.Length; i++)
            {
                if (!hole[i]) continue;
                float r = 0f, g = 0f, b = 0f, w = 0f; int x0 = i % W, y0 = i / W;
                for (int dy = -far; dy <= far; dy++) for (int dx = -far; dx <= far; dx++)
                {
                    int x = x0 + dx, y = y0 + dy; if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    int n = y * W + x; if (hole[n] || px[n].a < 250 || Lum(px[n]) < skin * 0.85f) continue;   // 描边的过渡像素不算肤色
                    float k = 1f / (dx * dx + dy * dy); k *= k; r += px[n].r * k; g += px[n].g * k; b += px[n].b * k; w += k;
                }
                if (w > 0f) outp[i] = new Color32((byte)(r / w), (byte)(g / w), (byte)(b / w), px[i].a);
            }
            // 闭眼的弧线：中间低、两头高
            float half = 0.06f * cell, thick = 0.0125f * cell, sag = 0.013f * cell;
            foreach (var c in arcs)
                for (int y = Mathf.Max(0, (int)(c.y - half)); y <= Mathf.Min(H - 1, (int)(c.y + half) + 1); y++)
                    for (int x = Mathf.Max(0, (int)(c.x - half) - 2); x <= Mathf.Min(W - 1, (int)(c.x + half) + 2); x++)
                    {
                        int i = y * W + x; if (px[i].a <= 128) continue;
                        float best = 99f;
                        for (int k = 0; k <= 16; k++)
                        {
                            float u = k / 8f - 1f, ax = c.x + u * half, ay = c.y - sag + 2f * sag * u * u;
                            best = Mathf.Min(best, Mathf.Sqrt((x - ax) * (x - ax) + (y - ay) * (y - ay)));
                        }
                        float a = Mathf.Clamp01(thick + 0.5f - best); if (a <= 0f) continue;
                        outp[i] = Color32.Lerp(outp[i], new Color32(12, 10, 10, outp[i].a), a);
                    }
            return outp;
        }

        static bool Near(int i, int W, float x, float y, float r) { float dx = i % W - x, dy = i / W - y; return dx * dx + dy * dy <= r * r; }
    }
}
