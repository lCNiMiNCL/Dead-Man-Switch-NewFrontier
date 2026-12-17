using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DMSNF
{
    /// <summary>
    /// 搬运工：取钢铁 -> 走到钻井 -> 放置 -> 计入材料需求条。
    /// 结构对照原版 JobDriver_Refuel。
    /// </summary>
    public class JobDriver_DeliverDrillMaterial : JobDriver
    {
        private const TargetIndex RigInd = TargetIndex.A;
        private const TargetIndex SteelInd = TargetIndex.B;
        private const int DeliverTicks = 240;

        private Thing Rig => job.GetTarget(RigInd).Thing;

        private CompDrillingCommission? Comp => Rig?.TryGetComp<CompDrillingCommission>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Rig, job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(job.GetTarget(SteelInd).Thing, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(RigInd);
            AddFailCondition(() => Comp == null || !Comp.NeedsMaterial);

            yield return Toils_Goto.GotoThing(SteelInd, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(SteelInd);
            yield return Toils_Haul.StartCarryThing(SteelInd);
            // 注意：走到钻井这一段不能再挂 FailOnCannotTouch。
            // StartCarryThing 是 Instant toil，取到钢铁后本 tick 内就会推进到这一段并立即
            // 评估它的结束条件；此时小人还站在钢铁旁、离钻井很远，CanReachImmediate 返回 false，
            // 作业被判为 Incompletable 结束，WorkGiver 立刻重新派发同一个作业 —— 于是出现
            // “一 tick 内启动 10 个作业”的死循环。原版 JobDriver_Refuel 同样只在 Wait 段做该检查。
            yield return Toils_Goto.GotoThing(RigInd, PathEndMode.Touch);
            yield return Toils_General.Wait(DeliverTicks)
                .FailOnCannotTouch(RigInd, PathEndMode.Touch)
                .WithProgressBarToilDelay(RigInd);

            Toil deliver = ToilMaker.MakeToil("DeliverDrillMaterial");
            deliver.initAction = () =>
            {
                CompDrillingCommission? comp = Rig?.TryGetComp<CompDrillingCommission>();
                Thing carried = pawn.carryTracker.CarriedThing;
                if (comp == null || carried == null || !comp.NeedsMaterial)
                {
                    return;
                }
                int take = Mathf.Min(carried.stackCount, comp.MaterialRemaining);
                if (take <= 0)
                {
                    return;
                }
                // 与 CompRefuelable.Refuel 一致：SplitOff 后销毁被切出的部分。
                Thing split = carried.SplitOff(take);
                split.Destroy();
                comp.AddMaterial(take);

                // 并发情况下可能有剩余（别的殖民者已补满），把多出来的放回地面，避免随身携带。
                Thing leftover = pawn.carryTracker.CarriedThing;
                if (leftover != null && leftover.stackCount > 0)
                {
                    pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
                }
            };
            deliver.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return deliver;
        }
    }
}
