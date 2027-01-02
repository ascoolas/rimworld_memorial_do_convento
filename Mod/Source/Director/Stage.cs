using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>每个演员的状态：导演给的当前工作、要面向的目标。</summary>
    public class ActorState
    {
        public Job directedJob;
        public Cue pendingPose;                       // 走路途中收到的 <姿势>：走到了再换
        public LocalTargetInfo faceTarget = LocalTargetInfo.Invalid;
        public Rot4 faceDir = Rot4.Invalid;

        // 表演（见 Performance.cs）
        public string pose = "stand";
        public PawnPosture posture = PawnPosture.Standing;
        public Vector3 poseOffset;
        public Rot4 layHead = Rot4.Invalid;            // 躺在地上时头朝哪边（仰面，看得见脸）；写了它就不看 layFace
        public bool inPropBed;                         // 躺在片场床上（不是原版 Building_Bed）：头枕枕头，脸朝上
        public Rot4 layFace = Rot4.Invalid;            // 躺着时朝哪边（原版按角色编号随便定，导演写了 面向 就按导演的）
        public bool sway;
        public bool hideLabel;
        public bool showWeapon;                       // 持械：手里的武器画出来（不用征召）
        public Rot4 lookRot = Rot4.Invalid; public int lookUntil;   // 环顾等动作临时改朝向                        // 登场 名牌="隐藏"：这条戏里不显示名字
        public List<Anim> anims = new List<Anim>();
        public float ticksPerCell, fixedTicksPerCell; // >0：导演指定的每格用时
        public float arriveBase;                      // 按时到达：路算出来那一刻定下的每格用时（之后只许小幅微调，不许突然加速）
        public int arriveTick;                        // >0：要在这个 tick 走到
        public Pawn yieldTo; public float yieldDist = 1.6f; public int yieldCooldown; public int yieldLookUntil;
        public CellRect? wanderRect; public int wanderUntil, wanderNext = -1;
        public System.Random wanderRng; public LocomotionUrgency wanderUrgency = LocomotionUrgency.Amble;

        public bool HasPerformance => sway || anims.Count > 0 || poseOffset != Vector3.zero;

        public void ClearFacing()
        {
            faceTarget = LocalTargetInfo.Invalid;
            faceDir = Rot4.Invalid;
        }
    }

    /// <summary>
    /// “舞台”：跟着存档一起存在的游戏组件。负责让演员待命、冻结需求、
    /// 运行剧本、控制镜头、显示坐标、响应快捷键。
    /// </summary>
    public class Stage : GameComponent
    {
        public static Stage Instance => Current.Game?.GetComponent<Stage>();
        static DirectorSettings S => DirectorMod.Settings;

        readonly Dictionary<Pawn, ActorState> actors = new Dictionary<Pawn, ActorState>();
        public ScriptRunner runner;
        public readonly CameraDirector camera = new CameraDirector();

        public Stage(Game game) { NewGame.Forget(); }   // 每读一次档都是新的一局：上一局的人和物件全忘掉

        // ---------- 地图上的人用的是哪张演员卡（随存档保存） ----------

        Dictionary<string, string> cardByPawn = new Dictionary<string, string>();

        public string CardOf(Pawn p) => p != null && cardByPawn.TryGetValue(p.ThingID, out var id) ? id : null;
        public void SetCard(Pawn p, string cardId) { if (p != null) cardByPawn[p.ThingID] = cardId; }
        public void Forget(Pawn p) { if (p != null) cardByPawn.Remove(p.ThingID); }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref cardByPawn, "actorCards", LookMode.Value, LookMode.Value);
            if (cardByPawn == null) cardByPawn = new Dictionary<string, string>();
            Scribe_Collections.Look(ref groupByPawn, "actorGroups", LookMode.Value, LookMode.Value);
            if (groupByPawn == null) groupByPawn = new Dictionary<string, string>();
            Scribe_Collections.Look(ref tethers, "tethers", LookMode.Value, LookMode.Value);
            if (tethers == null) tethers = new Dictionary<string, string>();
        }

        public bool Running => runner != null;

        /// <summary>正在拍或正在录（包括录制前后余量）。</summary>
        public bool Busy => runner != null || Recorder.Active;

        public bool TryGetState(Pawn p, out ActorState st) => actors.TryGetValue(p, out st);

        /// <summary>有没有人在做姿势/小动作（没有就跳过绘制补丁，省性能）。</summary>
        public bool AnyPerformance;

        // ---------- 拴住的动物（布景里放的鸡猪驴马，随存档保存：ThingID → "x,z"） ----------

        Dictionary<string, string> tethers = new Dictionary<string, string>();
        public void Tether(Pawn p, bool sleep = false)
        {
            if (p == null) return;
            tethers[p.ThingID] = $"{p.Position.x},{p.Position.z}" + (sleep ? ",睡" : "");
            HoldTethered(p, p.Position, sleep, true);
        }
        public void Untether(Pawn p)
        {
            if (p == null || !tethers.Remove(p.ThingID)) return;
            p.jobs?.EndCurrentJob(JobCondition.InterruptForced);
        }

        static void HoldTethered(Pawn p, IntVec3 cell, bool sleep, bool force = false)
        {
            if (p.jobs == null) return;
            var want = sleep ? JobDefOf.LayDown : JobDefOf.Wait_MaintainPosture;
            if (!force && p.CurJobDef == want && p.Position == cell) return;
            p.pather?.StopDead();
            if (p.Position != cell && cell.InBounds(p.Map) && cell.Standable(p.Map)) { p.Position = cell; p.Drawer?.tweener?.ResetTweenedPosToRoot(); }
            Job job;
            if (sleep) { job = JobMaker.MakeJob(JobDefOf.LayDown, cell); job.forceSleep = true; }
            else job = JobMaker.MakeJob(JobDefOf.Wait_MaintainPosture);
            job.expiryInterval = 999999;
            p.jobs.StartJob(job, JobCondition.InterruptForced);
        }

        void TickTethers()
        {
            if (tethers.Count == 0 || Find.TickManager.TicksGame % 30 != 0) return;
            var map = Find.CurrentMap;
            if (map == null) return;
            foreach (var p in map.mapPawns.AllPawnsSpawned)
            {
                if (p.Dead || Ride.IsRiding(p) || !tethers.TryGetValue(p.ThingID, out var at)) continue;   // 被剧本牵去绕圈的不拉回
                var xz = at.Split(',');
                if (xz.Length >= 2 && int.TryParse(xz[0], out var x) && int.TryParse(xz[1], out var z)) HoldTethered(p, new IntVec3(x, 0, z), xz.Length > 2 && xz[2] == "睡");
            }
        }

        // ---------- 群演分组（随存档保存） ----------

        Dictionary<string, string> groupByPawn = new Dictionary<string, string>();
        public string GroupOf(Pawn p) => p != null && groupByPawn.TryGetValue(p.ThingID, out var g) ? g : null;
        public void SetGroup(Pawn p, string g) { if (p != null) groupByPawn[p.ThingID] = g; }
        public void ForgetGroup(Pawn p) { if (p != null) groupByPawn.Remove(p.ThingID); }

        public ActorState GetState(Pawn p)
        {
            if (!actors.TryGetValue(p, out var st))
            {
                st = new ActorState();
                actors[p] = st;
            }
            return st;
        }

        // ---------- 演员待命 ----------

        /// <summary>这个角色现在是否受导演控制（待命）。</summary>
        public static bool IsActor(Pawn p)
        {
            if (S == null || !S.holdActors || p == null) return false;
            if (!p.Spawned || p.Dead || p.Downed || p.InMentalState || p.Drafted) return false;
            if (p.Faction == null || !p.Faction.IsPlayer) return false;
            if (!p.RaceProps.Humanlike && (Instance == null || Instance.GroupOf(p) == null)) return false;   // 动物：只管群演组里的（战马、拉车的马）
            if (Extras.IsExtra(p)) return false;   // 开拍后没被剧本点名的人：不待命，自己溜达
            return true;
        }

        public static bool TryStartHold(Pawn p)
        {
            if (!IsActor(p)) return false;
            StartHold(p);
            return true;
        }

        public static void StartHold(Pawn p)
        {
            var job = JobMaker.MakeJob(DirectorDefOf.MemorialDirector_Hold);
            job.playerForced = true;
            p.jobs.ClearQueuedJobs();
            p.jobs.StartJob(job, JobCondition.InterruptForced, cancelBusyStances: true);
        }

        /// <summary>让演员执行导演给的工作（走位等）。</summary>
        public void GiveDirectedJob(Pawn p, Job job)
        {
            job.playerForced = true;
            GetState(p).directedJob = job;
            p.jobs.ClearQueuedJobs();
            p.jobs.StartJob(job, JobCondition.InterruptForced, cancelBusyStances: true);
        }

        void KeepActorsInLine()
        {
            foreach (var map in Find.Maps)
            {
                var pawns = map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    var p = pawns[i];
                    if (Extras.IsExtra(p))
                    {
                        if (p.CurJobDef == DirectorDefOf.MemorialDirector_Hold && !p.Downed && !p.InMentalState) Extras.Start(p);
                        continue;
                    }
                    if (!IsActor(p)) continue;
                    var cur = p.CurJob;
                    if (cur != null)
                    {
                        if (cur.def == DirectorDefOf.MemorialDirector_Hold) continue;
                        if (actors.TryGetValue(p, out var st) && st.directedJob == cur) continue;
                        // 玩家手动右键下的命令：布景时有用，不打断
                        if (cur.playerForced && !Running) continue;
                    }
                    StartHold(p);
                }
            }
        }

        void FreezeNeeds()
        {
            foreach (var map in Find.Maps)
            {
                var pawns = map.mapPawns.FreeColonistsSpawned;
                for (int i = 0; i < pawns.Count; i++)
                {
                    var needs = pawns[i].needs?.AllNeeds;
                    if (needs == null) continue;
                    foreach (var n in needs)
                    {
                        if (n is Need_Mood) continue;
                        try { n.CurLevelPercentage = 1f; } catch { }
                    }
                }
            }
        }

        // ---------- 剧本 ----------

        public bool StartScript(Script script, Map map, out List<string> errors)
        {
            if (Recorder.Active)
            {
                errors = new List<string> { "上一条还在录制或正在停止录制，请等一两秒再开拍。" };
                return false;
            }
            errors = script.Validate(map);
            if (errors.Count > 0) return false;

            StopScript(false);
            Crowd.CleanupShotGroups(map, script);
            // 上一镜手里拿着的东西（硬币、纸、面包……）开拍时一律收掉：每镜手里有什么由本镜剧本自己写。
            // 不收的话，人一走路原版就把手里的东西丢在地上（SH97 硬币掉地）。
            foreach (var hp in map.mapPawns.AllPawnsSpawned.Where(x => x.RaceProps.Humanlike && x.carryTracker?.CarriedThing != null).ToList())
            {
                if (hp.carryTracker.CarriedThing is Pawn) hp.carryTracker.TryDropCarriedThing(hp.Position, ThingPlaceMode.Near, out _);
                else hp.carryTracker.DestroyCarriedThing();
            }
            actors.Clear();
            Lighting.Clear();
            Effects.Clear();
            Drag.Clear();
            Ride.Clear(); Rope.Clear(); Pole.Clear(); Chain.Clear(); Clasp.Clear(); PropFire.Clear(); SkirtCover.Clear(); Panic.Clear(); Gust.Clear(); Sky.Clear(); WayClear.Clear(); ActorFactory.dressed.Clear(); Patches.keepClean.Clear();
            E02.Clear(); Stake.Clear(); Performance.ClearBubbles(); Xray.Clear(); Tail.Clear(); Rename.Clear(); Sprinkle.Clear(); WeatherFade.Clear(); Birds.Clear(); Burning.Clear(); Wind.Clear(); MemorialDirector.Will.Clear(); HandOff.Clear(); Blasts.Clear(); KneelWave.Clear(); CarryChain.Clear(); Planks.Clear();
            Held.Clear(); Glint.Clear(); CarryPawn.Clear(map); Faint.Clear(map); Eyes.Clear(); Breath.Clear(script);
            TempProps.Clear(map);
            SetDressing.FixUpright(map);
            // 上一镜留下的血迹槽（御床床单上的血）每镜开头清掉，要的镜头自己再设
            foreach (var mp in map.listerThings.AllThings.OfType<Building_MDProp>().ToList()) mp.ClearSlot("血");
            // 上一镜/拍摄间隙里有人精神崩溃（红名、乱跑）：开拍前一律恢复正常
            foreach (var mp in map.mapPawns.AllPawnsSpawned.ToList())
                if (mp.InMentalState) { mp.MentalState.RecoverFromState(); mp.jobs?.StopAll(); }
            runner = new ScriptRunner(script, map, this, Recorder.WillRecord(script));
            Extras.Begin(script);
            if (S.hideOverlays) Find.Selector.ClearSelection(); // 选择框和选中信息栏都不出现在画面里
            if (S.autoScreenshotMode) SetScreenshotMode(true);
            Find.TickManager.CurTimeSpeed = TimeSpeed.Normal;
            runner.Process(); // 0 秒的指令立即执行，第一帧镜头就到位
            // 自动录制：先暂停在第一帧，等 OBS 开录；开录后游戏先空跑热身（剧本不走、演员在开场位置不动），画面和声音稳了再走剧本
            if (runner != null && Recorder.Begin(script)) Find.TickManager.Pause();
            return true;
        }

        public void StopScript(bool byUser)
        {
            if (Recorder.Active)
            {
                Recorder.Abort();
                if (runner == null) { camera.Reset(); return; }
            }
            if (byUser) { Extras.End(); TempProps.Clear(Find.CurrentMap); }
            if (runner == null) return;
            var name = runner.script.name;
            runner = null;
            camera.Reset();
            if (byUser) Messages.Message("[导演] 已停止：" + name, MessageTypeDefOf.NeutralEvent, false);
        }

        public void FinishScript()
        {
            var name = runner?.script.name;
            runner = null;
            Log.Message("[导演] 剧本播放完毕：" + name);
            // 布景剧本跑完：地图自带的远古遗物（围墙、机兽残骸……）清场清不掉的，这里整张图再扫一遍全部拿走
            if (name != null && name.StartsWith("布景")) FilmSet.RemoveAncient(Find.CurrentMap);
            if (Recorder.state == Recorder.State.Rolling)
            {
                Recorder.ScriptFinished(); // 继续录后余量，镜头照常跟随，余量录完再暂停
                return;
            }
            EndAfterPostRoll();
        }

        public void EndAfterPostRoll()
        {
            camera.StopFollow();
            if (S.pauseAtEnd) Find.TickManager.Pause();
        }

        public static void SetScreenshotMode(bool on)
        {
            var h = Find.UIRoot?.screenshotMode;
            if (h != null) Traverse.Create(h).Field("active").SetValue(on);
        }

        // ---------- 游戏回调 ----------

        public override void GameComponentTick()
        {
            Lighting.Tick();
            Breath.Tick();
            Effects.Tick();
            Drag.Tick();
            Ride.Tick();
            Stake.Tick();
            E02.Tick(Find.CurrentMap); Performance.TickBubbles(); Extras.Tick(Find.CurrentMap); Tail.Tick(this); Sprinkle.Tick(this); WeatherFade.Tick(); Blasts.Tick(); KneelWave.Tick(this); Panic.Tick(this); PropFire.Tick(); CarryChain.Tick(this); Planks.Tick(this);
            TorchLights.Tick(Find.CurrentMap); Faint.Tick(Find.CurrentMap);
            Held.Tick();
            TickTethers();
            if (Find.TickManager.TicksGame % 120 == 7) FilmSet.PurgeAll();
            if (S.holdActors) KeepActorsInLine();
            if (S.freezeNeeds && Find.TickManager.TicksGame % 60 == 0) FreezeNeeds();
            if (actors.Count > 0)
            {
                Performance.Tick(this, actors);
                bool any = false;
                foreach (var st in actors.Values) if (st.HasPerformance) { any = true; break; }
                AnyPerformance = any || Rope.Active || Pole.Active || Chain.Active;
            }
            else AnyPerformance = false;
            if (runner != null && !Recorder.HoldingScript)
            {
                runner.elapsed++;
                runner.Process();
            }
        }

        bool cursorHidden;

        public override void GameComponentUpdate()
        {
            CameraDirector.UnlockZoomRange();
            Recorder.Update(this);
            ShootGuard.Update(this);
            FrameRate.Update(runner);
            if (Busy && S.lockCamera)
                Traverse.Create(Find.CameraDriver).Field("velocity").SetValue(Vector3.zero);
            camera.Update();
            Ride.Draw(); Sky.Draw(); Gust.Draw(); Rope.Draw(); Pole.Draw(); Chain.Draw(); SkirtCover.Draw(); Clasp.Tick();
            E02.Draw();
            Xray.Draw();
            Eyes.Draw();
            MemorialDirector.Will.Draw();

            bool hide = Busy && S.hideCursor;
            if (hide) Cursor.visible = false;
            else if (cursorHidden) Cursor.visible = true;
            cursorHidden = hide;
        }

        public override void GameComponentOnGUI()
        {
            HandleHotkeys();
            DrawMouseCell();
        }

        void HandleHotkeys()
        {
            if (DirectorDefOf.MemorialDirector_Stop != null && DirectorDefOf.MemorialDirector_Stop.KeyDownEvent)
            {
                Event.current.Use();
                StopScript(true);
            }
            else if (DirectorDefOf.MemorialDirector_Start != null && DirectorDefOf.MemorialDirector_Start.KeyDownEvent)
            {
                Event.current.Use();
                MainTabWindow_Director.StartLastScript();
            }
        }

        void DrawMouseCell()
        {
            if (!S.showMouseCell || Busy) return;
            var map = Find.CurrentMap;
            if (map == null || WorldRendererUtility.WorldRendered) return;
            if (Find.UIRoot?.screenshotMode != null && Find.UIRoot.screenshotMode.Active) return;
            if (Event.current.type == EventType.Repaint) Anchors.DrawLabels(map);
            var c = UI.MouseCell();
            if (!c.InBounds(map)) return;
            var text = c.x + "," + c.z;
            var mouse = Event.current.mousePosition;
            Text.Font = GameFont.Small;
            var size = Text.CalcSize(text);
            var rect = new Rect(mouse.x + 18f, mouse.y + 18f, size.x + 8f, size.y + 2f);
            Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.6f));
            Widgets.Label(rect.ContractedBy(4f, 1f), text);
        }
    }
}
