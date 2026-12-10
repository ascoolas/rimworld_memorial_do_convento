using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>屏幕底部“导演”按钮打开的面板。</summary>
    public class MainTabWindow_Director : MainTabWindow
    {
        static DirectorSettings S => DirectorMod.Settings;

        List<string> files = new List<string>();
        Vector2 scroll;
        static string curEp;                                   // 当前选的那一集（EP01、EP02……；"其他" = 根目录）
        static string filter = "";
        static readonly HashSet<string> collapsed = new HashSet<string>();

        public override Vector2 RequestedTabSize => new Vector2(760f, 700f);

        public override void PreOpen()
        {
            base.PreOpen();
            Refresh();
        }

        void Refresh() => files = Script.ListFiles(DirectorMod.Instance.ScriptsDir);

        static string Relative(string path)
        {
            var root = DirectorMod.Instance.ScriptsDir;
            return path.StartsWith(root) ? path.Substring(root.Length).TrimStart('/', '\\') : path;
        }

        public override void DoWindowContents(Rect inRect)
        {
            var stage = Stage.Instance;
            var l = new Listing_Standard();
            l.Begin(inRect);

            Text.Font = GameFont.Medium;
            l.Label("导演面板");
            Text.Font = GameFont.Small;

            if (stage != null && stage.Busy)
            {
                var r = stage.runner;
                if (r != null) l.Label($"正在拍摄：{r.script.name}    {Script.FormatTime(r.elapsed)} / {r.script.Duration}");
                if (Recorder.StatusText != null) l.Label(Recorder.StatusText);
                if (l.ButtonText("停止（快捷键 F8）")) stage.StopScript(true);
            }
            else
            {
                l.Label("当前没有在拍摄。选中一个剧本，先点“检查”，没问题再点“开拍”。");
            }
            l.Label(S.obsRecord
                ? $"自动录制：开（素材存到 {S.footageRoot}）"
                : "自动录制：关（在“拍摄模式设置”里打开）");
            l.GapLine();

            var row = l.GetRect(30f);
            var w = row.width / 3f - 4f;
            if (Widgets.ButtonText(new Rect(row.x, row.y, w, 30f), "刷新列表")) Refresh();
            if (Widgets.ButtonText(new Rect(row.x + w + 6f, row.y, w, 30f), "打开剧本文件夹"))
            {
                Directory.CreateDirectory(DirectorMod.Instance.ScriptsDir);
                Application.OpenURL("file:///" + DirectorMod.Instance.ScriptsDir.Replace('\\', '/'));
            }
            if (Widgets.ButtonText(new Rect(row.x + 2 * (w + 6f), row.y, w, 30f), "拍摄模式设置"))
                Find.WindowStack.Add(new Dialog_DirectorSettings());
            l.Gap(4f);
            if (l.ButtonText("演员库（登场 / 存为演员卡）"))
            {
                Close();
                Find.WindowStack.Add(new Dialog_ActorLibrary());
            }
            l.Gap(6f);

            DrawScriptBrowser(l, inRect);
            l.Gap(6f);

            bool hasSel = files.Contains(S.lastScript);
            var row2 = l.GetRect(34f);
            var w2 = row2.width / 2f - 3f;
            if (Widgets.ButtonText(new Rect(row2.x, row2.y, w2, 34f), "检查剧本", active: hasSel) && hasSel)
                CheckScript(S.lastScript);
            if (Widgets.ButtonText(new Rect(row2.x + w2 + 6f, row2.y, w2, 34f), "开拍（快捷键 F7）", active: hasSel) && hasSel)
            {
                Close();
                StartScript(S.lastScript);
            }

            l.End();
        }

        // ---------------- 剧本浏览：按集分页、按场分组、可搜索 ----------------

        static string[] Parts(string rel) => rel.Split('/', '\\');
        static string EpOf(string rel) { var ps = Parts(rel); return ps.Length > 1 ? ps[0] : "其他"; }
        static string GroupOf(string rel)
        {
            var ps = Parts(rel);
            if (ps.Length <= 1) return "其他";
            if (ps.Length == 2) return "布景与试拍";
            return ps[1];
        }
        static string Pretty(string rel)
        {
            var name = Path.GetFileNameWithoutExtension(rel);
            // E02-S04-SH70_钩子与船 → SH70　钩子与船
            var m = System.Text.RegularExpressions.Regex.Match(name, @"^E\d+-S\d+-(SH\w+?)_(.+)$");
            if (m.Success) return m.Groups[1].Value + "　" + m.Groups[2].Value.Replace('_', ' ');
            return name.Replace('_', ' ');
        }
        static string EpLabel(string ep)
        {
            var m = System.Text.RegularExpressions.Regex.Match(ep, @"^EP0*(\d+)$");
            return m.Success ? $"第 {m.Groups[1].Value} 集" : ep;
        }

        void DrawScriptBrowser(Listing_Standard l, Rect inRect)
        {
            var rels = files.Select(f => (f, rel: Relative(f))).Where(x => !Parts(x.rel).Contains("_归档")).ToList();
            var eps = rels.Select(x => EpOf(x.rel)).Distinct().OrderBy(e => e == "其他" ? "~" : e).ToList();
            if (curEp == null || !eps.Contains(curEp))
                curEp = S.lastScript != null && rels.Any(x => x.f == S.lastScript) ? EpOf(Relative(S.lastScript)) : eps.LastOrDefault(e => e != "其他") ?? eps.FirstOrDefault();

            // 分集按钮
            var tabs = l.GetRect(32f);
            float tw = Mathf.Min(120f, (tabs.width - (eps.Count - 1) * 4f) / Mathf.Max(1, eps.Count));
            for (int i = 0; i < eps.Count; i++)
            {
                var r = new Rect(tabs.x + i * (tw + 4f), tabs.y, tw, 30f);
                int n = rels.Count(x => EpOf(x.rel) == eps[i]);
                bool on = eps[i] == curEp;
                if (on) Widgets.DrawBoxSolid(r, new Color(0.85f, 0.65f, 0.3f, 0.35f));
                if (Widgets.ButtonText(r, $"{EpLabel(eps[i])}（{n}）", drawBackground: !on)) { curEp = eps[i]; scroll = Vector2.zero; }
            }
            l.Gap(4f);

            // 搜索
            var sr = l.GetRect(28f);
            Widgets.Label(new Rect(sr.x, sr.y + 3f, 40f, 24f), "搜索");
            filter = Widgets.TextField(new Rect(sr.x + 44f, sr.y, sr.width - 44f - 70f, 26f), filter ?? "");
            if (Widgets.ButtonText(new Rect(sr.xMax - 64f, sr.y, 64f, 26f), "清空")) filter = "";
            l.Gap(4f);

            var shown = rels.Where(x => EpOf(x.rel) == curEp).ToList();
            bool searching = !string.IsNullOrWhiteSpace(filter);
            if (searching)
            {
                var q = filter.Trim();
                shown = rels.Where(x => x.rel.IndexOf(q, System.StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }
            var groups = shown.GroupBy(x => searching ? EpLabel(EpOf(x.rel)) + " · " + GroupOf(x.rel) : GroupOf(x.rel))
                              .OrderBy(g => g.Key.Contains("布景与试拍") ? "0" : g.Key).ToList();

            // 先量高度
            const float rowH = 26f, headH = 28f;
            float h = 0f;
            foreach (var g in groups) { h += headH; if (searching || !collapsed.Contains(curEp + "/" + g.Key)) h += g.Count() * rowH; h += 4f; }

            var listRect = l.GetRect(inRect.height - l.CurHeight - 100f);
            Widgets.DrawMenuSection(listRect);
            var inner = listRect.ContractedBy(4f);
            var view = new Rect(0f, 0f, inner.width - 16f, Mathf.Max(h, inner.height));
            Widgets.BeginScrollView(inner, ref scroll, view);
            float y = 0f;
            foreach (var g in groups)
            {
                string key = curEp + "/" + g.Key;
                bool open = searching || !collapsed.Contains(key);
                var hr = new Rect(0f, y, view.width, headH - 2f);
                Widgets.DrawBoxSolid(hr, new Color(1f, 1f, 1f, 0.06f));
                if (Mouse.IsOver(hr)) Widgets.DrawHighlight(hr);
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.82f, 0.55f);
                Widgets.Label(new Rect(hr.x + 6f, hr.y, hr.width - 12f, hr.height), $"{(open ? "▼" : "▶")}  {SceneLabel(g.Key)}    （{g.Count()}）");
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                if (!searching && Widgets.ButtonInvisible(hr)) { if (open) collapsed.Add(key); else collapsed.Remove(key); }
                y += headH;
                if (open)
                {
                    foreach (var x in g.OrderBy(x => x.rel))
                    {
                        var rr = new Rect(14f, y, view.width - 14f, rowH - 2f);
                        bool selected = x.f == S.lastScript;
                        if (selected) Widgets.DrawHighlightSelected(rr);
                        else if (Mouse.IsOver(rr)) Widgets.DrawHighlight(rr);
                        Text.Anchor = TextAnchor.MiddleLeft;
                        Widgets.Label(new Rect(rr.x + 6f, rr.y, rr.width - 12f, rr.height), Pretty(x.rel));
                        Text.Anchor = TextAnchor.UpperLeft;
                        TooltipHandler.TipRegion(rr, x.rel);
                        if (Widgets.ButtonInvisible(rr)) { S.lastScript = x.f; S.Write(); }
                        y += rowH;
                    }
                }
                y += 4f;
            }
            Widgets.EndScrollView();

            // 选中的是哪条
            var sel = S.lastScript != null && files.Contains(S.lastScript) ? Relative(S.lastScript) : null;
            l.Label(sel != null ? $"已选：{sel}" : "还没选剧本。");
        }

        static string SceneLabel(string key)
        {
            var m = System.Text.RegularExpressions.Regex.Match(key, @"^S0*(\d+)$");
            if (!m.Success) return key;
            return m.Groups[1].Value == "0" ? "S00 冷开场" : $"第 {m.Groups[1].Value} 场（{key}）";
        }

        static void CheckScript(string path)
        {
            var script = Script.Load(path);
            var errors = script.Validate(Find.CurrentMap);
            if (errors.Count == 0)
            {
                string rec = !DirectorMod.Settings.obsRecord ? "自动录制：关。"
                    : Recorder.ShotIdOf(script) is string id
                        ? $"自动录制：开拍后录成 {id}_t{Recorder.NextTake(id)}，存到 {Recorder.RawDirFor(id)}。"
                        : "自动录制：认不出镜头号，这个剧本不录。";
                Find.WindowStack.Add(new Dialog_Report(
                    $"“{script.name}”检查通过。\n\n共 {script.cues.Count} 条指令，时长 {script.Duration}。\n\n{rec}"));
            }
            else
            {
                ShowErrors(script, errors);
            }
        }

        static void ShowErrors(Script script, List<string> errors)
        {
            var head = $"“{script.name}”有 {errors.Count} 个问题：\n\n";
            var shown = errors.Take(60).ToList();
            var text = head + string.Join("\n\n", shown);
            if (errors.Count > shown.Count) text += $"\n\n……还有 {errors.Count - shown.Count} 个问题没有显示（点“复制”会复制全部）。";
            var file = System.IO.Path.GetFileName(S.lastScript ?? "");
            var copy = $"[检查剧本] {file}\n" + head + string.Join("\n\n", errors);
            Find.WindowStack.Add(new Dialog_Report(text, copy));
        }

        public static void StartScript(string path)
        {
            var stage = Stage.Instance;
            var map = Find.CurrentMap;
            if (stage == null || map == null) return;
            var script = Script.Load(path);
            if (!stage.StartScript(script, map, out var errors))
            {
                ShowErrors(script, errors);
                return;
            }
            Log.Message($"[导演] 开拍：{script.name}（{script.cues.Count} 条指令，时长 {script.Duration}）");
        }

        public static void StartLastScript()
        {
            var path = DirectorMod.Settings.lastScript;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                Messages.Message("[导演] 还没有选中剧本：先在底部“导演”面板里点一下要拍的剧本。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            StartScript(path);
        }
    }

    public class Dialog_DirectorSettings : Window
    {
        public override Vector2 InitialSize => new Vector2(680f, 790f);

        public Dialog_DirectorSettings()
        {
            doCloseX = true;
            doCloseButton = true;
            forcePause = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            var l = new Listing_Standard();
            l.Begin(inRect);
            DirectorMod.Settings.DoSettingsList(l);
            l.End();
        }

        public override void PostClose()
        {
            base.PostClose();
            DirectorMod.Settings.Write();
        }
    }
}
