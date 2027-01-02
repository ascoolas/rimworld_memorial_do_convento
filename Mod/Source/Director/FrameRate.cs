using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 帧率：每条剧本放完在日志里记一行“平均 xx 帧，最低一秒 xx 帧，场上 xx 人”（E07 弥撒三百五十人：低于 30 帧要减人）。
    /// 没开 OBS 也记；开头一秒（加载）不算。
    /// </summary>
    public static class FrameRate
    {
        static ScriptRunner on; static string name; static int frames, inSecond, pawns; static float time, second, worst;

        public static void Update(ScriptRunner r)
        {
            if (r != on)
            {
                if (on != null && time > 2f)
                    Log.Message($"[导演] 帧率 {name}：平均 {frames / time:0} 帧，最低一秒 {(worst >= 999f ? frames / time : worst):0} 帧，场上 {pawns} 人。{(frames / time < 30f ? "低于 30 帧，要减人。" : "")}");
                on = r; name = r?.script?.name; frames = inSecond = 0; time = second = 0f; worst = 999f; skip = 1f;
                pawns = Find.CurrentMap?.mapPawns?.AllPawnsSpawned?.Count ?? 0;
            }
            if (r == null || Recorder.HoldingScript || Find.TickManager.Paused) return;
            float d = Time.unscaledDeltaTime;
            if (skip > 0f) { skip -= d; return; }
            frames++; inSecond++; time += d; second += d;
            if (second >= 1f) { worst = Mathf.Min(worst, inSecond / second); inSecond = 0; second = 0f; }
        }
        static float skip;
    }
}
