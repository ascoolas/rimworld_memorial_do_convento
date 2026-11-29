using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace MemorialDirector
{
    /// <summary>“待命”：原地站着；如果导演指定了朝向，就一直面向那里（目标移动也会跟着转头）。</summary>
    public class JobDriver_Hold : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            var hold = ToilMaker.MakeToil("DirectorHold");
            hold.initAction = () =>
            {
                pawn.pather.StopDead();
                Face();
            };
            hold.tickAction = () =>
            {
                Face();
                // 导演给的姿势（躺、俯卧）
                var st = Stage.Instance != null && Stage.Instance.TryGetState(pawn, out var s) ? s : null;
                if (st != null && st.posture != RimWorld.PawnPosture.Standing) pawn.jobs.posture = st.posture;
            };
            hold.defaultCompleteMode = ToilCompleteMode.Never;
            hold.handlingFacing = true; // 朝向由导演控制，游戏不要自己转头
            yield return hold;
        }

        void Face()
        {
            var stage = Stage.Instance;
            if (stage == null) return;
            var st = stage.GetState(pawn);
            // 环顾等动作：临时朝向
            if (st.lookRot.IsValid && Find.TickManager.TicksGame < st.lookUntil) { pawn.Rotation = st.lookRot; return; }
            // 让路时：扭头看一眼经过的人，然后再转回去
            if (st.yieldTo != null && Find.TickManager.TicksGame < st.yieldLookUntil && st.yieldTo.Spawned && st.yieldTo.Position != pawn.Position)
            {
                pawn.rotationTracker.FaceCell(st.yieldTo.Position);
                return;
            }
            if (st.faceTarget.IsValid)
            {
                if (st.faceTarget.HasThing && (!st.faceTarget.Thing.Spawned || st.faceTarget.Thing.Map != pawn.Map)) return;
                if (st.faceTarget.Cell == pawn.Position) return;
                pawn.rotationTracker.FaceTarget(st.faceTarget);
            }
            else if (st.faceDir.IsValid)
            {
                pawn.Rotation = st.faceDir;
            }
        }
    }
}
