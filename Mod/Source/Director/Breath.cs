using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 叹气的白气：&lt;动作 类型="叹气" 白气="是"&gt; 呼出时从这个人嘴边冒出一长口白气（原版天冷哈气的粒子）；躺着也对得准。
    /// 原版天冷时每个站着、坐着的人每隔几秒自己哈一口白气，会让人以为是别人在叹气（E06 SH31），
    /// 所以剧本里写了 白气="是" 的那一条，原版的哈气全停，只剩剧本点名的人。其他剧本照原版。
    /// </summary>
    public static class Breath
    {
        class Puff { public Pawn p; public int start, end; }
        static readonly List<Puff> puffs = new List<Puff>();
        static bool scripted;

        public static void Clear(Script s)
        {
            puffs.Clear();
            scripted = s != null && s.cues.Any(c => c.kind == CommandKind.Anim && Commands.IsYesPublic(c.Get("白气")));
        }

        public static bool Vanilla_Prefix() => !(scripted && Stage.Instance != null && Stage.Instance.Busy);

        public static void Start(Pawn p, float seconds)
        {
            int now = Find.TickManager.TicksGame, len = Mathf.RoundToInt((seconds > 0f ? seconds : 2.2f) * 60f);
            puffs.Add(new Puff { p = p, start = now + Mathf.RoundToInt(len * 0.35f), end = now + Mathf.RoundToInt(len * 0.8f) });   // 先吸气，再呼出
        }

        public static void Tick()
        {
            if (puffs.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            foreach (var f in puffs)
            {
                if (now < f.start || now > f.end || (now - f.start) % 9 != 0 || f.p == null || !f.p.Spawned) continue;
                if (!Eyes.Mouth(f.p, out var at, out var ahead)) continue;
                FleckMaker.ThrowBreathPuff(at + ahead * 0.06f, f.p.Map, ahead.AngleFlat(), Vector3.zero);
            }
            puffs.RemoveAll(f => now > f.end);
        }
    }
}
