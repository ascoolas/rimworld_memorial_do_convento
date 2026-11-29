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
        /// <summary>其他槽的初始值，写成“槽=值”。</summary>
        public List<string> defaults = new List<string>();
        /// <summary>“中文=English”（默认槽）或“槽:中文=English”。</summary>
        public List<string> stateAliases = new List<string>();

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
        /// <summary>自转（度/秒），例如圆球里的意志暗云。</summary>
        public float spin;
    }

    /// <summary>
    /// 多层道具：按 MDPropLayers 逐层实时绘制。支持多槽状态、整体缩放/透明渐变、整体倾斜、单层转角/偏移/透明、摆动、自转。
    /// 剧本见使用说明里的 &lt;道具&gt;。
    /// </summary>
    public class Building_MDProp : Building
    {
        Dictionary<string, string> slots = new Dictionary<string, string>();
        Dictionary<string, float> layerAngle = new Dictionary<string, float>();
        Dictionary<string, Vector3> layerOffset = new Dictionary<string, Vector3>();
        Dictionary<string, float> layerAlpha = new Dictionary<string, float>();
        float tilt;
        float scale = 1f, scaleFrom = 1f, scaleTo = 1f;
        float alpha = 1f, alphaFrom = 1f, alphaTo = 1f;
        int tweenStart, tweenTicks;
        float swingAmp; int swingStart; bool swingLoop;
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
            Scribe_Values.Look(ref scale, "scale", 1f); Scribe_Values.Look(ref scaleTo, "scaleTo", 1f); Scribe_Values.Look(ref scaleFrom, "scaleFrom", 1f);
            Scribe_Values.Look(ref alpha, "alpha", 1f); Scribe_Values.Look(ref alphaTo, "alphaTo", 1f); Scribe_Values.Look(ref alphaFrom, "alphaFrom", 1f);
            Scribe_Values.Look(ref tweenStart, "tweenStart"); Scribe_Values.Look(ref tweenTicks, "tweenTicks");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                slots = slots ?? new Dictionary<string, string>(); layerAngle = layerAngle ?? new Dictionary<string, float>();
                layerOffset = layerOffset ?? new Dictionary<string, Vector3>(); layerAlpha = layerAlpha ?? new Dictionary<string, float>();
            }
        }

        /// <summary>“值”设默认槽；“槽=值”设别的槽；几项用 ; 隔开。</summary>
        public void SetState(string text)
        {
            if (text == null) return;
            foreach (var part in text.Split(';', '；', ','))
            {
                var p = part.Trim(); if (p.Length == 0 && text.Trim().Length > 0) continue;
                string slot = "", val = p;
                int i = p.IndexOf('='); if (i > 0) { slot = p.Substring(0, i).Trim(); val = p.Substring(i + 1).Trim(); }
                slots[slot] = Ext?.Resolve(slot, val) ?? val;
            }
        }

        public void SetLayer(string name, float? angle, Vector3? offset, float? layerA)
        {
            if (angle.HasValue) layerAngle[name] = angle.Value;
            if (offset.HasValue) layerOffset[name] = offset.Value;
            if (layerA.HasValue) layerAlpha[name] = layerA.Value;
        }

        public void SetTilt(float degrees) { tilt = degrees; }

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

        bool Matches(string cond)
        {
            string slot = "", val = cond;
            int i = cond.IndexOf(':'); if (i >= 0) { slot = cond.Substring(0, i); val = cond.Substring(i + 1); }
            return (slots.TryGetValue(slot, out var cur) ? cur : "") == val;
        }

        public override void Print(SectionLayer layer) { }   // 全部实时画

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            var ext = Ext; if (ext == null) return;
            Update();
            if (alpha <= 0.01f || scale <= 0.01f) return;
            string rotName = Rotation == Rot4.North ? "north" : Rotation == Rot4.East ? "east" : Rotation == Rot4.South ? "south" : "west";
            float now = Find.TickManager.TicksGame / 60f;
            float swing = 0f;
            if (swingAmp > 0f)
            {
                float secs = (Find.TickManager.TicksGame - swingStart) / 60f;
                swing = swingAmp * (swingLoop ? 1f : Mathf.Exp(-secs / 4f)) * Mathf.Sin(secs * Mathf.PI * 2f / 1.6f);
                if (!swingLoop && secs > 16f) swingAmp = 0f;
            }
            var center = DrawPos;
            var whole = Quaternion.AngleAxis(Rotation.AsAngle + tilt, Vector3.up);   // 位置跟着朝向和倾斜转
            foreach (var l in ext.layers)
            {
                if (l.onlyIn != null && l.onlyIn.Count > 0 && !l.onlyIn.Any(Matches)) continue;
                if (l.hideIn != null && l.hideIn.Any(Matches)) continue;
                string path = l.texPath.Replace("{state}", state).Replace("{rot}", rotName);
                foreach (var kv in slots) if (kv.Key.Length > 0) path = path.Replace("{" + kv.Key + "}", kv.Value);
                if (path.Contains("{") || path.EndsWith("_") || path.Contains("__")) continue;   // 槽没设或设成空 → 这层不画
                float a = Mathf.Clamp01(l.alpha * alpha * (l.name != null && layerAlpha.TryGetValue(l.name, out var la) ? la : 1f));
                if (a <= 0.01f) continue;
                var g = Get(path, a);
                if (g == null) continue;
                var off = l.offset;
                if (l.name != null && layerOffset.TryGetValue(l.name, out var lo)) off += lo;
                var pos = center + whole * (off * scale);
                var size = l.drawSize * scale;
                Quaternion q = l.rotateWithThing ? whole : Quaternion.AngleAxis(tilt, Vector3.up);
                float ang = (l.name != null && layerAngle.TryGetValue(l.name, out var lang) ? lang : 0f) + (l.swings ? swing : 0f);
                if (ang != 0f)
                {
                    // 绕挂点转：挂点也跟着整体转
                    var p = whole * (new Vector3(l.pivot.x, 0, l.pivot.y) * scale);
                    var pivotWorld = pos + p;
                    var aq = Quaternion.AngleAxis(ang, Vector3.up);
                    pos = pivotWorld + aq * (-p);
                    q = aq * q;
                }
                if (l.spin != 0f) q = Quaternion.AngleAxis(now * l.spin % 360f, Vector3.up) * q;
                pos.y = l.altitude.AltitudeFor();
                var m = Matrix4x4.TRS(pos, q, new Vector3(size.x, 1f, size.y));
                Graphics.DrawMesh(MeshPool.plane10, m, g.MatSingle, 0);
            }
        }

        static Graphic Get(string path, float alpha)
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
