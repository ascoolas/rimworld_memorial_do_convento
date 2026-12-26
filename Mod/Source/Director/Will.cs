using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// “意志密云”（E04 首秀；E05、E06、E08、E10 复用）：透视时在被看的人胃上方、心下方画一团深灰紫的云（Vontade）。
    /// · 只在 &lt;透视 … 意志="显示"&gt; 时画，跟着透视图层淡入淡出；巴尔塔萨不可透视，所以他的云永远不画。
    /// · 大小 0.25–0.45 格（每人固定，按演员名/编号），鼓动 0.95↔1.05 周期 3 秒，不旋转；每 6 人里 1 团慢慢上浮 0.3 格再回落。
    /// · 物品版（圣体 MD_Hostia）：冷光晕 + 0.36 格的云（淡紫边）0.8 秒里长出来、鼓动；物品被人拿着也跟着走。
    /// · &lt;意志 飞入 从=人 到=人|格子&gt;：云离开人体，沿上拱弧线 1.5 秒飘进瓶口（拖尾 Vontade_Rasto），瓶里暗一档。
    /// 挂点按美术 art/xray/out_e04/Vontade_Anchor.json（格，相对透视画布中心 = DrawPos + 0.2）。
    /// </summary>
    public static class Will
    {
        static readonly Color Tint = new Color(70 / 255f, 58 / 255f, 82 / 255f);
        static readonly HashSet<Pawn> shown = new HashSet<Pawn>();
        static bool viewAll;                       // 视野模式：视野里所有人都显示
        static readonly HashSet<Thing> things = new HashSet<Thing>();
        static readonly Dictionary<Pawn, int> bottle = new Dictionary<Pawn, int>();   // 拿着瓶子的人 → 瓶里收了几团
        class Flight { public Vector3 from; public Pawn fromPawn; public Pawn toPawn; public Vector3 to; public int start, ticks; public float size; }
        static readonly List<Flight> flights = new List<Flight>();
        static readonly HashSet<Pawn> gone = new HashSet<Pawn>();   // 云已经飞走的人

        public static void Clear() { shown.Clear(); viewAll = false; things.Clear(); thingStart.Clear(); bottle.Clear(); flights.Clear(); gone.Clear(); loose.Clear(); jars.Clear(); pours.Clear(); }
        public static void Show(Pawn p, bool on) { if (p == null) return; if (on) shown.Add(p); else shown.Remove(p); }
        public static void ShowView(bool on) => viewAll = on;
        public static void ShowThing(Thing t, bool on) { if (t == null) return; if (on) { if (things.Add(t)) thingStart[t] = Find.TickManager.TicksGame; } else { things.Remove(t); thingStart.Remove(t); } }
        static readonly Dictionary<Thing, int> thingStart = new Dictionary<Thing, int>();
        public static void HideAll() { shown.Clear(); viewAll = false; things.Clear(); thingStart.Clear(); }
        public static bool Shows(Pawn p) => p != null && !gone.Contains(p) && !Xray.Forbidden(p) && (shown.Contains(p) || viewAll);

        // ---------------- 挂点、大小、动态 ----------------

        // 美术定的“腹上”挂点：x 在南/北面左右略偏（心在左），侧面 0.03；z 都是画布中心下 0.15
        static Vector2 Anchor(string body, Rot4 rot)
        {
            float sx;
            switch (body) { case "Female": sx = 0.047f; break; case "Thin": sx = 0.041f; break; case "Fat": case "Hulk": sx = 0.072f; break; case "Child": sx = 0.052f; break; default: sx = 0.054f; break; }
            if (rot == Rot4.North) return new Vector2(-sx, -0.15f);
            if (rot == Rot4.East) return new Vector2(0.03f, -0.15f);
            if (rot == Rot4.West) return new Vector2(-0.03f, -0.15f);
            return new Vector2(sx, -0.15f);
        }

        static int Seed(Pawn p)
        {
            var card = Stage.Instance?.CardOf(p);
            return card != null ? card.GetHashCode() : p.thingIDNumber * 7919;
        }

        static float SizeOf(Pawn p) => 0.25f + 0.2f * Mathf.Abs(Seed(p) % 1000) / 1000f;

        /// <summary>这团云现在在地图上的位置（画布中心 + 挂点 + 外飘）。</summary>
        public static Vector3 CloudPos(Pawn p, string body, float scale)
        {
            Xray.BodyPose(p, out var at, out var rot, out var q);
            var a = Anchor(body, rot);
            var pos = at + q * new Vector3(a.x * scale, 0f, (0.2f + a.y) * scale);
            int seed = Mathf.Abs(Seed(p));
            pos.z += LooseOf(p) * scale;
            if (seed % 6 == 0 && !loose.ContainsKey(p))
            {
                float period = 4f + (seed / 6 % 3);   // 4–6 秒
                float t = (Find.TickManager.TicksGame / 60f + seed % 97) / period;
                pos.z += 0.3f * Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f));
            }
            return pos;
        }

        static float Pulse(int seed) => 1f + 0.05f * Mathf.Sin(Find.TickManager.TicksGame / 60f * Mathf.PI * 2f / 3f + (seed % 360) * Mathf.Deg2Rad);

        static Texture2D cloud, trail;
        static Texture2D Cloud => cloud ?? (cloud = ContentFinder<Texture2D>.Get("MemorialDirector/Flecks/Vontade", false));
        static Texture2D Trail => trail ?? (trail = ContentFinder<Texture2D>.Get("MemorialDirector/Flecks/Vontade_Rasto", false));
        static readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
        static readonly Color Rim = new Color(200 / 255f, 175 / 255f, 235 / 255f);   // 物品版云外圈的淡紫边
        static Material Mat(Texture2D tex, float alpha) => Mat(tex, alpha, Tint);
        static Material Mat(Texture2D tex, float alpha, Color tint)
        {
            int a = Mathf.Clamp(Mathf.RoundToInt(alpha * 20f), 0, 20);
            int key = (tex.GetInstanceID() * 32 + a) * 3 + (tint == Tint ? 0 : 1);
            if (!mats.TryGetValue(key, out var m))
            {
                m = MaterialPool.MatFrom(new MaterialRequest(tex, ShaderDatabase.Transparent, new Color(tint.r, tint.g, tint.b, a / 20f)));
                mats[key] = m;
            }
            return m;
        }

        static void DrawCloud(Vector3 pos, float size, float alpha) => DrawCloud(pos, size, alpha, Tint);
        static void DrawCloud(Vector3 pos, float size, float alpha, Color tint, float up = 0f, float ang = 0f)
        {
            var tex = Cloud; if (tex == null || alpha < 0.02f || size < 0.01f) return;
            pos.y = AltitudeLayer.PawnState.AltitudeFor() + (tint == Tint ? 0.03f : 0.028f) + up;   // 画在透视人体图层、病灶层之上；淡紫边垫在云下面
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.AngleAxis(ang, Vector3.up), new Vector3(size, 1f, size)), Mat(tex, alpha, tint), 0);
        }

        // 物品版的冷光晕（和人体透视同一种冷白蓝），程序生成的柔边圆
        static Texture2D halo; static Material haloMat;
        static void DrawHalo(Vector3 pos, float size, float strength)
        {
            if (strength < 0.02f) return;
            if (halo == null)
            {
                const int N = 64; halo = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy); float a = Mathf.Clamp01(1f - r); a = a * a;
                    halo.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                halo.Apply();
            }
            if (haloMat == null) haloMat = MaterialPool.MatFrom(new MaterialRequest(halo, ShaderDatabase.MoteGlow, new Color(0.78f, 0.95f, 1f, 1f)));
            pos.y = AltitudeLayer.PawnState.AltitudeFor() + 0.026f;
            var mpb = new MaterialPropertyBlock(); mpb.SetColor(ShaderPropertyIDs.Color, new Color(0.78f * strength, 0.95f * strength, strength, strength));
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size, 1f, size)), haloMat, 0, null, 0, mpb);
        }

        /// <summary>透视图层画完以后，给这个人画云（Xray.Draw 调）。</summary>
        public static void DrawOn(Pawn p, string body, float scale, float alpha)
        {
            if (!Shows(p)) return;
            int seed = Mathf.Abs(Seed(p));
            DrawCloud(CloudPos(p, body, scale), SizeOf(p) * scale * Pulse(seed), alpha);
        }

        // ---------------- 离体 / 缩回 ----------------
        class Loose { public float a, b; public int start, ticks; public float Now => Mathf.Lerp(a, b, Easing.K(null, (Find.TickManager.TicksGame - start) / (float)Mathf.Max(1, ticks))); }
        static readonly Dictionary<Pawn, Loose> loose = new Dictionary<Pawn, Loose>();
        static float LooseOf(Pawn p) { if (loose.Count == 0 || !loose.TryGetValue(p, out var l)) return 0f; float h = l.Now; return h + 0.03f * Mathf.Clamp01(h * 5f) * Mathf.Sin(Find.TickManager.TicksGame / 60f * 2.6f); }
        /// <summary>云从身体里慢慢浮起来（height 格）；height=0 = 缩回身体里。</summary>
        public static void Loosen(Pawn p, float height, float seconds)
        {
            if (p == null || Xray.Forbidden(p)) return;
            loose[p] = new Loose { a = loose.TryGetValue(p, out var o) ? o.Now : 0f, b = height, start = Find.TickManager.TicksGame, ticks = Mathf.RoundToInt(seconds * 60f) };
        }

        // ---------------- 放在桌上、箱子上的瓶子：瓶里的云显形 ----------------
        class Jar { public Vector3 pos; public float a, b; public int start, ticks, n; }
        static readonly List<Jar> jars = new List<Jar>();
        public static void JarAt(Vector3 pos, int n, float alpha, float seconds)
        {
            var j = jars.FirstOrDefault(x => (x.pos - pos).MagnitudeHorizontal() < 0.3f);
            if (j == null) jars.Add(j = new Jar { pos = pos });
            j.a = JarNow(j); j.b = alpha; j.n = n; j.start = Find.TickManager.TicksGame; j.ticks = Mathf.RoundToInt(seconds * 60f);
        }
        static float JarNow(Jar j) => Mathf.Lerp(j.a, j.b, j.ticks <= 0 ? 1f : Easing.K(null, (Find.TickManager.TicksGame - j.start) / (float)j.ticks));

        // ---------------- 倒进圆球：一长串云从瓶口流到道具的某个部位 ----------------
        class Pour { public Pawn from; public Building_MDProp prop; public Vector2 seat; public int start, ticks, n; public float level; }
        static readonly List<Pour> pours = new List<Pour>();
        public static void PourInto(Pawn from, Building_MDProp prop, Vector2 seat, int n, float seconds)
        {
            if (from == null || prop == null) return;
            pours.Add(new Pour { from = from, prop = prop, seat = seat, n = Mathf.Max(1, n), start = Find.TickManager.TicksGame, ticks = Mathf.Max(30, Mathf.RoundToInt(seconds * 60f)), level = bottle.TryGetValue(from, out var b) ? b : 0 });
        }

        static void DrawJarsAndPours()
        {
            foreach (var j in jars)
            {
                float a = JarNow(j); if (a < 0.02f) continue;
                float t = Find.TickManager.TicksGame / 60f, beat = 1f + 0.08f * Mathf.Sin(t * 2.1f);
                float deep = Mathf.Clamp01(0.35f + 0.13f * j.n);
                DrawCloud(j.pos + new Vector3(0.02f * Mathf.Sin(t * 0.9f), 0f, 0.015f * Mathf.Sin(t * 1.3f)), 0.3f * beat, 0.45f * a, Rim, 0.001f * 2f);
                DrawCloud(j.pos + new Vector3(0.03f * Mathf.Sin(t * 0.7f), 0f, 0.02f * Mathf.Cos(t * 0.8f)), 0.24f * beat, deep * a, Tint, 0f, 14f * Mathf.Sin(t * 0.5f));
                DrawCloud(j.pos + new Vector3(-0.03f * Mathf.Sin(t * 0.8f + 1f), 0f, -0.02f * Mathf.Cos(t * 0.6f)), 0.2f, deep * a * 0.8f, Tint, 0.001f, -t * 20f);
            }
            for (int i = pours.Count - 1; i >= 0; i--)
            {
                var r = pours[i];
                if (r.from == null || !r.from.Spawned || r.prop == null || !r.prop.Spawned) { pours.RemoveAt(i); continue; }
                float T = (Find.TickManager.TicksGame - r.start) / (float)r.ticks;
                const float One = 0.35f;   // 每团飞的时间占总长的比例，前后重叠成一串
                var a = HandPos(r.from) + new Vector3(0f, 0f, 0.12f); var b = r.prop.SeatWorld(r.seat);
                for (int k = 0; k < r.n; k++)
                {
                    float t = (T - k * (1f - One) / Mathf.Max(1, r.n - 1)) / One; if (t <= 0f || t >= 1f) continue;
                    float e = t * t * (3f - 2f * t);
                    var pos = Vector3.Lerp(a, b, e); pos.z += (0.35f + 0.12f * Mathf.Sin(k * 2.4f)) * Mathf.Sin(e * Mathf.PI); pos.x += 0.06f * Mathf.Sin(k * 1.7f + t * 5f);
                    DrawCloud(pos, Mathf.Lerp(0.14f, 0.34f, e), Mathf.Clamp01(Mathf.Min(t, 1f - t) * 6f), Tint, Above);
                }
                if (r.level > 0f) bottle[r.from] = Mathf.RoundToInt(r.level * Mathf.Clamp01(1f - T));
                if (T >= 1f) { pours.RemoveAt(i); bottle.Remove(r.from); }
            }
        }
        static float Above => AltitudeLayer.MoteOverhead.AltitudeFor() - AltitudeLayer.PawnState.AltitudeFor() - 0.06f;   // 画在帆、顶棚之上

        // ---------------- 物品、瓶子、飞入 ----------------

        /// <summary>物品现在画在哪：被人拿着就在那人手上。</summary>
        public static Vector3 ThingPos(Thing t)
        {
            if (t.Spawned) return t.DrawPos;
            if (t.ParentHolder is Pawn_CarryTracker ct && ct.pawn != null) return HandPos(ct.pawn);
            if (t.ParentHolder is Pawn_InventoryTracker it && it.pawn != null) return HandPos(it.pawn);
            return Vector3.zero;
        }

        static Vector3 HandPos(Pawn p)
        {
            var r = p.Rotation;
            var off = r == Rot4.North ? new Vector3(0f, 0f, 0.05f) : r == Rot4.East ? new Vector3(0.22f, 0f, -0.1f) : r == Rot4.West ? new Vector3(-0.22f, 0f, -0.1f) : new Vector3(0f, 0f, -0.1f);
            return p.DrawPos + off;
        }

        public static void Fly(Pawn from, Pawn toHolder, Vector3? toPoint, float seconds)
        {
            if (from == null || Xray.Forbidden(from)) return;
            string body = Xray.BodyKeyPublic(from); float sc = Xray.BodyScalePublic(body);
            flights.Add(new Flight { from = CloudPos(from, body, sc), fromPawn = from, toPawn = toHolder, to = toPoint ?? Vector3.zero,
                                     start = Find.TickManager.TicksGame, ticks = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f)), size = SizeOf(from) * sc });
            gone.Add(from);   // 云离开了这个人：他身上不再画
        }

        /// <summary>每帧画（Stage 调）：物品上的小云、瓶里的云、飞行中的云。</summary>
        public static void Draw()
        {
            var map = Find.CurrentMap; if (map == null) return;
            DrawJarsAndPours();
            foreach (var t in things.ToList())
            {
                if (t.Destroyed) { things.Remove(t); continue; }
                var pos = ThingPos(t); if (pos == Vector3.zero) continue;
                // 2026-12-19 Arend：圣体上的云原来 0.12 格，看着像屏幕上的污点。改成：冷光晕先亮起，云 0.8 秒里从圆片里“长”出来（0.36 格），
                // 外面一圈淡紫边把它和黑衣服分开，持续明显鼓动。
                float age = (Find.TickManager.TicksGame - (thingStart.TryGetValue(t, out var st0) ? st0 : 0)) / 60f;
                float grow = Mathf.Clamp01(age / 0.8f); grow = grow * grow * (3f - 2f * grow);
                float beat = 1f + 0.12f * Mathf.Sin(Find.TickManager.TicksGame / 60f * Mathf.PI * 2f / 1.6f);
                var c = pos + new Vector3(0f, 0f, 0.05f);
                DrawHalo(c, 1.1f * (0.6f + 0.4f * grow) * beat, 0.75f * Mathf.Clamp01(age / 0.4f));
                DrawCloud(c, 0.46f * grow * beat, 0.7f, Rim);
                DrawCloud(c, 0.36f * grow * beat, 1f);
            }
            foreach (var kv in bottle.ToList())
            {
                var p = kv.Key; if (p == null || !p.Spawned || p.Map != map || kv.Value <= 0) continue;
                if (!(p.carryTracker?.CarriedThing?.def.defName.StartsWith("MD_Frasco") ?? false)) continue;
                float level = Mathf.Clamp01(kv.Value * 0.3f);
                DrawCloud(HandPos(p), 0.18f, 0.35f + 0.6f * level);   // 瓶里一团，收得越多越浓
            }
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                float t = Mathf.Clamp01((Find.TickManager.TicksGame - f.start) / (float)f.ticks);
                var to = f.toPawn != null && f.toPawn.Spawned ? HandPos(f.toPawn) : f.to;
                float e = t * t * (3f - 2f * t);
                var pos = Vector3.Lerp(f.from, to, e); pos.z += 0.6f * Mathf.Sin(e * Mathf.PI);   // 上拱弧线，拱高 0.6 格
                float size = Mathf.Lerp(f.size, 0.1f, e);
                // 拖尾：沿飞行方向画在云后面
                var tex = Trail;
                if (tex != null && t < 0.98f)
                {
                    float e2 = Mathf.Clamp01(e + 0.02f);
                    var ahead = Vector3.Lerp(f.from, to, e2); ahead.z += 0.6f * Mathf.Sin(e2 * Mathf.PI);
                    var dir = ahead - pos; dir.y = 0f;
                    float ang = dir.sqrMagnitude > 1e-6f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg - 90f : 0f;   // 贴图左淡右浓：右端对着云
                    float len = 0.9f * (1f - 0.6f * e);
                    var back = pos - (dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.zero) * len * 0.5f;
                    back.y = AltitudeLayer.PawnState.AltitudeFor() + 0.025f;
                    Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(back, Quaternion.AngleAxis(ang, Vector3.up), new Vector3(len, 1f, len * 0.25f)), Mat(tex, 0.85f * (1f - e * 0.5f)), 0);
                }
                DrawCloud(pos, size, 1f);
                if (t >= 1f)
                {
                    flights.RemoveAt(i);
                    if (f.toPawn != null) bottle[f.toPawn] = (bottle.TryGetValue(f.toPawn, out var n) ? n : 0) + 1;
                }
            }
        }

        /// <summary>瓶子：这个人手里的瓶开始显示瓶内云（从 n 团起）。</summary>
        public static void SetBottle(Pawn p, int n) { if (p == null) return; if (n < 0) bottle.Remove(p); else bottle[p] = n; }
    }
}
