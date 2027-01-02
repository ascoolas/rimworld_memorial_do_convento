using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 通用多层道具的配置（写在 ThingDef 的 modExtensions 里）。每层一张贴图，可以分别放在人物下层或上层。
    /// 状态可以有好几个“槽”（例如大鸟的 阶段、帆、伪装），默认槽名为空。
    /// texPath 里可以写 {state}（默认槽）、{槽名}、{rot}（north/east/south/west）。
    /// </summary>
    public class MDPropLayers : DefModExtension
    {
        public List<MDPropLayer> layers = new List<MDPropLayer>();
        public string defaultState = "";
        /// <summary>不能转向的道具（贴图只画了一面）车头朝哪：east/west/south/north。座位“前后”按这个方向算（矮车贴图车头朝东）。</summary>
        public string front;
        /// <summary>其他槽的初始值，写成“槽=值”。</summary>
        public List<string> defaults = new List<string>();
        /// <summary>“中文=English”（默认槽）或“槽:中文=English”。</summary>
        public List<string> stateAliases = new List<string>();

        /// <summary>能躺人的床：每个枕头一个位置（x = 横向，y = 从床中心往床头方向），人的身子中心放这里，头就枕在枕头上。</summary>
        public List<Vector2> sleepSlots = new List<Vector2>();

        /// <summary>会飞的道具（大鸟）：&lt;道具 高度=…&gt; 时整件（连同坐在上面的人）往上抬、变大，影子留在地上变淡变小。</summary>
        public bool flies;
        /// <summary>每升高 1，画面上往上抬几格 / 放大多少。</summary>
        public float flyLift = 0.5f, flyScale = 0.05f;
        /// <summary>扇翅时翅膀往身子收拢再张开（海鸥），不只是前后摆。</summary>
        public bool flapFold;
        /// <summary>坐在上面的人画在光照层之上（站在屋顶覆盖层上的人）。</summary>
        public bool seatsAboveLight;

        public string Resolve(string slot, string s)
        {
            s = s?.Trim() ?? "";
            foreach (var a in stateAliases)
            {
                int i = a.IndexOf('='); if (i <= 0) continue;
                string key = a.Substring(0, i).Trim(), aslot = "";
                int j = key.IndexOf(':'); if (j >= 0) { aslot = key.Substring(0, j).Trim(); key = key.Substring(j + 1).Trim(); }
                if (aslot == slot && key == s) return a.Substring(i + 1).Trim();
            }
            return s;
        }
    }

    public class MDPropLayer
    {
        /// <summary>层名：&lt;道具 层="…" 角度/偏移/透明/&gt; 用它找层；同名的几层一起动。</summary>
        public string name;
        public string texPath;
        public AltitudeLayer altitude = AltitudeLayer.Building;
        public Vector2 drawSize = Vector2.one;
        public Vector3 offset = Vector3.zero;
        public float alpha = 1f;
        /// <summary>只在这些状态下画（空 = 都画）。写“值”（默认槽）或“槽:值”。</summary>
        public List<string> onlyIn;
        /// <summary>这些状态下不画。</summary>
        public List<string> hideIn;
        /// <summary>转动和摆动的挂点（相对贴图中心，单位：格）。(0,0) = 绕中心。</summary>
        public Vector2 pivot = Vector2.zero;
        /// <summary>能被 摆动 带动（铃绳、吊链、桨）。</summary>
        public bool swings;
        /// <summary>贴图跟着道具朝向一起转。</summary>
        public bool rotateWithThing;
        /// <summary>长方形贴图配 {rot}：东/西两面画成横的，drawSize 按北面写，转到东西时自动对调宽高（淬火槽 1×2）。</summary>
        public bool rotSize;
        /// <summary>自转（度/秒），例如圆球里的意志暗云。</summary>
        public float spin;
        /// <summary>升空：&lt;道具 高度="…"/&gt; 时这层在画面上往上抬 高度×lift 格（纸气球 1）。</summary>
        public float lift;
        /// <summary>离地影子：越高越淡、越大（纸气球的影子）。</summary>
        public bool liftShadow;
        /// <summary>卷帆：贴图路径里的 {帆} 由“张开多少”决定，收和张之间沿挂点（桅杆）慢慢卷起，不是一帧换图。</summary>
        public bool roll;
        /// <summary>发光（琥珀的光）：加亮叠上去，不受昼夜影响。</summary>
        public bool glow;
        /// <summary>平时不画，剧本写 层=… 透明=… 才显出来。</summary>
        public bool startHidden;
        /// <summary>同一高度的几层谁压谁：数大的在上（一抱一抱盖上去的树枝）。</summary>
        public int order;
        /// <summary>画在光照层之上，自己按天色变暗（屋顶覆盖层：底下的屋里是暗的，屋顶本身在太阳下）。</summary>
        public bool aboveLight;
        /// <summary>“开合”槽（木头小教堂）：全开时这层宽、高各乘多少，往哪挪（格）；中间按开了多少插值。</summary>
        public Vector2 openSize = Vector2.one;
        public Vector3 openOffset = Vector3.zero;
        /// <summary>这层在开到多少以后才开始动（0–1）：侧墙等正面墙上去一截再往外分。</summary>
        public float openFrom;
        /// <summary>这层是装着意志的瓶子：瓶里画几团的云（大木箱里的两只琥珀瓶）。0 = 没有。</summary>
        public int will;
    }

    /// <summary>
    /// 多层道具：按 MDPropLayers 逐层实时绘制。支持多槽状态、整体缩放/透明渐变、整体倾斜、单层转角/偏移/透明、摆动、自转。
    /// 剧本见使用说明里的 &lt;道具&gt;。
    /// </summary>
    public class Building_MDProp : Building
    {
        /// <summary>镜头剧本放的（不是布景）：下一条剧本开拍或停拍时收走。</summary>
        public bool scriptOnly;
        Dictionary<string, string> slots = new Dictionary<string, string>();
        Dictionary<string, float> layerAngle = new Dictionary<string, float>();
        /// <summary>拉磨的牲口：&lt;绕&gt; 绕着这个道具走时，会转的层（spin）直接指向它（拉杆拴在驴身上，方向、快慢都跟驴一致）。不存档。</summary>
        [Unsaved] public Pawn driver;
        public bool HasSpinLayer => Ext?.layers?.Any(l => l.spin != 0f) ?? false;
        Dictionary<string, Vector3> layerOffset = new Dictionary<string, Vector3>();
        Dictionary<string, float> layerAlpha = new Dictionary<string, float>();
        float tilt;
        float scale = 1f, scaleFrom = 1f, scaleTo = 1f;
        float alpha = 1f, alphaFrom = 1f, alphaTo = 1f;
        int tweenStart, tweenTicks;
        float swingAmp; int swingStart; bool swingLoop;
        Dictionary<string, Color> layerColor = new Dictionary<string, Color>();
        // 移动道具：画面位置 = 原位置 + 行进偏移（格子位置不变，只是画在别处）
        List<Vector3> route = new List<Vector3>();   // 相对原位置的折线，第一个点是出发时的偏移
        int routeStart, routeTicks;
        int routeEase = 3;                           // 1 起步缓、2 停下缓、3 两头缓、0 匀速（镜头之间接着走）
        bool routeOn;                                // 在天上飞、没写停下缓：飞到终点也不停，照原速往前，直到这条拍完
        Vector3 travel;
        Rot4 faceOverride = Rot4.Invalid;
        float rockAmp;
        Building_MDProp carrier; Vector2 carrierSeat;   // 放在别的道具上（桨挂在船上）
        static readonly Dictionary<string, Graphic> cache = new Dictionary<string, Graphic>();

        public MDPropLayers Ext => def.GetModExtension<MDPropLayers>();
        public string state => slots.TryGetValue("", out var s) ? s : "";

        public override void PostMake()
        {
            base.PostMake();
            var ext = Ext; if (ext == null) return;
            slots[""] = ext.defaultState ?? "";
            foreach (var d in ext.defaults) { int i = d.IndexOf('='); if (i > 0) slots[d.Substring(0, i).Trim()] = d.Substring(i + 1).Trim(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref slots, "slots", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref layerAngle, "layerAngle", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref layerOffset, "layerOffset", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref layerAlpha, "layerAlpha", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref tilt, "tilt");
            Scribe_Values.Look(ref scriptOnly, "scriptOnly");
            Scribe_Values.Look(ref scale, "scale", 1f); Scribe_Values.Look(ref scaleTo, "scaleTo", 1f); Scribe_Values.Look(ref scaleFrom, "scaleFrom", 1f);
            Scribe_Values.Look(ref alpha, "alpha", 1f); Scribe_Values.Look(ref alphaTo, "alphaTo", 1f); Scribe_Values.Look(ref alphaFrom, "alphaFrom", 1f);
            Scribe_Values.Look(ref tweenStart, "tweenStart"); Scribe_Values.Look(ref tweenTicks, "tweenTicks");
            Scribe_Collections.Look(ref layerColor, "layerColor", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref route, "route", LookMode.Value);
            Scribe_Values.Look(ref routeEase, "routeEase", 3); Scribe_Values.Look(ref routeStart, "routeStart"); Scribe_Values.Look(ref routeTicks, "routeTicks");
            Scribe_Values.Look(ref travel, "travel");
            Scribe_Values.Look(ref faceOverride, "faceOverride", Rot4.Invalid);
            Scribe_Values.Look(ref rockAmp, "rockAmp");
            Scribe_References.Look(ref carrier, "carrier");
            Scribe_Values.Look(ref carrierSeat, "carrierSeat");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                slots = slots ?? new Dictionary<string, string>(); layerAngle = layerAngle ?? new Dictionary<string, float>();
                layerOffset = layerOffset ?? new Dictionary<string, Vector3>(); layerAlpha = layerAlpha ?? new Dictionary<string, float>();
                layerColor = layerColor ?? new Dictionary<string, Color>(); route = route ?? new List<Vector3>();
            }
        }

        /// <summary>“值”设默认槽；“槽=值”设别的槽；几项用 ; 隔开。</summary>
        public void SetState(string text, float seconds = 0f, string ease = null)
        {
            if (text == null) return;
            foreach (var part in text.Split(';', '；', ','))
            {
                var p = part.Trim(); if (p.Length == 0 && text.Trim().Length > 0) continue;
                string slot = "", val = p;
                int i = p.IndexOf('='); if (i > 0) { slot = p.Substring(0, i).Trim(); val = p.Substring(i + 1).Trim(); }
                string now = Ext?.Resolve(slot, val) ?? val;
                if (slot == "帆") { sailFrom = SailOpen; sailStart = Find.TickManager.TicksGame; sailTicks = Mathf.RoundToInt(Mathf.Max(0f, seconds) * 60f); }
                if (slot == "开合") { openWas = OpenNow; openStart = Find.TickManager.TicksGame; openTicks = Mathf.RoundToInt(Mathf.Max(0f, seconds) * 60f); openEase = ease; }
                slots[slot] = now;
                if (slot == "全") { slots.Remove("全"); for (int n = 1; n <= 6; n++) slots["条" + n] = Ext?.Resolve("条" + n, val) ?? val; }   // 屋顶：六条一起
                if (slot == "球") { slots["左球"] = now; slots["右球"] = now; }   // 大鸟：旧写法 球=满 两个一起
            }
        }

        // ---- 帆：张开多少（1 张、0.75 半张、0 收），换状态写了 用时 就慢慢卷 ----
        float sailFrom; int sailStart, sailTicks;
        static float OpenOf(string s) => s == "Aberta" ? 1f : s == "Meia" ? 0.75f : 0f;
        public float SailOpen
        {
            get
            {
                float to = OpenOf(slots.TryGetValue("帆", out var s) ? s : "");
                if (sailTicks <= 0) return to;
                float t = (Find.TickManager.TicksGame - sailStart) / (float)sailTicks;
                if (t >= 1f) { sailTicks = 0; return to; }
                return Mathf.Lerp(sailFrom, to, Easing.K("两头", t));
            }
        }

        // ---- 开合（木头小教堂）：关 0、半开 0.5、开 1；换状态写了 用时 就慢慢开 ----
        float openWas; int openStart, openTicks; string openEase;
        public float OpenNow
        {
            get
            {
                string s = slots.TryGetValue("开合", out var v) ? v : "";
                float to = s == "开" ? 1f : s == "半开" ? 0.5f : 0f;
                if (openTicks <= 0) return to;
                float t = (Find.TickManager.TicksGame - openStart) / (float)openTicks;
                if (t >= 1f) { openTicks = 0; return to; }
                return Mathf.Lerp(openWas, to, Easing.K(openEase, t));
            }
        }

        /// <summary>去掉一个槽（例如床单上的血），没设过就什么都不做。</summary>
        public void ClearSlot(string slot) { if (slots != null) slots.Remove(slot); }

        // 单层慢慢变（不存档，镜头里现做）
        class LayerTween { public float a0, al0, s0; public Vector3 o0; public int start, ticks; public string ease; }
        readonly Dictionary<string, LayerTween> layerTween = new Dictionary<string, LayerTween>();
        readonly Dictionary<string, float> layerScale = new Dictionary<string, float>();
        float LayerK(string n, out LayerTween w)
        {
            w = null;
            if (n == null || !layerTween.TryGetValue(n, out w)) return 1f;
            float t = (Find.TickManager.TicksGame - w.start) / (float)w.ticks;
            if (t >= 1f) { layerTween.Remove(n); w = null; return 1f; }
            return Easing.K(w.ease, t);
        }
        float AngleOf(string n) { if (n == null) return 0f; float k = LayerK(n, out var w); float to = layerAngle.TryGetValue(n, out var v) ? v : 0f; return w == null ? to : Mathf.Lerp(w.a0, to, k); }
        float AlphaOf(string n, float def) { if (n == null) return def; float k = LayerK(n, out var w); float to = layerAlpha.TryGetValue(n, out var v) ? v : def; return w == null ? to : Mathf.Lerp(w.al0, to, k); }
        float ScaleOf(string n) { if (n == null) return 1f; float k = LayerK(n, out var w); float to = layerScale.TryGetValue(n, out var v) ? v : 1f; return w == null ? to : Mathf.Lerp(w.s0, to, k); }
        Vector3 OffsetOf(string n) { if (n == null) return Vector3.zero; float k = LayerK(n, out var w); var to = layerOffset.TryGetValue(n, out var v) ? v : Vector3.zero; return w == null ? to : Vector3.Lerp(w.o0, to, k); }

        public void SetLayer(string name, float? angle, Vector3? offset, float? layerA, float? lScale = null, float seconds = 0f, string ease = null)
        {
            if (seconds > 0f)
            {
                bool hidden = Ext?.layers.Any(l => l.name == name && l.startHidden) ?? false;
                var w = new LayerTween { a0 = AngleOf(name), al0 = AlphaOf(name, hidden ? 0f : 1f), s0 = ScaleOf(name), o0 = OffsetOf(name), start = Find.TickManager.TicksGame, ticks = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f)), ease = ease };
                layerTween[name] = w;
            }
            else layerTween.Remove(name);
            if (lScale.HasValue) layerScale[name] = lScale.Value;
            if (angle.HasValue) layerAngle[name] = angle.Value;
            if (offset.HasValue) layerOffset[name] = offset.Value;
            if (layerA.HasValue) layerAlpha[name] = layerA.Value;
        }

        public void SetTilt(float degrees) { tilt = degrees; tiltTicks = 0; }
        // 自转：从现在的角度再转 degrees 度（可以好几圈），正数 = 顺时针；不回弹
        string spinEase;
        public void SpinBy(float degrees, float seconds, string ease)
        {
            tiltFrom = Heading; tilt = tiltFrom + degrees; tiltStart = Find.TickManager.TicksGame;
            tiltTicks = Mathf.RoundToInt(seconds * 60f); spinEase = ease ?? "两头";
        }
        // 扇翅：左右翼一起一落（幅度 0 = 停）
        float flapAmp, flapPeriod = 1.5f;
        public void Flap(float amp, float period) { flapAmp = amp; flapPeriod = Mathf.Max(0.2f, period); }

        /// <summary>回到停着的样子：原格、不倾斜、不离地、原大小、各层复位（状态不动）。</summary>
        public void ResetPose()
        {
            travel = Vector3.zero; routeTicks = 0; tilt = 0f; tiltTicks = 0; shakeTicks = 0; rockAmp = 0f; flapAmp = 0f;
            scale = scaleTo = scaleFrom = 1f; alpha = alphaTo = alphaFrom = 1f; tweenTicks = 0; liftFrom = liftTo = 0f; liftTicks = 0; sailTicks = 0; openTicks = 0;
            layerAngle.Clear(); layerOffset.Clear(); layerAlpha.Clear(); layerScale.Clear(); layerTween.Clear(); layerColor.Clear();
            faceOverride = Rot4.Invalid; swingAmp = 0f;
        }
        // 慢慢歪过去（风吹歪界桩）：不存档，镜头里现做
        float tiltFrom; int tiltStart, tiltTicks;
        public void TiltTo(float degrees, float seconds)
        {
            spinEase = null; tiltFrom = Heading; tilt = degrees; tiltStart = Find.TickManager.TicksGame; tiltTicks = Mathf.RoundToInt(seconds * 60f);
        }
        // 抖：整件来回晃几下（大鸟骨架被摇，SH98）
        float shakeAmp; int shakeStart, shakeTicks;
        public void Shake(float degrees, int times) { shakeAmp = degrees; shakeStart = Find.TickManager.TicksGame; shakeTicks = Mathf.Max(1, times) * 16; }
        float ShakeNow
        {
            get
            {
                if (shakeTicks <= 0) return 0f;
                int t = Find.TickManager.TicksGame - shakeStart;
                if (t >= shakeTicks) { shakeTicks = 0; return 0f; }
                float u = t / (float)shakeTicks;
                return shakeAmp * Mathf.Sin(t / 16f * Mathf.PI * 2f) * (1f - 0.5f * u);
            }
        }
        float Tilt => Heading + ShakeNow;
        /// <summary>现在转到多少度（不含抖）。</summary>
        public float Heading
        {
            get
            {
                if (tiltTicks <= 0) return tilt;
                if (spinEase != null)
                {
                    float st = (Find.TickManager.TicksGame - tiltStart) / (float)tiltTicks;
                    if (st >= 1f) { tiltTicks = 0; return tilt; }
                    return Mathf.LerpUnclamped(tiltFrom, tilt, Easing.K(spinEase, st));
                }
                float t = Mathf.Clamp01((Find.TickManager.TicksGame - tiltStart) / (float)tiltTicks);
                // 先被风推过头一点再回弹到定格角度
                float k = t < 0.7f ? Mathf.SmoothStep(0f, 1.15f, t / 0.7f) : Mathf.Lerp(1.15f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.3f));
                return Mathf.LerpUnclamped(tiltFrom, tilt, k);
            }
        }

        public void SetLayerColor(string name, Color c) { layerColor[name] = c; }

        // ---------------- 移动 ----------------

        /// <summary>画面朝向：移动道具可以只在画面上转向（格子朝向不变）。</summary>
        public Rot4 Facing => bearMode == "推" && Bearing ? bearer.Rotation : faceOverride.IsValid ? faceOverride : !def.rotatable && FixedFront.IsValid ? FixedFront : Rotation;
        Rot4 FixedFront
        {
            get
            {
                var f = Ext?.front?.Trim().ToLowerInvariant();
                return f == "east" || f == "东" ? Rot4.East : f == "west" || f == "西" ? Rot4.West : f == "south" || f == "南" ? Rot4.South : f == "north" || f == "北" ? Rot4.North : Rot4.Invalid;
            }
        }
        public void SetFacing(Rot4 r) { faceOverride = r; }
        public void SetRock(float degrees) { rockAmp = degrees; }
        public bool Moving => routeTicks > 0;
        /// <summary>画面上直接摆到某个位置（铺板：脚夫放下的木板落在王后前面）。</summary>
        public void SetVisualAt(Vector3 w) { routeTicks = 0; var b = base.DrawPos; travel = new Vector3(w.x - b.x, 0f, w.z - b.z); }
        /// <summary>开过（画面位置已离开原格）：上一镜留下的船。</summary>
        public bool HasTravelled => routeTicks > 0 || travel.sqrMagnitude > 0.0001f;
        public Building_MDProp Carrier => carrier;

        /// <summary>沿折线（地图格子）走过去。speed 格/秒；seconds &gt; 0 时按总用时。</summary>
        public void MoveAlong(List<IntVec3> cells, float speed, float seconds, int ease = 3)
            => MoveAlongPoints(cells.Select(c => new Vector2(c.x, c.z)).ToList(), speed, seconds, ease);

        /// <summary>沿一串点（可以是小数坐标，如 152,117.7）移过去。</summary>
        public void MoveAlongPoints(List<Vector2> points, float speed, float seconds, int ease = 3, bool turn = false)
        {
            UpdateTravel();   // 先按旧路线算到这一刻，再换新路线
            routeEase = ease;
            routeOn = Sky.Active && (ease & 2) == 0;
            routeTurn = turn; turnTick = Find.TickManager.TicksGame;
            var pts = new List<Vector3> { travel };
            foreach (var c in points) pts.Add(new Vector3(c.x - Position.x, 0f, c.y - Position.z));
            float len = 0f; for (int i = 1; i < pts.Count; i++) len += (pts[i] - pts[i - 1]).magnitude;
            route = pts; routeStart = Find.TickManager.TicksGame;
            routeTicks = seconds > 0f ? Mathf.RoundToInt(seconds * 60f) : speed > 0f ? Mathf.RoundToInt(len / speed * 60f) : 0;
            if (routeTicks <= 0) { travel = pts[pts.Count - 1]; routeTicks = 0; }
        }

        /// <summary>立刻摆到某格（不走过去）。</summary>
        public void Teleport(IntVec3 c) { travel = (c - Position).ToVector3(); routeTicks = 0; }
        public void Teleport(Vector2 c) { travel = new Vector3(c.x - Position.x, 0f, c.y - Position.z); routeTicks = 0; }

        // 转向="是"：头一直朝着飞的方向（海鸥兜圈）。取前后各半格的连线，折线拐角也转得顺
        bool routeTurn; int turnTick;
        Vector3 RouteAt(float want)
        {
            for (int i = 1; i < route.Count; i++)
            {
                float seg = (route[i] - route[i - 1]).magnitude;
                if (want <= seg || i == route.Count - 1) return Vector3.Lerp(route[i - 1], route[i], seg > 0f ? Mathf.Clamp01(want / seg) : 1f);
                want -= seg;
            }
            return travel;
        }
        void UpdateTravel()
        {
            if (routeTicks <= 0 || route.Count < 2) return;
            float raw = (Find.TickManager.TicksGame - routeStart) / (float)routeTicks, t = Mathf.Clamp01(raw);
            // 起步和停下各缓一点（总长的 8%），中间匀速
            float u = Ease(t, (routeEase & 1) != 0 ? 0.08f : 0f, (routeEase & 2) != 0 ? 0.08f : 0f);
            float len = 0f; for (int i = 1; i < route.Count; i++) len += (route[i] - route[i - 1]).magnitude;
            float want = u * len;
            travel = RouteAt(want);
            if (routeTurn)
            {
                var d = RouteAt(Mathf.Min(len, want + 0.5f)) - RouteAt(Mathf.Max(0f, want - 0.5f));
                if (d.sqrMagnitude > 0.0001f) {
                    // 每秒最多转 200 度：换一条路线时也是转弯，不是一下子调头
                    int now = Find.TickManager.TicksGame;
                    if (tiltTicks > 0) { tilt = Heading; tiltTicks = 0; }
                    tilt = Mathf.MoveTowardsAngle(tilt, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Clamp(now - turnTick, 0, 6) * 200f / 60f);
                    turnTick = now;
                }
            }
            if (t < 1f) return;
            // 天上的镜头：剧本播完还有一秒后余量，路程先用完的话大地会先停住，穿帮。照最后的方向和速度接着飞，游戏停了才停
            if (routeOn && Stage.Instance != null && Stage.Instance.Busy)
            {
                var last = route[route.Count - 1] - route[route.Count - 2];
                float v = 1f / (1f - ((routeEase & 1) != 0 ? 0.04f : 0f));   // 和 Ease 的匀速段同一个速度
                travel = route[route.Count - 1] + last.normalized * ((raw - 1f) * v * len);
                return;
            }
            routeTicks = 0;
        }

        /// <summary>匀速中间段，前 a、后 b 比例的时间里线性加减速；速度处处连续。</summary>
        static float Ease(float t, float a, float b)
        {
            float v = 1f / (1f - a / 2f - b / 2f);          // 中间段速度
            if (t < a) return v * t * t / (2f * a);
            if (t > 1f - b) { float r = 1f - t; return 1f - v * r * r / (2f * b); }
            return v * (t - a / 2f);
        }

        /// <summary>当前摇晃角度（度）。</summary>
        public float Rock => carrier != null && carrier.Spawned ? carrier.Rock : rockAmp > 0f ? rockAmp * Mathf.Sin(Find.TickManager.TicksGame / 60f * Mathf.PI * 2f * 0.3f + thingIDNumber) : 0f;

        // ---- 被人拿着走（钩子上挂着 / 扛在肩上）----
        Pawn bearer; string bearMode = "钩";
        public Pawn Bearer => bearer;
        const float BearScale = 0.72f;
        float BearK => bearMode == "推" ? 1f : BearScale;   // 推车：车不缩小

        /// <summary>挂到人身上跟着走；who = null 放下：留在当前画面位置。</summary>
        public void Bear(Pawn who, string mode)
        {
            if (who == null)
            {
                if (bearer != null)
                {
                    var here = DrawPos; travel = new Vector3(here.x - base.DrawPos.x, 0f, here.z - base.DrawPos.z); routeTicks = 0;
                    float full = scale; if (bearMode != "推") { scale = full * BearScale; Tween(full, null, 0.4f); }   // 挂回墙上：慢慢恢复原大小
                }
                bearer = null; return;
            }
            // 从现在的样子（墙上挂着）用 0.5 秒过渡到人身上，不瞬移
            Update();
            blendFromDraw = DrawPos; blendStart = Find.TickManager.TicksGame;
            bearer = who; bearMode = mode ?? "钩"; carrier = null; routeTicks = 0;
        }
        Vector3 blendFromDraw; int blendStart = -9999;
        const int BlendTicks = 30;
        float BlendT => Mathf.Clamp01((Find.TickManager.TicksGame - blendStart) / (float)BlendTicks);

        bool Bearing => bearer != null && bearer.Spawned && bearer.Map == Map;

        // 手（钩子）在人身上的位置：左手（巴尔塔萨的钩子在左腕）；朝北时在画面左边、朝南在右边
        static Vector3 HandOffset(Rot4 r)
        {
            if (r == Rot4.North) return new Vector3(-0.24f, 0f, 0.32f);
            if (r == Rot4.South) return new Vector3(0.24f, 0f, 0.12f);
            if (r == Rot4.East) return new Vector3(0.22f, 0f, 0.2f);
            return new Vector3(-0.22f, 0f, 0.2f);
        }

        /// <summary>挂着时：整张图的中心、角度、比例、要不要压在人后面。</summary>
        void BearPose(out Vector3 center, out float angle, out bool behind)
        {
            var r = bearer.Rotation;
            var bp = bearer.DrawPos;
            bool moving = bearer.pather != null && bearer.pather.Moving;
            float bob = moving ? Mathf.Sin(Find.TickManager.TicksGame * 0.35f) : 0f;
            if (bearMode == "推")
            {
                // 推独轮车：车在人前面一格，车头朝人走的方向（车把冲着人）；人背对镜头时车在人前上方，被人挡住车把
                var d = r.FacingCell.ToVector3();
                center = bp + d * 0.95f + new Vector3(0f, 0f, r == Rot4.East || r == Rot4.West ? -0.12f : 0f);
                angle = 1.5f * bob;
                behind = r == Rot4.North;
                return;
            }
            if (bearMode == "扛")
            {
                // 横着扛在肩上：长边东西向，压在肩背上；脸朝镜头（朝南）时在身后
                float back = r == Rot4.East ? -0.12f : r == Rot4.West ? 0.12f : 0f;
                center = bp + new Vector3(back, 0f, 0.38f + 0.02f * bob);
                angle = (r == Rot4.West ? -90f : 90f) + 3f * bob;
                behind = r == Rot4.South;
                return;
            }
            // 钩子上挂着：钩尖在手上，肉往下垂；人背对镜头时肉在身前（被身子挡住一部分）
            var hand = bp + HandOffset(r);
            center = hand - new Vector3(0f, 0f, 1.0f * BearScale);
            angle = 4f * bob;
            behind = r == Rot4.North;
        }

        public override Vector3 DrawPos
        {
            get
            {
                if (Bearing)
                {
                    BearPose(out var c, out var ang, out _);
                    var ext = Ext; var off = ext != null && ext.layers.Count > 0 ? ext.layers[0].offset : Vector3.zero;
                    float t = BlendT, k = t * t * (3f - 2f * t);
                    var q = Quaternion.AngleAxis(ang * k, Vector3.up);
                    var d = c - q * (off * Mathf.Lerp(1f, BearK, k) * scale);
                    if (k < 1f) d = Vector3.Lerp(blendFromDraw, d, k);
                    d.y = base.DrawPos.y; return d;
                }
                if (carrier != null && carrier != this && carrier.Spawned) { var w = carrier.SeatWorld(carrierSeat); w.y = base.DrawPos.y; return w; }
                UpdateTravel(); return base.DrawPos + travel;
            }
        }

        /// <summary>放到另一件道具的座位上（跟着它走）；carrier = null 取下来，留在原格。</summary>
        public void MountOn(Building_MDProp c, Vector2 seat) { carrier = c == this ? null : c; carrierSeat = seat; }

        /// <summary>道具上某个座位（相对道具中心，+z 是道具朝向的前方）现在在地图上的位置。</summary>
        public Vector3 SeatWorld(Vector2 local)
        {
            var q = Quaternion.AngleAxis(Facing.AsAngle + Tilt + Rock, Vector3.up);
            if (Ext?.flies ?? false) return BodyCenter + q * new Vector3(local.x, 0f, local.y) * ScaleNow;
            return DrawPos + q * new Vector3(local.x, 0f, local.y);
        }

        // ---- 会飞的道具 ----
        public bool Airborne => (Ext?.flies ?? false) && Height > 0.02f;
        /// <summary>船身现在画多大（缩放 × 离地近大远小）；坐在上面的人跟着一起变大变小。</summary>
        public float ScaleNow { get { Update(); return scale * (1f + Height * (Ext?.flyScale ?? 0f)); } }
        /// <summary>船身现在画在哪（地面位置 + 抬高 + 轻轻浮动）。</summary>
        public Vector3 BodyCenter
        {
            get
            {
                var p = DrawPos; float h = Height;
                p.z += h * (Ext?.flyLift ?? 0f) * scale + 0.07f * Mathf.Min(1f, h * 2f) * Mathf.Sin(Find.TickManager.TicksGame / 60f * 1.7f);
                return p;
            }
        }
        static float Step => AltitudeLayer.Item.AltitudeFor() - AltitudeLayer.BuildingOnTop.AltitudeFor();
        static float AtLayer(float n) => n * Step + (AltitudeLayer.Item.AltitudeFor() - (int)AltitudeLayer.Item * Step);
        /// <summary>离地后整件压缩画在“地面的人”之上、头顶气泡之下（25–27.9 层），飞过墙、树、人群都盖在它们上面。</summary>
        public static float AirAltitude(AltitudeLayer l) => AtLayer(25f + ((int)l - (int)AltitudeLayer.Building) * 0.22f);
        /// <summary>坐在上面的人该画在哪一层；NaN = 照原版。</summary>
        public float SeatAltitude => Airborne ? AirAltitude(AltitudeLayer.Pawn) : (Ext?.seatsAboveLight ?? false) ? AtLayer(33.5f) : float.NaN;

        /// <summary>画面上现在占的格子范围（找道具用）。</summary>
        public CellRect VisualRect => GenAdj.OccupiedRect(DrawPos.ToIntVec3(), Rotation, def.size);

        string tweenEase;
        public void Tween(float? toScale, float? toAlpha, float seconds, string ease = null)
        {
            tweenEase = ease;
            Update();
            scaleFrom = scale; alphaFrom = alpha;
            scaleTo = toScale ?? scale; alphaTo = toAlpha ?? alpha;
            tweenStart = Find.TickManager.TicksGame; tweenTicks = Mathf.RoundToInt(seconds * 60f);
            if (tweenTicks <= 0) { scale = scaleTo; alpha = alphaTo; }
        }

        /// <summary>摆动：loop=false 时慢慢停下（铃绳、吊链），true 时一直摆（划桨）；degrees=0 停。</summary>
        // 升空（不存档：镜头里现做）
        float liftFrom, liftTo; int liftStart, liftTicks;
        string liftEase;
        public void Lift(float to, float seconds, string ease = null)
        {
            liftEase = ease;
            liftFrom = Height; liftTo = Mathf.Max(0f, to);
            liftStart = Find.TickManager.TicksGame; liftTicks = Mathf.RoundToInt(seconds * 60f);
        }
        public float Height
        {
            get
            {
                if (liftTicks <= 0) return liftTo;
                float t = Mathf.Clamp01((Find.TickManager.TicksGame - liftStart) / (float)liftTicks);
                return Mathf.Lerp(liftFrom, liftTo, Easing.K(liftEase, t));
            }
        }

        public void Swing(float degrees, bool loop) { swingAmp = degrees; swingLoop = loop; swingStart = Find.TickManager.TicksGame; }

        void Update()
        {
            if (tweenTicks <= 0) return;
            float t = Mathf.Clamp01((Find.TickManager.TicksGame - tweenStart) / (float)tweenTicks);
            t = Easing.K(tweenEase, t);
            scale = Mathf.Lerp(scaleFrom, scaleTo, t); alpha = Mathf.Lerp(alphaFrom, alphaTo, t);
            if (t >= 1f) tweenTicks = 0;
        }

        bool Matches(string cond)
        {
            string slot = "", val = cond;
            int i = cond.IndexOf(':'); if (i >= 0) { slot = cond.Substring(0, i); val = cond.Substring(i + 1); }
            return (slots.TryGetValue(slot, out var cur) ? cur : "") == val;
        }

        Graphic_Shadow shadow;
        public override void Print(SectionLayer layer) { }   // 全部实时画

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            var ext = Ext; if (ext == null) return;
            Update();
            if (alpha <= 0.01f || scale <= 0.01f) return;
            var facing = Facing;
            string rotName = facing == Rot4.North ? "north" : facing == Rot4.East ? "east" : facing == Rot4.South ? "south" : "west";
            float now = Find.TickManager.TicksGame / 60f;
            float swing = 0f;
            if (swingAmp > 0f)
            {
                float secs = (Find.TickManager.TicksGame - swingStart) / 60f;
                swing = swingAmp * (swingLoop ? 1f : Mathf.Exp(-secs / 4f)) * Mathf.Sin(secs * Mathf.PI * 2f / 1.6f);
                if (!swingLoop && secs > 16f) swingAmp = 0f;
            }
            var center = DrawPos;
            // 地上的影子（def 里 graphicData/shadowData）：跟着道具走，淡出时一起消失
            var sd = def.graphicData?.shadowData;
            if (sd != null && alpha > 0.5f)
            {
                if (shadow == null) shadow = new Graphic_Shadow(sd);
                shadow.Draw(new Vector3(center.x, AltitudeLayer.Shadows.AltitudeFor(), center.z), def.rotatable ? facing : Rotation, this, 0f);   // 只画一面的道具贴图不转，影子也不转
            }
            center += Pole.Lift(this);                      // 被抬着：离地一点，影子留在地上
            float rock = Rock + Pole.Swing(this);
            var whole = Quaternion.AngleAxis(facing.AsAngle + Tilt + rock, Vector3.up);   // 位置跟着朝向和倾斜转
            bool bearing = Bearing, behindBearer = false; float savedScale = scale;
            if (bearing)
            {
                BearPose(out _, out var bang, out behindBearer);
                float t = BlendT, k = t * t * (3f - 2f * t);
                whole = Quaternion.AngleAxis(bang * k, Vector3.up);
                scale = savedScale * Mathf.Lerp(1f, BearK, k);
                if (k < 0.5f) behindBearer = false;
            }
            bool air = Airborne; float flyH = ext.flies ? Height : 0f, flyK = 1f + flyH * ext.flyScale;
            var body = ext.flies ? BodyCenter : center;
            var sky = Map?.skyManager?.CurSky.colors.sky ?? Color.white; sky.a = 1f;
            if (ext.flies) sailOpen = SailOpen;
            float open = OpenNow;
            try {
            foreach (var l in ext.layers)
            {
                if (l.onlyIn != null && l.onlyIn.Count > 0 && !l.onlyIn.Any(Matches)) continue;
                if (l.hideIn != null && l.hideIn.Any(Matches)) continue;
                string path = l.texPath.Replace("{state}", state).Replace("{rot}", rotName);
                if (l.roll) path = path.Replace("{帆}", sailOpen > 0.04f ? "Aberta" : "Recolhida");
                foreach (var kv in slots) if (kv.Key.Length > 0) path = path.Replace("{" + kv.Key + "}", kv.Value.IndexOf('|') >= 0 ? kv.Value.Split('|')[thingIDNumber % (kv.Value.Count(c => c == '|') + 1)] : kv.Value);   // 型=a|b|c：按摆放顺序轮流（工棚）
                if (path.Contains("{") || path.EndsWith("_") || path.Contains("__")) continue;   // 槽没设或设成空 → 这层不画
                float a = Mathf.Clamp01(l.alpha * alpha * AlphaOf(l.name, l.startHidden ? 0f : 1f));
                if (a <= 0.01f) continue;
                bool mirror = false;
                if (rotName == "west" && path.Contains("west") && ContentFinder<Texture2D>.Get(path, false) == null)
                { path = path.Replace("west", "east"); mirror = true; }   // 没画西面：用东面镜像
                Color tint = l.name != null && layerColor.TryGetValue(l.name, out var lc) ? lc : Color.white;
                bool shade = ext.flies && l.altitude == AltitudeLayer.Shadows;
                if (shade && flyH > 0f) a *= Mathf.Max(0.45f, 1f / (1f + flyH * 0.14f));   // 飞得再高也看得见影子留在地上
                if (l.aboveLight) tint *= sky;
                var g = Get(path, a, tint, l.glow);
                if (g == null) continue;
                var off = l.offset + OffsetOf(l.name);
                float k0 = scale * ScaleOf(l.name), kf = shade ? scale * (1f - 0.02f * Mathf.Min(10f, flyH)) : scale * flyK;   // 影子越高越小、越淡，往右下错开
                if (ext.flies) k0 = kf * ScaleOf(l.name); else kf = scale;
                var from = ext.flies && !shade ? body : center;
                if (shade) from += new Vector3(0.18f, 0f, -0.12f) * flyH * scale;
                var size = l.drawSize * k0;
                if (open > 0f && (l.openSize != Vector2.one || l.openOffset != Vector3.zero))
                {
                    float ok = Mathf.Clamp01((open - l.openFrom) / Mathf.Max(0.01f, 1f - l.openFrom));
                    size.x *= Mathf.Lerp(1f, l.openSize.x, ok); size.y *= Mathf.Lerp(1f, l.openSize.y, ok); off += l.openOffset * ok;
                }
                if (l.roll && sailOpen > 0.04f && sailOpen < 1f) { size.y *= sailOpen; off.z = Mathf.Lerp(l.pivot.y, off.z, sailOpen); }   // 沿桅杆卷
                var pos = from + whole * (off * kf);
                if (l.rotSize && (rotName == "east" || rotName == "west")) size = new Vector2(size.y, size.x);
                if (l.lift != 0f || l.liftShadow)
                {
                    float h = Height;
                    if (l.lift != 0f) pos.z += (h + (h > 0.05f ? 0.05f * Mathf.Sin(now * 1.7f) : 0f)) * l.lift;   // 飘着：轻轻上下浮
                    if (l.liftShadow) { a *= 1f / (1f + h * 0.45f); size *= 1f + h * 0.12f; }
                }
                Quaternion q = l.rotateWithThing ? whole : Quaternion.AngleAxis(Tilt + rock, Vector3.up);
                float ang = AngleOf(l.name) + (l.swings ? swing : 0f);
                if (flapAmp > 0f && (l.name == "左翼" || l.name == "右翼"))
                {
                    float beat = Mathf.Sin(now * Mathf.PI * 2f / flapPeriod);
                    ang += (l.name == "左翼" ? 1f : -1f) * flapAmp * beat;
                    if (ext.flapFold)
                    {
                        // 收拢：翅膀横向变短，肩膀那头不动
                        float fold = 1f - Mathf.Clamp01(flapAmp / 20f) * (0.5f - 0.5f * beat);
                        pos += whole * new Vector3(l.pivot.x * kf * (1f - fold), 0f, 0f); size.x *= fold;
                    }
                }
                if (ang != 0f)
                {
                    // 绕挂点转：挂点也跟着整体转
                    var p = whole * (new Vector3(l.pivot.x, 0, l.pivot.y) * kf);
                    var pivotWorld = pos + p;
                    var aq = Quaternion.AngleAxis(ang, Vector3.up);
                    pos = pivotWorld + aq * (-p);
                    q = aq * q;
                }
                if (l.spin != 0f)
                {
                    float spinAng = now * l.spin % 360f;
                    if (driver != null && driver.Spawned && Ride.IsRiding(driver))
                    {
                        var dv = driver.DrawPos - DrawPos;   // 拉杆贴图 0 度朝东；AngleAxis 正角是顺时针
                        if (dv.sqrMagnitude > 0.01f) spinAng = -Mathf.Atan2(dv.z, dv.x) * Mathf.Rad2Deg;
                    }
                    q = Quaternion.AngleAxis(spinAng, Vector3.up) * q;
                }
                pos.y = l.aboveLight ? AtLayer(33f) : !air ? l.altitude.AltitudeFor() : shade ? AtLayer(24.6f) : AirAltitude(l.altitude) + (l.glow ? 0.01f : 0f);
                pos.y += l.order * 0.004f;
                if (bearing) { q = whole; pos.y = behindBearer ? AltitudeLayer.LayingPawn.AltitudeFor() : AltitudeLayer.PawnState.AltitudeFor(); }
                var m = Matrix4x4.TRS(pos, q, new Vector3(size.x, 1f, size.y));
                if (Sky.Active && !bearing && air && shade) m = Matrix4x4.Translate(new Vector3(0f, AtLayer(14.5f) - pos.y, 0f)) * Sky.OnGround(m);   // 天空镜头：影子落在远处的大地上、低云下面
                else if (Sky.Active && (def.defName == "MD_Fumo_Queimada" || def.defName == "MD_Sol_Mar")) m = Sky.OnGround(m);   // 贴在大地上的烟、落日
                Graphics.DrawMesh(mirror ? MeshPool.plane10Flip : MeshPool.plane10, m, g.MatSingle, 0);
                if (l.will > 0) Will.InProp(pos, l.will, a, thingIDNumber + (l.name?.Length ?? 0) + Mathf.RoundToInt(l.offset.x * 50f));
            }
            } finally { scale = savedScale; }
        }

        float sailOpen;
        static Graphic Get(string path, float alpha, Color tint, bool glow = false)
        {
            int q = Mathf.RoundToInt(alpha * 20f);
            string key = path + "|" + q + "|" + ColorUtility.ToHtmlStringRGB(tint) + (glow ? "g" : "");
            if (!cache.TryGetValue(key, out var g))
            {
                if (ContentFinder<Texture2D>.Get(path, false) == null) { cache[key] = null; Log.WarningOnce("[导演] 找不到贴图 " + path, path.GetHashCode()); return null; }
                var shader = glow ? ShaderDatabase.MoteGlow : q >= 20 ? ShaderDatabase.Cutout : ShaderDatabase.Transparent;
                g = GraphicDatabase.Get<Graphic_Single>(path, shader, Vector2.one, new Color(tint.r, tint.g, tint.b, q / 20f));
                cache[key] = g;
            }
            return g;
        }
    }
}
