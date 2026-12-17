using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF
{
    /// <summary>
    /// 可在研究台上使用的物品。复刻原版 Biotech 数据核心（CompUseableDatacore）的机制：
    /// 使用时为 Job 提供最近可达的研究台作为目标，无研究台则拒绝使用。
    /// </summary>
    public class CompUsableMagneticTape : CompUsable
    {
        /// <summary>为使用 Job 提供研究台目标（job.targetB）。</summary>
        public override LocalTargetInfo GetExtraTarget(Pawn pawn)
        {
            return GenClosest.ClosestThingReachable(
                pawn.Position,
                pawn.Map,
                ThingRequest.ForGroup(ThingRequestGroup.ResearchBench),
                PathEndMode.InteractionCell,
                TraverseParms.For(pawn, Danger.Some, TraverseMode.ByPawn, false, false, false, true),
                9999f,
                (Thing thing) => !thing.IsForbidden(pawn) && pawn.CanReserve(thing, 1, -1, null, false),
                null, 0, -1, false, RegionType.Set_Passable, false, false);
        }

        public override AcceptanceReport CanBeUsedBy(Pawn p, bool forced = false, bool ignoreReserveAndReachable = false)
        {
            AcceptanceReport acceptanceReport = base.CanBeUsedBy(p, forced, ignoreReserveAndReachable);
            if (!acceptanceReport.Accepted)
            {
                return acceptanceReport;
            }
            if (!GetExtraTarget(p).HasThing)
            {
                return "DMSNF_MagneticTape_NoResearchBench".Translate();
            }
            return true;
        }
    }
}
