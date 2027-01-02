using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 一条裙子罩两个人（E07 SH28–29、SH54–55）：&lt;罩头 角色="布里蒙达" 同="巴尔塔萨-39" 用时="1.4" 湿="0.7"/&gt;。
    /// 裙子从她手里扬起来、展开、落到两人头上；两张贴图：后片画在两人身后，前片画在头发上面，脸露着。
    /// 每帧按两人实时画出来的位置取中点，所以两人一起走时裙子跟着走；人不受影响，不改任何人的位置。
    /// 手里的 MD_Saia 在扬起那一刻收走（它就是罩上去的这一条）。用时 0 = 开场就罩着。
    /// </summary>
    public static class SkirtCover
    {
        static Pawn a, b; static Vector3 from; static int start, ticks; static float wet, walk; static int lastTick;
        static Material front, back, drop;
        const float W = 2.6f, H = 2.2f, Up = 0.385f, Face = 0.45f;   // 美术画布 2.6×2.2 格，左右脸中心 ±0.45；Up 使画布里的眼睛线正好落在原版眼睛的高度（DrawPos 往上 0.31）

        public static void Clear() { a = b = null; walk = 0f; }

        public static void Set(Pawn who, Pawn other, float seconds, float wetness)
        {
            if (who == null || other == null || !who.Spawned || !other.Spawned) { Log.Warning("[导演] 罩头：两个人都要在场。"); return; }
            a = who; b = other; wet = Mathf.Clamp01(wetness); start = lastTick = Find.TickManager.TicksGame; ticks = Mathf.RoundToInt(Mathf.Max(0f, seconds) * 60f); walk = 0f;
            var held = who.carryTracker?.CarriedThing;
            from = held != null && HandOff.SeenAt(held, out var at) ? at : who.DrawPos + new Vector3(0f, 0f, -0.15f);
            if (held != null && held.def.defName == "MD_Saia") held.Destroy();
        }

        static float S(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        public static void Draw()
        {
            if (a == null) return;
            if (b == null || !a.Spawned || !b.Spawned || a.Map != b.Map) { Clear(); return; }
            if (a.Map != Find.CurrentMap) return;
            if (front == null)
            {
                front = MaterialPool.MatFrom("MemorialDirector/Apparel/Saia_Dois/Saia_Dois_Frente", ShaderDatabase.Cutout);
                back = MaterialPool.MatFrom("MemorialDirector/Apparel/Saia_Dois/Saia_Dois_Tras", ShaderDatabase.Cutout);
                drop = MaterialPool.MatFrom("MemorialDirector/Flecks/Gota", ShaderDatabase.Transparent, new Color(0.7f, 0.85f, 1f, 0.75f));
            }
            int now = Find.TickManager.TicksGame; float secs = now / 60f;
            bool moving = a.pather.Moving || b.pather.Moving;
            walk = Mathf.MoveTowards(walk, moving ? 1f : 0f, Mathf.Clamp(now - lastTick, 0, 10) / 15f); lastTick = now;

            Vector3 pa = a.DrawPos, pb = b.DrawPos, mid = (pa + pb) / 2f;
            float gap = Mathf.Abs(pa.x - pb.x);
            float wide = Mathf.Clamp(gap / (Face * 2f), 0.85f, 1.3f);          // 两人靠近，裙子跟着收窄
            float u = ticks <= 0 ? 1f : Mathf.Clamp01((now - start) / (float)ticks);
            float rise = S(u / 0.55f), fall = S((u - 0.5f) / 0.5f);            // 先扬起展开，再落到头上
            var over = mid + new Vector3(0f, 0f, Up + 0.55f);
            var at = Vector3.Lerp(from, over, rise); at = Vector3.Lerp(at, mid + new Vector3(0f, 0f, Up), fall);
            at.z += -0.025f * walk * Mathf.Abs(Mathf.Sin(secs * Mathf.PI * 2.1f));
            float ang = Mathf.Sin(secs * 1.7f) * 0.7f + Mathf.Sin(secs * Mathf.PI * 2.1f) * 1.1f * walk + (1f - fall) * Mathf.Sin(u * Mathf.PI * 2f) * 7f;
            float sx = W * wide * Mathf.Lerp(0.3f, 1f, rise), sz = H * Mathf.Lerp(0.3f, 1f, rise) * (1f + 0.012f * Mathf.Sin(secs * 2.3f));
            var q = Quaternion.AngleAxis(ang, Vector3.up);
            var tint = Color.Lerp(Color.white, new Color(0.62f, 0.6f, 0.64f), wet);   // 湿了：压暗，偏冷一点
            var mpb = new MaterialPropertyBlock(); mpb.SetColor(ShaderPropertyIDs.Color, tint);
            void Quad(Material m, float y, float hz)
            {
                var p = at; p.y = y; p.z += (sz - sz * hz) / 2f;              // 后片从上往下垂开
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(p, q, new Vector3(sx, 1f, sz * hz)), m, 0, null, 0, mpb);
            }
            Quad(front, AltitudeLayer.PawnState.AltitudeFor() + 0.05f, 1f);
            if (rise > 0.6f) Quad(back, AltitudeLayer.LayingPawn.AltitudeFor(), Mathf.Lerp(0.45f, 0.86f, fall));
            if (wet > 0.05f && u >= 1f)
                for (int i = 0; i < 4; i++)                                   // 裙边滴水：四处，各滴各的
                {
                    float per = 1.1f + 0.37f * i, t = (secs + i * 0.61f) % per / 0.45f; if (t >= 1f) continue;
                    var p = at + q * new Vector3(new[] { -0.47f, 0.46f, -0.4f, 0.39f }[i] * sx, 0f, -0.28f * sz - 0.75f * t * t);
                    p.y = AltitudeLayer.PawnState.AltitudeFor() + 0.06f;
                    Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(p, Quaternion.identity, new Vector3(0.1f, 1f, 0.14f)), drop, 0);
                }
        }
    }
}
