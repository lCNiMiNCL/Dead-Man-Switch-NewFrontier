using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// 发射后回收第一级助推器：优先返回到可用发射台，否则返回发射点附近。
    /// </summary>
    internal static class RocketBoosterReturnUtility
    {
        private sealed class ReturnSpec
        {
            public string ReturnedDefName = null!;
            public string IncomingDefName = null!;
            public string ActivePodDefName = null!;
        }

        private static readonly Dictionary<string, ReturnSpec> ReturnSpecsByRocketDef = new Dictionary<string, ReturnSpec>
        {
            ["DMSNF_Building_CV3R"] = new ReturnSpec
            {
                ReturnedDefName = "DMSNF_Building_CV3R_Returned",
                IncomingDefName = "DMSNF_DropPodIncoming_CV3R_Booster",
                ActivePodDefName = "DMSNF_ActivePod_CV3R_Booster"
            },
            ["DMSNF_Building_CV8R"] = new ReturnSpec
            {
                ReturnedDefName = "DMSNF_Building_CV8R_Returned",
                IncomingDefName = "DMSNF_DropPodIncoming_CV8R_Booster",
                ActivePodDefName = "DMSNF_ActivePod_CV8R_Booster"
            },
            ["DMSNF_Building_CV12R"] = new ReturnSpec
            {
                ReturnedDefName = "DMSNF_Building_CV12R_Returned",
                IncomingDefName = "DMSNF_DropPodIncoming_CV12R_Booster",
                ActivePodDefName = "DMSNF_ActivePod_CV12R_Booster"
            }
        };

        internal static void TrySpawnReturnedBooster(Building launchpad, CompLaunchable launchable)
        {
            if (launchpad == null || !launchpad.Spawned || launchpad.Map == null)
            {
                return;
            }

            ThingDef launchedDef = launchable?.parent?.def!;
            if (launchedDef == null || !ReturnSpecsByRocketDef.ContainsKey(launchedDef.defName))
            {
                return;
            }

            Map map = launchpad.Map;
            IntVec3 launchPos = FuelingPortUtility.GetFuelingPortCell(launchpad);
            MapComponent_DMSNFRocketBoosterReturnScheduler scheduler =
                map.GetComponent<MapComponent_DMSNFRocketBoosterReturnScheduler>();
            if (scheduler == null)
            {
                Log.Warning("[DMSNF] MapComponent_DMSNFRocketBoosterReturnScheduler missing; spawning booster return immediately.");
                ExecuteSpawnReturnedBooster(map, launchPos, launchedDef.defName);
                return;
            }

            scheduler.ScheduleReturn(launchPos, launchedDef.defName);
        }

        /// <summary>
        /// 延迟结束后执行：重新解析落点并生成入轨 skyfaller，并弹出返回提示。
        /// </summary>
        internal static void ExecuteSpawnReturnedBooster(Map map, IntVec3 launchPos, string launchedRocketDefName)
        {
            if (map == null || launchedRocketDefName == null ||
                !ReturnSpecsByRocketDef.TryGetValue(launchedRocketDefName, out ReturnSpec? spec))
            {
                return;
            }

            ThingDef launchedDef = DefDatabase<ThingDef>.GetNamedSilentFail(launchedRocketDefName);
            ThingDef returnedDef = DefDatabase<ThingDef>.GetNamedSilentFail(spec.ReturnedDefName);
            ThingDef incomingDef = DefDatabase<ThingDef>.GetNamedSilentFail(spec.IncomingDefName);
            ThingDef activePodDef = DefDatabase<ThingDef>.GetNamedSilentFail(spec.ActivePodDefName);
            if (launchedDef == null || returnedDef == null || incomingDef == null || activePodDef == null)
            {
                Log.Warning("[DMSNF] Rocket booster return defs missing; skip booster return.");
                return;
            }

            IntVec3 landingCell;
            if (!TryFindPreferredLaunchpadCell(map, launchPos, spec, out landingCell) &&
                !TryFindFallbackCell(map, launchPos, incomingDef, out landingCell))
            {
                return;
            }

            ActiveTransporter activeTransporter = (ActiveTransporter)ThingMaker.MakeThing(activePodDef);
            activeTransporter.Contents = new ActiveTransporterInfo();

            Thing returnedBooster = ThingMaker.MakeThing(returnedDef);
            if (Faction.OfPlayer != null)
            {
                returnedBooster.SetFactionDirect(Faction.OfPlayer);
            }

            activeTransporter.Contents.innerContainer.TryAddOrTransfer(returnedBooster);
            activeTransporter.Contents.sentTransporterDef = launchedDef;

            Skyfaller skyfaller = SkyfallerMaker.MakeSkyfaller(incomingDef, activeTransporter);
            GenSpawn.Spawn(skyfaller, landingCell, map);

            TaggedString msg = "DMSNFBoosterReturned".Translate(launchedDef.LabelCap);
            Messages.Message(msg, new TargetInfo(landingCell, map), MessageTypeDefOf.PositiveEvent);
        }

        private static bool TryFindPreferredLaunchpadCell(Map map, IntVec3 launchPos, ReturnSpec spec, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            ThingDef launchpadS = DefDatabase<ThingDef>.GetNamedSilentFail("DMSNF_LaunchpadS");
            ThingDef launchpadL = DefDatabase<ThingDef>.GetNamedSilentFail("DMSNF_LaunchpadL");
            if (launchpadS == null || launchpadL == null)
            {
                return false;
            }

            List<Building> allBuildingsColonist = map.listerBuildings.allBuildingsColonist;
            Building best = null!;
            float bestDist = float.MaxValue;

            for (int i = 0; i < allBuildingsColonist.Count; i++)
            {
                Building b = allBuildingsColonist[i];
                if (b == null || !b.Spawned || (b.def != launchpadS && b.def != launchpadL))
                {
                    continue;
                }

                if (!CenteredFuelingPortUtil.CanRebuildOnPad(spec.ReturnedDefName, b.def.defName))
                {
                    continue;
                }

                if (b.Position.Roofed(map))
                {
                    continue;
                }

                if (HasBlockingRocketOrBlueprintAt(map, b.Position))
                {
                    continue;
                }

                float dist = launchPos.DistanceToSquared(b.Position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = b;
                }
            }

            if (best == null)
            {
                return false;
            }

            cell = best.Position;
            return true;
        }

        private static bool HasBlockingRocketOrBlueprintAt(Map map, IntVec3 cell)
        {
            List<Thing> thingsAtCell = map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < thingsAtCell.Count; i++)
            {
                Thing t = thingsAtCell[i];
                if (t is Building building && (building.def.IsRocket() || CenteredFuelingPortUtil.IsRocketReturnedFirstStage(building.def.defName)))
                {
                    return true;
                }

                if (t is Blueprint blueprint)
                {
                    ThingDef? buildDef = blueprint.def.entityDefToBuild as ThingDef;
                    if (buildDef != null && (buildDef.IsRocket() || CenteredFuelingPortUtil.IsRocketReturnedFirstStage(buildDef.defName)))
                    {
                        return true;
                    }
                }

                if (t is Frame frame)
                {
                    ThingDef? buildDef = frame.def.entityDefToBuild as ThingDef;
                    if (buildDef != null && (buildDef.IsRocket() || CenteredFuelingPortUtil.IsRocketReturnedFirstStage(buildDef.defName)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TryFindFallbackCell(Map map, IntVec3 nearLoc, ThingDef incomingDef, out IntVec3 cell)
        {
            if (CellFinderLoose.TryFindSkyfallerCell(incomingDef, map, TerrainAffordanceDefOf.Light, out cell, 10, nearLoc, 20, allowRoofedCells: false, allowCellsWithItems: false, allowCellsWithBuildings: false, colonyReachable: false, avoidColonistsIfExplosive: true, alwaysAvoidColonists: false))
            {
                return true;
            }

            return DropCellFinder.TryFindDropSpotNear(nearLoc, map, out cell, allowFogged: true, canRoofPunch: false, allowIndoors: false, incomingDef.size);
        }
    }
}
