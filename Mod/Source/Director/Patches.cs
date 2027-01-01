using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>
    /// 用 Harmony 关掉游戏里会“自己发生”的东西。每个补丁单独安装，
    /// 某一个失败（比如游戏更新改了函数名）也不影响其它补丁。
    /// </summary>
    public static class Patches
    {
        static DirectorSettings S => DirectorMod.Settings;

        public static void Apply(Harmony h)
        {
            AirPawns.Patch(h); Sky.Patch(h);
            Prefix(h, typeof(Storyteller), "StorytellerTick", nameof(Storyteller_Prefix));
            Prefix(h, typeof(IncidentWorker), "TryExecute", nameof(Incident_Prefix));
            Prefix(h, typeof(WeatherDecider), "WeatherDeciderTick", nameof(Weather_Prefix));
            Prefix(h, typeof(MentalBreaker), "MentalBreakerTickInterval", nameof(Mental_Prefix));
            Prefix(h, typeof(InspirationHandler), "InspirationHandlerTickInterval", nameof(Mental_Prefix));
            Prefix(h, typeof(MentalStateHandler), "TryStartMentalState", nameof(TryStartMentalState_Prefix));
            Prefix(h, typeof(Pawn_InteractionsTracker), "InteractionsTrackerTickInterval", nameof(Interactions_Prefix));
            Prefix(h, typeof(Pawn_JobTracker), "TryFindAndStartJob", nameof(TryFindAndStartJob_Prefix));
            // 片场：围观处决（目睹死亡、看到尸体）的人冒绿色加心情气泡，不冒红色负面气泡（这出戏里群众是高兴的）
            Prefix(h, typeof(MoteMaker), "MakeMoodThoughtBubble", nameof(MoodBubble_Prefix));
            Prefix(h, typeof(Pawn_JobTracker), "CheckForJobOverride", nameof(CheckForJobOverride_Prefix));
            // 躺姿：朝向听导演的；床上的小动作要动到身子
            try
            {
                h.Patch(AccessTools.Method(typeof(PawnRenderer), "LayingFacing"),
                    postfix: new HarmonyMethod(typeof(Performance), nameof(Performance.LayingFacing_Postfix)));
                h.Patch(AccessTools.Method(typeof(PawnRenderer), "GetBodyPos"),
                    postfix: new HarmonyMethod(typeof(Performance), nameof(Performance.GetBodyPos_Postfix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装躺姿补丁失败：" + e); }
            // 气泡不闪：挂着的气泡别人不能销毁；这人头上挂着气泡时，原版的各种气泡一律不弹
            try
            {
                h.Patch(AccessTools.Method(typeof(Thing), nameof(Thing.Destroy)),
                    prefix: new HarmonyMethod(typeof(Performance), nameof(Performance.MoteDestroy_Prefix)));
                foreach (var m in new[] { "MakeThoughtBubble", "MakeInteractionBubble", "MakeSpeechBubble", "MakeMoodThoughtBubble" })
                {
                    var mi = AccessTools.Method(typeof(MoteMaker), m);
                    if (mi == null) { Log.Warning("[导演] 找不到 MoteMaker." + m); continue; }
                    h.Patch(mi, prefix: new HarmonyMethod(typeof(Patches), nameof(VanillaBubble_Prefix)) { priority = Priority.First });
                }
            }
            catch (Exception e) { Log.Error("[导演] 安装气泡补丁失败：" + e); }
            Prefix(h, typeof(NamePlayerFactionAndSettlementUtility), "CanNameAnythingNow", nameof(CanName_Prefix));
            Prefix(h, typeof(CameraDriver), "CameraDriverOnGUI", nameof(CameraInput_Prefix));
            Postfix(h, typeof(CameraDriver), "CalculateCurInputDollyVect", nameof(CameraDolly_Postfix));
            Prefix(h, typeof(PawnUIOverlay), "DrawPawnGUIOverlay", nameof(PawnLabel_Prefix));
            // 片场里布景物品不画“禁用”红叉（物品仍然保持禁用，免得群演、牲口去搬、去吃布景里的道具）
            Postfix(h, typeof(CompForbiddable), "UpdateOverlayHandle", nameof(ForbiddenOverlay_Postfix));
            Postfix(h, typeof(PawnRenderNode_AnimalPart), "GraphicFor", nameof(AnimalGraphic_Postfix));
            // 名字以数字结尾的自制物件：读档时编号别把名字里的数字也算进去（壁毯红字）
            try { h.Patch(AccessTools.Method(typeof(Thing), "IDNumberFromThingID"), prefix: new HarmonyMethod(typeof(ThingIds), nameof(ThingIds.IDNumber_Prefix))); }
            catch (Exception e) { Log.Warning("[导演] 物件编号补丁没装上：" + e.Message); }
            Postfix(h, typeof(PawnRenderNode_Head), "GraphicFor", nameof(HeadGraphic_Postfix));
            // 毛色统一：整组马同一种原版毛色
            try { h.Patch(AccessTools.Method(typeof(PawnGraphicUtils), "TryGetAlternate"), prefix: new HarmonyMethod(typeof(AnimalSkins), nameof(AnimalSkins.TryGetAlternate_Prefix))); }
            catch (Exception e) { Log.Warning("[导演] 毛色补丁没装上：" + e.Message); }
            // 风：导演定风速，草木跟着摆
            try
            {
                h.Patch(AccessTools.Method(typeof(WindManager), "BaseWindSpeedAt"), postfix: new HarmonyMethod(typeof(Wind), nameof(Wind.BaseWindSpeedAt_Postfix)));
                h.Patch(AccessTools.Method(typeof(WindManager), "WindManagerTick"), postfix: new HarmonyMethod(typeof(Wind), nameof(Wind.WindManagerTick_Postfix)));
            }
            catch (Exception e) { Log.Warning("[导演] 风的补丁没装上：" + e.Message); }
            // 着火不死：导演点的火不伤身、不蔓延
            try
            {
                h.Patch(AccessTools.Method(typeof(Fire), "DoFireDamage"), prefix: new HarmonyMethod(typeof(Burning), nameof(Burning.DoFireDamage_Prefix)));
                h.Patch(AccessTools.Method(typeof(Fire), "TrySpread"), prefix: new HarmonyMethod(typeof(Burning), nameof(Burning.TrySpread_Prefix)));
                h.Patch(AccessTools.Method(typeof(Fire), "TryBurnFloor"), prefix: new HarmonyMethod(typeof(Burning), nameof(Burning.TryBurnFloor_Prefix)));
                h.Patch(AccessTools.Method(typeof(Fire), "DoComplexCalcs"), prefix: new HarmonyMethod(typeof(PropFire), nameof(PropFire.DoComplexCalcs_Prefix)));
                h.Patch(AccessTools.PropertyGetter(typeof(AttachableThing), "DrawPos"), postfix: new HarmonyMethod(typeof(PropFire), nameof(PropFire.DrawPos_Postfix)));
            }
            catch (Exception e) { Log.Warning("[导演] 着火补丁没装上：" + e.Message); }
            // 躺着的动物（车上的死牛）：身子侧倒，不是站着
            try { h.Patch(((System.Func<Thing, float, UnityEngine.Vector2>)GenMapUI.LabelDrawPosFor).Method, postfix: new HarmonyMethod(typeof(Performance), nameof(Performance.LabelDrawPos_Postfix))); }
            catch (System.Exception e) { Log.Warning("[导演] 床上名字位置补丁失败：" + e.Message); }
            try { h.Patch(AccessTools.Method(typeof(PawnRenderer), "BodyAngle"), postfix: new HarmonyMethod(typeof(Performance), nameof(Performance.BodyAngle_Postfix))); }
            catch (Exception e) { Log.Warning("[导演] 动物躺姿补丁没装上：" + e.Message); }
            // 原版鸟：导演让它飞着时一直飞，不中途落地
            try
            {
                h.Patch(AccessTools.Method(typeof(Pawn_FlightTracker), "FlightTick"), prefix: new HarmonyMethod(typeof(Birds), nameof(Birds.FlightTick_Prefix)));
                h.Patch(AccessTools.Method(typeof(Pawn_FlightTracker), "ForceLand"), prefix: new HarmonyMethod(typeof(Birds), nameof(Birds.ForceLand_Prefix)));
            }
            catch (Exception e) { Log.Warning("[导演] 鸟的飞行补丁没装上：" + e.Message); }
            // 表演：姿势/小动作的绘制偏移；导演指定速度时的每格用时
            try
            {
                h.Patch(AccessTools.PropertyGetter(typeof(Pawn_DrawTracker), "DrawPos"),
                    postfix: new HarmonyMethod(typeof(Ride), nameof(Ride.DrawPos_Postfix)) { priority = Priority.First });   // 先放到座位上
                h.Patch(AccessTools.PropertyGetter(typeof(Pawn_DrawTracker), "DrawPos"),
                    postfix: new HarmonyMethod(typeof(Performance), nameof(Performance.DrawPos_Postfix)));   // 再加表演偏移
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 Pawn_DrawTracker.DrawPos 失败：" + e); }
            try
            {
                h.Patch(AccessTools.Method(typeof(PawnCollisionTweenerUtility), "PawnCollisionPosOffsetFor"),
                    prefix: new HarmonyMethod(typeof(Ride), nameof(Ride.CollisionOffset_Prefix)));
            }
            catch (Exception e) { Log.Warning("[导演] 安装补丁 PawnCollisionPosOffsetFor 失败：" + e.Message); }
            try
            {
                var cost = AccessTools.Method(typeof(Pawn_PathFollower), "CostToMoveIntoCell", new[] { typeof(Pawn), typeof(IntVec3) });
                if (cost == null) Log.Warning("[导演] 找不到 Pawn_PathFollower.CostToMoveIntoCell，“到达/速度”不起作用。");
                else h.Patch(cost, postfix: new HarmonyMethod(typeof(Performance), nameof(Performance.Cost_Postfix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 CostToMoveIntoCell 失败：" + e); }
            Prefix(h, typeof(SelectionDrawer), "DrawSelectionOverlays", nameof(HideOverlay_Prefix));
            try
            {
                var sky = AccessTools.Method(typeof(SkyManager), "CurrentSkyTarget");
                if (sky == null) Log.Warning("[导演] 找不到 SkyManager.CurrentSkyTarget，<环境光> 不起作用。");
                else h.Patch(sky, postfix: new HarmonyMethod(typeof(Lighting), nameof(Lighting.SkyTarget_Postfix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 SkyManager.CurrentSkyTarget 失败：" + e); }
            // 琥珀一闪：光叠在东西本身被画出来的位置（手里的东西走 DrawNowAt）
            try
            {
                foreach (var t in new[] { typeof(Thing), typeof(ThingWithComps) })
                {
                    var m = AccessTools.DeclaredMethod(t, "DrawNowAt");
                    if (m != null) h.Patch(m, prefix: new HarmonyMethod(typeof(Patches), nameof(HandOff_Prefix)), postfix: new HarmonyMethod(typeof(Patches), nameof(Glint_Postfix)));
                }
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 DrawNowAt 失败：" + e); }
            // 昏倒：带 MD_Desmaio 的人原版一律算倒地（不靠 hediff 的 forceDowned 字段自己生效，2026-12-21 SH36 加了 hediff 人没倒）
            try
            {
                var m = AccessTools.Method(typeof(Pawn_HealthTracker), "ShouldBeDowned");
                if (m != null) h.Patch(m, postfix: new HarmonyMethod(typeof(Patches), nameof(Faint_ShouldBeDowned)));
                else Log.Error("[导演] 找不到 Pawn_HealthTracker.ShouldBeDowned，<昏倒> 可能不起作用。");
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 ShouldBeDowned 失败：" + e); }
            // 持械：不征召也画出手里的武器
            try
            {
                var m = AccessTools.Method(typeof(PawnRenderUtility), "CarryWeaponOpenly");
                if (m != null) h.Patch(m, postfix: new HarmonyMethod(typeof(Patches), nameof(CarryWeapon_Postfix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 CarryWeaponOpenly 失败：" + e); }
            // 拿着的东西：换工作（走路→待命）时不放下
            try
            {
                // 原版：人走路会随手掉垃圾、带泥，牲口会拉脏。平时照原版；只有剧本写了 <清场 保持干净="是"> 的区域，本条里走路不留（SH42 地毯。Arend：仅限那一场）
                var m = AccessTools.Method(typeof(Pawn_FilthTracker), "Notify_EnteredNewCell");
                if (m != null) h.Patch(m, prefix: new HarmonyMethod(typeof(Patches), nameof(NoLitter_Prefix)));
                else Log.Warning("[导演] 找不到 Pawn_FilthTracker.Notify_EnteredNewCell，走路可能会掉垃圾。");
            }
            catch (System.Exception e) { Log.Warning("[导演] 走路不掉垃圾的补丁没装上：" + e.Message); }
            try
            {
                var m = AccessTools.Method(typeof(Pawn_JobTracker), "CleanupCurrentJob");
                if (m != null) h.Patch(m, prefix: new HarmonyMethod(typeof(Patches), nameof(KeepCarry_Prefix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 CleanupCurrentJob 失败：" + e); }
            // 坐船：船上的人在水面上不算游泳
            try
            {
                var m = AccessTools.PropertyGetter(typeof(Pawn), "Swimming");
                if (m != null) h.Patch(m, prefix: new HarmonyMethod(typeof(Ride), nameof(Ride.Swimming_Prefix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 Pawn.Swimming 失败：" + e); }
            // 被举起/抱着的婴儿按站姿画（婴儿原版算倒地，会躺着和大人穿模）
            try
            {
                var m = new Func<Pawn, PawnPosture>(PawnUtility.GetPosture).Method;   // 写成委托：版本里没有这个方法就编译不过
                if (m != null) h.Patch(m, postfix: new HarmonyMethod(typeof(Ride), nameof(Ride.GetPosture_Postfix)));
                else Log.Error("[导演] 找不到 PawnUtility.GetPosture");
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 GetPosture 失败：" + e); }
            // 拖尸体：尸体画在拖的人身后
            try
            {
                h.Patch(AccessTools.PropertyGetter(typeof(Thing), "DrawPos"), postfix: new HarmonyMethod(typeof(Drag), nameof(Drag.DrawPos_Postfix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 Thing.DrawPos 失败：" + e); }
            // 拍摄中不弹信件（演员死亡等），免得进画面
            try
            {
                var m = AccessTools.Method(typeof(LetterStack), "ReceiveLetter", new[] { typeof(Letter), typeof(string), typeof(int), typeof(bool) });
                if (m != null) h.Patch(m, prefix: new HarmonyMethod(typeof(Patches), nameof(Letter_Prefix)));
            }
            catch (Exception e) { Log.Error("[导演] 安装补丁 ReceiveLetter 失败：" + e); }
            // 片场开局：没有殖民者也不算游戏结束；不刷野生动物和野草
            Prefix(h, typeof(PawnBreathMoteMaker), "TryMakeBreathMote", nameof(Breath_Prefix));   // 剧本点名叹气的那一条，原版哈气停掉
            ShootGuard.Install(h);
            Prefix(h, typeof(GameEnder), "CheckOrUpdateGameOver", nameof(FilmSet_Prefix));
            Prefix(h, typeof(WildAnimalSpawner), "WildAnimalSpawnerTick", nameof(FilmSet_Prefix));
            Prefix(h, typeof(WildPlantSpawner), "WildPlantSpawnerTick", nameof(FilmSet_Prefix));
        }

        static bool Breath_Prefix() => Breath.Vanilla_Prefix();

        static bool FilmSet_Prefix() => !ScenPart_FilmSet.Active;

        static void Faint_ShouldBeDowned(Pawn ___pawn, ref bool __result) { if (!__result && Faint.IsFainted(___pawn)) __result = true; }

        static void Glint_Postfix(Thing __instance, UnityEngine.Vector3 __0) { Glint.DrawAt_Postfix(__instance, __0); MemorialDirector.Will.NoteDrawn(__instance, __0); HandOff.Note(__instance, __0); }

        static void HandOff_Prefix(Thing __instance, ref UnityEngine.Vector3 __0) => HandOff.Draw_Prefix(__instance, ref __0);

        static void CarryWeapon_Postfix(Pawn pawn, ref bool __result)
        {
            if (__result) return;
            var stage = Stage.Instance;
            if (stage != null && stage.TryGetState(pawn, out var st) && st.showWeapon) __result = true;
        }

        /// <summary>本条剧本里走路不留垃圾的区域（开拍时清空）。</summary>
        public static readonly System.Collections.Generic.List<CellRect> keepClean = new System.Collections.Generic.List<CellRect>();
        public static bool NoLitter_Prefix(Pawn ___pawn)
        {
            if (keepClean.Count == 0 || ___pawn == null) return true;
            foreach (var r in keepClean) if (r.Contains(___pawn.Position)) return false;
            return true;
        }

        static void KeepCarry_Prefix(Pawn ___pawn, ref bool? carryThingAfterJobOverride)
        {
            if (___pawn?.carryTracker?.CarriedThing != null && Stage.IsActor(___pawn)) carryThingAfterJobOverride = true;
        }

        static bool Letter_Prefix(Letter let)
        {
            var stage = Stage.Instance;
            if (stage == null || !stage.Busy) return true;
            // 演员死亡、心情等信件在拍摄中直接丢掉
            return false;
        }

        /// <summary>拍摄时（含录制前后余量）不画选择框。</summary>
        static bool HideOverlay_Prefix() => !(S.hideOverlays && Stage.Instance != null && Stage.Instance.Busy);

        static readonly AccessTools.FieldRef<PawnUIOverlay, Pawn> overlayPawn = AccessTools.FieldRefAccess<PawnUIOverlay, Pawn>("pawn");

        /// <summary>群演任何时候都不显示名字；拍摄时其他人也只留按演员卡登场、没写 名牌="隐藏" 的主要人物。</summary>
        static bool PawnLabel_Prefix(PawnUIOverlay __instance)
        {
            var stage = Stage.Instance;
            var p = overlayPawn(__instance);
            if (stage != null && stage.GroupOf(p) != null) return false; // 群演任何时候都不显示名字
            if (!S.hideOverlays || stage == null || !stage.Busy) return true;
            return stage.CardOf(p) != null && !(stage.TryGetState(p, out var st) && st.hideLabel);
        }

        /// <summary>换了外形的动物（公牛）：身体贴图换成本 Mod 的。</summary>
        static void AnimalGraphic_Postfix(object[] __args, ref Graphic __result)
        {
            if (__args != null && __args.Length > 0 && __args[0] is Pawn p) __result = AnimalSkins.GraphicFor(p, __result);
        }

        /// <summary>闭着眼的人：头换成闭眼的那张。</summary>
        static void HeadGraphic_Postfix(object[] __args, ref Graphic __result)
        {
            if (__args != null && __args.Length > 0 && __args[0] is Pawn p) __result = ShutHead.For(p, __result);
        }

        static void Prefix(Harmony h, Type type, string method, string prefix)
        {
            try
            {
                var target = AccessTools.Method(type, method);
                if (target == null)
                {
                    Log.Warning($"[导演] 找不到 {type.Name}.{method}，这一项拍摄保护不起作用。");
                    return;
                }
                h.Patch(target, prefix: new HarmonyMethod(typeof(Patches), prefix));
            }
            catch (Exception e)
            {
                Log.Error($"[导演] 安装补丁 {type.Name}.{method} 失败：{e}");
            }
        }

        static void Postfix(Harmony h, Type type, string method, string postfix)
        {
            try
            {
                var target = AccessTools.Method(type, method);
                if (target == null)
                {
                    Log.Warning($"[导演] 找不到 {type.Name}.{method}，这一项拍摄保护不起作用。");
                    return;
                }
                h.Patch(target, postfix: new HarmonyMethod(typeof(Patches), postfix));
            }
            catch (Exception e)
            {
                Log.Error($"[导演] 安装补丁 {type.Name}.{method} 失败：{e}");
            }
        }

        static bool CameraLocked => S.lockCamera && Stage.Instance != null && Stage.Instance.Running;

        static bool CanName_Prefix(ref bool __result)
        {
            if (!S.blockNaming) return true;
            __result = false;
            return false;
        }

        // 鼠标拖动、滚轮缩放、键盘缩放都在这里处理：拍摄中跳过
        static bool CameraInput_Prefix() => !CameraLocked;

        // WASD / 方向键 / 屏幕边缘滚动：拍摄中归零
        static void CameraDolly_Postfix(ref UnityEngine.Vector2 __result)
        {
            if (CameraLocked) __result = UnityEngine.Vector2.zero;
        }

        static bool Storyteller_Prefix() => !S.silentStoryteller;

        /// <summary>片场开局里一切事件都不发生（机械族、血肉兽、虫巢、坑门……任务和别的来源也拦住）。</summary>
        static bool Incident_Prefix(ref bool __result)
        {
            if (!ScenPart_FilmSet.Active) return true;
            __result = false; return false;
        }

        static bool Weather_Prefix() => !S.lockWeather;

        static bool Mental_Prefix() => !S.blockMental;

        static bool Interactions_Prefix() => !S.blockInteractions;

        static bool TryStartMentalState_Prefix(ref bool __result)
        {
            if (!S.blockMental) return true;
            __result = false;
            return false;
        }

        // 一个工作结束、游戏要给角色找下一件事做时：演员一律改为“待命”。
        static bool TryFindAndStartJob_Prefix(Pawn ___pawn)
        {
            // 开拍中没被点名的人：只溜达、站着，不去干活吃饭（不碰布景）
            if (___pawn != null && ___pawn.RaceProps.Humanlike && ___pawn.Spawned && !___pawn.Downed && Extras.IsExtra(___pawn)
                && ___pawn.Faction != null && ___pawn.Faction.IsPlayer && !___pawn.InMentalState && !___pawn.Drafted)
            { Extras.Start(___pawn); return false; }
            return !Stage.TryStartHold(___pawn);
        }

        // 我们的气泡挂着时不让原版另弹；开拍中演员不冒原版心情气泡（剧本没写的气泡一律不出现）
        static bool VanillaBubble_Prefix(MethodBase __originalMethod, Pawn __0)
        {
            if (Performance.spawningOwnBubble || __0 == null) return true;
            if (Performance.HasHeldBubble(__0)) return false;
            if (__originalMethod.Name == "MakeMoodThoughtBubble" && ScenPart_FilmSet.Active && Extras.Active && Stage.IsActor(__0)) return false;
            return true;
        }

        static bool MoodBubble_Prefix(Pawn pawn, Thought thought, ref MoteBubble __result)
        {
            if (!ScenPart_FilmSet.Active || pawn == null || thought?.def == null || !pawn.Spawned) return true;
            var n = thought.def.defName ?? "";
            if (!(n.Contains("Death") || n.Contains("Died") || n.Contains("Corpse") || n.Contains("Execut") || n.Contains("Burn"))) return true;
            try { if (thought.MoodOffset() >= 0f) return true; } catch { return true; }
            var mb = (MoteBubble)ThingMaker.MakeThing(ThingDefOf.Mote_ThoughtGood);
            mb.SetupMoteBubble(thought.Icon, null);
            mb.Attach(pawn);
            GenSpawn.Spawn(mb, pawn.Position, pawn.Map);
            __result = mb;
            return false;
        }

        static void ForbiddenOverlay_Postfix(CompForbiddable __instance, ref OverlayHandle? ___overlayHandle)
        {
            if (!ScenPart_FilmSet.Active) return;
            var t = __instance.parent;
            if (t == null || !t.Spawned || ___overlayHandle == null) return;
            t.Map.overlayDrawer.Disable(t, ref ___overlayHandle);
        }

        // 游戏会定期检查“有没有更要紧的事”，演员跳过这一检查。
        static bool CheckForJobOverride_Prefix(Pawn ___pawn)
        {
            return !Stage.IsActor(___pawn) && !Extras.IsExtra(___pawn);
        }
    }
}
