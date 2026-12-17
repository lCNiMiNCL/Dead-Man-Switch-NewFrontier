using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// 火箭重建任务：前往返回舱并将其转换为目标火箭 Frame。
    /// 后续搬运与施工完全由原版 Frame 建造流程处理。
    /// </summary>
    public class JobDriver_RebuildRocket : JobDriver
    {
        // 只保留“转换准备”阶段时长；真正施工工时由 Frame/ThingDef 的 WorkToBuild 决定。
        private const int ConvertWaitTicks = 300;

        private const TargetIndex ReturnedRocketInd = TargetIndex.A;
        private const TargetIndex LaunchpadInd = TargetIndex.B;

        private Building ReturnedRocket => (job.GetTarget(ReturnedRocketInd).Thing as Building)!;
        private Building Launchpad => (job.GetTarget(LaunchpadInd).Thing as Building)!;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(ReturnedRocket, job, 1, -1, null, errorOnFailed))
                return false;
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            // 指定被取消/目标离开台心等状态变化时，任务立即失败，避免脏状态。
            this.FailOnDespawnedNullOrForbidden(ReturnedRocketInd);
            this.FailOnDestroyedOrNull(ReturnedRocketInd);
            this.FailOn(() => ReturnedRocket == null || Map.designationManager.DesignationOn(ReturnedRocket, DMSNFLaunchPadDefOf.DMSNF_DesignateRebuildRocket) == null);
            this.FailOn(() => Launchpad == null || !CenteredFuelingPortUtil.IsDMSNFLaunchpad(Launchpad.def));
            this.FailOn(() => ReturnedRocket.Position != Launchpad.Position);

            yield return Toils_Goto.GotoThing(ReturnedRocketInd, PathEndMode.Touch);
            yield return Toils_General.Wait(ConvertWaitTicks).WithProgressBarToilDelay(ReturnedRocketInd).FailOnCannotTouch(ReturnedRocketInd, PathEndMode.Touch);

            Toil convert = ToilMaker.MakeToil("ConvertReturnedRocketToFrame");
            convert.initAction = delegate
            {
                Building target = ReturnedRocket;
                if (target == null || target.Destroyed || target.Map == null)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                Designation rebuildDesignation = target.Map.designationManager.DesignationOn(target, DMSNFLaunchPadDefOf.DMSNF_DesignateRebuildRocket);
                if (rebuildDesignation != null)
                {
                    target.Map.designationManager.RemoveDesignation(rebuildDesignation);
                }

                if (!RocketRebuildFrameUtility.TryConvertReturnedToFrame(target, pawn, out string failReason))
                {
                    if (!failReason.NullOrEmpty())
                    {
                        Messages.Message(failReason, MessageTypeDefOf.RejectInput);
                    }
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                Messages.Message("RocketRebuildFrameReady".Translate(), MessageTypeDefOf.PositiveEvent);
            };
            convert.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return convert;
        }
    }
}
