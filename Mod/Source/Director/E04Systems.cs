using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MemorialDirector
{
    /// <summary>
    /// &lt;爆炸 秒 区域|到 次数="20" 间隔="0.4" 大小="1.5" 震="0.05"&gt;：工地爆破（E04 SH46）。原版爆炸闪光、尘土、烟、碎石
    /// 和原版爆炸声，不伤人、不着火、不毁地形；地上留碎石（原版 Filth_RubbleRock，临时）。
    /// </summary>
    public static class Blasts
    {
        class Run { public Map map; public CellRect rect; public int left, every, next; public float size, shake; public System.Random rng; }
        static readonly List<Run> runs = new List<Run>();
        public static void Clear() => runs.Clear();

        public static void Start(Map map, CellRect rect, int count, float every, float size, float shake, int seed)
        {
            int now = Find.TickManager.TicksGame;
            runs.Add(new Run { map = map, rect = rect, left = Mathf.Max(1, count), every = Mathf.Max(1, Mathf.RoundToInt(every * 60f)), next = now, size = size, shake = Mathf.Min(shake, 0.1f), rng = new System.Random(seed) });
        }

        public static void Tick()
        {
            if (runs.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                var r = runs[i];
                if (now < r.next) continue;
                var c = new IntVec3(r.rect.minX + r.rng.Next(r.rect.Width), 0, r.rect.minZ + r.rng.Next(r.rect.Height));
                Boom(r.map, c, r.size * (0.8f + 0.4f * (float)r.rng.NextDouble()), r.shake);
                r.left--; r.next = now + Mathf.RoundToInt(r.every * (0.7f + 0.6f * (float)r.rng.NextDouble()));   // 不齐，像一声一声的放炮
                if (r.left <= 0) runs.RemoveAt(i);
            }
        }

        public static void Boom(Map map, IntVec3 c, float size, float shake)
        {
            if (map == null || !c.InBounds(map)) return;
            var v = c.ToVector3Shifted();
            FleckMaker.Static(v, map, FleckDefOf.ExplosionFlash, size * 5f);
            for (int k = 0; k < 4; k++) FleckMaker.ThrowDustPuffThick(v + new Vector3(Rand.Range(-0.6f, 0.6f) * size, 0f, Rand.Range(-0.6f, 0.6f) * size), map, Rand.Range(1.5f, 2.6f) * size, new Color(0.55f, 0.48f, 0.4f));
            for (int k = 0; k < 2; k++) FleckMaker.ThrowSmoke(v, map, Rand.Range(1.2f, 2f) * size);
            FleckMaker.ThrowMicroSparks(v, map);
            foreach (var cc in GenRadial.RadialCellsAround(c, Mathf.Max(1f, size), true))
                if (cc.InBounds(map) && cc.Standable(map) && Rand.Chance(0.35f)) FilthMaker.TryMakeFilth(cc, map, ThingDefOf.Filth_RubbleRock, 1);
            DamageDefOf.Bomb.soundExplosion?.PlayOneShot(new TargetInfo(c, map));
            if (shake > 0f) Find.CameraDriver.shaker.DoShake(shake * 10f, 18);   // 短促一下（≤0.3 秒）
        }
    }

    /// <summary>
    /// &lt;跪 秒 区域 触发="组:游行" 半径="3" 比例="1"&gt;：区域里的群众，队伍走到他身边（半径内）时一个个跪下，跪着不起（E04 SH82）。
    /// 比例 &lt; 1 时只有这么多人跪（按编号定，重拍一样）。
    /// </summary>
    public static class KneelWave
    {
        class W { public Map map; public HashSet<Pawn> crowd; public string trigger; public float r; }
        static readonly List<W> waves = new List<W>();
        public static void Clear() => waves.Clear();

        public static void Start(Map map, CellRect rect, string trigger, float radius, float ratio)
        {
            var crowd = new HashSet<Pawn>();
            foreach (var p in map.mapPawns.AllPawnsSpawned)
                if (p.RaceProps.Humanlike && rect.Contains(p.Position) && (Mathf.Abs(p.thingIDNumber * 2654435761L % 1000) / 1000f) < ratio) crowd.Add(p);
            waves.Add(new W { map = map, crowd = crowd, trigger = trigger, r = radius });
        }

        public static void Tick(Stage stage)
        {
            if (waves.Count == 0 || stage == null || Find.TickManager.TicksGame % 6 != 0) return;
            foreach (var w in waves)
            {
                var lead = Crowd.IsGroupRef(w.trigger) ? Crowd.Members(w.map, Crowd.GroupName(w.trigger)).ToList()
                         : new List<Pawn> { Commands.FindPawn(w.trigger, w.map, out _) }.Where(x => x != null).ToList();
                if (lead.Count == 0) continue;
                foreach (var p in w.crowd.ToList())
                {
                    if (!p.Spawned) { w.crowd.Remove(p); continue; }
                    if (!lead.Any(l => l.Spawned && (l.DrawPos - p.DrawPos).MagnitudeHorizontalSquared() <= w.r * w.r)) continue;
                    var st = stage.GetState(p);
                    var face = lead[0].DrawPos - p.DrawPos;
                    st.ClearFacing(); st.faceDir = Mathf.Abs(face.x) > Mathf.Abs(face.z) ? (face.x > 0 ? Rot4.East : Rot4.West) : (face.z > 0 ? Rot4.North : Rot4.South);
                    p.Rotation = st.faceDir;
                    Performance.SetPose(p, st, "跪");
                    stage.AnyPerformance = true;
                    w.crowd.Remove(p);
                }
            }
        }
    }
}
