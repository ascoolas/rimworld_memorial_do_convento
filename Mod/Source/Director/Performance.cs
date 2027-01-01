using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>一个正在播放的小动作（用绘制偏移实现，不改变角色真正站的格子）。</summary>
    public class Anim
    {
        public string type;
        public int start, dur;   // dur <= 0 表示一直持续，直到 停止
        public Vector3 dir;      // 让开等动作的方向
        public float side;      // 在船上侧搂：站左（-1）还是站右（1），搂住那一刻定下
        public Pawn target; public float share;   // 抱住：抱的是谁、靠过去走多少（按实时位置算，不按开抱那一刻）
    }

    /// <summary>
    /// 表演：姿势、头顶气泡、小动作、闲逛、按时到达的走位。
    /// </summary>
    public static class Performance
    {
        // ---------------- 姿势 ----------------

        public static readonly Dictionary<string, string> poseNames = new Dictionary<string, string>
        {
            { "站", "stand" }, { "站立", "stand" },
            { "坐", "sit" }, { "坐下", "sit" }, { "坐起", "sit" }, { "坐起来", "sit" },
            { "跪", "kneel" }, { "跪下", "kneel" },
            { "躺", "lie" }, { "仰卧", "lie" }, { "躺下", "lie" },
            { "俯卧", "prone" }, { "趴", "prone" },
            { "侧卧", "side" },
        };

        public static void SetPose(Pawn p, ActorState st, string pose)
        {
            pose = poseNames.TryGetValue(pose?.Trim() ?? "", out var k) ? k : "stand";
            st.pose = pose;
            switch (pose)
            {
                case "lie":
                    // 躺在床上：用“在床上”的姿势，游戏会盖上被子、头放在枕头上
                    st.posture = p.Spawned && p.Position.GetEdifice(p.Map) is Building_Bed ? PawnPosture.LayingInBed : PawnPosture.LayingOnGroundFaceUp;
                    st.poseOffset = Vector3.zero; break;
                case "prone": st.posture = PawnPosture.LayingOnGroundNormal; st.poseOffset = Vector3.zero; break;
                case "side": st.posture = PawnPosture.LayingOnGroundNormal; st.poseOffset = Vector3.zero; break;
                case "kneel": st.posture = PawnPosture.Standing; st.poseOffset = new Vector3(0f, 0f, -0.15f); break;
                case "sit":
                    st.posture = PawnPosture.Standing;
                    // 格子上有椅子/长凳就照原样（游戏本身就画成坐着）；坐在地上时身体下移一点
                    bool seat = p.Spawned && p.Position.GetEdifice(p.Map) is Building b && b.def.building != null && b.def.building.isSittable;
                    st.poseOffset = seat ? Vector3.zero : new Vector3(0f, 0f, -0.12f);
                    break;
                default: st.posture = PawnPosture.Standing; st.poseOffset = Vector3.zero; break;
            }
            if (p.Spawned)
            {
                if (p.CurJobDef != DirectorDefOf.MemorialDirector_Hold) Stage.StartHold(p);
                p.jobs.posture = st.posture;
                p.Drawer.renderer.SetAllGraphicsDirty();
            }
        }

        /// <summary>片场床（木板床等带 sleepSlots 的多层道具）不是原版的床，原来躺上去按“躺地上”画：身子横在床上、脸朝下、看不见脸。
        /// 这里把人摆到离他最近的枕头上：头朝床头、脸朝上。面向 东/西 = 躺着把脸转向画面的那一边。</summary>
        public static void LieInPropBed(Pawn p, ActorState st)
        {
            st.inPropBed = false;
            if (!p.Spawned) return;
            foreach (var t in p.Position.GetThingList(p.Map))
            {
                var slots = t.def.GetModExtension<MDPropLayers>()?.sleepSlots;
                if (slots == null || slots.Count == 0) continue;
                var rot = Quaternion.AngleAxis(t.Rotation.AsAngle, Vector3.up);
                var cell = p.Position.ToVector3Shifted();
                Vector3 best = Vector3.zero; float bestD = float.MaxValue;
                foreach (var s in slots)
                {
                    var d = t.TrueCenter() + rot * new Vector3(s.x, 0f, s.y) - cell; d.y = 0f;
                    if (d.sqrMagnitude < bestD) { bestD = d.sqrMagnitude; best = d; }
                }
                st.poseOffset = best;
                st.layHead = t.Rotation;
                st.inPropBed = true;
                return;
            }
        }

        /// <summary>头朝画面下方躺在片场床上的人：名字往下挪，别压在脸上。</summary>
        public static void LabelDrawPos_Postfix(Thing __0, ref Vector2 __result)
        {
            var stage = Stage.Instance;
            if (stage == null || !(__0 is Pawn p) || !stage.TryGetState(p, out var st) || !st.inPropBed || st.posture == PawnPosture.Standing || st.layHead != Rot4.South) return;
            __result.y += 0.45f * Find.CameraDriver.CellSizePixels;
        }

        // ---------------- 气泡 ----------------

        static readonly Dictionary<string, string> bubbleDefs = new Dictionary<string, string>
        {
            { "说话", "Chitchat" }, { "聊天", "Chitchat" },
            { "深谈", "DeepTalk" },
            { "怒", "Insult" }, { "骂", "Insult" }, { "侮辱", "Insult" },
            { "安慰", "KindWords" }, { "好话", "KindWords" }, { "微笑", "KindWords" }, { "美言", "KindWords" },
            { "轻蔑", "Slight" },
            { "爱", "RomanceAttempt" }, { "示爱", "RomanceAttempt" },
            { "求婚", "MarriageProposal" },
            { "分手", "Breakup" },
            { "笑", "Chitchat" },
            { "嘘声", "Insult" }, { "嘘", "Insult" },
        };

        // 自制内容的气泡：和原版一样用思考气泡 Mote_ThoughtGood（白底圆泡、跟着人头顶），只把里面的图换成我们的（Textures/MemorialDirector/Bubbles，Tools/art/gen_bubbles.py 生成）
        static readonly Dictionary<string, string> iconBubbles = new Dictionary<string, string>
        {
            { "祈祷", "MemorialDirector/Bubbles/Prece" }, { "合掌", "MemorialDirector/Bubbles/Prece" },
            { "哭", "MemorialDirector/Bubbles/Choro" }, { "泪", "MemorialDirector/Bubbles/Choro" },
            { "唱", "MemorialDirector/Bubbles/Nota" }, { "唱歌", "MemorialDirector/Bubbles/Nota" }, { "音乐", "MemorialDirector/Bubbles/Nota" },
            { "?", "MemorialDirector/Bubbles/Pergunta" }, { "？", "MemorialDirector/Bubbles/Pergunta" },
            { "!", "MemorialDirector/Bubbles/Exclama" }, { "！", "MemorialDirector/Bubbles/Exclama" }, { "!!", "MemorialDirector/Bubbles/Exclama" },
            { "?!", "MemorialDirector/Bubbles/Interrobang" }, { "？！", "MemorialDirector/Bubbles/Interrobang" },
            { "沮丧", "MemorialDirector/Bubbles/Nuvem" }, { "乌云", "MemorialDirector/Bubbles/Nuvem" }, { "灰心", "MemorialDirector/Bubbles/Nuvem" }, { "叹气", "MemorialDirector/Bubbles/Nuvem" },
            { "…", "MemorialDirector/Bubbles/Reticencias" }, { "...", "MemorialDirector/Bubbles/Reticencias" }, { "无语", "MemorialDirector/Bubbles/Reticencias" },
            { "心", "Things/Mote/Heart" }, { "爱心", "Things/Mote/Heart" },
            { "心形蜡烛", "MemorialDirector/Bubbles/Vela_Coracao" }, { "想念", "MemorialDirector/Bubbles/Vela_Coracao" },
            { "十字", "MemorialDirector/Bubbles/Cruz" }, { "虔诚", "MemorialDirector/Bubbles/Cruz" }, { "王冠", "MemorialDirector/Bubbles/Coroa" }, { "国王", "MemorialDirector/Bubbles/Coroa" }, { "金币", "MemorialDirector/Bubbles/Moeda" }, { "钱", "MemorialDirector/Bubbles/Moeda" },
            { "怒火", "MemorialDirector/Bubbles/Ira" }, { "生气", "MemorialDirector/Bubbles/Ira" },
            { "嚎叫", "MemorialDirector/Bubbles/Urro" }, { "尖叫", "MemorialDirector/Bubbles/Urro" },
            { "恐惧", "MemorialDirector/Bubbles/Medo" }, { "害怕", "MemorialDirector/Bubbles/Medo" }, { "咒骂", "MemorialDirector/Bubbles/Praga" }, { "脏话", "MemorialDirector/Bubbles/Praga" }, { "魔鬼", "MemorialDirector/Bubbles/Diabo" },
            { "男孩", "MemorialDirector/Bubbles/Menino" }, { "女孩", "MemorialDirector/Bubbles/Menina" }, { "婴儿", "MemorialDirector/Bubbles/Bebe" },
            { "太阳", "MemorialDirector/Bubbles/Sol" }, { "金星", "MemorialDirector/Bubbles/Venus" }, { "维纳斯", "MemorialDirector/Bubbles/Venus" }, { "痛", "MemorialDirector/Bubbles/Dor" }, { "疼", "MemorialDirector/Bubbles/Dor" },
        };

        // <粒子 角色=…> 的这些类型 → 气泡类型（嘘声 = 原版辱骂对话气泡）
        static readonly Dictionary<string, string> fleckToBubble = new Dictionary<string, string>
        {
            { "祈祷", "祈祷" }, { "合掌", "祈祷" }, { "心", "心" }, { "爱心", "心" }, { "心形蜡烛", "心形蜡烛" }, { "想念", "心形蜡烛" },
            { "十字", "十字" }, { "祝福", "十字" }, { "怒火", "怒火" }, { "生气", "怒火" }, { "嘘声", "骂" }, { "嘘", "骂" },
            { "嚎叫", "嚎叫" }, { "尖叫", "嚎叫" }, { "音符", "唱" }, { "唱", "唱" }, { "泪", "哭" }, { "眼泪", "哭" },
        };
        public static string FleckAsBubble(string type) => type != null && fleckToBubble.TryGetValue(type.Trim(), out var b) ? b : null;

        public static string BubbleNames => string.Join("、", bubbleDefs.Keys.Concat(iconBubbles.Keys).Distinct());

        public static bool BubbleKnown(string type)
        {
            type = type?.Trim() ?? "";
            return bubbleDefs.ContainsKey(type) || iconBubbles.ContainsKey(type) || DefDatabase<InteractionDef>.GetNamedSilentFail(type) != null;
        }

        /// <summary>原版头顶气泡。说话类 = 原版对话气泡 Mote_Speech（带互动图标）；其余 = 原版思考气泡里放我们的图。
        /// seconds &gt; 0：这段时间里气泡一直挂在头上（消失了马上补一个），方便看清谁在说话。</summary>
        public static void Bubble(Pawn p, string type, Pawn recipient, float seconds = 0f)
        {
            if (p == null || !p.Spawned) return;
            type = type.Trim();
            var run = new BubbleRun { p = p, to = recipient, end = Find.TickManager.TicksGame + Mathf.RoundToInt(Mathf.Max(0f, seconds) * 60f) };
            if (iconBubbles.TryGetValue(type, out var path))
            {
                run.iconPath = path;
                run.icon = ContentFinder<Texture2D>.Get(path, false);
                run.def = ThingDefOf.Mote_ThoughtGood;
            }
            else
            {
                var defName = bubbleDefs.TryGetValue(type, out var dn) ? dn : type;
                var idef = DefDatabase<InteractionDef>.GetNamedSilentFail(defName) ?? InteractionDefOf.Chitchat;
                run.def = idef.interactionMote ?? ThingDefOf.Mote_Speech;
                run.icon = idef.GetSymbol(p.Faction, p.Ideo);
                run.color = idef.GetSymbolColor(p.Faction);
            }
            if (run.icon == null || run.def == null) return;
            // 同一个人头上只留一个气泡。同一种气泡还挂着：不重弹，只把停留时间续长（不闪）
            for (int i = bubbleRuns.Count - 1; i >= 0; i--)
            {
                var o = bubbleRuns[i];
                if (o.p != p) continue;
                if (o.mote != null && !o.mote.Destroyed && o.def == run.def && o.icon == run.icon)
                {
                    o.end = Mathf.Max(o.end, run.end);
                    SetLife(o.mote, o.end - Find.TickManager.TicksGame);
                    return;
                }
                KillMote(o.mote); bubbleRuns.RemoveAt(i);
            }
            SpawnBubble(run, false);
            bubbleRuns.Add(run);   // 不写 用时 也记下：紧接着同一种气泡再来时接着用这一个
        }

        class BubbleRun { public Pawn p, to; public ThingDef def; public Texture2D icon; public string iconPath; public Color? color; public int end; public MoteBubble mote; }
        static readonly List<BubbleRun> bubbleRuns = new List<BubbleRun>();

        /// <summary>我们自己正在生成气泡（放行原版 MoteMaker 的这一次调用）。</summary>
        public static bool spawningOwnBubble;
        /// <summary>正在挂着的气泡：别的代码（原版心情气泡、社交气泡、开工图标）不许把它销毁，也不许在这人头上另弹气泡。</summary>
        static readonly HashSet<Thing> protectedMotes = new HashSet<Thing>();
        static bool killingOwn;

        public static bool HasHeldBubble(Pawn p)
        {
            if (p == null) return false;
            int now = Find.TickManager.TicksGame;
            for (int i = 0; i < bubbleRuns.Count; i++)
                if (bubbleRuns[i].p == p && bubbleRuns[i].mote != null && !bubbleRuns[i].mote.Destroyed && now < bubbleRuns[i].end) return true;
            return false;
        }

        /// <summary>这附近（半径 r 格）已经有人挂着气泡：人堆里再加就叠成一团，看不清了。</summary>
        public static bool BubbleNear(Pawn p, float r)
        {
            int now = Find.TickManager.TicksGame;
            foreach (var b in bubbleRuns)
                if (b.p != p && b.p != null && b.p.Spawned && now < b.end && (b.p.DrawPos - p.DrawPos).MagnitudeHorizontalSquared() < r * r) return true;
            return false;
        }

        /// <summary>Thing.Destroy 前缀：挂着的气泡只能由我们自己撤（到点或换别的气泡）。</summary>
        public static bool MoteDestroy_Prefix(Thing __instance)
        {
            if (protectedMotes.Count == 0 || killingOwn || !protectedMotes.Contains(__instance)) return true;
            for (int i = 0; i < bubbleRuns.Count; i++)
                if (bubbleRuns[i].mote == __instance)
                {
                    var r = bubbleRuns[i];
                    if (Find.TickManager.TicksGame < r.end && r.p != null && r.p.Spawned && !r.p.Dead) return false;
                }
            protectedMotes.Remove(__instance);
            return true;
        }

        /// <summary>MoteMaker 各种气泡的前缀：这人头上挂着我们的气泡时，原版气泡一律不弹（防止把我们的顶掉再重弹 = 闪）。</summary>
        public static bool VanillaBubble_Prefix(Pawn __0, ref MoteBubble __result)
        {
            if (spawningOwnBubble || !HasHeldBubble(__0)) return true;
            __result = null;
            return false;
        }

        static void KillMote(Mote m)
        {
            if (m == null) return;
            protectedMotes.Remove(m);
            if (m.Destroyed) return;
            killingOwn = true;
            try { m.Destroy(); } finally { killingOwn = false; }
        }

        static void SetLife(Mote m, int leftTicks)
        {
            if (m == null || leftTicks <= 0) return;
            // 停留时间从“出生”算起：已经活了多久 + 还要挂多久 − 渐显
            float age = (Find.TickManager.TicksGame - m.spawnTick) / 60f;
            m.solidTimeOverride = Mathf.Max(0.1f, age + leftTicks / 60f - m.def.mote.fadeInTime);
        }

        static void SpawnBubble(BubbleRun r, bool skipFadeIn)
        {
            if (r.p == null || !r.p.Spawned) return;
            int left = r.end - Find.TickManager.TicksGame;
            spawningOwnBubble = true;
            try
            {
                if (r.iconPath != null)
                    // 思考气泡：原版 MakeThoughtBubble（白底，和原版一模一样）；挂住模式不出图，所以不挂住，改拉长停留时间
                    r.mote = MoteMaker.MakeThoughtBubble(r.p, r.iconPath, false);
                else
                {
                    var m = (MoteBubble)ThingMaker.MakeThing(r.def);
                    m.SetupMoteBubble(r.icon, r.to, r.color);
                    m.Attach(r.p);
                    GenSpawn.Spawn(m, r.p.Position, r.p.Map);
                    r.mote = m;
                }
            }
            finally { spawningOwnBubble = false; }
            if (r.mote == null) return;
            // 补出来的气泡不再渐显（万一被别的东西撤掉，补上也看不出闪）
            if (skipFadeIn) r.mote.ForceSpawnTick(Find.TickManager.TicksGame - Mathf.CeilToInt(r.mote.def.mote.fadeInTime * 60f) - 1);
            if (left > 0) { SetLife(r.mote, left); protectedMotes.Add(r.mote); }
        }

        public static void ClearBubbles() { bubbleRuns.Clear(); protectedMotes.Clear(); }

        public static void TickBubbles()
        {
            if (bubbleRuns.Count == 0) return;
            int now = Find.TickManager.TicksGame;
            for (int i = bubbleRuns.Count - 1; i >= 0; i--)
            {
                var r = bubbleRuns[i];
                if (r.p == null || !r.p.Spawned || r.p.Dead || r.mote == null || (now >= r.end && r.mote.Destroyed))
                {
                    if (r.mote != null) protectedMotes.Remove(r.mote);
                    bubbleRuns.RemoveAt(i); continue;
                }
                // 到点：不再保护，让它按原版渐隐；渐隐完之前同一个人同一种气泡再来，就把这一个续上（不重弹）
                if (now >= r.end) { protectedMotes.Remove(r.mote); continue; }
                if (r.mote == null || r.mote.Destroyed) { protectedMotes.Remove(r.mote); SpawnBubble(r, true); }
            }
        }

        // ---------------- 小动作 ----------------

        public static readonly Dictionary<string, string> animNames = new Dictionary<string, string>
        {
            { "微动", "sway" }, { "原地微动", "sway" },
            { "让开", "shove" }, { "侧让", "shove" },
            { "抬头", "lookup" }, { "仰望", "lookup" },
            { "低头", "lookdown" },
            { "点头", "nod" }, { "点一下头", "nodonce" },
            { "鞠躬", "bow" },
            { "颤抖", "tremble" }, { "发抖", "tremble" },
            { "踉跄", "stagger" },
            { "后仰", "recoil" },
            { "跳", "hop" },
            { "摇头", "headshake" },
            { "咬", "bite" }, { "绑义肢", "bite" },
            { "挥手", "wave" },
            { "缩", "flinch" }, { "一缩", "flinch" },
            { "绊", "stumble" }, { "绊倒", "stumble" },
            { "伸手", "extend" }, { "前伸", "extend" },
            { "俯身", "lean" },
            { "放", "place" },
            { "拿起", "pick" },
            { "摆弄", "interact" },
            { "扑", "lunge" },
            { "倒地", "knockdown" }, { "被击倒", "knockdown" },
            { "耸肩", "shrug" },
            { "环顾", "lookaround" },
            { "吃", "eat" },
            { "抬臂", "liftarms" }, { "两臂微抬", "liftarms" },
            { "捶胸", "beatchest" }, { "打耳光", "beatchest" }, { "摸索", "grope" }, { "摸", "grope" }, { "捂脸", "coverface" }, { "捂眼", "coverface" }, { "挡眼", "coverface" }, { "挖", "dig" }, { "翻找", "rummage" }, { "叹气", "sigh" }, { "叹息", "sigh" }, { "泄气", "sigh" }, { "找", "rummage" }, { "四处找", "rummage" },
            { "捂肚", "clutchbelly" }, { "捂肚子", "clutchbelly" }, { "按肚子", "clutchbelly" },
            { "按胸", "handchest" }, { "手按胸口", "handchest" },
            { "驼背", "hunch" }, { "弯腰", "hunch" },
            { "吻手", "kisshand" },
            { "叠", "fold" }, { "叠毯子", "fold" },
            { "停止", "stop" },
            // ---- E05 新增（全身偏移做法，和以前的动作一样：画面上看人在动，手不单独画） ----
            { "踩风箱", "treadle" }, { "踩踏板", "treadle" },
            { "弹琴", "play" }, { "中速弹琴", "play" }, { "慢弹", "playslow" }, { "慢弹琴", "playslow" }, { "快弹", "playfast" }, { "快弹琴", "playfast" }, { "空弹", "playair" }, { "空手弹琴", "playair" },
            { "锤", "hammer" }, { "打铁", "hammer" }, { "敲鼓", "drum" }, { "砍", "chop" }, { "劈", "chop" }, { "刮", "scrape" }, { "刮皮", "scrape" },
            { "锄", "hoe" }, { "锄草", "hoe" }, { "画", "draw" }, { "画画", "draw" }, { "蘸", "dip" },
            { "掐", "strangle" }, { "掐脖子", "strangle" }, { "扇耳光", "slap" }, { "扇风", "fan" }, { "敲门", "knock" },
            { "写", "write" }, { "写字", "write" }, { "读", "read" }, { "看书", "read" }, { "持枪礼", "salute" }, { "刺", "lunge" },
            { "开窗", "extend" }, { "关窗", "extend" }, { "解布条", "untie" }, { "按额", "coverface" }, { "抱头", "coverface" },
            { "抖", "tremble" }, { "仰头", "lookup" }, { "倚靠", "leanhold" }, { "靠着", "leanhold" },
        };

        public static string AnimNames => string.Join("、", animNames.Keys);

        /// <summary>&lt;抱住 角色 目标 用时&gt;：两人面对面，抱的人靠过去贴住（被抱的人也微微迎上来），抱着轻晃，用时到了松开。</summary>
        public static void Hug(Pawn a, ActorState sa, Pawn b, ActorState sb, float seconds, bool side = false)
        {
            int now = Find.TickManager.TicksGame;
            int dur = Mathf.Max(60, Mathf.RoundToInt((seconds > 0f ? seconds : 3f) * 60f));
            if (side)
            {
                // 侧搂（E05 SH31）：两人并排站着、都朝原来的方向看（看游行），搂的人往对方那边靠一点，被搂的人也稍稍靠过来；不转身、不晃
                sa.anims.RemoveAll(x => x.type == "hug" || x.type == "sidehug");
                sa.anims.Add(new Anim { type = "sidehug", start = now, dur = dur, target = b, share = 0.6f });
                if (sb != null) { sb.anims.RemoveAll(x => x.type == "hug" || x.type == "sidehug"); sb.anims.Add(new Anim { type = "sidehug", start = now, dur = dur, target = a, share = 0.4f }); }
                return;
            }
            // 2026-12-18 SH07：开抱时母亲还卡在门口没走到，按那一刻的距离算的“靠过去”在她走到之后又加了一遍，
            // 结果画到了巴尔塔萨另一边背对背。现在：谁还在走就先等他站定，靠过去的距离和朝向每帧按两人实时位置算。
            sa.anims.RemoveAll(x => x.type == "hug");
            sa.anims.Add(new Anim { type = "hug", start = now, dur = dur, target = b, share = 0.8f });
            if (sb != null) { sb.anims.RemoveAll(x => x.type == "hug"); sb.anims.Add(new Anim { type = "hug", start = now, dur = dur, target = a, share = 0.2f }); }
            FaceHug(a, sa, b, sb);
        }

        /// <summary>从 p 到 q 有多远、往哪边。两人在同一件道具上（大鸟在飞、在转）时按座位算：按格子算的话，
        /// 船一动人就在两格之间来回换，方向跟着一跳一跳，两个人互相顶着抽搐（E06 SH93）。</summary>
        static Vector3 Apart(Pawn p, Pawn q)
        {
            var prop = Ride.PropOf(p);
            if (prop != null && prop == Ride.PropOf(q) && Ride.SeatOf(p) is Vector2 a && Ride.SeatOf(q) is Vector2 b)
                return Quaternion.AngleAxis(prop.Facing.AsAngle + prop.Heading, Vector3.up) * new Vector3(b.x - a.x, 0f, b.y - a.y);
            var d = q.Position.ToVector3Shifted() - p.Position.ToVector3Shifted(); d.y = 0f; return d;
        }

        /// <summary>在道具上侧搂着的两个人是一个整体：船怎么转，谁在左谁在右、脸朝哪边都不变。</summary>
        public static bool HoldsStill(Pawn p)
        {
            var stage = Stage.Instance; var prop = Ride.PropOf(p);
            if (stage == null || prop == null || !stage.TryGetState(p, out var st)) return false;
            foreach (var x in st.anims) if (x.type == "sidehug" && x.target != null && Ride.PropOf(x.target) == prop) return true;
            return false;
        }

        static void FaceHug(Pawn a, ActorState sa, Pawn b, ActorState sb)
        {
            var d = Apart(a, b);
            if (d.sqrMagnitude < 0.01f) return;
            var fa = Mathf.Abs(d.x) >= Mathf.Abs(d.z) ? (d.x > 0 ? Rot4.East : Rot4.West) : (d.z > 0 ? Rot4.North : Rot4.South);
            sa.ClearFacing(); sa.faceDir = fa; if (!a.pather.Moving) a.Rotation = fa;
            if (sb != null) { sb.ClearFacing(); sb.faceDir = fa.Opposite; if (!b.pather.Moving) b.Rotation = fa.Opposite; }
        }

        public static void StartAnim(Pawn p, ActorState st, string name, float seconds, Rot4 dir)
        {
            var type = animNames.TryGetValue(name.Trim(), out var k) ? k : name.Trim();
            int now = Find.TickManager.TicksGame;
            if (type == "stop") { st.anims.Clear(); st.sway = false; return; }
            if (type == "sway") { st.sway = true; return; }
            int dur;
            switch (type)
            {
                case "shove": dur = 36; break;
                case "nod": dur = 36; break;
                case "nodonce": dur = 32; break;
                case "bow": dur = 72; break;
                case "stagger": dur = 60; break;
                case "recoil": dur = 30; break;
                case "hop": dur = 24; break;
                case "tremble": dur = 120; break;
                case "treadle": dur = 600; break;
                case "headshake": dur = 48; break;
                case "bite": dur = 90; break;
                case "wave": dur = 60; break;
                case "flinch": dur = 18; break;
                case "stumble": dur = 30; break;
                case "extend": dur = 40; break;
                case "lean": dur = 60; break;
                case "place": case "pick": dur = 30; break;
                case "interact": dur = 90; break;
                case "lunge": dur = 18; break;
                case "knockdown": dur = 120; break;
                case "shrug": dur = 30; break;
                case "lookaround": dur = 240; break;
                case "eat": dur = 180; break;
                case "liftarms": dur = 60; break;
                case "beatchest": dur = 180; break;
                case "grope": dur = 150; break;
                case "rummage": dur = 150; break;
                case "coverface": dur = 180; break;
                case "dig": dur = 120; break;
                case "sigh": dur = 132; break;
                case "clutchbelly": dur = 180; break;
                case "handchest": dur = 120; break;
                case "kisshand": dur = 72; break;
                case "fold": dur = 150; break;
                case "hug": dur = 180; break;
                case "sidehug": dur = 180; break;
                case "play": case "playslow": case "playfast": case "playair": dur = 0; break;   // 弹琴：一直弹，<动作 停止> 或 用时 结束
                case "hammer": dur = 162; break;   // 三下，每下 0.9 秒
                case "drum": dur = 180; break;
                case "chop": dur = 180; break;
                case "scrape": dur = 180; break;
                case "hoe": dur = 240; break;
                case "draw": dur = 300; break;
                case "dip": dur = 72; break;
                case "strangle": dur = 120; break;
                case "slap": dur = 24; break;
                case "fan": dur = 180; break;
                case "knock": dur = 60; break;
                case "write": dur = 0; break;
                case "read": dur = 0; break;
                case "salute": dur = 120; break;
                case "untie": dur = 90; break;
                case "leanhold": dur = 0; break;
                default: dur = 0; break; // 抬头、低头：一直保持
            }
            if (seconds > 0f) dur = Mathf.RoundToInt(seconds * 60f);
            // 同类的持续动作只保留一个
            st.anims.RemoveAll(a => a.type == type || ((type == "lookup" || type == "lookdown") && (a.type == "lookup" || a.type == "lookdown")));
            // 有方向的动作（伸手、俯身、扑……）默认朝着自己面向的方向
            bool forward = type == "play" || type == "playslow" || type == "playfast" || type == "hammer" || type == "drum" || type == "chop" || type == "scrape" || type == "hoe" || type == "draw" || type == "dip" || type == "strangle" || type == "knock" || type == "write" || type == "read" || type == "leanhold" || type == "kisshand" || type == "fold" || type == "extend" || type == "lean" || type == "place" || type == "pick" || type == "interact" || type == "lunge" || type == "stumble";
            var v = dir.IsValid ? dir.FacingCell.ToVector3() : (forward ? p.Rotation.FacingCell.ToVector3() : Vector3.right);
            st.anims.Add(new Anim { type = type, start = now, dur = dur, dir = v });
        }

        /// <summary>来回的下数：动作写得比平常短，就少做几下，不加快（SH56 翻找 0.7 秒硬挤进七下，看着像抽搐）。</summary>
        static float Beats(Anim a, int full, int naturalTicks) => a.dur <= 0 || a.dur >= naturalTicks ? full : Mathf.Max(1, Mathf.RoundToInt(full * a.dur / (float)naturalTicks));

        /// <summary>当前的绘制偏移（姿势 + 小动作 + 微动）。</summary>
        public static Vector3 Offset(Pawn p, ActorState st)
        {
            Vector3 o = st.poseOffset + Rope.BodyOffset(p) + Pole.BodyOffset(p) + Clasp.BodyOffset(p);
            int now = Find.TickManager.TicksGame;
            if (st.sway)
            {
                float ph = (p.thingIDNumber * 0.6180339f) % 1f;
                o.x += 0.025f * Mathf.Sin(2f * Mathf.PI * (now / 170f + ph));
                o.z += 0.012f * Mathf.Sin(2f * Mathf.PI * (now / 230f + ph * 1.7f));
            }
            for (int i = st.anims.Count - 1; i >= 0; i--)
            {
                var a = st.anims[i];
                float t = now - a.start;
                if (a.dur > 0 && t > a.dur) { st.anims.RemoveAt(i); continue; }
                float u = a.dur > 0 ? Mathf.Clamp01(t / a.dur) : 1f;
                float bell = Mathf.Sin(Mathf.PI * u);
                switch (a.type)
                {
                    case "shove": o += a.dir * (0.8f * bell); break;
                    case "lookup": o.z += 0.05f * Mathf.Clamp01(t / 20f); break;
                    case "lookdown": o.z -= 0.04f * Mathf.Clamp01(t / 20f); break;
                    case "nod": o.z -= 0.05f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * u)); break;
                    case "nodonce": o.z -= 0.06f * bell; break;   // 只点一下
                    case "bow": o.z -= 0.12f * bell; break;
                    case "stagger": o.x += 0.18f * Mathf.Sin(3f * Mathf.PI * u) * (1f - u); break;
                    case "recoil": o.z += 0.1f * bell; break;
                    case "hop": o.z += 0.25f * bell; break;
                    case "tremble": o.x += 0.02f * Mathf.Sin(t * 1.9f); break;
                    case "headshake": o.x += 0.04f * Mathf.Sin(6f * Mathf.PI * u); break;
                    case "bite": { float d = Mathf.Abs(Mathf.Sin(3f * Mathf.PI * u)); o.x -= 0.07f * d; o.z -= 0.07f * d; break; }
                    case "wave": o.x += 0.03f * Mathf.Sin(8f * Mathf.PI * u); o.z += 0.02f * bell; break;
                    case "flinch": o.z -= 0.06f * bell; break;
                    case "treadle":   // 踩风箱：一脚一脚往下踏，越踩越慢（SH84 踩到坐倒）
                    {
                        float secs = t / 60f, total = Mathf.Max(1f, a.dur / 60f);
                        float ph = 2f * Mathf.PI * (1.5f * secs - 0.55f * secs * secs / total);   // 1.5 下/秒 → 0.4 下/秒
                        o.z -= 0.1f * Mathf.Abs(Mathf.Sin(ph * 0.5f)); o.x += 0.03f * Mathf.Sin(ph * 0.5f);
                        break;
                    }
                    case "stumble": o += a.dir * (0.25f * bell); o.z -= 0.05f * bell; break;
                    case "extend": o += a.dir * (0.2f * bell); break;
                    case "lean": o += a.dir * (0.12f * bell); o.z -= 0.05f * bell; break;
                    case "place": case "pick": o += a.dir * (0.15f * bell); o.z -= 0.04f * bell; break;
                    case "interact": o += a.dir * (0.1f * Mathf.Abs(Mathf.Sin(Beats(a, 4, 90) * Mathf.PI * u))); break;
                    case "lunge": o += a.dir * (0.35f * bell); break;
                    case "shrug": o.z += 0.04f * bell; break;
                    case "liftarms": o.z += 0.08f * Mathf.Clamp01(Mathf.Min(u * 4f, (1f - u) * 4f)); break;
                    case "eat": o.z -= 0.03f * Mathf.Abs(Mathf.Sin(6f * Mathf.PI * u)); break;
                    case "beatchest": o.z -= 0.035f * Mathf.Abs(Mathf.Sin(9f * Mathf.PI * u)); o.x += 0.012f * Mathf.Sin(9f * Mathf.PI * u); break;   // 一下一下捶胸（约 1.5 下/秒）
                    case "grope": o += a.dir * (0.12f * bell); o.x += 0.14f * Mathf.Sin(3f * Mathf.PI * u); o.z -= 0.03f * bell; break;            // 闭眼左右摸三下
                    case "coverface": { float h = Mathf.Clamp01(Mathf.Min(u * 6f, (1f - u) * 6f)); o.z -= 0.06f * h; o.x += 0.01f * Mathf.Sin(t * 1.3f) * h; break; }   // 低头缩着、微微发抖
                    case "rummage":   // 翻找：身子探过去，左右来回扒拉，一下一下往下按（坐着、跪着、躺着都看得出）
                    {
                        var side = new Vector3(a.dir.z, 0f, -a.dir.x);
                        float reach = Mathf.Clamp01(Mathf.Min(u * 5f, (1f - u) * 5f));
                        o += a.dir * (0.2f * reach) + side * (0.17f * Mathf.Sin(Beats(a, 4, 150) * Mathf.PI * u) * reach);
                        o.z -= 0.05f * Mathf.Abs(Mathf.Sin(Beats(a, 7, 150) * Mathf.PI * u)) * reach;
                        break;
                    }
                    case "sigh":   // 叹气：先吸一口气肩膀抬起，再长长呼出、整个人塌下去，慢慢回来
                        if (u < 0.35f) o.z += 0.045f * Mathf.Sin(Mathf.PI * u / 0.35f);
                        else o.z -= 0.06f * Mathf.Sin(Mathf.PI * (u - 0.35f) / 0.65f);
                        break;
                    case "clutchbelly":   // 捂肚：弯下去护着肚子，身子微微发抖
                    { float h = Mathf.Clamp01(Mathf.Min(u * 5f, (1f - u) * 5f)); o.z -= 0.07f * h; o.x += 0.008f * Mathf.Sin(t * 1.7f) * h; break; }
                    case "handchest":     // 按胸：手放到胸口，略低头
                    { float h = Mathf.Clamp01(Mathf.Min(u * 6f, (1f - u) * 6f)); o.z -= 0.035f * h; break; }
                    case "hunch":         // 驼背：一直弯着；走路时一颠一颠
                    {
                        float h = Mathf.Clamp01(t / 20f); o.z -= 0.07f * h;
                        if (p.pather != null && p.pather.Moving) o.z -= 0.02f * Mathf.Abs(Mathf.Sin(t * 0.25f));
                        break;
                    }
                    case "kisshand": o += a.dir * (0.15f * bell); o.z -= 0.1f * bell; break;   // 弯腰凑过去吻手
                    case "fold":          // 叠：探身两次对折，再拍平
                        o += a.dir * (0.12f * Mathf.Clamp01(Mathf.Min(u * 6f, (1f - u) * 6f)));
                        o.z -= 0.05f * Mathf.Abs(Mathf.Sin(3f * Mathf.PI * u)); break;
                    case "sidehug":
                    {
                        if (a.target != null)
                        {
                            if (p.pather.Moving || a.target.pather.Moving || !a.target.Spawned) { a.start = now; continue; }
                            var d = Apart(p, a.target);
                            if (Ride.PropOf(p) != null && Ride.PropOf(p) == Ride.PropOf(a.target))
                            {
                                // 在船上：两人以中点为准并排站，左右位置从搂住那一刻起固定，船转也不换边
                                if (a.share > 0f) { a.side = Mathf.Abs(d.x) > 0.05f ? (d.x > 0f ? -1f : 1f) : p.thingIDNumber < a.target.thingIDNumber ? -1f : 1f; a.share = 0f; }
                                a.dir = d * 0.5f + new Vector3(0.3f * a.side, 0f, 0f);
                                float hs = Mathf.Clamp01(Mathf.Min(t / 24f, (a.dur - t) / 24f));
                                o += a.dir * (hs * hs * (3f - 2f * hs));
                                break;
                            }
                            float dist = d.magnitude;
                            a.dir = dist > 0.01f ? d / dist * (Mathf.Max(0f, dist - 0.55f) * a.share) : Vector3.zero;   // 两人之间留半格：肩并肩，不叠在一起
                        }
                        float h = Mathf.Clamp01(Mathf.Min(t / 24f, (a.dur - t) / 24f));
                        o += a.dir * (h * h * (3f - 2f * h));
                        break;
                    }
                    case "hug":           // 抱住：靠过去贴住（按两人此刻的位置算），抱着时轻轻晃
                    {
                        if (a.target != null)
                        {
                            if (p.pather.Moving || a.target.pather.Moving || !a.target.Spawned) { a.start = now; continue; }   // 还在走：等站定再抱
                            var d = Apart(p, a.target);
                            float dist = d.magnitude;
                            a.dir = dist > 0.01f ? d / dist * (Mathf.Max(0f, dist - 0.35f) * a.share) : Vector3.zero;
                            if (t < 2f) { var stg = Stage.Instance; if (stg != null && stg.TryGetState(a.target, out var ts)) FaceHug(p, st, a.target, ts); else FaceHug(p, st, a.target, null); }
                        }
                        float h = Mathf.Clamp01(Mathf.Min(t / 18f, (a.dur - t) / 18f));
                        float k = h * h * (3f - 2f * h);
                        o += a.dir * k; o.x += 0.015f * Mathf.Sin(t * 0.09f) * k;
                        break;
                    }
                    case "play": case "playslow": case "playfast": case "playair":
                    {
                        // 弹琴：身子微微前倾到琴键上，左右小幅移动（手在键盘上找音），一下一下轻轻往下按。慢=公主（慢且不匀），快=斯卡拉蒂
                        float hz = a.type == "playslow" ? 1.3f : a.type == "playfast" ? 4.2f : 2.6f;
                        float sec = t / 60f, h = Mathf.Clamp01(t / 15f);
                        float irregular = a.type == "playslow" ? (0.6f + 0.4f * Mathf.Sin(sec * 2.3f + 1f)) : 1f;
                        if (a.type != "playair") o += a.dir * (0.06f * h);
                        var side = new Vector3(a.dir.z, 0f, -a.dir.x);
                        o += side * (0.035f * Mathf.Sin(sec * 0.9f * Mathf.PI) * h);
                        o.z -= 0.022f * Mathf.Abs(Mathf.Sin(sec * hz * Mathf.PI)) * irregular * h;
                        if (a.type == "playair") o.z += 0.04f * h;
                        break;
                    }
                    case "hammer": case "drum":
                    {
                        // 锤：抬起（身子往后上）再猛地砸下去（往前下），每下 0.9 秒；敲鼓更快更轻
                        float per = a.type == "drum" ? 24f : 54f;
                        float ph = (t % per) / per;
                        float k = a.type == "drum" ? 0.5f : 1f;
                        if (ph < 0.6f) { float r = ph / 0.6f; o.z += 0.06f * k * r; o -= a.dir * (0.04f * k * r); }
                        else { float r = (ph - 0.6f) / 0.4f; float hit = 1f - r * r; o.z += 0.06f * k * (1f - r) - 0.03f * k * Mathf.Sin(Mathf.PI * r); o += a.dir * (0.08f * k * r) - a.dir * (0.04f * k * hit * 0f); }
                        break;
                    }
                    case "chop":
                    {
                        float ph = (t % 60f) / 60f;
                        if (ph < 0.55f) { float r = ph / 0.55f; o.z += 0.09f * r; o -= a.dir * (0.05f * r); }
                        else { float r = (ph - 0.55f) / 0.45f; o.z += 0.09f * (1f - r) - 0.05f * Mathf.Sin(Mathf.PI * r); o += a.dir * (0.12f * Mathf.Sin(Mathf.PI * r)); }
                        break;
                    }
                    case "scrape":   // 刮皮：探身，一下一下往自己这边刮（向前伸 → 拉回）
                    { float ph = (t % 45f) / 45f; float reach = Mathf.Clamp01(Mathf.Min(u * 6f, (1f - u) * 6f)); o += a.dir * ((0.08f + 0.1f * (1f - ph)) * reach); o.z -= 0.03f * reach; break; }
                    case "hoe":      // 锄草：弯腰，锄头往前抡下再往回拉
                    { float ph = (t % 66f) / 66f; float bend = Mathf.Clamp01(Mathf.Min(u * 6f, (1f - u) * 6f)); o.z -= 0.06f * bend; o += a.dir * (0.14f * Mathf.Sin(Mathf.PI * ph) * bend); if (ph < 0.3f) o.z += 0.05f * Mathf.Sin(Mathf.PI * ph / 0.3f) * bend; break; }
                    case "draw":     // 在墙上画：手伸到墙上，慢慢上下左右移动
                    {
                        var side = new Vector3(a.dir.z, 0f, -a.dir.x);
                        float reach = Mathf.Clamp01(Mathf.Min(u * 8f, (1f - u) * 8f));
                        float sec = t / 60f;
                        o += a.dir * (0.16f * reach) + side * (0.12f * Mathf.Sin(sec * 1.1f) * reach);
                        o.z += 0.06f * Mathf.Sin(sec * 1.7f + 0.8f) * reach;
                        break;
                    }
                    case "dip": o += a.dir * (0.16f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * u))); o.z -= 0.03f * bell; break;   // 蘸两下
                    case "strangle": // 掐：扑上去、掐住、发抖用力
                    { float h = Mathf.Clamp01(Mathf.Min(t / 8f, (a.dur - t) / 12f)); o += a.dir * (0.3f * h); o.x += 0.02f * Mathf.Sin(t * 2.1f) * h; o.z -= 0.02f * h; break; }
                    case "slap": { var side = new Vector3(a.dir.z, 0f, -a.dir.x); if (side.sqrMagnitude < 0.01f) side = Vector3.right; o += side * (0.09f * bell); break; }
                    case "fan": o.x += 0.025f * Mathf.Sin(t * 0.7f); o.z += 0.015f; break;   // 扇风：手在脸边来回扇
                    case "knock": o += a.dir * (0.07f * Mathf.Abs(Mathf.Sin(3f * Mathf.PI * u))); break;   // 敲三下门
                    case "write":    // 写字：低头伏在桌上，手一点点往旁边移、回行
                    { var side = new Vector3(a.dir.z, 0f, -a.dir.x); float h = Mathf.Clamp01(t / 20f); float sec = t / 60f; o += a.dir * (0.05f * h) + side * (0.03f * ((sec * 0.5f) % 1f) * h); o.z -= 0.035f * h + 0.006f * Mathf.Sin(sec * 9f) * h; break; }
                    case "read":     // 读：低头看着手里的东西，偶尔点一下
                    { float h = Mathf.Clamp01(t / 20f); o += a.dir * (0.03f * h); o.z -= 0.03f * h + 0.01f * Mathf.Abs(Mathf.Sin(t / 60f * 0.8f)) * h; break; }
                    case "salute": o.z += 0.06f * Mathf.Clamp01(Mathf.Min(u * 5f, (1f - u) * 5f)); break;   // 持枪礼：挺直，枪举起
                    case "untie":    // 解布条：双手举到头上，解开，放下
                    { float h = Mathf.Clamp01(Mathf.Min(u * 4f, (1f - u) * 4f)); o.z += 0.07f * h; o.x += 0.012f * Mathf.Sin(t * 0.8f) * h; break; }
                    case "leanhold": o += Quaternion.AngleAxis(Ride.PropOf(p)?.Heading ?? 0f, Vector3.up) * a.dir * (0.14f * Mathf.Clamp01(t / 25f)); o.z -= 0.03f * Mathf.Clamp01(t / 25f); break;   // 倚靠：身子靠过去一直靠着
                    case "dig": o += a.dir * (0.12f * Mathf.Abs(Mathf.Sin(Beats(a, 5, 120) * Mathf.PI * u))); o.z -= 0.08f * Mathf.Clamp01(Mathf.Min(u * 5f, (1f - u) * 5f)); break;   // 蹲下一下一下往地里戳
                }
            }
            return o;
        }

        // ---------------- 每 tick ----------------

        public static void Tick(Stage stage, Dictionary<Pawn, ActorState> actors)
        {
            int now = Find.TickManager.TicksGame;
            foreach (var kv in actors)
            {
                var p = kv.Key;
                var st = kv.Value;
                if (p == null || !p.Spawned || p.Dead) continue;

                // 走路途中收到的姿势：走到了再换
                if (st.pendingPose != null && (p.pather == null || !p.pather.Moving))
                {
                    var pc = st.pendingPose; st.pendingPose = null;
                    PerformanceCommands.ApplyPose(p, st, pc);
                }
                // 姿势：每 tick 确保躺着的人保持躺姿；“倒地”动作期间临时躺下
                bool knocked = st.anims.Any(a => a.type == "knockdown");
                if (p.CurJobDef == DirectorDefOf.MemorialDirector_Hold)
                {
                    if (knocked) p.jobs.posture = PawnPosture.LayingOnGroundNormal;
                    else if (st.posture != PawnPosture.Standing || p.jobs.posture != PawnPosture.Standing) p.jobs.posture = st.posture;
                }
                // 环顾：每秒换一个方向（由角色编号决定，每次一样）
                var look = st.anims.FirstOrDefault(a => a.type == "lookaround");
                if (look != null && (now - look.start) % 60 == 0)
                {
                    st.lookRot = new Rot4((p.thingIDNumber + (now - look.start) / 60 * 3) % 4);
                    st.lookUntil = look.dur > 0 ? look.start + look.dur : int.MaxValue;
                }

                // 按时到达：每 10 tick 根据剩下的路和剩下的时间重新算速度
                if (st.arriveTick > 0 && now % 10 == 0)
                {
                    if (!p.pather.Moving) { st.arriveTick = 0; st.arriveBase = 0f; st.ticksPerCell = st.fixedTicksPerCell; }
                    else
                    {
                        // 2026-12-20 SH54：原来每 10 tick 按剩下的路重算，路一变长（绕土堤）或快到点就猛加速、像瞬移。
                        // 现在：第一次拿到真实路径时定一个匀速；之后只在 ±15% 内慢慢微调，到点没到也不冲刺（宁可晚一点）。
                        float left = PathUnitsLeft(p);
                        int remain = st.arriveTick - now;
                        if (left > 0.01f && remain > 0)
                        {
                            float want = Mathf.Clamp(remain / left, 3f, 600f);
                            if (st.arriveBase <= 0f) { st.ticksPerCell = want; if (p.pather.curPath != null && p.pather.curPath.Found) st.arriveBase = want; }
                            else
                            {
                                want = Mathf.Clamp(want, st.arriveBase * 0.85f, st.arriveBase * 1.15f);
                                st.ticksPerCell = Mathf.Lerp(st.ticksPerCell, want, 0.1f);
                            }
                        }
                    }
                }

                // 让路：靠近的人经过时，向远离他的方向让开一下
                if (st.yieldTo != null && now % 6 == 0)
                {
                    var who = st.yieldTo;
                    if (who.Spawned && who.Map == p.Map && now >= st.yieldCooldown
                        && (who.DrawPos - p.DrawPos).MagnitudeHorizontalSquared() < st.yieldDist * st.yieldDist && who.pather.Moving)
                    {
                        var away = p.DrawPos - who.DrawPos;
                        away.y = 0f;
                        var moveDir = (who.pather.nextCell.ToVector3Shifted() - who.DrawPos); moveDir.y = 0f;
                        // 往行进方向的侧面让：取垂直于行进方向、朝向自己这一侧的单位向量
                        var side = new Vector3(-moveDir.z, 0f, moveDir.x).normalized;
                        if (Vector3.Dot(side, away) < 0f) side = -side;
                        if (side == Vector3.zero) side = away.normalized;
                        st.anims.RemoveAll(a => a.type == "shove");
                        st.anims.Add(new Anim { type = "shove", start = now, dur = 36, dir = side });
                        st.yieldCooldown = now + 90;
                        st.yieldLookUntil = now + 30; // 扭头看她 0.5 秒
                    }
                }

                // 闲逛
                if (st.wanderRect.HasValue)
                {
                    if (st.wanderUntil > 0 && now >= st.wanderUntil) { st.wanderRect = null; continue; }
                    bool idle = !p.pather.Moving && (p.CurJobDef == DirectorDefOf.MemorialDirector_Hold || p.CurJob == null);
                    if (!idle) continue;
                    if (st.wanderNext < 0) { st.wanderNext = now + st.wanderRng.Next(60, 300); continue; }
                    if (now < st.wanderNext) continue;
                    st.wanderNext = -1;
                    var rect = st.wanderRect.Value;
                    for (int tries = 0; tries < 12; tries++)
                    {
                        var c = new IntVec3(st.wanderRng.Next(rect.minX, rect.maxX + 1), 0, st.wanderRng.Next(rect.minZ, rect.maxZ + 1));
                        if (!c.InBounds(p.Map) || !c.Standable(p.Map) || c == p.Position) continue;
                        if ((c - p.Position).LengthHorizontalSquared > 49) continue;
                        if (c.GetFirstPawn(p.Map) != null) continue;
                        if (!p.CanReach(c, PathEndMode.OnCell, Danger.Deadly)) continue;
                        var job = JobMaker.MakeJob(JobDefOf.Goto, c);
                        job.locomotionUrgency = st.wanderUrgency;
                        stage.GiveDirectedJob(p, job);
                        break;
                    }
                }
            }
        }

        static float PathUnitsLeft(Pawn p)
        {
            var path = p.pather.curPath;
            if (path == null || !path.Found) return (p.pather.Destination.Cell - p.Position).LengthHorizontal;
            float sum = 0f;
            var prev = p.Position;
            int n = path.NodesLeftCount;
            for (int i = 0; i < n; i++)
            {
                var c = path.Peek(i);
                if (c == prev) continue;
                sum += (c.x != prev.x && c.z != prev.z) ? 1.41421f : 1f;
                prev = c;
            }
            return sum;
        }

        // ---------------- Harmony ----------------

        static readonly AccessTools.FieldRef<Pawn_DrawTracker, Pawn> drawPawn = AccessTools.FieldRefAccess<Pawn_DrawTracker, Pawn>("pawn");

        public static void DrawPos_Postfix(Pawn_DrawTracker __instance, ref Vector3 __result)
        {
            var stage = Stage.Instance;
            if (stage == null || !stage.AnyPerformance) return;
            var p = drawPawn(__instance);
            if (p == null || !stage.TryGetState(p, out var st)) return;
            var o = Offset(p, st) * Ride.ScaleOf(p);
            __result.x += o.x;
            __result.z += o.z;
        }

        static readonly AccessTools.FieldRef<PawnRenderer, Pawn> rendererPawn = AccessTools.FieldRefAccess<PawnRenderer, Pawn>("pawn");

        /// <summary>躺着的朝向：导演在 姿势 里写了 面向 就照写的（原版按角色编号随机定）。</summary>
        public static void LayingFacing_Postfix(PawnRenderer __instance, ref Rot4 __result)
        {
            var stage = Stage.Instance;
            if (stage == null) return;
            var p = rendererPawn(__instance);
            if (p == null || !stage.TryGetState(p, out var st) || st.posture == PawnPosture.Standing) return;
            if (st.inPropBed && st.layHead.IsValid && st.layFace.IsValid && st.layFace.IsHorizontal)
            {
                // 整个人会按床头方向转过去，贴图朝向要反着转回来，脸才朝画面上写的那一边
                var f = new Rot4((st.layFace.AsInt - st.layHead.AsInt + 4) % 4);
                __result = f.IsHorizontal ? f : Rot4.South;
                return;
            }
            if (st.layHead.IsValid) { __result = st.pose == "prone" ? Rot4.North : Rot4.South; return; }   // 头向：仰面露出脸，趴着露后脑勺；身子往哪边由 BodyAngle 转
            if (!st.layFace.IsValid) return;
            __result = st.layFace;
        }

        /// <summary>动物躺下：原版只有倒地/死了才把动物侧倒，睡觉的动物画得和站着一样。导演让它躺（姿势 躺 面向 东/西）就侧倒画。</summary>
        public static void BodyAngle_Postfix(PawnRenderer __instance, ref float __result)
        {
            var stage = Stage.Instance;
            if (stage == null) return;
            var p = rendererPawn(__instance);
            if (p == null || p.Dead || p.Downed || !stage.TryGetState(p, out var st)) return;
            if (p.RaceProps.Humanlike)
            {
                // 人躺在地上：原版身子的角度 = LayingFacing 的角度，“面向 东”画出来是侧脸朝下趴着，南/北是头朝下倒着（E04 SH69 的毛病）。
                // 写 头向=东/西/北/南：脸朝上仰卧，头在那一边，脚在另一边。床上的人由床决定，不改。
                if (st.layHead.IsValid && st.posture != PawnPosture.Standing && !st.posture.InBed()) __result = st.layHead.AsAngle;
                return;
            }
            if (st.posture == PawnPosture.Standing || !st.layFace.IsValid) return;
            __result = st.layFace == Rot4.West ? 270f : st.layFace == Rot4.East ? 90f : 180f;
        }

        /// <summary>躺在床上时原版把身子钉在床位上、不看 DrawPos，于是小动作只动名字不动人。这里把表演偏移补到身子上。</summary>
        public static void GetBodyPos_Postfix(PawnRenderer __instance, PawnPosture posture, ref Vector3 __result)
        {
            if (posture != PawnPosture.LayingInBed) return;
            var stage = Stage.Instance;
            if (stage == null || !stage.AnyPerformance) return;
            var p = rendererPawn(__instance);
            if (p == null || !stage.TryGetState(p, out var st)) return;
            var o = Offset(p, st);
            __result.x += o.x;
            __result.z += o.z;
        }

        /// <summary>导演指定了速度（或按时到达）的人，每格用时由导演决定，不受地形和步态影响。</summary>
        public static void Cost_Postfix(Pawn pawn, IntVec3 c, ref float __result)
        {
            var stage = Stage.Instance;
            if (stage == null || pawn == null || !stage.TryGetState(pawn, out var st) || st.ticksPerCell <= 0f) return;
            bool diag = c.x != pawn.Position.x && c.z != pawn.Position.z;
            __result = Mathf.Max(1f, st.ticksPerCell * (diag ? 1.41421f : 1f));
        }
    }
}
