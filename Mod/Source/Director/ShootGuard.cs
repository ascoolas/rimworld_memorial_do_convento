using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 录制看门（2026-12-30 E06 SH31：录到第 45 秒游戏被暂停，剧本钟停了，OBS 一直录到退出游戏）。
    /// 正式录制时：
    /// 1. 游戏被暂停（弹窗、快捷键、别的 Mod……）：马上恢复运转，弹窗收起来、录完再放出来，谁按的暂停写进日志。
    /// 2. 剧本钟超过 8 秒没往前走（包括自己打开了菜单）：自动停拍、停录，弹窗说停在第几秒。
    /// 3. 回主菜单、退出游戏：OBS 一起停录。
    /// 4. 窗口失去焦点时游戏照常运转。
    /// </summary>
    public static class ShootGuard
    {
        const float StallSeconds = 8f;
        static int lastElapsed = -1, resumed;
        static float lastMove;
        static ScriptRunner watched;
        static string pausedBy;
        static bool own;
        static readonly List<Window> stash = new List<Window>();

        static bool Filming => Recorder.state == Recorder.State.Rolling || Recorder.state == Recorder.State.PostRoll;

        /// <summary>每帧（Recorder.Update 之后）。</summary>
        public static void Update(Stage stage)
        {
            if (!Recorder.Active)
            {
                if (resumed > 0)
                {
                    Messages.Message($"[导演] 录制中游戏被暂停过 {resumed} 次，已自动接着走（原因见日志）。请看一眼这条录像有没有顿一下。", MessageTypeDefOf.CautionInput, false);
                    resumed = 0;
                }
                if (stash.Count > 0) { foreach (var w in stash) Find.WindowStack.Add(w); stash.Clear(); }
                watched = null;
                return;
            }
            Application.runInBackground = true;
            float now = Time.realtimeSinceStartup;
            var r = stage.runner;
            if (Recorder.state != Recorder.State.Rolling || r == null) { watched = null; }
            else if (watched != r || r.elapsed != lastElapsed) { watched = r; lastElapsed = r.elapsed; lastMove = now; }
            if (!Filming) return;

            bool menu = Find.MainTabsRoot?.OpenTab != null;   // 自己打开了菜单：不抢，过 8 秒按停拍处理
            var tm = Find.TickManager;
            if (tm.Paused && !menu && !LongEventHandler.ForcePause)
            {
                var holding = Find.WindowStack.Windows.Where(w => w.forcePause).ToList();
                foreach (var w in holding)
                {
                    Find.WindowStack.TryRemove(w, false);
                    if (!stash.Contains(w)) stash.Add(w);
                }
                if (tm.CurTimeSpeed == TimeSpeed.Paused) { own = true; tm.CurTimeSpeed = TimeSpeed.Normal; own = false; }
                resumed++;
                if (resumed <= 5)
                    Log.Warning($"[导演] 录制中游戏被暂停（剧本第 {(r?.elapsed ?? 0) / 60f:0.00} 秒），已恢复。弹窗：{(holding.Count == 0 ? "无" : string.Join("、", holding.Select(w => w.GetType().FullName)))}；按下暂停的是：{pausedBy ?? "没抓到"}");
                pausedBy = null;
            }

            if (watched != null && now - lastMove > StallSeconds)
            {
                float at = lastElapsed / 60f;
                string why = menu ? "菜单开着" : LongEventHandler.ForcePause ? "游戏在等一个后台任务" : tm.Paused ? "游戏一直暂停着" : "游戏时间没有往前走";
                Log.Error($"[导演] {r.script.name} 停在第 {at:0.0} 秒超过 {StallSeconds:0} 秒（{why}），自动停拍、停录。{pausedBy}");
                watched = null;
                stage.StopScript(false);
                Find.WindowStack.Add(new Dialog_MessageBox($"[导演] 这一条停在第 {at:0.0} 秒不动了（{why}），已经自动停拍、停录，录像不能用，请重拍。\n\n如果重拍还是停在这里，请把 Player.log 发给总导演。"));
            }
        }

        // ---- 补丁 ----
        public static void Install(Harmony h)
        {
            void Try(string what, Action a) { try { a(); } catch (Exception e) { Log.Warning($"[导演] 录制看门：{what} 没装上：{e.Message}"); } }
            var note = new HarmonyMethod(typeof(ShootGuard), nameof(NotePause));
            Try("Pause", () => h.Patch(AccessTools.Method(typeof(TickManager), "Pause"), prefix: note));
            Try("TogglePaused", () => h.Patch(AccessTools.Method(typeof(TickManager), "TogglePaused"), prefix: note));
            Try("CurTimeSpeed", () => h.Patch(AccessTools.PropertySetter(typeof(TickManager), "CurTimeSpeed"), prefix: new HarmonyMethod(typeof(ShootGuard), nameof(NoteSpeed))));
            var no = new HarmonyMethod(typeof(ShootGuard), nameof(NotWhileFilming));
            Try("起名弹窗", () => h.Patch(AccessTools.Method(typeof(NamePlayerFactionAndSettlementUtility), "CanNameFactionNow"), prefix: no));
            Try("起名弹窗2", () => h.Patch(AccessTools.Method(typeof(NamePlayerFactionAndSettlementUtility), "CanNameSettlementNow"), prefix: no));
            Try("自动存档", () => h.Patch(AccessTools.Method(typeof(Autosaver), "AutosaverTick"), prefix: no));
            Try("回主菜单", () => h.Patch(AccessTools.Method(typeof(GenScene), "GoToMainMenu"), prefix: new HarmonyMethod(typeof(ShootGuard), nameof(Leaving))));
            Try("退出", () => Application.quitting += Recorder.StopNow);
        }

        static void NotePause()
        {
            if (own || Recorder.state != Recorder.State.Rolling) return;
            pausedBy = Environment.StackTrace;
        }
        static void NoteSpeed(TimeSpeed value) { if (value == TimeSpeed.Paused) NotePause(); }
        static bool NotWhileFilming() => !Recorder.Active;
        static void Leaving() { Recorder.StopNow(); stash.Clear(); resumed = 0; }
    }
}
