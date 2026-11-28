using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using DMSNF.SpaceProject.Program;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 把正在试车的试车台派给研究员——但工作地点是**控制台**，不是试车台。
    /// 试车台周围会被高温和烟雾覆盖，人站台边会烧伤；研究员在控制台远程推进。
    /// 发射台没有可开始的活动，因此不会产生工作。
    /// </summary>
    public sealed class WorkGiver_AerospaceOperation : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.InteractionCell;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            Map? map = pawn?.Map;
            if (map == null)
            {
                yield break;
            }

            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                Comp_AerospaceConsole? console = building.TryGetComp<Comp_AerospaceConsole>();
                if (console == null)
                {
                    continue;
                }

                Comp_AerospaceFacility? stand = console.LinkedStand;
                if (stand != null && stand.IsRunning)
                {
                    yield return building;
                }
            }
        }

        public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Comp_AerospaceConsole? console = t.TryGetComp<Comp_AerospaceConsole>();
            if (console == null)
            {
                return null;
            }

            Comp_AerospaceFacility? stand = console.LinkedStand;
            if (stand == null || !stand.IsRunning || stand.ActiveActivity == null)
            {
                return null;
            }

            if (!stand.CanStart(stand.ActiveActivity))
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
                    PathEndMode.InteractionCell,
                    pawn.NormalMaxDanger(),
                    1,
                    -1,
                    null,
                    forced))
            {
                return null;
            }

            return JobMaker.MakeJob(DMSNF_SpaceProjectDefOf.DMSNF_AerospaceOperation, t);
        }
    }
}
