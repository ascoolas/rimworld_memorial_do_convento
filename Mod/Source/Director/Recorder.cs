using System;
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

        /// <summary>每帧（真实时间）调用。</summary>
        public static void Update(Stage stage)
        {
            if (failMessage != null)
            {
                var msg = failMessage;
                failMessage = null;
                stage.StopScript(false);
                Find.WindowStack.Add(new Dialog_MessageBox("[导演] 没能开始录制，这次没有开拍。\n\n" + msg +
                    "\n\n如果这次不想录制，可以在 导演面板 → 拍摄模式设置 里关掉“开拍时让 OBS 自动录制”。"));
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
                    phaseStart = Time.realtimeSinceStartup;
                    break;
                case State.PreRoll:
                    if (!Find.TickManager.Paused) Find.TickManager.Pause();
                    if (Time.realtimeSinceStartup - phaseStart >= S.preRoll)
                    {
                        state = State.Rolling;
                        Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
                        QueryDuration(v => scriptStartSec = v);
                    }
                    break;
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
                    case State.PreRoll: return $"● 录制中 {fileBase}（前余量）";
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
                try { lock (c) set(Json.Num(c.Call("GetRecordStatus"), "outputDuration") / 1000.0); }
                catch { }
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
                F(S.preRoll), F(S.postRoll), Csv(scriptName), Csv(Path.GetFileName(scriptFile ?? ""))
            }));
            File.AppendAllText(path, sb.ToString(), new UTF8Encoding(isNew));
        }

        /// <summary>设置里的“测试连接”按钮。</summary>
        public static string TestConnection()
        {
            try
            {
                using (var c = ObsClient.Connect(S.obsHost, S.obsPort, S.obsPassword))
                {
                    var v = c.Call("GetVersion");
                    return $"连接成功：OBS {Json.Str(v, "obsVersion")}，WebSocket {Json.Str(v, "obsWebSocketVersion")}。\n\n素材会存到：{Path.Combine(S.footageRoot, "EP01", "raw")}（按集自动分文件夹）";
                }
            }
            catch (Exception e) { return "连接失败：" + e.Message; }
        }
    }
}
