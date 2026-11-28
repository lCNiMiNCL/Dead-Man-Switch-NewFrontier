using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 从库存取一整堆以内的试车物料（工质 / 整备钢 / 整备零部件），走到试车台互动格，装进本次试车。
    /// 装填时消耗真实物品；装不下的部分放回地面。
    /// 搬的是哪一种由 <see cref="WorkGiver_AerospaceRefuel.NextNeededSupply"/> 决定，本驱动不区分物料。
    /// </summary>
    public sealed class JobDriver_HaulFuelToTestStand : JobDriver
    {
        private const TargetIndex StandInd = TargetIndex.A;
        private const TargetIndex SupplyInd = TargetIndex.B;

        private float workDone;
        private float workNeeded;

        private Comp_AerospaceFacility? Facility =>
            job.GetTarget(StandInd).Thing?.TryGetComp<Comp_AerospaceFacility>();

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(StandInd), job, 1, -1, null, errorOnFailed)
                && pawn.Reserve(job.GetTarget(SupplyInd), job, 10, job.count, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(StandInd);
            this.FailOn(() =>
            {
                Comp_AerospaceFacility? facility = Facility;
                return facility == null || !WorkGiver_AerospaceRefuel.NeedsSupply(facility);
            });

            yield return Toils_Goto.GotoThing(SupplyInd, PathEndMode.ClosestTouch);
            yield return Toils_Haul.StartCarryThing(SupplyInd, putRemainderInQueue: false, subtractNumTakenFromJobCount: true);
            yield return Toils_Goto.GotoThing(StandInd, PathEndMode.InteractionCell);
            yield return LoadToil();
        }

        private Toil LoadToil()
        {
            Toil toil = ToilMaker.MakeToil("DMSNF_LoadSupply");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.WithProgressBar(StandInd, () => workNeeded <= 0f ? 0f : workDone / workNeeded);
            toil.initAction = () =>
            {
                workDone = 0f;
                workNeeded = TicksForCarried();
            };
            toil.tickIntervalAction = delta =>
            {
                workDone += delta;
                if (workDone >= workNeeded)
                {
                    TransferSupply();
                    ReadyForNextToil();
                }
            };
            return toil;
        }

        private float TicksForCarried()
        {
            Comp_AerospaceFacility? facility = Facility;
            Thing? carried = pawn.carryTracker.CarriedThing;
            if (facility == null || carried == null)
            {
                return 1f;
            }

            CompProperties_AerospaceFacility props = facility.FacilityProps;
            return props.loadTicksBase + carried.stackCount * props.loadTicksPerUnit;
        }

        private void TransferSupply()
        {
            Comp_AerospaceFacility? facility = Facility;
            Thing? carried = pawn.carryTracker.CarriedThing;
            if (facility == null || carried == null)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }

            int carriedCount = carried.stackCount;
            int accepted = facility.AddLoadedSupply(carried);
            if (accepted <= 0)
            {
                return;
            }

            Thing? leftover = null;
            if (accepted < carriedCount)
            {
                leftover = carried.SplitOff(carriedCount - accepted);
            }

            carried.Destroy(DestroyMode.Vanish);

            if (leftover != null)
            {
                GenPlace.TryPlaceThing(leftover, pawn.Position, pawn.Map, ThingPlaceMode.Near);
            }
        }
    }
}
