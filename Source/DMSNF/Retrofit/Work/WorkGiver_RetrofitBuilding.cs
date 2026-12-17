using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 改造安装派工：<see cref="PotentialWorkThingsGlobal"/> 仅枚举 <see cref="MapComponent_DMSNF.PendingInstall"/> 并做廉价过滤（无零件寻路）；
    /// <see cref="HasJobOnThing"/> / <see cref="JobOnThing"/> 再执行 <c>GenClosest</c>，避免与工作扫描重复全量寻路。
    /// </summary>
    public class WorkGiver_RetrofitBuilding : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;
        
        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            var mapComp = pawn.Map.GetComponent<MapComponent_DMSNF>();
            if (mapComp == null)
                yield break;
            
            foreach (Thing thing in mapComp.PendingInstall)
            {
                if (RetrofitInstallWorkCheapFilter(pawn, thing, false))
                    yield return thing;
            }
        }

        /// <summary>
        /// 与 <see cref="HasJobOnThing"/> 前半段一致，不含零件寻路；供 <see cref="PotentialWorkThingsGlobal"/> 避免重复 GenClosest。
        /// </summary>
        private static bool RetrofitInstallWorkCheapFilter(Pawn pawn, Thing t, bool forced)
        {
            Building? building = t as Building;
            if (building == null)
                return false;

            CompRetrofittable comp = building.GetComp<CompRetrofittable>();
            if (comp == null)
                return false;

            if (!comp.NeedsRetrofit)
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
            if (!RetrofitInstallWorkCheapFilter(pawn, t, forced))
                return false;

            Building building = (Building)t;
            CompRetrofittable comp = building.GetComp<CompRetrofittable>();

            // 资源可用性检查
            foreach (var retrofit in comp.RetrofitsToInstall())
            {
                int requiredCount = Mathf.Max(retrofit.requiredCount, 1);
                if (FindClosestPart(pawn, retrofit.requiredPart, requiredCount) != null)
                    return true;
            }
            
            return false;
        }
        
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            CompRetrofittable? comp = (t as ThingWithComps)?.TryGetComp<CompRetrofittable>();
            if (comp == null)
                return null!;
            
            foreach (var retrofit in comp.RetrofitsToInstall())
            {
                int requiredCount = Mathf.Max(retrofit.requiredCount, 1);
                Thing part = FindClosestPart(pawn, retrofit.requiredPart, requiredCount);
                if (part != null)
                {
                    Job job = JobMaker.MakeJob(DMSNFDefOf.DMSNF_RetrofitBuilding, t, part);
                    job.count = requiredCount;
                    return job;
                }
            }
            
            return null!;
        }
        
        /// <summary>查找最近的改造组件</summary>
        private Thing FindClosestPart(Pawn pawn, ThingDef partDef, int requiredCount)
        {
            if (partDef == null)
                return null!;
            
            System.Predicate<Thing> validator = (Thing x) => 
                x.stackCount >= requiredCount &&
                !x.IsForbidden(pawn) && 
                pawn.CanReserve(x, requiredCount, -1, null, false);
            
            return GenClosest.ClosestThingReachable(
                pawn.Position,
                pawn.Map,
                ThingRequest.ForDef(partDef),
                PathEndMode.InteractionCell,
                TraverseParms.For(pawn, pawn.NormalMaxDanger(), TraverseMode.ByPawn, false, false, false, true),
                9999f,
                validator,
                null, 0, -1, false,
                RegionType.Set_Passable,
                false, false
            );
        }
    }
}
