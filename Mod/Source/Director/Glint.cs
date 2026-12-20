using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 琥珀一闪（E04 SH65）：闪光锁死在“这件东西本身被画出来的那一处”。
    /// 不算位置、不发粒子：给 Thing.DrawNowAt / DrawAt 挂后缀，东西画在哪儿，光就叠在哪儿，跟着手臂抬起、换手、走动。
    /// 东西没被画出来（不在手里也不在地上），这一帧就不闪，绝不会闪到头顶或别处。
    /// </summary>
    public static class Glint
    {
        static readonly Dictionary<Thing, int> start = new Dictionary<Thing, int>();
        const int Dur = 36;   // 0.6 秒：0.12 秒亮起，再 0.48 秒灭
        static Texture2D tex; static Material mat;
        static int lastFrame = -1; static readonly HashSet<Thing> drawnThisFrame = new HashSet<Thing>();

        public static void Start(Thing t) { if (t != null) start[t] = Find.TickManager.TicksGame; }
        public static void Clear() => start.Clear();

        public static void DrawAt_Postfix(Thing __instance, Vector3 drawLoc)
        {
            if (start.Count == 0 || __instance == null || !start.TryGetValue(__instance, out int s)) return;
            int age = Find.TickManager.TicksGame - s;
            if (age < 0 || age > Dur) { if (age > Dur) start.Remove(__instance); return; }
            if (Time.frameCount != lastFrame) { lastFrame = Time.frameCount; drawnThisFrame.Clear(); }
            if (!drawnThisFrame.Add(__instance)) return;   // 同一帧 DrawNowAt 和 DrawAt 都走到时只画一次
            float a = age < 7 ? age / 7f : 1f - (age - 7) / (float)(Dur - 7);
            a = Mathf.Clamp01(a);
            if (tex == null)
            {
                const int N = 64; tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Clamp01(1f - r * 2.2f);          // 瓶身里的亮芯
                    float glow = Mathf.Clamp01(1f - r); glow *= glow;   // 外圈柔光
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(core + 0.6f * glow)));
                }
                tex.Apply();
            }
            if (mat == null) mat = MaterialPool.MatFrom(new MaterialRequest(tex, ShaderDatabase.MoteGlow, Color.white));
            var pos = drawLoc; pos.y += 0.02f;   // 就在瓶子上面一层
            float size = 0.55f + 0.15f * a;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(ShaderPropertyIDs.Color, new Color(1f * a, 0.68f * a, 0.22f * a, a));
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size, 1f, size)), mat, 0, null, 0, mpb);
        }
    }
}
