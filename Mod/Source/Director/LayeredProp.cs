using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 通用多层道具的配置（写在 ThingDef 的 modExtensions 里）。每层一张贴图，可以分别放在人物下层或上层。
    /// texPath 里可以写 {state}（换成当前状态）和 {rot}（换成 north/east/south/west）。
    /// </summary>
    public class MDPropLayers : DefModExtension
    {
        public List<MDPropLayer> layers = new List<MDPropLayer>();
        public string defaultState = "";
        /// <summary>“中文=English”，剧本里可以写中文状态名。</summary>
        public List<string> stateAliases = new List<string>();

        public string Resolve(string s)
        {
            s = s?.Trim() ?? "";
            foreach (var a in stateAliases)
            {
                int i = a.IndexOf('='); if (i <= 0) continue;
                if (a.Substring(0, i).Trim() == s) return a.Substring(i + 1).Trim();
            }
            return s;
        }
    }

    public class MDPropLayer
    {
        public string texPath;
        public AltitudeLayer altitude = AltitudeLayer.Building;
        public Vector2 drawSize = Vector2.one;
        public Vector3 offset = Vector3.zero;
        public float alpha = 1f;
        /// <summary>只在这些状态下画（空 = 都画）。</summary>
        public List<string> onlyIn;
        /// <summary>这些状态下不画。</summary>
        public List<string> hideIn;
        /// <summary>摆动的挂点（相对贴图中心，单位：格）。设了就可以用 &lt;状态 摆动="…"/&gt; 让这一层摆。</summary>
        public Vector2 pivot = Vector2.zero;   // (0,0) = 不摆
        /// <summary>贴图跟着道具朝向一起转（单张贴图的木板、桨）。</summary>
        public bool rotateWithThing;
    }

    /// <summary>
    /// 多层道具：按 MDPropLayers 逐层实时绘制。支持状态切换、整体缩放/透明渐变、某层绕挂点摆动。
    /// 剧本：&lt;状态 到="…" 状态="开"/&gt;、&lt;状态 到="…" 缩放="1" 透明="0" 用时="3"/&gt;、&lt;状态 到="…" 摆动="10"/&gt;
    /// </summary>
    public class Building_MDProp : Building
    {
        public string state;
        float scale = 1f, scaleFrom = 1f, scaleTo = 1f;
        float alpha = 1f, alphaFrom = 1f, alphaTo = 1f;
        int tweenStart, tweenTicks;
        float swingAmp; int swingStart; bool swingLoop;
        static readonly Dictionary<string, Graphic> cache = new Dictionary<string, Graphic>();

        public MDPropLayers Ext => def.GetModExtension<MDPropLayers>();

        public override void PostMake()
        {
            base.PostMake();
            state = Ext?.defaultState ?? "";
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref state, "state", Ext?.defaultState ?? "");
            Scribe_Values.Look(ref scale, "scale", 1f); Scribe_Values.Look(ref scaleTo, "scaleTo", 1f); Scribe_Values.Look(ref scaleFrom, "scaleFrom", 1f);
            Scribe_Values.Look(ref alpha, "alpha", 1f); Scribe_Values.Look(ref alphaTo, "alphaTo", 1f); Scribe_Values.Look(ref alphaFrom, "alphaFrom", 1f);
            Scribe_Values.Look(ref tweenStart, "tweenStart"); Scribe_Values.Look(ref tweenTicks, "tweenTicks");
        }

        public void SetState(string s) { if (s != null) state = Ext?.Resolve(s) ?? s; }

        public void Tween(float? toScale, float? toAlpha, float seconds)
        {
            Update();
            scaleFrom = scale; alphaFrom = alpha;
            scaleTo = toScale ?? scale; alphaTo = toAlpha ?? alpha;
            tweenStart = Find.TickManager.TicksGame; tweenTicks = Mathf.RoundToInt(seconds * 60f);
            if (tweenTicks <= 0) { scale = scaleTo; alpha = alphaTo; }
        }

        /// <summary>摆动：loop=false 时慢慢停下（铃绳、吊链），true 时一直摆（划桨）；degrees=0 停。</summary>
        public void Swing(float degrees, bool loop) { swingAmp = degrees; swingLoop = loop; swingStart = Find.TickManager.TicksGame; }

        void Update()
        {
            if (tweenTicks <= 0) return;
            float t = Mathf.Clamp01((Find.TickManager.TicksGame - tweenStart) / (float)tweenTicks);
            t = t * t * (3f - 2f * t);
            scale = Mathf.Lerp(scaleFrom, scaleTo, t); alpha = Mathf.Lerp(alphaFrom, alphaTo, t);
            if (t >= 1f) tweenTicks = 0;
        }

        public override void Print(SectionLayer layer) { }   // 全部实时画

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            var ext = Ext; if (ext == null) return;
            Update();
            if (alpha <= 0.01f || scale <= 0.01f) return;
            string rotName = Rotation == Rot4.North ? "north" : Rotation == Rot4.East ? "east" : Rotation == Rot4.South ? "south" : "west";
            float swing = 0f;
            if (swingAmp > 0f)
            {
                float secs = (Find.TickManager.TicksGame - swingStart) / 60f;
                swing = swingAmp * (swingLoop ? 1f : Mathf.Exp(-secs / 4f)) * Mathf.Sin(secs * Mathf.PI * 2f / 1.6f);
                if (!swingLoop && secs > 16f) swingAmp = 0f;
            }
            var center = DrawPos;
            foreach (var l in ext.layers)
            {
                if (l.onlyIn != null && l.onlyIn.Count > 0 && !l.onlyIn.Contains(state)) continue;
                if (l.hideIn != null && l.hideIn.Contains(state)) continue;
                string path = l.texPath.Replace("{state}", state).Replace("{rot}", rotName);
                if (l.texPath.Contains("{state}") && string.IsNullOrEmpty(state)) continue;
                float a = Mathf.Clamp01(l.alpha * alpha);
                var g = Get(path, l.drawSize, a);
                if (g == null) continue;
                var off = l.offset.RotatedBy(Rotation);
                var size = l.drawSize * scale;
                var pos = center + off * scale;
                Quaternion q = l.rotateWithThing ? Quaternion.AngleAxis(Rotation.AsAngle, Vector3.up) : Quaternion.identity;
                if (l.pivot != Vector2.zero && swing != 0f)
                {
                    // 绕挂点转：先把贴图中心移到相对挂点的位置
                    var p = new Vector3(l.pivot.x, 0, l.pivot.y) * scale;
                    var pivotWorld = pos + p;
                    var sq = Quaternion.AngleAxis(swing, Vector3.up);
                    pos = pivotWorld + sq * (-p);
                    q = sq * q;
                }
                pos.y = l.altitude.AltitudeFor();
                var m = Matrix4x4.TRS(pos, q, new Vector3(size.x, 1f, size.y));
                Graphics.DrawMesh(MeshPool.plane10, m, g.MatSingle, 0);
            }
        }

        static Graphic Get(string path, Vector2 size, float alpha)
        {
            int q = Mathf.RoundToInt(alpha * 20f);
            string key = path + "|" + q;
            if (!cache.TryGetValue(key, out var g))
            {
                if (ContentFinder<Texture2D>.Get(path, false) == null) { cache[key] = null; Log.WarningOnce("[导演] 找不到贴图 " + path, path.GetHashCode()); return null; }
                var shader = q >= 20 ? ShaderDatabase.Cutout : ShaderDatabase.Transparent;
                g = GraphicDatabase.Get<Graphic_Single>(path, shader, Vector2.one, new Color(1f, 1f, 1f, q / 20f));
                cache[key] = g;
            }
            return g;
        }
    }
}
