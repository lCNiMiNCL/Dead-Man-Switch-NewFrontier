using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using DMSNF.SpaceProject.Program;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 把试车要用的物料搬到试车台：工质、整备钢、整备零部件都走这一条链。
    /// 工作类型是搬运，任何殖民者都能做。
    /// 一趟取 min(剩余缺口, 单趟上限, 堆叠上限)，装填时消耗真实物品。
    /// 缺什么搬什么，顺序：工质 → 钢 → 零部件。
    /// </summary>
    public sealed class WorkGiver_AerospaceRefuel : WorkGiver_Scanner
    {
        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map == null)
            {
                yield break;
            }

            foreach (Building building in pawn.Map.listerBuildings.allBuildingsColonist)
            {
                Comp_AerospaceFacility? comp = building.TryGetComp<Comp_AerospaceFacility>();
                if (comp != null && NeedsSupply(comp))
                {
                    yield return building;
                }
            }
        }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (pawn?.Map == null)
            {
                return true;
            }

            foreach (Building building in pawn.Map.listerBuildings.allBuildingsColonist)
            {
                Comp_AerospaceFacility? comp = building.TryGetComp<Comp_AerospaceFacility>();
                if (comp != null && NeedsSupply(comp))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Comp_AerospaceFacility? comp = t.TryGetComp<Comp_AerospaceFacility>();
            if (comp == null || !NeedsSupply(comp))
            {
                return false;
            }

            if (!pawn.CanReserve(t, 1, -1, null, forced))
            {
                return false;
            }

            if (!pawn.CanReach(t, PathEndMode.InteractionCell, Danger.Deadly, false, false))
            {
                return false;
            }

            ThingDef? def = NextNeededSupply(comp);
            return def != null && FindSupplyStack(pawn, def) != null;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            Comp_AerospaceFacility? comp = t.TryGetComp<Comp_AerospaceFacility>();
            if (comp == null)
            {
                return null!;
            }

            ThingDef? def = NextNeededSupply(comp);
            if (def == null)
            {
                return null!;
            }

            Thing? stack = FindSupplyStack(pawn, def);
            if (stack == null)
            {
                return null!;
            }

            int tripCap = comp.FacilityProps.haulTripCap;
            int stackLimit = stack.def.stackLimit > 0 ? stack.def.stackLimit : tripCap;
            if (stackLimit < tripCap)
            {
                tripCap = stackLimit;
            }

            int amount = AerospaceProgramRules.TripAmount(comp.LoadedOf(def), comp.RequiredOf(def), tripCap);
            if (amount <= 0)
            {
                return null!;
            }

            Job job = JobMaker.MakeJob(DMSNF_SpaceProjectDefOf.DMSNF_HaulFuelToTestStand, t, stack);
            job.count = amount;
            return job;
        }

        /// <summary>本次还缺哪一样物料：工质优先，其次钢，最后零部件；都够了返回 null。</summary>
        internal static ThingDef? NextNeededSupply(Comp_AerospaceFacility comp)
        {
            if (comp.FacilityProps.kind != AerospaceFacilityKind.TestStand
                || !comp.IsStaged
                || comp.IsRunning)
            {
                return null;
            }

            ThingDef? fuelDef = comp.FacilityProps.fuelDef;
            if (fuelDef != null && comp.LoadedFuel < comp.RequiredFuel)
            {
                return fuelDef;
            }

            if (comp.LoadedSteel < comp.RequiredSteel)
            {
                return ThingDefOf.Steel;
            }

            if (comp.LoadedComponents < comp.RequiredComponents)
            {
                return ThingDefOf.ComponentIndustrial;
            }

            return null;
        }

        /// <summary>台体还有物料没搬齐（工质或整备件）。</summary>
        internal static bool NeedsSupply(Comp_AerospaceFacility comp)
        {
            return NextNeededSupply(comp) != null;
        }

        private static Thing? FindSupplyStack(Pawn pawn, ThingDef def)
        {
            Map? map = pawn.Map;
            if (map == null)
            {
                return null;
            }

            foreach (Thing thing in map.listerThings.ThingsOfDef(def))
            {
                if (thing.IsForbidden(pawn) || thing.stackCount <= 0)
                {
                    continue;
                }

                if (!pawn.CanReserveAndReach(thing, PathEndMode.ClosestTouch, Danger.Deadly, 10, 1, null, false))
                {
                    continue;
                }

                return thing;
            }

            return null;
        }
    }
}
