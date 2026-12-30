using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 按镜头自动录制：开拍时让 OBS 开录，文件名自动为 镜头号_条数（E01_SH60_t1.mkv），
    /// 重拍自动变 t2、t3，不覆盖旧条；前后各留余量；每条写一行拍摄日志。
    ///
    /// 素材根目录\EP01\raw\    OBS 输出的视频
    /// 素材根目录\EP01\logs\   E01_拍摄日志.csv
    /// </summary>
    public static class Recorder
    {
        public enum State { Idle, Preparing, PreRoll, Rolling, PostRoll, Stopping }

        static DirectorSettings S => DirectorMod.Settings;

        public static volatile State state = State.Idle;
        public static bool Active => state != State.Idle;

        static ObsClient obs;
        static string shot, episode, rawDir, logDir, fileBase, scriptName, scriptFile;
        static int take;
        static DateTime startedAt;
        static float phaseStart;
        static double scriptStartSec = -1, scriptEndSec = -1;
        static volatile string failMessage;
        static volatile bool cancel;
        static volatile string doneMessage;

        // ---------------- 镜头号 ----------------

        static readonly Regex shotRx = new Regex(@"E(\d{1,2}).*?SH(\d+[A-Za-z]?)", RegexOptions.IgnoreCase);

        /// <summary>剧本的镜头号，例如 E01_SH60。剧本根元素写了 镜头号="…" 就用它，否则从剧本名称或文件名里认。认不出就返回 null（不录制，比如布景剧本）。</summary>
        public static string ShotIdOf(Script script)
        {
            if (!string.IsNullOrEmpty(script.shotId)) return Normalize(script.shotId) ?? script.shotId.Trim();
            return Normalize(script.name) ?? Normalize(Path.GetFileNameWithoutExtension(script.path ?? ""));
        }

        static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var m = shotRx.Match(s);
            if (!m.Success) return null;
            return $"E{int.Parse(m.Groups[1].Value):00}_SH{m.Groups[2].Value.ToUpperInvariant()}";
        }

        static string EpisodeOf(string shotId) => "EP" + shotId.Substring(1, 2);

        public static string RawDirFor(string shotId) => Path.Combine(S.footageRoot, EpisodeOf(shotId), "raw");
        public static string LogPathFor(string shotId) => Path.Combine(S.footageRoot, EpisodeOf(shotId), "logs", shotId.Substring(0, 3) + "_拍摄日志.csv");

        /// <summary>下一条的条数：raw 文件夹里已有文件和日志里记过的条数，取最大值 + 1。</summary>
        public static int NextTake(string shotId)
        {
            int max = 0;
            var rx = new Regex("^" + Regex.Escape(shotId) + @"_t(\d+)\.", RegexOptions.IgnoreCase);
            try
            {
                var dir = RawDirFor(shotId);
                if (Directory.Exists(dir))
                    foreach (var f in Directory.GetFiles(dir))
                    {
                        var m = rx.Match(Path.GetFileName(f));
                        if (m.Success) max = Math.Max(max, int.Parse(m.Groups[1].Value));
                    }
                var log = LogPathFor(shotId);
                if (File.Exists(log))
                    foreach (var line in File.ReadAllLines(log, Encoding.UTF8).Skip(1))
                    {
                        var cols = line.Split(',');
                        if (cols.Length > 1 && cols[0] == shotId && int.TryParse(cols[1].TrimStart('t'), out var t)) max = Math.Max(max, t);
                    }
            }
            catch { }
            return max + 1;
        }

        // ---------------- 流程 ----------------

        /// <summary>热身最短秒数：开录后游戏恢复运转时会卡一下、声音“咔”一声，都要落在剧本 0 秒之前。</summary>
        const float MinPreRoll = 2f;
        /// <summary>热身最长秒数：机器一直卡也不无限等。</summary>
        const float MaxWarmUp = 5f;
        /// <summary>一帧超过这么久算卡顿；最后一次卡顿过去 CalmSeconds 秒以后才开始走剧本。</summary>
        const float HitchSeconds = 0.2f, CalmSeconds = 0.5f;
        static float lastHitch;
        static float PreRollSeconds => Mathf.Max(MinPreRoll, S.preRoll);

        /// <summary>这个剧本开拍后会不会自动录制（和 Begin 的判断一致）。</summary>
        public static bool WillRecord(Script script) => S.obsRecord && ShotIdOf(script) != null;

        /// <summary>开拍时调用。返回 false 表示这个剧本不录（没有镜头号或没开自动录制）。</summary>
        public static bool Begin(Script script)
        {
            if (!S.obsRecord) return false;
            var id = ShotIdOf(script);
            if (id == null)
            {
                // 截图模式下右上角消息看不见，所以用弹窗提醒；剧本照常开拍
                Find.WindowStack.Add(new Dialog_MessageBox($"[导演] “{script.name}”的名称里认不出镜头号（如 E01-S06-SH60），这条不录制，剧本照常播放。\n\n如果这是正式镜头，请在剧本根元素上写 镜头号=\"E01_SH60\"。"));
                return false;
            }
            shot = id;
            episode = EpisodeOf(id);
            rawDir = RawDirFor(id);
            logDir = Path.GetDirectoryName(LogPathFor(id));
            scriptName = script.name;
            scriptFile = script.path;
            take = NextTake(id);
            fileBase = $"{shot}_t{take}";
            scriptStartSec = scriptEndSec = -1;
            failMessage = null;
            doneMessage = null;
            cancel = false;
            state = State.Preparing;

            string host = S.obsHost, pw = S.obsPassword;
            int port = S.obsPort;
            Task.Run(() =>
            {
                try
                {
                    Directory.CreateDirectory(rawDir);
                    Directory.CreateDirectory(logDir);
                    obs = ObsClient.Connect(host, port, pw);
                    var st = obs.Call("GetRecordStatus");
                    if (Json.Bool(st, "outputActive"))
                        throw new Exception("OBS 现在已经在录制了。请先在 OBS 里停止录制，再开拍。");
                    // 输出文件夹：OBS 30 起有 SetRecordDirectory；老版本改配置项
                    if (!obs.TryCall("SetRecordDirectory", "{\"recordDirectory\":" + Json.Quote(rawDir) + "}"))
                    {
                        obs.TryCall("SetProfileParameter", Param("SimpleOutput", "FilePath", rawDir));
                        obs.TryCall("SetProfileParameter", Param("AdvOut", "RecFilePath", rawDir));
                    }
                    obs.Call("SetProfileParameter", Param("Output", "FilenameFormatting", fileBase));
                    obs.TryCall("SetProfileParameter", Param("Output", "OverwriteIfExists", "false"));
                    foreach (var sec in new[] { "SimpleOutput", "AdvOut" })
                        foreach (var key in new[] { "RecFormat2", "RecFormat" })
                            obs.TryCall("SetProfileParameter", Param(sec, key, "mkv"));
                    CheckAudio(obs);   // E02 整集没录到游戏声：1.7 的程序名换成了 RimWorld.exe，OBS 还对着旧程序
                    if (cancel) throw new OperationCanceledException();
                    obs.Call("StartRecord");
                    var t0 = DateTime.Now;
                    while (!Json.Bool(obs.Call("GetRecordStatus"), "outputActive"))
                    {
                        if ((DateTime.Now - t0).TotalSeconds > 8) throw new Exception("OBS 没能开始录制（8 秒内没有开录）。请看 OBS 有没有报错。");
                        System.Threading.Thread.Sleep(50);
                    }
                    startedAt = DateTime.Now;
                    if (cancel) { StopAndLog("中断"); return; }
                    state = State.PreRoll;
                }
                catch (OperationCanceledException) { Close(); state = State.Idle; }
                catch (Exception e)
                {
                    Close();
                    failMessage = e.Message;
                    state = State.Idle;
                }
            });
            return true;
        }

        /// <summary>剧本自然播完时调用：开始录后余量。</summary>
        public static void ScriptFinished()
        {
            if (state != State.Rolling) return;
            QueryDuration(v => scriptEndSec = v);
            phaseStart = Time.realtimeSinceStartup;
            state = State.PostRoll;
        }

        /// <summary>中途停止（F8）：立即停录，日志里记“中断”。</summary>
        public static void Abort()
        {
            if (state == State.Idle) return;
            if (state == State.Preparing) { cancel = true; return; }
            if (state == State.Stopping) return;
            state = State.Stopping;
            Task.Run(() => StopAndLog("中断"));
        }

        /// <summary>退出游戏、回主菜单：当场让 OBS 停录（等它答完再走）。</summary>
        public static void StopNow()
        {
            if (state == State.Idle || state == State.Stopping) return;
            if (state == State.Preparing) { cancel = true; return; }
            state = State.Stopping;
            Task.Run(() => StopAndLog("中断")).Wait(4000);
        }

        /// <summary>每帧（真实时间）调用。</summary>
        public static void Update(Stage stage)
        {
            WayClear.Update(stage);
            if (failMessage != null)
            {
                var msg = failMessage;
                failMessage = null;
                stage.StopScript(false);
                Find.WindowStack.Add(new Dialog_MessageBox("[导演] 没能开始录制，这次没有开拍。\n\n" + msg +
                    "\n\n如果这次不想录制，可以在 导演面板 → 拍摄模式设置 里关掉“开拍时让 OBS 自动录制”。"));
            }
            if (warnMessage != null)
            {
                var w = warnMessage; warnMessage = null;
                Messages.Message("[导演] " + w, MessageTypeDefOf.CautionInput, false);
                Log.Warning("[导演] " + w);
            }
            if (doneMessage != null)
            {
                Messages.Message(doneMessage, MessageTypeDefOf.PositiveEvent, false);
                Log.Message(doneMessage);
                doneMessage = null;
            }

            switch (state)
            {
                case State.Preparing:
                    if (!Find.TickManager.Paused) Find.TickManager.Pause();
                    phaseStart = lastHitch = Time.realtimeSinceStartup;
                    break;
                case State.PreRoll:
                {
                    // 热身：游戏照常运转，剧本时钟不走（HoldingScript），0 秒的动作还压着。
                    // 以前这里一直暂停，到剧本 0 秒才恢复，恢复那一下的卡顿和“咔”声正好落在剧本开头。
                    if (Find.TickManager.CurTimeSpeed != TimeSpeed.Normal) Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                    float now = Time.realtimeSinceStartup, warm = now - phaseStart;
                    if (Time.unscaledDeltaTime > HitchSeconds) lastHitch = now;
                    if (warm >= PreRollSeconds && (now - lastHitch >= CalmSeconds || warm >= MaxWarmUp))
                    {
                        state = State.Rolling;
                        QueryDuration(v => scriptStartSec = v);
                        stage.runner?.ReleaseHeld();
                    }
                    break;
                }
                case State.PostRoll:
                    if (Time.realtimeSinceStartup - phaseStart >= S.postRoll)
                    {
                        state = State.Stopping;
                        stage.EndAfterPostRoll();
                        Task.Run(() => StopAndLog("完成"));
                    }
                    break;
            }
        }

        /// <summary>开拍是否在等 OBS（这期间剧本不走）。</summary>
        public static bool HoldingScript => state == State.Preparing || state == State.PreRoll;

        public static string StatusText
        {
            get
            {
                switch (state)
                {
                    case State.Preparing: return $"正在连接 OBS，准备录制 {fileBase}……";
                    case State.PreRoll: return $"● 录制中 {fileBase}（热身）";
                    case State.Rolling: return $"● 录制中 {fileBase}";
                    case State.PostRoll: return $"● 录制中 {fileBase}（后余量）";
                    case State.Stopping: return $"正在停止录制 {fileBase}……";
                    default: return null;
                }
            }
        }

        // ---------------- 内部 ----------------

        static string Param(string cat, string name, string value) =>
            "{\"parameterCategory\":" + Json.Quote(cat) + ",\"parameterName\":" + Json.Quote(name) + ",\"parameterValue\":" + Json.Quote(value) + "}";

        static void QueryDuration(Action<double> set)
        {
            var c = obs;
            if (c == null) return;
            Task.Run(() =>
            {
                // OBS 刚开录时偶尔还报 0（E05 有三条日志因此记成 0.000）：隔一会儿再问，减掉这段时间
                var asked = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 20; i++)
                {
                    try
                    {
                        double late = asked.Elapsed.TotalSeconds, v;
                        lock (c) v = Json.Num(c.Call("GetRecordStatus"), "outputDuration") / 1000.0;
                        if (v > 0) { set(Math.Max(0, v - late)); return; }
                    }
                    catch { return; }
                    System.Threading.Thread.Sleep(250);
                }
            });
        }

        static void StopAndLog(string status)
        {
            string file = fileBase;
            try
            {
                if (obs != null)
                    lock (obs)
                    {
                        var r = obs.Call("StopRecord");
                        var path = Json.Str(r, "outputPath");
                        if (!string.IsNullOrEmpty(path)) file = Path.GetFileName(path);
                    }
            }
            catch (Exception e) { Log.Warning("[导演] 停止录制时出错：" + e.Message); }
            Close();
            try { WriteLog(file, status); }
            catch (Exception e) { Log.Warning("[导演] 写拍摄日志失败：" + e.Message); }
            doneMessage = status == "完成"
                ? $"[导演] 已录制 {file}（{episode}\\raw）"
                : $"[导演] 已中断，{file} 在日志里记为“中断”。";
            state = State.Idle;
        }

        static void Close()
        {
            try { obs?.Dispose(); } catch { }
            obs = null;
        }

        static void WriteLog(string file, string status)
        {
            var path = LogPathFor(shot);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            bool isNew = !File.Exists(path);
            string F(double v) => v < 0 ? "" : v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            string Csv(string s) => s == null ? "" : (s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s);
            var sb = new StringBuilder();
            if (isNew) sb.AppendLine("镜头,条,录制文件名,状态,开拍时间,剧本起点秒,剧本终点秒,前余量秒,后余量秒,剧本名称,剧本文件");
            sb.AppendLine(string.Join(",", new[]
            {
                shot, "t" + take, Csv(file), status, startedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                F(scriptStartSec), F(scriptEndSec),
                F(PreRollSeconds), F(S.postRoll), Csv(scriptName), Csv(Path.GetFileName(scriptFile ?? ""))
            }));
            File.AppendAllText(path, sb.ToString(), new UTF8Encoding(isNew));
        }

        static volatile string warnMessage;

        /// <summary>
        /// 开录前查 OBS 的声音来源：当前场景里要有对着本程序（RimWorld.exe）的“应用音频采集”且没静音；
        /// 没有的话，有没静音的桌面音频也行（提醒一句）；两样都没有就不录，免得又录一集无声素材。
        /// </summary>
        public static void CheckAudio(ObsClient c)
        {
            string exe = System.Diagnostics.Process.GetCurrentProcess().ProcessName + ".exe";
            var inputs = Json.Get(c.Call("GetInputList"), "inputs") as List<object> ?? new List<object>();
            var inScene = new HashSet<string>();
            try
            {
                var scene = Json.Str(c.Call("GetCurrentProgramScene"), "currentProgramSceneName");
                var items = Json.Get(c.Call("GetSceneItemList", "{\"sceneName\":" + Json.Quote(scene) + "}"), "sceneItems") as List<object>;
                if (items != null) foreach (var it in items) { var n = Json.Str(it, "sourceName"); if (n != null) inScene.Add(n); }
            }
            catch { }
            bool appOk = false, desktopOk = false; var wrong = new List<string>();
            foreach (var o in inputs)
            {
                string name = Json.Str(o, "inputName"), kind = Json.Str(o, "inputKind") ?? Json.Str(o, "unversionedInputKind") ?? "";
                if (name == null) continue;
                bool muted;
                try { muted = Json.Bool(c.Call("GetInputMute", "{\"inputName\":" + Json.Quote(name) + "}"), "inputMuted"); } catch { muted = false; }
                if (kind.StartsWith("wasapi_process_output_capture"))
                {
                    var set = Json.Obj(c.Call("GetInputSettings", "{\"inputName\":" + Json.Quote(name) + "}"), "inputSettings");
                    var win = Json.Str(set, "window") ?? "";
                    if (win.IndexOf(exe, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (!muted && (inScene.Count == 0 || inScene.Contains(name))) appOk = true;
                    }
                    else wrong.Add($"“{name}”对着 {(win.Length > 0 ? win.Substring(win.LastIndexOf(':') + 1) : "（未选程序）")}");
                }
                else if (kind.StartsWith("wasapi_output_capture") && !muted) desktopOk = true;
            }
            if (appOk) return;
            if (desktopOk)
            {
                warnMessage = $"提醒：OBS 里没有对着 {exe} 的应用音频采集{(wrong.Count > 0 ? "（" + string.Join("，", wrong) + "）" : "")}，这条只录到桌面音频。";
                return;
            }
            throw new Exception($"OBS 没有能录到游戏声音的来源：当前场景里没有对着 {exe} 的应用音频采集{(wrong.Count > 0 ? "（现在 " + string.Join("，", wrong) + "）" : "")}，桌面音频也没开。请在 OBS 里把应用音频采集的程序改成 {exe}，再开拍。");
        }

        /// <summary>设置里的“测试连接”按钮。</summary>
        public static string TestConnection()
        {
            try
            {
                using (var c = ObsClient.Connect(S.obsHost, S.obsPort, S.obsPassword))
                {
                    var v = c.Call("GetVersion");
                    string audio;
                    try { CheckAudio(c); audio = warnMessage ?? "声音来源正常（应用音频采集对着本程序）。"; warnMessage = null; }
                    catch (Exception ae) { audio = "声音来源有问题：" + ae.Message; }
                    return $"连接成功：OBS {Json.Str(v, "obsVersion")}，WebSocket {Json.Str(v, "obsWebSocketVersion")}。\n\n{audio}\n\n素材会存到：{Path.Combine(S.footageRoot, "EP01", "raw")}（按集自动分文件夹）";
                }
            }
            catch (Exception e) { return "连接失败：" + e.Message; }
        }
    }
}
