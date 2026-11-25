using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 把试车台上进行中的发动机试车派给研究员。发射台没有可开始的活动，
    /// 因此不会产生工作；飞行事件由 PFL/原版在成功路径调用 AerospaceProgramUtility 记录。
    /// </summary>
    public sealed class WorkGiver_AerospaceOperation : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            Map? map = pawn?.Map;
            if (map == null)
            {
                yield break;
            }

            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                Comp_AerospaceFacility? comp = building.TryGetComp<Comp_AerospaceFacility>();
                if (comp != null && comp.IsRunning)
                {
                    yield return building;
                }
            }
        }

        public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Comp_AerospaceFacility? comp = t.TryGetComp<Comp_AerospaceFacility>();
            if (comp == null || !comp.IsRunning || comp.ActiveActivity == null)
            {
                return null;
            }

            if (!comp.CanStart(comp.ActiveActivity))
            {
                return null;
            }

            if (t.IsForbidden(pawn))
            {
                return null;
            }

            if (pawn.GetStatValue(StatDefOf.ResearchSpeed) <= 0.01f)
            {
                return null;
            }

            if (!pawn.CanReserveAndReach(
                    t,
                    PathEndMode.Touch,
                    pawn.NormalMaxDanger(),
                    1,
                    -1,
                    null,
                    forced))
            {
                return null;
            }

            return JobMaker.MakeJob(DMSNF_SpaceResearchDefOf.DMSNF_AerospaceOperation, t);
        }
    }
}
