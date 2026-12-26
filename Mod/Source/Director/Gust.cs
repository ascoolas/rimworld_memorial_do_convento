using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 气流：&lt;气流 到="58,50" 半径="9" 推="2" 用时="1.6"/&gt; 大鸟扇起的风把地上的碎瓦、断板条、麦茬、落叶、尘土往外推一圈。
    /// 推的是地上那几件真东西（污渍），滑到新格子就留在那里；墙挡住的停在墙前。
    /// </summary>
    public static class Gust
    {
        class Bit { public Filth f; public Map map; public Vector3 from; public IntVec3 to; public int start, ticks; public float turn; }
        static readonly List<Bit> bits = new List<Bit>();

        public static void Clear() { foreach (var b in bits.ToList()) Land(b); bits.Clear(); }

        static void Land(Bit b)
        {
            if (b.f == null || b.f.Destroyed || b.f.Spawned || b.map == null || !Find.Maps.Contains(b.map)) return;
            GenSpawn.Spawn(b.f, b.to, b.map);
        }

        public static void Blow(Map map, IntVec3 at, float radius, float push, float seconds)
        {
            if (map == null) return;
            var c = at.ToVector3Shifted(); int now = Find.TickManager.TicksGame, ticks = Mathf.Max(20, Mathf.RoundToInt(seconds * 60f));
            var room = at.GetRoom(map);
            foreach (var f in GenRadial.RadialCellsAround(at, Mathf.Min(radius, 30f), true).Where(x => x.InBounds(map)).SelectMany(x => x.GetThingList(map)).OfType<Filth>().ToList())
            {
                var pos = f.Position.ToVector3Shifted(); var d = pos - c; d.y = 0f; float r = d.magnitude; if (r < 0.1f) continue;
                float p = push * (1f - 0.55f * r / radius) * (0.7f + 0.6f * Rand.ValueSeeded(f.thingIDNumber));   // 近处推得远
                var to = f.Position;
                for (float k = 0.5f; k <= p; k += 0.5f)
                {
                    var q = (pos + d / r * k).ToIntVec3();
                    if (!q.InBounds(map) || q.Filled(map) || q.GetEdifice(map) is Building_Door || q.GetRoom(map) != room) break;
                    to = q;
                }
                if (to == f.Position) continue;
                // 越近越早动：一圈一圈往外推
                bits.Add(new Bit { f = f, map = map, from = pos, to = to, start = now + Mathf.RoundToInt(r * 1.2f), ticks = ticks, turn = (Rand.ValueSeeded(f.thingIDNumber + 7) - 0.5f) * 60f });
                f.DeSpawn();
            }
            for (int i = 0; i < 14; i++)
            {
                float a = i * 360f / 14f; var dir = Quaternion.AngleAxis(a, Vector3.up) * Vector3.forward;
                var data = FleckMaker.GetDataStatic(c + dir * 3f, map, FleckDefOf.DustPuffThick, 1.4f);
                data.velocityAngle = a; data.velocitySpeed = 1.6f; data.instanceColor = new Color(0.62f, 0.55f, 0.46f, 0.5f);
                map.flecks.CreateFleck(data);
            }
        }

        public static void Draw()
        {
            if (bits.Count == 0) return;
            float now = Find.TickManager.TicksGame;
            foreach (var b in bits.ToList())
            {
                float t = (now - b.start) / b.ticks;
                if (t >= 1f) { Land(b); bits.Remove(b); continue; }
                if (b.map != Find.CurrentMap || b.f?.Graphic == null) continue;
                float k = Easing.K("停", Mathf.Clamp01(t));
                var p = Vector3.Lerp(b.from, b.to.ToVector3Shifted(), k); p.y = AltitudeLayer.Filth.AltitudeFor() + 0.02f;
                p.z += 0.12f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
                var s = b.f.Graphic.drawSize;
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(p, Quaternion.AngleAxis(b.turn * Mathf.Sin(Mathf.PI * k), Vector3.up), new Vector3(s.x, 1f, s.y)), b.f.Graphic.MatSingleFor(b.f), 0);
            }
        }
    }
}
