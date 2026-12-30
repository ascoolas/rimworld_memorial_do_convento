using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 抬杠（E06 SH05、SH06）：两个人一前一后，一根长木杠压在两人肩上，重东西用绳子兜底吊在杠下（里斯本脚夫的抬法，不画手）。
    /// 先把两个人 &lt;上道具&gt; 到道具两头，再 &lt;抬杠 到="57,40" 状态="抬|放|收" 用时="0.6"/&gt;。
    /// 抬：两人一沉再直起来，东西离地（影子留在地上），走的时候一步一颠、东西在绳子里微晃；放：东西落地，绳子松；收：杠拿走。
    /// 停下就不晃；每条剧本开拍时清空。
    /// </summary>
    public static class Pole
    {
        class Run { public Building_MDProp prop; public float a, b; public int start, ticks; public float move, phase; public int tick = -1; public List<Pawn> who = new List<Pawn>(); }
        static readonly List<Run> runs = new List<Run>();
        const float Up = 0.13f, Shoulder = -0.02f, Over = 0.42f, Station = 0.68f;

        public static void Clear() => runs.Clear();
        public static bool Active => runs.Count > 0;

        public static void Set(Building_MDProp prop, string state, float secs)
        {
            var r = Of(prop);
            if (state == "收") { if (r != null) runs.Remove(r); return; }
            if (r == null) runs.Add(r = new Run { prop = prop });
            r.a = Now(r); r.b = state == "抬" ? 1f : 0f; r.start = Find.TickManager.TicksGame; r.ticks = Mathf.RoundToInt(secs * 60f);
        }

        static Run Of(Building_MDProp prop) { foreach (var r in runs) if (r.prop == prop) return r; return null; }
        static float T(Run r) => r.ticks <= 0 ? 1f : Mathf.Clamp01((Find.TickManager.TicksGame - r.start) / (float)r.ticks);
        static float Now(Run r) { float t = T(r); return Mathf.Lerp(r.a, r.b, t * t * (3f - 2f * t)); }

        // 步子：走起来慢慢颠开，停下慢慢收住
        static void Step(Run r)
        {
            int now = Find.TickManager.TicksGame; if (now == r.tick) return;
            int d = r.tick < 0 ? 0 : Mathf.Clamp(now - r.tick, 0, 10); r.tick = now;
            r.move = Mathf.MoveTowards(r.move, r.prop.Moving ? 1f : 0f, d / 18f);
            r.phase += d / 60f;
            r.who = r.prop.Map.mapPawns.AllPawnsSpawned.Where(p => Ride.PropOf(p) == r.prop).ToList();
        }

        /// <summary>抬的人：起杠时先往下一沉再直起来；走的时候一步一颠，前后两人错半步。</summary>
        public static Vector3 BodyOffset(Pawn p)
        {
            if (runs.Count == 0) return Vector3.zero;
            var prop = Ride.PropOf(p); var r = prop == null ? null : Of(prop); if (r == null) return Vector3.zero;
            float t = T(r), heave = r.a != r.b && t < 1f ? Mathf.Sin(Mathf.PI * t) : 0f;
            bool front = (Ride.SeatOf(p)?.y ?? 0f) > 0f;
            return new Vector3(0f, 0f, -0.1f * heave - 0.045f * r.move * Mathf.Abs(Mathf.Sin(Mathf.PI * (1.7f * r.phase + (front ? 0f : 0.5f)))));
        }

        public static Vector3 Lift(Building_MDProp prop)
        {
            if (runs.Count == 0) return Vector3.zero;
            var r = Of(prop); if (r == null) return Vector3.zero;
            return new Vector3(0f, 0f, Up * Now(r) - 0.025f * r.move * Mathf.Abs(Mathf.Sin(Mathf.PI * (1.7f * r.phase + 0.25f))));
        }

        /// <summary>吊在绳子里走，轻轻荡；停下不动。</summary>
        public static float Swing(Building_MDProp prop)
        {
            if (runs.Count == 0) return 0f;
            var r = Of(prop); return r == null ? 0f : 0.9f * r.move * Now(r) * Mathf.Sin(r.phase * Mathf.PI * 1.7f);
        }

        static Material wood;
        public static void Draw()
        {
            if (runs.Count == 0) return;
            foreach (var r in runs.ToList())
            {
                var prop = r.prop;
                if (prop == null || !prop.Spawned) { runs.Remove(r); continue; }
                if (prop.Map != Find.CurrentMap) continue;
                Step(r);
                var f = r.who.Where(p => Ride.SeatOf(p).HasValue).OrderByDescending(p => Ride.SeatOf(p).Value.y).ToList();
                if (f.Count < 2) continue;
                Vector3 At(Pawn p) => prop.SeatWorld(Ride.SeatOf(p).Value) + BodyOffset(p) + new Vector3(0f, 0f, Shoulder);
                Vector3 front = At(f[0]), back = At(f[f.Count - 1]), dir = front - back; dir.y = 0f; float len = dir.magnitude; if (len < 0.5f) continue; dir /= len;
                if (wood == null) wood = MaterialPool.MatFrom("MemorialDirector/Props/Vara_Carga", ShaderDatabase.Cutout);
                float yPole = AltitudeLayer.PawnState.AltitudeFor(), yRope = AltitudeLayer.BuildingOnTop.AltitudeFor() + 0.02f;
                var mid = (front + back) / 2f; mid.y = yPole;
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(mid, Quaternion.AngleAxis(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, Vector3.up), new Vector3(0.16f, 1f, len + Over * 2f)), wood, 0);
                // 兜底的绳：每一道从杠上分两股，绕过琴的上下两边（琴尾那头弧形收窄，绳落点跟着收）
                var c = prop.DrawPos + Lift(prop); var q = Quaternion.AngleAxis(prop.Facing.AsAngle + Swing(prop), Vector3.up);
                float half = 0.5f, slack = 0.05f * (1f - Now(r));
                foreach (float z in new[] { Station, -Station })
                {
                    var e = c + q * new Vector3(0f, 0f, z);
                    var knot = front + (back - front) * Mathf.Clamp01(Vector3.Dot(front - e, dir) / len);
                    foreach (float w in new[] { -0.13f, 0.13f })
                    {
                        var south = e + dir * w + new Vector3(0f, 0f, -half); var north = e + dir * w + new Vector3(0f, 0f, z < 0f ? half : w > 0f ? 0.25f : 0.34f);
                        Rope.Segments(knot + dir * (w * slack * 4f), south, 0.8f, yRope); Rope.Segments(knot + dir * (w * slack * 4f), north, 0.8f, yRope);
                    }
                }
            }
        }
    }
}
