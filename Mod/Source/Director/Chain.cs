using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 锁链（E07 SH59）：&lt;锁链 秒="0" 角色="组:被贩1|组:被贩2|…"/&gt; 从前一人的颈圈到后一人的颈圈画一条铁链，按写的顺序一个连一个，中间垂一点，人走链子跟着走。
    /// 状态="收" 去掉。每条剧本开拍时清空。链段贴图 Apparel/Grilheta/Corrente_Elo（一格 4 环）。
    /// </summary>
    public static class Chain
    {
        static readonly List<List<Pawn>> lines = new List<List<Pawn>>();
        static readonly Mesh[] link = new Mesh[4];
        static Material mat;
        public static bool Active => lines.Count > 0;
        public static void Clear() => lines.Clear();

        public static List<Pawn> Resolve(Map map, string text)
        {
            var o = new List<Pawn>();
            foreach (var raw in (text ?? "").Split('|', ';'))
            {
                var n = raw.Trim(); if (n == "") continue;
                if (n.StartsWith("组:") || n.StartsWith("组：")) o.AddRange(Crowd.Members(map, n.Substring(2).Trim()).OrderByDescending(p => p.Position.x));
                else { var p = Commands.FindPawn(n, map, out _); if (p != null) o.Add(p); }
            }
            return o;
        }

        public static void Set(Map map, string who, string state)
        {
            var ps = Resolve(map, who); lines.RemoveAll(l => l.Any(ps.Contains));
            if (state != "收" && ps.Count > 1) lines.Add(ps);
        }

        static Vector3 Neck(Pawn p) { var r = p.Rotation; float x = r == Rot4.East ? -0.08f : r == Rot4.West ? 0.08f : 0f; return p.DrawPos + new Vector3(x, 0f, 0.3f); }

        static Mesh Link(int i)
        {
            if (link[i] != null) return link[i];
            float a = i / 4f, b = (i + 1) / 4f;   // 横向贴图平铺：第 i 环
            var m = new Mesh { name = "MD_Chain" + i, vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) }, uv = new[] { new Vector2(a, 0), new Vector2(a, 1), new Vector2(b, 1), new Vector2(b, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            m.RecalculateNormals(); m.RecalculateBounds(); return link[i] = m;
        }

        public static void Draw()
        {
            if (lines.Count == 0) return;
            if (mat == null) mat = MaterialPool.MatFrom("MemorialDirector/Apparel/Grilheta/Corrente_Elo", ShaderDatabase.Cutout);
            float y = AltitudeLayer.PawnState.AltitudeFor();
            foreach (var l in lines)
                for (int k = 0; k + 1 < l.Count; k++)
                {
                    Pawn p = l[k], q = l[k + 1]; if (!p.Spawned || !q.Spawned || p.Map != Find.CurrentMap) continue;
                    Vector3 a = Neck(p), b = Neck(q); a.y = b.y = y; float d = (b - a).magnitude; if (d < 0.2f) continue;
                    float sag = Mathf.Clamp(0.42f - 0.1f * d, 0.1f, 0.32f); int n = Mathf.Max(4, Mathf.CeilToInt(d * 4f));
                    Vector3 At(float t) => Vector3.Lerp(a, b, t) + new Vector3(0f, 0f, -4f * sag * t * (1f - t));
                    var u = At(0f);
                    for (int i = 0; i < n; i++)
                    {
                        var v = At((i + 1f) / n); var e = v - u; var mid = (u + v) / 2f;
                        Graphics.DrawMesh(Link(i % 4), Matrix4x4.TRS(mid, Quaternion.AngleAxis(-Mathf.Atan2(e.z, e.x) * Mathf.Rad2Deg, Vector3.up), new Vector3(e.magnitude * 1.04f, 1f, 0.16f)), mat, 0);
                        u = v;
                    }
                }
        }
    }
}
