using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 改造卸载派工：与 <see cref="WorkGiver_RetrofitBuilding"/> 结构对称——<see cref="PotentialWorkThingsGlobal"/> 仅枚举 <see cref="MapComponent_DMSNF.PendingUninstall"/> 并做廉价过滤，
    /// <see cref="HasJobOnThing"/> 先复用该过滤（卸载路径无第二段高价逻辑，但便于与安装侧对照、避免两处条件漂移）。
    /// </summary>
    public class WorkGiver_RetrofitUninstallBuilding : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            var mapComp = pawn.Map.GetComponent<MapComponent_DMSNF>();
            if (mapComp == null)
                yield break;

            foreach (Thing thing in mapComp.PendingUninstall)
            {
                if (RetrofitUninstallWorkCheapFilter(pawn, thing, false))
                    yield return thing;
            }
        }

        /// <summary>
        /// 与 <see cref="HasJobOnThing"/> 一致；卸载无第二段高价逻辑。命名与用法对齐 <see cref="WorkGiver_RetrofitBuilding"/> 的廉价过滤模式。
        /// </summary>
        private static bool RetrofitUninstallWorkCheapFilter(Pawn pawn, Thing t, bool forced)
        {
            Building? building = t as Building;
            if (building == null)
                return false;

            CompRetrofittable comp = building.GetComp<CompRetrofittable>();
            if (comp == null)
                return false;

            if (!comp.NeedsUninstall)
                return false;

            if (t.Faction != pawn.Faction)
                return false;

            if (t.IsBrokenDown())
                return false;

            if (building.IsBurning())
                return false;

            if (!pawn.CanReserve(building, 1, -1, null, forced))
                return false;

            if (pawn.Map.designationManager.DesignationOn(building, DesignationDefOf.Deconstruct) != null)
                return false;

            return true;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return RetrofitUninstallWorkCheapFilter(pawn, t, forced);
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            CompRetrofittable? comp = (t as ThingWithComps)?.TryGetComp<CompRetrofittable>();
            if (comp == null)
                return null!;

            foreach (var retrofit in comp.RetrofitsToUninstall())
            {
                Job job = JobMaker.MakeJob(DMSNFDefOf.DMSNF_RetrofitUninstallBuilding, t);
                return job;
            }

            return null!;
        }
    }
}
