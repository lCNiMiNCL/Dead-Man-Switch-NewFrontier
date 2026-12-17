using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DMSNF
{
    /// <summary>
    /// 把钢铁搬给“等待钻探材料”的自动燃料钻井。
    /// 复用 ThingRequestGroup.Refuelable 扫描目标（该组判定为 def 含 CompRefuelable，
    /// 本钻井的钨钢料槽正好满足），但补料逻辑完全自定义——因为原版
    /// RefuelWorkGiverUtility 只认第一个 CompRefuelable，无法再挂第二个料槽。
    /// </summary>
    public class WorkGiver_DeliverDrillMaterial : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest =>
            ThingRequest.ForGroup(ThingRequestGroup.Refuelable);

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobOnThing(pawn, t, forced) != null;
        }

        public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            CompDrillingCommission comp = t.TryGetComp<CompDrillingCommission>();
            if (comp == null || !comp.NeedsMaterial)
            {
                return null;
            }
            if (t.Faction != pawn.Faction || t.IsForbidden(pawn) || !pawn.CanReserve(t, 1, -1, null, forced))
            {
                return null;
            }
            if (pawn.Map.designationManager.DesignationOn(t, DesignationDefOf.Deconstruct) != null)
            {
                return null;
            }

            Thing steel = GenClosest.ClosestThingReachable(
                pawn.Position, pawn.Map, ThingRequest.ForDef(ThingDefOf.Steel),
                PathEndMode.ClosestTouch, TraverseParms.For(pawn), 9999f,
                x => !x.IsForbidden(pawn) && pawn.CanReserve(x));

            if (steel == null)
            {
                JobFailReason.Is("DMSNF_NoSteelToDeliver".Translate());
                return null;
            }

            Job job = JobMaker.MakeJob(DMSNF_DrillCommissionDefOf.DMSNF_DeliverDrillMaterial, t, steel);
            // 关键：必须给出期望搬运量，否则 StartCarryThing 会把 count 视为非法并退化为 1，
            // 导致“一次只搬一块”或反复往返。封顶到实际需要的量，避免多搬后剩余。
            job.count = Mathf.Max(1, Mathf.Min(comp.MaterialRemaining, steel.stackCount));
            return job;
        }
    }
}
