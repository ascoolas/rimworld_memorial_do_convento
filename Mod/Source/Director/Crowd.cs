using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 群演模板：Mod/Crowds/*.xml。规定一类群众演员的性别比例、年龄、可选的几套服装、配色、发色。
    /// 同一个模板 + 同一个种子，每次生成的人群完全一样。
    /// </summary>
    public class CrowdTemplate
    {
        public string name, path;
        public int malePercent = 50;
        public int minAge = 18, maxAge = 60;
        public List<List<ActorCard.Item>> maleOutfits = new List<List<ActorCard.Item>>();
        public List<List<ActorCard.Item>> femaleOutfits = new List<List<ActorCard.Item>>();
        public List<Color> palette = new List<Color>();
        public List<Color> hairColors = new List<Color>();
        public List<Color> skinColors = new List<Color>();
        public List<string> maleHair = new List<string>(), femaleHair = new List<string>();
        public List<string> errors = new List<string>();

        public static string Dir => Path.Combine(DirectorMod.Instance.Content.RootDir, "Crowds");

        public static List<CrowdTemplate> LoadAll()
        {
            if (!Directory.Exists(Dir)) return new List<CrowdTemplate>();
            return Directory.GetFiles(Dir, "*.xml", SearchOption.AllDirectories)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Select(Load).ToList();
        }

        public static CrowdTemplate Find(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            return LoadAll().FirstOrDefault(t => string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(Path.GetFileNameWithoutExtension(t.path), name, StringComparison.OrdinalIgnoreCase));
        }

        public static string Names => string.Join("、", LoadAll().Select(t => t.name));

        static string A(XElement el, string k) => el?.Attribute(k)?.Value?.Trim().NullIfEmpty();

        public static CrowdTemplate Load(string path)
        {
            var t = new CrowdTemplate { path = path, name = Path.GetFileNameWithoutExtension(path) };
            XElement root;
            try { root = XDocument.Load(path).Root; }
            catch (Exception e) { t.errors.Add($"{Path.GetFileName(path)}：XML 格式错误（{e.Message}）"); return t; }
            t.name = A(root, "名") ?? t.name;
            if (int.TryParse(A(root, "男性比例"), out var mp)) t.malePercent = Mathf.Clamp(mp, 0, 100);
            var ages = A(root, "年龄");
            if (ages != null)
            {
                var p = ages.Replace('–', '-').Replace('~', '-').Split('-');
                if (p.Length == 2 && int.TryParse(p[0], out var a0) && int.TryParse(p[1], out var a1)) { t.minAge = a0; t.maxAge = Math.Max(a0, a1); }
            }
            List<ActorCard.Item> Outfit(XElement set) => set.Elements("服装")
                .Select(e => { var fc = Colors(A(e, "颜色")); return new ActorCard.Item { def = A(e, "物品"), stuff = A(e, "材料"), color = fc.Count > 0 ? fc[0] : (Color?)null }; }).ToList();   // 写了 颜色 的这件固定颜色（帽子统一黑）
            foreach (var s in root.Element("男装")?.Elements("套") ?? Enumerable.Empty<XElement>()) t.maleOutfits.Add(Outfit(s));
            foreach (var s in root.Element("女装")?.Elements("套") ?? Enumerable.Empty<XElement>()) t.femaleOutfits.Add(Outfit(s));
            t.palette = Colors(root.Element("配色")?.Value);
            t.hairColors = Colors(root.Element("发色")?.Value);
            t.skinColors = Colors(root.Element("肤色")?.Value);
            List<string> Names(XElement e) => (e?.Value ?? "").Split(new[] { ',', '，', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            t.maleHair = Names(root.Element("男发型"));
            t.femaleHair = Names(root.Element("女发型"));
            return t;
        }

        /// <summary>颜色写法：#RRGGBB，用逗号、空格或换行分隔。</summary>
        static List<Color> Colors(string text)
        {
            var list = new List<Color>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var raw in text.Split(new[] { ',', '，', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                if (ColorUtility.TryParseHtmlString(raw.StartsWith("#") ? raw : "#" + raw, out var c)) list.Add(c);
            return list;
        }

        public List<string> Check()
        {
            var errs = new List<string>(errors);
            string who = $"群演模板“{name}”";
            if (malePercent > 0 && maleOutfits.Count == 0) errs.Add($"{who}：有男性，但没有 <男装>。");
            if (malePercent < 100 && femaleOutfits.Count == 0) errs.Add($"{who}：有女性，但没有 <女装>。");
            foreach (var it in maleOutfits.Concat(femaleOutfits).SelectMany(o => o))
            {
                if (ActorFactory.PickDef(it.def) == null) errs.Add($"{who}：找不到物品 {it.def}");
                if (it.stuff != null && DefDatabase<ThingDef>.GetNamedSilentFail(it.stuff) == null) errs.Add($"{who}：找不到材料 {it.stuff}");
            }
            // 发型可以多列几个候选（不同 Mod 的发型名），有一个存在就行；不存在的生成时自动跳过
            foreach (var list in new[] { maleHair, femaleHair })
                if (list.Count > 0 && !list.Any(h => DefDatabase<HairDef>.GetNamedSilentFail(h) != null)) errs.Add($"{who}：发型 {string.Join(" ", list)} 一个都找不到");
            return errs.Distinct().ToList();
        }

        /// <summary>第 i 个群演的“演员卡”（只在内存里）。</summary>
        public ActorCard MakeCard(string group, int i, int seed)
        {
            var rng = new System.Random(Gen.HashCombineInt(seed, i * 7919 + 13));
            var c = new ActorCard { path = null };
            c.first = $"{group}{i + 1:00}";
            c.nick = c.first;
            c.last = "";
            c.gender = rng.Next(100) < malePercent ? Gender.Male : Gender.Female;
            c.age = rng.Next(minAge, maxAge + 1);
            c.seed = rng.Next(1, int.MaxValue);
            var outfits = c.gender == Gender.Male ? maleOutfits : femaleOutfits;
            if (outfits.Count > 0)
                foreach (var it in outfits[rng.Next(outfits.Count)])
                    {
                    Color? pick = palette.Count > 0 ? palette[rng.Next(palette.Count)] : (Color?)null;   // 照常抽一次，种子结果不变
                    c.apparel.Add(new ActorCard.Item { def = it.def, stuff = it.stuff, color = it.color ?? pick });
                }
            if (hairColors.Count > 0) c.hairColor = hairColors[rng.Next(hairColors.Count)];
            if (skinColors.Count > 0) c.skinColor = skinColors[rng.Next(skinColors.Count)];
            var hairs = c.gender == Gender.Male ? maleHair : femaleHair;
            if (hairs.Count > 0)
            {
                string pickH = hairs[rng.Next(hairs.Count)];   // 照常抽一次，种子结果不变
                var ok = hairs.Where(h => DefDatabase<HairDef>.GetNamedSilentFail(h) != null).ToList();
                c.hair = DefDatabase<HairDef>.GetNamedSilentFail(pickH) != null ? pickH : ok.Count > 0 ? ok[Math.Abs(pickH.GetHashCode()) % ok.Count] : null;
            }
            if (c.gender == Gender.Female) c.beard = "NoBeard";
            return c;
        }
    }

    /// <summary>群众演员：按区域批量生成、按组调度。组里的人在剧本里写 角色="组:名字"。</summary>
    public static class Crowd
    {
        public const string Prefix = "组:";

        public static readonly HashSet<string> plannedGroups = new HashSet<string>();

        public static bool IsGroupRef(string name) => name != null && (name.Trim().StartsWith(Prefix) || name.Trim().StartsWith("组："));

        public static string GroupName(string name) => name.Trim().Substring(2).Trim();

        public static List<Pawn> Members(Map map, string group)
        {
            var stage = Stage.Instance;
            if (stage == null || map == null) return new List<Pawn>();
            return map.mapPawns.AllPawnsSpawned.Where(p => stage.GroupOf(p) == group).OrderBy(p => p.thingIDNumber).ToList();
        }

        /// <summary>在区域里找 count 个可站的格子（固定种子，彼此至少隔 spacing 格）。</summary>
        public static List<IntVec3> PickCells(Map map, CellRect rect, int count, int seed, float spacing, HashSet<IntVec3> keepEmpty = null)
        {
            var rng = new System.Random(seed);
            bool Doorway(IntVec3 c) => rect.Area > 1 && c.GetEdifice(map) is Building_Door;   // 一片区域里碰巧有门：不让人卡在门里（SH42 侍从）
            var cells = rect.Cells.Where(c => c.InBounds(map) && c.Standable(map) && !Doorway(c) && (keepEmpty == null || !keepEmpty.Contains(c))).ToList();
            // 床、某些家具是“只能穿过”的格子，不算可站；人数不够时也用上它们（例如区域就是一张床：躺在床上的丈夫）
            if (cells.Count < count)
                cells.AddRange(rect.Cells.Where(c => c.InBounds(map) && !cells.Contains(c) && c.Walkable(map) && !Doorway(c) && (keepEmpty == null || !keepEmpty.Contains(c))));
            // 洗牌（固定种子）
            for (int i = cells.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = cells[i]; cells[i] = cells[j]; cells[j] = t; }
            var picked = new List<IntVec3>();
            float s2 = spacing * spacing;
            foreach (var c in cells)
            {
                if (picked.Count >= count) break;
                if (picked.Any(o => (o - c).LengthHorizontalSquared < s2)) continue;
                picked.Add(c);
            }
            // 太挤放不下：放宽间距补齐
            foreach (var c in cells)
            {
                if (picked.Count >= count) break;
                if (!picked.Contains(c)) picked.Add(c);
            }
            return picked;
        }

        /// <summary>append=true 时不先解散这一组，新的人接着编号加进来（前排、中段、后段分几次铺）。</summary>
        public static void Spawn(Map map, string group, CrowdTemplate t, int count, CellRect rect, int seed, Rot4 face, float spacing, bool append = false, HashSet<IntVec3> keepEmpty = null)
        {
            var stage = Stage.Instance;
            int offset = 0;
            if (append) offset = Members(map, group).Count;
            else Dismiss(map, group);
            if (stage?.runner != null && Recorder.ShotIdOf(stage.runner.script) != null) shotGroups.Add(group);
            var cells = PickCells(map, rect, count, seed, spacing, keepEmpty);
            for (int i = 0; i < cells.Count; i++)
            {
                var card = t.MakeCard(group, i + offset, seed);
                var p = ActorFactory.Spawn(card, map, cells[i], face.IsValid ? face : Rot4.South);
                stage?.SetGroup(p, group);
                if (stage != null && face.IsValid) stage.GetState(p).faceDir = face;
            }
        }

        /// <summary>动物群演（战马、拉车的马）：玩家阵营、驯服，归到组里，可以 走/面向/骑。</summary>
        public static void SpawnAnimals(Map map, string group, ThingDef race, int count, CellRect rect, int seed, Rot4 face, float spacing, bool append = false)
        {
            var stage = Stage.Instance;
            if (append) { } else Dismiss(map, group);
            if (stage?.runner != null && Recorder.ShotIdOf(stage.runner.script) != null) shotGroups.Add(group);
            var kind = DefDatabase<PawnKindDef>.AllDefs.FirstOrDefault(k => k.race == race);
            if (kind == null) { Log.Warning("[导演] 找不到动物 " + race?.defName); return; }
            var cells = PickCells(map, rect, count, seed, spacing);
            Rand.PushState(seed);
            try
            {
                foreach (var cell in cells)
                {
                    var p = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfPlayer, PawnGenerationContext.NonPlayer, fixedBiologicalAge: 5f, fixedGender: Gender.Male));
                    GenSpawn.Spawn(p, cell, map, face.IsValid ? face : Rot4.South);
                    stage?.SetGroup(p, group);
                    if (stage != null && face.IsValid) stage.GetState(p).faceDir = face;
                    Stage.TryStartHold(p);
                }
            }
            finally { Rand.PopState(); }
        }

        public static ThingDef AnimalDef(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            name = name.Trim();
            if (name == "马" || name == "战马") name = "Horse";
            if (AnimalSkins.aliases.TryGetValue(name, out var al)) name = al.race;
            foreach (var one in name.Split('|'))   // 可写候选：Bison|Muffalo|Cow，第一个存在的生效
            {
                var d = DefDatabase<ThingDef>.GetNamedSilentFail(one.Trim());
                if (d != null && d.race != null && d.race.Animal) return d;
            }
            return Birds.Race(name);   // 鸽子/麻雀/乌鸦/蓝鸮：按游戏里的中文名或“鸽子”找会飞的原版鸟
        }

        // 镜头剧本生成的群演组：下一条镜头开拍时，新剧本没用到的就清走（贼、路人不跟到下一镜）
        public static readonly HashSet<string> shotGroups = new HashSet<string>();

        public static void CleanupShotGroups(Map map, Script next)
        {
            var keep = new HashSet<string>();
            if (Recorder.ShotIdOf(next) == null) return; // 布景、测试剧本不清
            foreach (var cue in next.cues)
                foreach (var kv in cue.attrs)
                {
                    var v = kv.Value ?? "";
                    if (kv.Key == "组") keep.Add(v.Trim());
                    int i = 0;
                    while ((i = v.IndexOf("组:", i)) >= 0)
                    {
                        int j = i + 2; int k = j;
                        while (k < v.Length && v[k] != ',' && v[k] != ';' && v[k] != ' ' && v[k] != '"') k++;
                        keep.Add(v.Substring(j, k - j).Trim());
                        i = k;
                    }
                }
            foreach (var g in shotGroups.ToList())
                if (!keep.Contains(g)) { Dismiss(map, g); shotGroups.Remove(g); }
            // 上一镜留下的点名演员（坐车走了的亲王、游行里的西蒙……）：新镜头剧本里提都没提的，开拍前请下场
            var stage = Stage.Instance;
            if (stage == null) return;
            var text = string.Join("\n", next.cues.SelectMany(cue => cue.attrs.Values));
            foreach (var p in map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (p.Dead || !p.RaceProps.Humanlike || stage.GroupOf(p) != null) continue;
                var card = stage.CardOf(p);
                if (card == null) continue;
                var names = new List<string> { card, card.Split('-')[0], p.LabelShort, p.Name?.ToStringShort };
                if (names.Any(n => !string.IsNullOrWhiteSpace(n) && text.Contains(n.Trim()))) continue;
                ActorFactory.Remove(p);
            }
        }

        public static void Dismiss(Map map, string group)
        {
            var stage = Stage.Instance;
            foreach (var p in Members(map, group))
            {
                stage?.ForgetGroup(p);
                ActorFactory.Remove(p);
            }
        }
    }
}
