using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// WorkGiver：告诉殖民者可以执行火箭重建工作
    /// </summary>
    public class WorkGiver_RebuildRocket : WorkGiver_Scanner
    {
        public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.BuildingArtificial);

        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!(t is Building building))
                return false;

            // 必须是回收的第一级助推器
            if (!CenteredFuelingPortUtil.IsRocketReturnedFirstStage(building.def.defName))
                return false;

            // 必须在发射台上
            Building launchpad = building.Position.GetFirstBuilding(building.Map);
            if (launchpad == null || !CenteredFuelingPortUtil.IsDMSNFLaunchpad(launchpad.def))
                return false;

            // 发射台必须支持该回收物
            if (!CenteredFuelingPortUtil.CanRebuildOnPad(building.def.defName, launchpad.def.defName))
                return false;

            // 必须在中心位置
            if (building.Position != launchpad.Position)
                return false;

            // 必须有重建设计指令，否则不应派发该工作
            if (building.Map.designationManager.DesignationOn(building, DMSNFLaunchPadDefOf.DMSNF_DesignateRebuildRocket) == null)
                return false;

            // 检查是否有正在进行的工作
            if (building.Map.reservationManager.IsReservedByAnyoneOf(building, pawn.Faction))
                return false;

            // 检查殖民者是否可以到达
            if (!pawn.CanReserve(building, 1, -1, null, forced))
                return false;

            return true;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Building? returnedBuilding = t as Building;
            if (returnedBuilding == null || returnedBuilding.Map == null)
                return null!;

            // 二次确认 designations，避免 HasJobOnThing 与实际派工间被取消导致的竞态
            if (returnedBuilding.Map.designationManager.DesignationOn(returnedBuilding, DMSNFLaunchPadDefOf.DMSNF_DesignateRebuildRocket) == null)
                return null!;

            Building launchpad = returnedBuilding.Position.GetFirstBuilding(returnedBuilding.Map);
            if (launchpad == null)
                return null!;

            // 使用 DefOf，避免字符串查找与命名误拼
            JobDef jobDef = DMSNFLaunchPadDefOf.DMSNF_RebuildRocket;
            if (jobDef == null)
                return null!;

            Job job = JobMaker.MakeJob(jobDef, returnedBuilding, launchpad);
            
            return job;
        }
    }
}
