using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// “布里蒙达之眼”（E03 首秀，E04、E10 复用）。被看的人身上叠一层人体图层（半透明羊皮纸底 + 骨骼线描 + 内脏），
    /// 可再叠个人病灶层；物品版把病灶贴在某一格的物品上；地下物品在地表画发光描边。
    /// 巴尔塔萨永远不可透视（原著誓言）。
    /// 贴图（美术第五批第 1 节 + 第八批 A1）：Textures/MemorialDirector/Overlays/Olho/
    ///   Veu_/Orgaos_/Esqueleto_{体型}_{south|north|east}（体型 Male/Female/Thin/Fat/Hulk/Child），
    ///   状态件 {名}.png 与 {名}_east.png（Verme 有 _b 第二帧），物品 {名}.png（Fissura_Chapa），地下 Olho_Contorno（着淡金）。
    /// </summary>
    public static class Xray
    {
        const string Root = "MemorialDirector/Overlays/Olho/";
        static Map map;
        static Pawn viewer;              // 视野模式：以这个人为中心
        static float radius;
        static readonly HashSet<Pawn> picked = new HashSet<Pawn>();      // 点名透视的人
        static readonly Dictionary<Pawn, string> lesions = new Dictionary<Pawn, string>();
        static readonly Dictionary<IntVec3, string> items = new Dictionary<IntVec3, string>();
        static readonly HashSet<IntVec3> buried = new HashSet<IntVec3>();
        static readonly Dictionary<Pawn, float> fade = new Dictionary<Pawn, float>();   // 每人自己的淡入淡出（走进/走出视野）
        static int flashStart = -99999, lastTick = -1;
        static float itemFade;

        public static bool Active => viewer != null || picked.Count > 0 || items.Count > 0 || buried.Count > 0 || fade.Count > 0;

        public static void Clear()
        {
            map = null; viewer = null; picked.Clear(); lesions.Clear(); items.Clear(); buried.Clear(); fade.Clear();
            flashStart = -99999; itemFade = 0f;
        }

        /// <summary>巴尔塔萨（任何版本的演员卡）不可透视。</summary>
        public static bool Forbidden(Pawn p)
        {
            if (p == null) return true;
            var card = Stage.Instance?.CardOf(p) ?? "";
            if (card.StartsWith("巴尔塔萨") || card.StartsWith("Baltasar")) return true;
            var n = p.Name?.ToStringFull ?? p.LabelShort ?? "";
            return n.Contains("巴尔塔萨") || n.Contains("Baltasar");
        }

        public static string LesionName(string s)
        {
            switch ((s ?? "").Trim())
            {
                case "": return null;
                case "胎儿": case "脐带": case "绕颈": case "Feto_Cordao": return "Feto";
                case "腐烂": case "梅毒": case "烂": case "Podre": return "Pus";
                case "蛔虫": case "Lombriga": return "Verme";
                case "肠虫": case "肠": case "虫": case "Intestino": return "Intestino_Vermes";
                case "瘤": case "肿瘤": case "病瘤": return "Tumor";
                case "腹部肿块": case "肚子肿块": case "肿块": case "Tumor_Ventre": return "Tumor_Ventre";
                case "空胃": case "饿": return "Estomago_Vazio";
                case "饱胃": case "吃饱": return "Estomago_Cheio";
                case "神经": return "Nervos";
                case "裂缝": case "裂纹": case "Fissura": return "Fissura_Chapa";
            }
            return s.Trim().Replace("MD_Xray_", "");
        }

        public static void SetViewer(Map m, Pawn v, float r) { map = m; viewer = v; radius = r; }
        public static void Add(Map m, Pawn p, string lesion)
        {
            if (Forbidden(p)) { Log.Warning("[导演] <透视>：巴尔塔萨不能被透视（原著誓言），已跳过。"); return; }
            map = m; picked.Add(p);
            if (lesion != null) lesions[p] = lesion;
        }
        public static void SetLesion(Pawn p, string lesion) { if (lesion == null) lesions.Remove(p); else lesions[p] = lesion; }
        public static void AddItem(Map m, IntVec3 c, string lesion) { map = m; items[c] = lesion ?? "Fissura_Chapa"; }
        public static void AddBuried(Map m, IntVec3 c) { map = m; buried.Add(c); }
        public static void Remove(Pawn p) { picked.Remove(p); }
        public static void Off() { viewer = null; picked.Clear(); items.Clear(); buried.Clear(); }
        public static void OffBuried() => buried.Clear();
        public static void Flash() => flashStart = Find.TickManager.TicksGame;

        static bool Wanted(Pawn p)
        {
            if (p == null || !p.Spawned || p.Dead || p.Map != map || Forbidden(p)) return false;
            if (picked.Contains(p)) return true;
            if (viewer == null || p == viewer || !viewer.Spawned || !p.RaceProps.Humanlike) return false;
            return (p.DrawPos - viewer.DrawPos).MagnitudeHorizontalSquared() <= radius * radius;
        }

        /// <summary>闪：1.2 秒里图层灭三下（月相，SH49）。</summary>
        static float FlashMul()
        {
            int t = Find.TickManager.TicksGame - flashStart;
            if (t < 0 || t >= 72) return 1f;
            return (t / 12) % 2 == 0 ? 0.08f : 1f;
        }

        static void Step()
        {
            int now = Find.TickManager.TicksGame;
            int dt = lastTick < 0 ? 1 : Mathf.Clamp(now - lastTick, 0, 30);
            lastTick = now;
            if (dt == 0) return;
            float k = dt / 18f;   // 0.3 秒淡入/淡出
            if (map != null && viewer != null)
                foreach (var p in map.mapPawns.AllPawnsSpawned)
                    if (!fade.ContainsKey(p) && Wanted(p)) fade[p] = 0f;
            foreach (var p in picked) if (!fade.ContainsKey(p) && Wanted(p)) fade[p] = 0f;
            foreach (var p in fade.Keys.ToList())
            {
                float target = Wanted(p) ? 1f : 0f;
                float v = Mathf.MoveTowards(fade[p], target, k);
                if (v <= 0f && target <= 0f) fade.Remove(p); else fade[p] = v;
            }
            itemFade = Mathf.MoveTowards(itemFade, items.Count > 0 || buried.Count > 0 ? 1f : 0f, k);
        }

        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<long, Material> matCache = new Dictionary<long, Material>();

        static Texture2D Tex(string path)
        {
            if (!texCache.TryGetValue(path, out var t))
            {
                t = ContentFinder<Texture2D>.Get(Root + path, false);
                texCache[path] = t;
            }
            return t;
        }

        static readonly Color Gold = new Color(0xF0 / 255f, 0xD2 / 255f, 0x78 / 255f);

        static Material Mat(Texture2D tex, float alpha) => Mat(tex, alpha, Color.white);

        // 透视光：冷白微青，和琥珀调的布景、衣服拉开（观众一眼看出“透视了”）
        static readonly Color Glow = new Color(0.78f, 0.95f, 1f);
        static readonly Dictionary<long, Material> glowCache = new Dictionary<long, Material>();
        static Material MatGlow(Texture2D tex, float strength)
        {
            int a = Mathf.Clamp(Mathf.RoundToInt(strength * 30f), 0, 30);
            long key = ((long)tex.GetInstanceID() << 6) | (long)a;
            if (!glowCache.TryGetValue(key, out var m))
            {
                float k = a / 30f;   // 叠加发光：颜色乘强度
                m = MaterialPool.MatFrom(new MaterialRequest(tex, ShaderDatabase.MoteGlow, new Color(Glow.r * k, Glow.g * k, Glow.b * k, k)));
                glowCache[key] = m;
            }
            return m;
        }
        static Material Mat(Texture2D tex, float alpha, Color tint)
        {
            int a = Mathf.Clamp(Mathf.RoundToInt(alpha * 20f), 0, 20);
            long key = ((long)tex.GetInstanceID() << 9) | ((tint == Color.white ? 0L : 1L) << 8) | (long)a;
            if (!matCache.TryGetValue(key, out var m))
            {
                m = MaterialPool.MatFrom(new MaterialRequest(tex, ShaderDatabase.Transparent, new Color(tint.r, tint.g, tint.b, a / 20f)));
                matCache[key] = m;
            }
            return m;
        }

        static string BodyKey(Pawn p)
        {
            var stage = p.DevelopmentalStage;
            if (stage == DevelopmentalStage.Baby || stage == DevelopmentalStage.Newborn) return "Baby";   // 婴儿用儿童图缩小
            if (stage == DevelopmentalStage.Child) return "Child";
            var bt = p.story?.bodyType?.defName ?? "Male";
            switch (bt) { case "Female": case "Fat": case "Thin": case "Hulk": return bt; default: return "Male"; }
        }

        // 第八批 A1 的名字 → 美术定稿文件里的名字
        static string OldLesion(string les)
        {
            switch (les)
            {
                case "Feto": return "Feto_Cordao";
                case "Pus": return "Podre";
                case "Verme": return "Lombriga";
                case "Intestino_Vermes": return "Intestino";
                case "Tumor": return "Tumor";
                case "Tumor_Ventre": return "Tumor_Ventre";
                case "Estomago_Vazio": case "Estomago_Cheio": case "Nervos": return les;   // 空胃、饱胃没有 north：背面看不见胃
                default: return null;
            }
        }

        public static string BodyKeyPublic(Pawn p) => BodyKey(p);
        public static float BodyScalePublic(string key) => BodyScale(key);
        static float BodyScale(string key) => key == "Baby" ? 0.55f : key == "Child" ? 0.75f : 1f;

        static readonly System.Reflection.MethodInfo mAngle = AccessTools.Method(typeof(PawnRenderer), "BodyAngle"), mFacing = AccessTools.Method(typeof(PawnRenderer), "LayingFacing"), mPos = AccessTools.Method(typeof(PawnRenderer), "GetBodyPos");
        /// <summary>这个人的身子现在画在哪、脸朝哪、转了几度：躺在床上、地上的也对得准（E06 病人屋）。</summary>
        public static void BodyPose(Pawn p, out Vector3 at, out Rot4 rot, out Quaternion q)
        {
            at = p.DrawPos; rot = p.Rotation; q = Quaternion.identity;
            var posture = p.GetPosture();
            float angle = 0f;
            try
            {
                var r = p.Drawer.renderer;
                if (posture != PawnPosture.Standing)
                {
                    rot = (Rot4)mFacing.Invoke(r, null);
                    angle = (float)mAngle.Invoke(r, new object[] { PawnRenderFlags.None });
                    q = Quaternion.AngleAxis(angle, Vector3.up);
                    var args = new object[] { at, posture, true };
                    at = (Vector3)mPos.Invoke(r, args);
                }
                // 孩子、婴儿的身子原版画的时候整体有偏移：取原版真正用的根位置
                var m = XrayFit.Parms(p, at, angle, rot).matrix;
                at.x = m.m03; at.z = m.m23;
            }
            catch (System.Exception e) { Log.WarningOnce("[导演] 算不出躺着的身子在哪，透视按站着画：" + e.Message, 77120611); }
        }

        /// <summary>孩子胸口的真实位置（大人的云位置是美术定稿的锚点，不动）。</summary>
        public static bool ChildChest(Pawn p, string key, Rot4 rot, out Vector2 at)
        {
            at = Vector2.zero;
            if (key != "Child" && key != "Baby") return false;
            string dir = rot == Rot4.North ? "north" : rot == Rot4.South ? "south" : "east";
            var whole = Tex($"Body_{key}_{dir}") ?? Tex($"Body_Male_{dir}");
            return whole != null && XrayFit.Chest(XrayFit.Get(p, rot, whole), rot == Rot4.West, out at);
        }

        /// <summary>每帧画（Stage.GameComponentUpdate 调）。</summary>
        public static void Draw()
        {
            if (!Active || map == null || map != Find.CurrentMap) return;
            Step();
            float flash = FlashMul();
            float yBody = AltitudeLayer.PawnState.AltitudeFor() + 0.02f;
            foreach (var kv in fade)
            {
                var p = kv.Key;
                if (!p.Spawned || p.Map != map) continue;
                float a = kv.Value * flash;
                if (a < 0.02f) continue;
                string key = BodyKey(p);
                BodyPose(p, out var at, out var rot, out var bq);
                string dir = rot == Rot4.North ? "north" : rot == Rot4.South ? "south" : "east";
                var mesh = rot == Rot4.West ? MeshPool.plane10Flip : MeshPool.plane10;
                float s = BodyScale(key);
                var pos = at + bq * new Vector3(0f, 0f, 0.2f * s);
                pos.y = yBody;
                var trs = Matrix4x4.TRS(pos, bq, new Vector3(1.5f * s, 1f, 2f * s));
                // 美术定稿：一张 Body_{体型}_{方向}（羊皮纸底 + 器官 + 骨骼合成一张）；没有就退回三层 Veu/Orgaos/Esqueleto
                var whole = Tex($"Body_{key}_{dir}") ?? Tex($"Body_Male_{dir}");
                // 贴合：按这个人真实的身体轮廓拉伸、裁剪；外加光晕和提亮（见 XrayFit）
                var fit = whole != null ? XrayFit.Get(p, rot, whole) : null;
                if (fit != null)
                {
                    float fv = kv.Value;
                    float pulse = 0.8f + 0.2f * Mathf.Sin(Find.TickManager.TicksGame * 0.07f + p.thingIDNumber);
                    float boost = 1f + 3f * fv * (1f - fv);          // 刚亮起来的那一下更亮
                    pos = at + bq * new Vector3(0f, 0f, 0.2f); pos.y = yBody;
                    trs = Matrix4x4.TRS(pos, bq, new Vector3(1.5f, 1f, 2f));
                    Graphics.DrawMesh(mesh, trs, MatGlow(fit.halo, Mathf.Clamp01(a * 0.6f * pulse * boost)), 0);
                    pos.y += 0.002f; trs = Matrix4x4.TRS(pos, bq, new Vector3(1.5f, 1f, 2f));
                    Graphics.DrawMesh(mesh, trs, Mat(fit.body, a), 0);
                    pos.y += 0.001f; trs = Matrix4x4.TRS(pos, bq, new Vector3(1.5f, 1f, 2f));
                    Graphics.DrawMesh(mesh, trs, MatGlow(fit.shine, Mathf.Clamp01(a * 0.3f * pulse * boost)), 0);
                }
                else if (whole != null) Graphics.DrawMesh(mesh, trs, Mat(whole, a), 0);
                else
                    foreach (var layer in new[] { "Veu", "Orgaos", "Esqueleto" })
                    {
                        var t = Tex($"{layer}_{(key == "Baby" ? "Child" : key)}_{dir}");
                        if (t == null) continue;
                        Graphics.DrawMesh(mesh, trs, Mat(t, a), 0);
                    }
                if (lesions.TryGetValue(p, out var les) && les != null)
                {
                    pos.y += 0.004f; trs = Matrix4x4.TRS(pos, bq, new Vector3(1.5f * s, 1f, 2f * s));
                    bool b = (Find.TickManager.TicksGame / 24) % 2 == 1;   // 蛔虫 0.4 秒换一帧
                    string old = OldLesion(les);
                    string frame = b && (les == "Verme") ? "_b" : "";
                    bool side = rot == Rot4.East || rot == Rot4.West;
                    var lt = (old != null ? Tex($"Lesion_{old}{frame}_{dir}") ?? Tex($"Lesion_{old}_{dir}") : null)
                             ?? (side ? Tex($"{les}{frame}_east") : null) ?? Tex($"{les}{frame}") ?? Tex(les);
                    if (lt != null && fit != null) { lt = XrayFit.Lesion(fit, lt); pos.y += 0.001f; trs = Matrix4x4.TRS(pos, bq, new Vector3(1.5f, 1f, 2f)); }
                    if (lt != null) Graphics.DrawMesh(mesh, trs, Mat(lt, a), 0);
                }
                Will.DrawOn(p, key, s, a);   // 意志密云（E04）：画在人体和病灶之上
            }
            if (itemFade > 0.02f)
            {
                float a = itemFade * flash;
                foreach (var kv in items)
                {
                    var t = (kv.Value == "Fissura_Chapa" ? Tex("Item_Fissura") : null) ?? Tex(kv.Value);
                    if (t == null) continue;
                    var pos = kv.Key.ToVector3Shifted(); pos.y = AltitudeLayer.MetaOverlays.AltitudeFor() - 0.1f;
                    Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(1.2f, 1f, 1.2f)), Mat(t, a), 0);
                }
                var ringGold = Tex("Glow_Ring");             // 美术定稿（本身是金色）
                var ring = ringGold ?? Tex("Olho_Contorno");  // 白色描边，着淡金
                if (ring != null)
                    foreach (var c in buried)
                    {
                        float pulse = 0.65f + 0.35f * Mathf.Sin(Find.TickManager.TicksGame * 0.12f);
                        var pos = c.ToVector3Shifted(); pos.y = AltitudeLayer.ItemImportant.AltitudeFor() + 0.05f;
                        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(1.4f, 1f, 1.4f)), Mat(ring, a * pulse, ringGold != null ? Color.white : Gold), 0);
                    }
            }
        }
    }

    /// <summary>&lt;透视&gt; 指令的检查和执行。</summary>
    public static class E03Commands
    {
        static float F(Cue c, string key, float def) =>
            float.TryParse(c.Get(key) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;

        static readonly string[] states = { "开", "关", "闪" };

        // 对象="布里蒙达视野" / "视野"（默认看的人是布里蒙达）/ "孕妇" / "组:信徒" / "115,97"（物品格）
        static bool IsView(string o, out string viewerName)
        {
            viewerName = null;
            if (o == null || !o.EndsWith("视野")) return false;
            viewerName = o.Substring(0, o.Length - 2).Trim();
            if (viewerName.Length == 0) viewerName = "布里蒙达";
            return true;
        }

        public static void Check(Cue c, Map map, Action<string> err)
        {
            var st = c.Get("状态") ?? "开";
            if (!states.Contains(st)) err("状态 写 开、关 或 闪。");
            var o = c.Get("对象");
            if (c.Has("意志") && c.Get("意志").Trim() != "显示" && c.Get("意志").Trim() != "隐藏") err("意志 写 显示 或 隐藏。");
            if (o != null && o.StartsWith("物品:"))
            {
                var dn = o.Substring(3).Trim();
                if (DefDatabase<ThingDef>.GetNamedSilentFail(dn) == null) err($"没有物品 {dn}。");
                else if (FindThing(map, o) == null && !(Commands.plannedPlacements.TryGetValue(dn, out var pt) && pt <= c.tick)) err($"（提醒）检查时场上还没有 {dn}；要在这条透视之前放好或拿在手里。");
                return;
            }
            if (c.Has("地下")) { if (st == "开" && !c.Has("到")) err("地下透视要写 到（埋东西的格子）。"); return; }
            if (o == null) { if (st == "开") err("缺少 对象（布里蒙达视野、某个人、组:X，或物品所在的坐标）。"); return; }
            if (IsView(o, out var vn))
            {
                Commands.FindPawn(vn, map, out var e); if (e != null) err(e);
                if (c.Has("半径") && F(c, "半径", -1f) <= 0f) err("半径 写格数，例如 14。");
                return;
            }
            if (Commands.TryParseCell(o, out _) && !Crowd.IsGroupRef(o)) return;
            if (!Crowd.IsGroupRef(o))
            {
                var p = Commands.FindPawn(o, map, out var e2);
                if (e2 != null) err(e2);
                // 还没登场的人（剧本后面才登场）p 是空的：按名字判断，不能当成巴尔塔萨
                else if (p != null ? Xray.Forbidden(p) : (o.Contains("巴尔塔萨") || o.Contains("Baltasar"))) err("巴尔塔萨不能被透视（原著誓言，全剧都要守）。");
            }
        }

        static bool? WillArg(Cue c) => !c.Has("意志") ? (bool?)null : c.Get("意志").Trim() == "显示" || c.Get("意志").Trim() == "是";

        /// <summary>对象="物品:MD_Hostia"：场上（或谁手里）的那件东西。</summary>
        public static Thing FindThing(Map map, string spec)
        {
            if (spec == null || !spec.StartsWith("物品:")) return null;
            var defName = spec.Substring(3).Trim();
            var t = map.listerThings.AllThings.Where(x => x.def.defName == defName).OrderByDescending(x => x.thingIDNumber).FirstOrDefault();
            if (t != null) return t;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                var ct = p.carryTracker?.CarriedThing; if (ct != null && ct.def.defName == defName) return ct;
            }
            return null;
        }

        public static void Execute(Cue c, Map map, Stage stage)
        {
            var st = c.Get("状态") ?? "开";
            var will = WillArg(c);
            var o0 = c.Get("对象");
            if (o0 != null && o0.StartsWith("物品:"))
            {
                var th = FindThing(map, o0);
                if (th == null) { Log.Warning($"[导演] 透视：场上找不到 {o0}"); return; }
                Will.ShowThing(th, st == "开" && will != false);
                return;
            }
            var o = c.Get("对象");
            string lesion = Xray.LesionName(c.Get("病灶"));
            if (st == "闪") { Xray.Flash(); return; }
            if (c.Has("地下"))
            {
                bool on = st == "开" && !Commands.IsNoPublic(c.Get("地下"));
                if (!on) { Xray.OffBuried(); return; }
                foreach (var part in (c.Get("到") ?? "").Split(new[] { ';', '；' }, StringSplitOptions.RemoveEmptyEntries))
                    if (Commands.TryParseCell(part.Trim(), out var cell)) Xray.AddBuried(map, cell);
                return;
            }
            if (st == "关")
            {
                if (o == null) { Xray.Off(); Will.HideAll(); return; }
                if (IsView(o, out _)) { Xray.SetViewer(map, null, 0f); return; }
                if (Crowd.IsGroupRef(o)) { foreach (var p in Crowd.Members(map, Crowd.GroupName(o))) Xray.Remove(p); return; }
                var q = Commands.FindPawn(o, map, out _); if (q != null) Xray.Remove(q);
                return;
            }
            // 开
            if (IsView(o, out var vn))
            {
                var v = Commands.FindPawn(vn, map, out _);
                if (v != null) Xray.SetViewer(map, v, F(c, "半径", 14f));
                if (will.HasValue) Will.ShowView(will.Value);
                return;
            }
            if (Crowd.IsGroupRef(o)) { foreach (var p in Crowd.Members(map, Crowd.GroupName(o))) { Xray.Add(map, p, lesion); if (will.HasValue) Will.Show(p, will.Value); } return; }
            var who = Commands.FindPawn(o, map, out _);
            if (who != null) { Xray.Add(map, who, lesion); if (will.HasValue) Will.Show(who, will.Value); return; }
            if (Commands.TryParseCell(o, out var at)) Xray.AddItem(map, at, lesion);
        }
    }
}
