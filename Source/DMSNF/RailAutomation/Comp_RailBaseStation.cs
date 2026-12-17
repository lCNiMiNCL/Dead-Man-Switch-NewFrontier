using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DMSNF
{
    public class CompProperties_RailBaseStation : CompProperties
    {
        public int capacity = 2;
        public int inputCapacity = 500;
        public List<ThingDefCountClass> manufactureCost = new List<ThingDefCountClass>();
        public int manufactureWork = 10000;
        public float idlePower = 250f;
        public float workPower = 250f;
        public float chargePerDay = 50f;
        public float autoReleaseThreshold = 0.8f;
        public bool autoReleaseDefault = true;
        public bool autoDockOnlyWhenNeeded = true;
        public float autoDockEnergyThreshold = 0.7f;
        public int maintenanceIntervalTicks = 60;
        public PawnKindDef? spawnPawnKind;

        public CompProperties_RailBaseStation()
        {
            compClass = typeof(Comp_RailBaseStation);
        }
    }

    /// <summary>
    /// 基站输入仓：只接受当前制造配方需要的材料。
    /// 旧存档如果已有输入仓，会在 <see cref="Comp_RailBaseStation.PostSpawnSetup"/> 里迁移；
    /// 非配方旧物会被移到基站附近，不会静默删除。
    /// </summary>
    public sealed class RailBaseStationInputOwner : ThingOwner<Thing>
    {
        private readonly Comp_RailBaseStation station;

        public RailBaseStationInputOwner(Comp_RailBaseStation station)
            : base(station, false, LookMode.Deep)
        {
            this.station = station;
        }

        private bool IsAllowed(Thing? item)
        {
            return item != null && station.IsInputMaterial(item.def);
        }

        public override int GetCountCanAccept(Thing item, bool canMergeWithExistingStacks = true)
        {
            return IsAllowed(item) ? base.GetCountCanAccept(item, canMergeWithExistingStacks) : 0;
        }

        public override bool TryAdd(Thing item, bool canMergeWithExistingStacks = true)
        {
            return IsAllowed(item) && base.TryAdd(item, canMergeWithExistingStacks);
        }

        public override int TryAdd(Thing item, int count, bool canMergeWithExistingStacks = true)
        {
            return IsAllowed(item) ? base.TryAdd(item, count, canMergeWithExistingStacks) : 0;
        }
    }

    /// <summary>
    /// 河姆渡基站：只管理河姆渡个体，不管理轨道网络。
    ///
    /// 职责：
    /// ① 归属管理：由 CompRailUnitId.HomeStation 反向登记，基站不维护第二份所有者列表；
    /// ② 停靠入库：河姆渡沿玩家轨道走到 InteractionCell 后自动 DeSpawn 到基站内部 holder；
    /// ③ 存放、充电、免费维修、自动放出；
    /// ④ 制造新河姆渡（材料进 inputContainer，workDone 通电累积）。
    ///
    /// 刻意不做：自动返航、全图召回、系统寻路。河姆渡怎么回基站完全由玩家铺设的轨道与道岔决定。
    /// </summary>
    public class Comp_RailBaseStation : ThingComp, IThingHolder
    {
        private ThingOwner<Thing> inputContainer;
        private ThingOwner<Pawn> storedPawns;

        private int workDone;
        private bool manufacturing;
        private bool autoReleaseEnabled = true;
        private float autoReleaseThreshold = 0.8f;
        private bool autoDockOnlyWhenNeeded = true;
        private float autoDockEnergyThreshold = 0.7f;

        // 维修进度是纯运行期缓存；读档后从 0 重新累积，不影响“修好/没修好”的最终判定。
        private readonly Dictionary<Pawn, int> repairProgress = new Dictionary<Pawn, int>();

        public CompProperties_RailBaseStation Props => (CompProperties_RailBaseStation)props;

        public int Capacity => Mathf.Max(0, Props.capacity);

        public int StoredCount => storedPawns?.Count ?? 0;

        public bool IsManufacturing => manufacturing;

        public int WorkDone => workDone;

        public int WorkRequired => Mathf.Max(1, Props.manufactureWork);

        public int InputCapacity => Mathf.Max(0, Props.inputCapacity);

        public int TotalStored
        {
            get
            {
                int total = 0;
                for (int i = 0; i < inputContainer.Count; i++)
                {
                    total += inputContainer[i].stackCount;
                }

                return total;
            }
        }

        public int InputSpaceLeft => Mathf.Max(0, InputCapacity - TotalStored);

        public bool AutoReleaseEnabled
        {
            get => autoReleaseEnabled;
            set => autoReleaseEnabled = value;
        }

        public int AutoReleaseThresholdPercent
        {
            get => Mathf.RoundToInt(autoReleaseThreshold * 100f);
            set => autoReleaseThreshold = RailBaseStationMath.Clamp01(value / 100f);
        }

        public bool AutoDockOnlyWhenNeeded
        {
            get => autoDockOnlyWhenNeeded;
            set => autoDockOnlyWhenNeeded = value;
        }

        public int AutoDockEnergyThresholdPercent
        {
            get => Mathf.RoundToInt(autoDockEnergyThreshold * 100f);
            set => autoDockEnergyThreshold = RailBaseStationMath.Clamp01(value / 100f);
        }

        public Comp_RailBaseStation()
        {
            inputContainer = new RailBaseStationInputOwner(this);
            storedPawns = new ThingOwner<Pawn>(this, false, LookMode.Deep);
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return inputContainer;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, inputContainer);
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, storedPawns);
        }

        public bool IsInputMaterial(ThingDef? def)
        {
            if (def == null)
            {
                return false;
            }

            List<ThingDefCountClass> costs = Props.manufactureCost;
            if (costs == null || costs.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                ThingDefCountClass cost = costs[i];
                if (cost?.thingDef == def && cost.count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void MigrateInputContainerIfNeeded()
        {
            if (inputContainer == null)
            {
                inputContainer = new RailBaseStationInputOwner(this);
                return;
            }

            if (inputContainer is RailBaseStationInputOwner)
            {
                return;
            }

            // 旧存档的输入仓没有硬过滤。迁移时保留配方材料；非配方旧物移到基站附近，不静默删除。
            RailBaseStationInputOwner filtered = new RailBaseStationInputOwner(this);
            ThingOwner<Thing> old = inputContainer;
            for (int i = old.Count - 1; i >= 0; i--)
            {
                Thing thing = old[i];
                old.Remove(thing);
                if (!filtered.TryAdd(thing, true) && parent.Spawned && parent.Map != null)
                {
                    GenPlace.TryPlaceThing(thing, parent.PositionHeld, parent.Map, ThingPlaceMode.Near);
                }
            }

            inputContainer = filtered;
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            MigrateInputContainerIfNeeded();
            storedPawns ??= new ThingOwner<Pawn>(this, false, LookMode.Deep);

            if (!respawningAfterLoad)
            {
                autoReleaseEnabled = Props.autoReleaseDefault;
                autoReleaseThreshold = RailBaseStationMath.Clamp01(Props.autoReleaseThreshold);
                autoDockOnlyWhenNeeded = Props.autoDockOnlyWhenNeeded;
                autoDockEnergyThreshold = RailBaseStationMath.Clamp01(Props.autoDockEnergyThreshold);
                workDone = 0;
                manufacturing = false;
            }
            else
            {
                autoReleaseThreshold = RailBaseStationMath.Clamp01(autoReleaseThreshold);
                autoDockEnergyThreshold = RailBaseStationMath.Clamp01(autoDockEnergyThreshold);
                workDone = Mathf.Clamp(workDone, 0, WorkRequired);
            }

            UpdatePowerOutput();

            if (!HasValidManufactureCost)
            {
                Log.ErrorOnce(
                    "[DMSNF] 基站 " + parent.def.defName + " 的 manufactureCost 为空或含无效条目；制造已禁用，请检查 XML。",
                    51731237);
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Deep.Look(ref inputContainer, "railBaseInput", this);
            Scribe_Deep.Look(ref storedPawns, "railBaseStoredPawns", this);
            Scribe_Values.Look(ref workDone, "railBaseWorkDone", 0);
            Scribe_Values.Look(ref manufacturing, "railBaseManufacturing", false);
            Scribe_Values.Look(ref autoReleaseEnabled, "railBaseAutoRelease", true);
            Scribe_Values.Look(ref autoReleaseThreshold, "railBaseAutoReleaseThreshold", 0.8f);
            Scribe_Values.Look(ref autoDockOnlyWhenNeeded, "railBaseAutoDockOnlyWhenNeeded", true);
            Scribe_Values.Look(ref autoDockEnergyThreshold, "railBaseAutoDockEnergyThreshold", 0.7f);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                inputContainer ??= new RailBaseStationInputOwner(this);
                storedPawns ??= new ThingOwner<Pawn>(this, false, LookMode.Deep);
                autoReleaseThreshold = RailBaseStationMath.Clamp01(autoReleaseThreshold);
                autoDockEnergyThreshold = RailBaseStationMath.Clamp01(autoDockEnergyThreshold);
                workDone = Mathf.Clamp(workDone, 0, WorkRequired);
                if (!manufacturing)
                {
                    workDone = 0;
                }

                repairProgress.Clear();
            }
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            ReleaseAllOnDespawn(map, mode);
        }

        public override void CompTick()
        {
            if (!parent.Spawned || props == null)
            {
                return;
            }

            int interval = Props.maintenanceIntervalTicks > 0 ? Props.maintenanceIntervalTicks : 60;
            if (!parent.IsHashIntervalTick(interval))
            {
                return;
            }

            CleanupStoredPawns();
            UpdatePowerOutput();
            TickManufacturing(interval);
            TickMaintenance(interval);
            TryAutoReleaseStored();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_RailBaseStation_Gizmo".Translate(),
                defaultDesc = "DMSNF_RailBaseStation_GizmoDesc".Translate(),
                icon = TexCommand.Install,
                action = () => Find.WindowStack.Add(new Dialog_RailBaseStation(this))
            };

            if (Prefs.DevMode)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 填满制造材料",
                    action = DevFillManufactureCost
                };
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 制造进度 +2500",
                    action = () => DevAddWork(2500)
                };
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 立即完成制造",
                    action = DevCompleteManufacture
                };
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 清空输入仓",
                    action = DevClearInput
                };
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 强制放出存放单位",
                    action = DevForceRelease
                };
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 让归属河姆渡低电",
                    action = DevDrainOwnedMechs
                };
            }
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            if (selPawn == null || parent.Faction != Faction.OfPlayer || !parent.Spawned)
            {
                yield break;
            }

            List<ThingDefCountClass> costs = Props.manufactureCost;
            if (costs == null)
            {
                yield break;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                ThingDefCountClass cost = costs[i];
                if (cost?.thingDef == null || cost.count <= 0)
                {
                    continue;
                }

                int missing = cost.count - StoredOf(cost.thingDef);
                if (missing <= 0)
                {
                    continue;
                }

                int canCarry = Mathf.Min(missing, InputSpaceLeft);
                if (canCarry <= 0)
                {
                    continue;
                }

                List<Thing> candidates = HaulAIUtility.FindFixedIngredientCount(selPawn, cost.thingDef, canCarry);
                if (candidates == null || candidates.Count == 0)
                {
                    yield return new FloatMenuOption(
                        "DMSNF_RailBaseStation_HaulMissingNone".Translate(cost.thingDef.LabelCap, missing),
                        null);
                    continue;
                }

                Job? job = HaulAIUtility.HaulToContainerJob(selPawn, candidates[0], parent);
                if (job == null || job.count <= 0)
                {
                    yield return new FloatMenuOption(
                        "DMSNF_RailBaseStation_HaulMissingNone".Translate(cost.thingDef.LabelCap, missing),
                        null);
                    continue;
                }

                job.count = Mathf.Min(job.count, canCarry);
                job.targetQueueB = new List<LocalTargetInfo>();
                for (int j = 1; j < candidates.Count; j++)
                {
                    job.targetQueueB.Add(new LocalTargetInfo(candidates[j]));
                }

                yield return new FloatMenuOption(
                    "DMSNF_RailBaseStation_HaulMissing".Translate(cost.thingDef.LabelCap, missing),
                    () => selPawn.jobs?.TryTakeOrderedJob(job));
            }
        }

        public override string CompInspectStringExtra()
        {
            if (!parent.Spawned)
            {
                return null!;
            }

            int occupancy = CurrentOccupancy;
            string power = PowerOn ? "DMSNF_RailBaseStation_On".Translate().ToString() : "DMSNF_RailBaseStation_Off".Translate().ToString();
            string dock = HasRailAtInteractionCell(out _)
                ? "DMSNF_RailBaseStation_DockReady".Translate().ToString()
                : "DMSNF_RailBaseStation_DockMissingRail".Translate().ToString();

            string result = "DMSNF_RailBaseStation_Inspect".Translate(occupancy, Capacity, power, StoredCount, dock).ToString();
            if (manufacturing)
            {
                result += "\n" + "DMSNF_RailBaseStation_Manufacturing".Translate(WorkDone, WorkRequired).ToString();
            }

            return result;
        }

        public override void PostDrawExtraSelectionOverlays()
        {
            base.PostDrawExtraSelectionOverlays();
            try
            {
                if (!parent.Spawned || !Find.Selector.IsSelected(parent) || !(parent is Building building))
                {
                    return;
                }

                IntVec3 cell = building.InteractionCell;
                if (!cell.InBounds(parent.Map))
                {
                    return;
                }

                bool hasRail = HasRailAtInteractionCell(out _);
                Color color = hasRail ? new Color(0.45f, 0.9f, 0.55f) : new Color(0.95f, 0.35f, 0.35f);
                GenDraw.DrawFieldEdges(new List<IntVec3> { cell }, color);
            }
            catch (System.Exception ex)
            {
                RailDrawGuard.Report("基站停靠格 Comp_RailBaseStation", parent, ex);
            }
        }

        /// <summary>基站当前占用的槽位：已部署归属 + 存放中 + 制造占位。</summary>
        public int CurrentOccupancy => CountDeployedOwned() + StoredCount + (manufacturing ? 1 : 0);

        public List<Pawn> GetStoredPawnsSnapshot()
        {
            return new List<Pawn>(storedPawns.InnerListForReading);
        }

        public List<Pawn> GetDeployedOwnedPawns()
        {
            List<Pawn> result = new List<Pawn>();
            Map? map = parent.Map;
            if (map == null)
            {
                return result;
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn.GetComp<CompRailUnitId>()?.HomeStation == parent as Building)
                {
                    result.Add(pawn);
                }
            }

            return result;
        }

        public int CountDeployedOwned()
        {
            return GetDeployedOwnedPawns().Count;
        }

        public int StoredOf(ThingDef def)
        {
            int total = 0;
            for (int i = 0; i < inputContainer.Count; i++)
            {
                Thing thing = inputContainer[i];
                if (thing.def == def)
                {
                    total += thing.stackCount;
                }
            }

            return total;
        }

        public bool HasValidManufactureCost
        {
            get
            {
                List<ThingDefCountClass> costs = Props.manufactureCost;
                if (costs == null || costs.Count == 0)
                {
                    return false;
                }

                for (int i = 0; i < costs.Count; i++)
                {
                    ThingDefCountClass cost = costs[i];
                    if (cost?.thingDef == null || cost.count <= 0)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public bool HasIngredients()
        {
            if (!HasValidManufactureCost)
            {
                return false;
            }

            List<ThingDefCountClass> costs = Props.manufactureCost;
            for (int i = 0; i < costs.Count; i++)
            {
                ThingDefCountClass cost = costs[i];
                if (StoredOf(cost.thingDef) < cost.count)
                {
                    return false;
                }
            }

            return true;
        }

        public bool CanStartManufacture(out string reason)
        {
            if (manufacturing)
            {
                reason = "DMSNF_RailBaseStation_AlreadyManufacturing".Translate().ToString();
                return false;
            }

            if (!RailBaseStationMath.HasCapacity(CurrentOccupancy, Capacity))
            {
                reason = "DMSNF_RailBaseStation_CapacityFull".Translate().ToString();
                return false;
            }

            if (!HasValidManufactureCost)
            {
                reason = "DMSNF_RailBaseStation_ConfigNoCost".Translate().ToString();
                return false;
            }

            if (!HasIngredients())
            {
                reason = "DMSNF_RailBaseStation_NeedMaterials".Translate().ToString();
                return false;
            }

            if (!PowerOn)
            {
                reason = "DMSNF_RailBaseStation_NoPower".Translate().ToString();
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryStartManufacture(out string reason)
        {
            if (!CanStartManufacture(out reason))
            {
                return false;
            }

            if (!ConsumeIngredients())
            {
                reason = "DMSNF_RailBaseStation_NeedMaterials".Translate().ToString();
                return false;
            }

            manufacturing = true;
            workDone = 0;
            UpdatePowerOutput();
            return true;
        }

        public bool TryCancelManufacture(out string reason)
        {
            if (!manufacturing)
            {
                reason = "DMSNF_RailBaseStation_NotManufacturing".Translate().ToString();
                return false;
            }

            manufacturing = false;
            workDone = 0;
            RefundMaterials();
            UpdatePowerOutput();
            reason = string.Empty;
            return true;
        }

        public bool TryAssignHome(Pawn pawn, out string reason)
        {
            if (pawn == null || pawn.Destroyed)
            {
                reason = "DMSNF_RailBaseStation_InvalidPawn".Translate().ToString();
                return false;
            }

            CompRailUnitId? unitId = pawn.GetComp<CompRailUnitId>();
            if (unitId == null)
            {
                reason = "DMSNF_RailBaseStation_InvalidPawn".Translate().ToString();
                return false;
            }

            if (unitId.HomeStation == parent as Building)
            {
                reason = string.Empty;
                return true;
            }

            if (!RailBaseStationMath.HasCapacity(CurrentOccupancy, Capacity))
            {
                reason = "DMSNF_RailBaseStation_CapacityFull".Translate().ToString();
                return false;
            }

            unitId.SetHomeStation(this);
            reason = string.Empty;
            return true;
        }

        public bool CanStore(Pawn pawn, out string reason)
        {
            if (!(parent is Building building) || !parent.Spawned)
            {
                reason = "DMSNF_RailBaseStation_Unavailable".Translate().ToString();
                return false;
            }

            if (pawn == null || pawn.Destroyed || pawn.Dead || pawn.Downed)
            {
                reason = "DMSNF_RailBaseStation_InvalidPawn".Translate().ToString();
                return false;
            }

            if (!pawn.Spawned)
            {
                reason = "DMSNF_RailBaseStation_PawnNotSpawned".Translate().ToString();
                return false;
            }

            if (pawn.Position != building.InteractionCell)
            {
                reason = "DMSNF_RailBaseStation_NotAtDock".Translate().ToString();
                return false;
            }

            if (!HasRailAtInteractionCell(out _))
            {
                reason = "DMSNF_RailBaseStation_DockMissingRail".Translate().ToString();
                return false;
            }

            if (pawn.jobs != null && pawn.jobs.curJob != null)
            {
                reason = "DMSNF_RailBaseStation_PawnBusy".Translate().ToString();
                return false;
            }

            if (pawn.pather != null && pawn.pather.Moving)
            {
                reason = "DMSNF_RailBaseStation_PawnBusy".Translate().ToString();
                return false;
            }

            if (pawn.GetComp<CompRailUnitId>()?.HomeStation != building)
            {
                reason = "DMSNF_RailBaseStation_NotOwner".Translate().ToString();
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryStorePawn(Pawn pawn, bool dropCarried, out string reason)
        {
            if (!CanStore(pawn, out reason))
            {
                return false;
            }

            if (dropCarried && pawn.carryTracker?.CarriedThing != null
                && !pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _))
            {
                reason = "DMSNF_RailBaseStation_DropCarriedFailed".Translate().ToString();
                return false;
            }

            Find.Selector?.Deselect(pawn);
            pawn.DeSpawn();

            if (!storedPawns.TryAdd(pawn, true))
            {
                // 极端情况下加不进去，至少不要让河姆渡停留在未 spawn 状态。
                Map? map = parent.Map;
                if (map != null)
                {
                    SpawnPawnNear(pawn, map);
                }

                reason = "DMSNF_RailBaseStation_StoreFailed".Translate().ToString();
                return false;
            }

            repairProgress.Remove(pawn);
            reason = string.Empty;
            return true;
        }

        public bool IsPoweredForUI => PowerOn;

        public bool HasRailAtInteractionCellForUI(out string reason)
        {
            if (HasRailAtInteractionCell(out _))
            {
                reason = string.Empty;
                return true;
            }

            reason = "DMSNF_RailBaseStation_DockMissingRail".Translate().ToString();
            return false;
        }

        public bool ShouldAutoDock(Pawn pawn, out string reason)
        {
            if (!CanStore(pawn, out reason))
            {
                return false;
            }

            bool needsRepair = MechRepairUtility.CanRepair(pawn);
            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            bool needsCharge = need != null && need.CurLevelPercentage < autoDockEnergyThreshold;

            if (!RailBaseStationMath.ShouldAutoDock(
                autoDockOnlyWhenNeeded,
                autoReleaseEnabled,
                needsRepair,
                needsCharge))
            {
                reason = autoDockOnlyWhenNeeded
                    ? (autoReleaseEnabled
                        ? "DMSNF_RailBaseStation_NoMaintenanceNeeded".Translate().ToString()
                        : "DMSNF_RailBaseStation_AutoDockDisabledByRelease".Translate().ToString())
                    : string.Empty;
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryAutoDock(Pawn pawn)
        {
            return ShouldAutoDock(pawn, out _) && TryStorePawn(pawn, true, out _);
        }

        public bool CanDeploy(Pawn pawn, out string reason)
        {
            if (!(parent is Building building) || !parent.Spawned || parent.Map == null)
            {
                reason = "DMSNF_RailBaseStation_Unavailable".Translate().ToString();
                return false;
            }

            if (pawn == null || pawn.Destroyed || pawn.Dead)
            {
                reason = "DMSNF_RailBaseStation_InvalidPawn".Translate().ToString();
                return false;
            }

            if (!storedPawns.Contains(pawn))
            {
                reason = "DMSNF_RailBaseStation_NotStored".Translate().ToString();
                return false;
            }

            Map map = parent.Map;
            IntVec3 cell = building.InteractionCell;
            if (!cell.InBounds(map))
            {
                reason = "DMSNF_RailBaseStation_DockInvalid".Translate().ToString();
                return false;
            }

            if (!RailGrid.TryGetCommand(map, cell, out RailCommand command))
            {
                reason = "DMSNF_RailBaseStation_DockMissingRail".Translate().ToString();
                return false;
            }

            if (cell.GetFirstPawn(map) != null)
            {
                reason = "DMSNF_RailBaseStation_DockOccupied".Translate().ToString();
                return false;
            }

            CompRailRider? rider = pawn.GetComp<CompRailRider>();
            if (rider == null)
            {
                reason = "DMSNF_RailBaseStation_MissingRider".Translate().ToString();
                return false;
            }

            if (command.inheritDirection && !rider.HasLastDirection)
            {
                reason = "DMSNF_RailBaseStation_DirectionUnknown".Translate().ToString();
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryDeployPawn(Pawn pawn, out string reason)
        {
            if (!CanDeploy(pawn, out reason) || !(parent is Building building))
            {
                return false;
            }

            Map? map = parent.Map;
            if (map == null)
            {
                reason = "DMSNF_RailBaseStation_Unavailable".Translate().ToString();
                return false;
            }

            IntVec3 cell = building.InteractionCell;
            if (!RailGrid.TryGetCommand(map, cell, out RailCommand command))
            {
                reason = "DMSNF_RailBaseStation_DockMissingRail".Translate().ToString();
                return false;
            }

            CompRailRider? rider = pawn.GetComp<CompRailRider>();
            if (rider == null)
            {
                reason = "DMSNF_RailBaseStation_MissingRider".Translate().ToString();
                return false;
            }

            RailDirection direction = command.inheritDirection ? rider.LastDirection : command.direction;

            if (!storedPawns.Remove(pawn))
            {
                reason = "DMSNF_RailBaseStation_NotStored".Translate().ToString();
                return false;
            }

            if (GenSpawn.Spawn(pawn, cell, map, Rot4.South, WipeMode.Vanish) == null)
            {
                storedPawns.TryAdd(pawn, true);
                reason = "DMSNF_RailBaseStation_DeployFailed".Translate().ToString();
                return false;
            }

            rider.NotifyDeployed(direction, cell);
            repairProgress.Remove(pawn);
            reason = string.Empty;
            return true;
        }

        private void TickManufacturing(int delta)
        {
            if (!manufacturing)
            {
                return;
            }

            if (PowerOn)
            {
                workDone = RailBaseStationMath.AccumulateWork(workDone, delta, WorkRequired);
            }

            if (RailBaseStationMath.IsWorkComplete(workDone, WorkRequired))
            {
                CompleteManufacture();
            }
        }

        private void CompleteManufacture()
        {
            PawnKindDef? kind = Props.spawnPawnKind;
            if (kind == null)
            {
                kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("DMSNF_Mech_RailDrone");
            }

            if (kind == null)
            {
                Log.Error("[DMSNF] 基站制造完成，但 spawnPawnKind 为空且找不到 DMSNF_Mech_RailDrone；本次制造取消并退还材料。");
                manufacturing = false;
                workDone = 0;
                RefundMaterials();
                UpdatePowerOutput();
                return;
            }

            Pawn pawn = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
            pawn.needs?.AddOrRemoveNeedsAsAppropriate();
            pawn.GetComp<CompRailUnitId>()?.SetHomeStation(this);

            if (!storedPawns.TryAdd(pawn, true))
            {
                Map? map = parent.Map;
                if (map != null)
                {
                    SpawnPawnNear(pawn, map);
                }
                else
                {
                    Log.Error("[DMSNF] 基站制造出的河姆渡无法存入 holder，且基站不在地图上：" + pawn);
                }
            }

            manufacturing = false;
            workDone = 0;
            UpdatePowerOutput();
            Messages.Message(
                "DMSNF_RailBaseStation_ManufactureComplete".Translate(pawn.LabelShortCap),
                parent,
                MessageTypeDefOf.PositiveEvent,
                false);
        }

        private void TickMaintenance(int delta)
        {
            for (int i = storedPawns.Count - 1; i >= 0; i--)
            {
                Pawn pawn = storedPawns[i];
                if (pawn == null)
                {
                    storedPawns.RemoveAt(i);
                    continue;
                }

                if (pawn.Destroyed || pawn.Dead)
                {
                    storedPawns.RemoveAt(i);
                    repairProgress.Remove(pawn);
                    continue;
                }

                if (PowerOn)
                {
                    ChargeStoredPawn(pawn, delta);
                }

                RepairStoredPawn(pawn, delta);
            }
        }

        private void ChargeStoredPawn(Pawn pawn, int delta)
        {
            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            if (need == null || need.CurLevel >= need.MaxLevel)
            {
                return;
            }

            need.CurLevel += (Props.chargePerDay / GenDate.TicksPerDay) * delta;
        }

        private void RepairStoredPawn(Pawn pawn, int delta)
        {
            if (!MechRepairUtility.CanRepair(pawn))
            {
                repairProgress.Remove(pawn);
                return;
            }

            float speed = Mathf.Max(0.01f, pawn.GetStatValue(StatDefOf.MechRepairSpeed));
            int ticksPerHeal = Mathf.Max(1, Mathf.RoundToInt(1f / speed * 120f));

            repairProgress.TryGetValue(pawn, out int progress);
            progress += delta;
            if (progress >= ticksPerHeal)
            {
                MechRepairUtility.RepairTick(pawn);
                progress -= ticksPerHeal;
            }

            repairProgress[pawn] = progress;
        }

        private void TryAutoReleaseStored()
        {
            if (!autoReleaseEnabled)
            {
                return;
            }

            for (int i = storedPawns.Count - 1; i >= 0; i--)
            {
                Pawn pawn = storedPawns[i];
                if (!CanAutoRelease(pawn))
                {
                    continue;
                }

                if (TryDeployPawn(pawn, out _) && RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("基站自动放出：" + pawn.LabelShortCap + " @ " + parent.LabelShort);
                }
            }
        }

        private bool CanAutoRelease(Pawn pawn)
        {
            if (pawn == null || pawn.Destroyed || pawn.Dead)
            {
                return false;
            }

            bool fullyRepaired = !MechRepairUtility.CanRepair(pawn);
            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            float energyFraction = need?.CurLevelPercentage ?? 1f;

            return RailBaseStationMath.ShouldAutoRelease(
                autoReleaseEnabled,
                fullyRepaired,
                energyFraction,
                autoReleaseThreshold)
                && CanDeploy(pawn, out _);
        }

        private void CleanupStoredPawns()
        {
            for (int i = storedPawns.Count - 1; i >= 0; i--)
            {
                Pawn? pawn = storedPawns[i];
                if (pawn == null || pawn.Destroyed || pawn.Dead)
                {
                    storedPawns.RemoveAt(i);
                    if (pawn != null)
                    {
                        repairProgress.Remove(pawn);
                    }
                }
            }
        }

        private void DevFillManufactureCost()
        {
            List<ThingDefCountClass> costs = Props.manufactureCost;
            if (costs == null)
            {
                return;
            }

            for (int i = 0; i < costs.Count; i++)
            {
                ThingDefCountClass cost = costs[i];
                if (cost?.thingDef == null || cost.count <= 0)
                {
                    continue;
                }

                int remaining = cost.count - StoredOf(cost.thingDef);
                while (remaining > 0)
                {
                    Thing thing = ThingMaker.MakeThing(cost.thingDef, cost.thingDef.MadeFromStuff ? GenStuff.DefaultStuffFor(cost.thingDef) : null);
                    int stack = Mathf.Min(remaining, thing.def.stackLimit);
                    thing.stackCount = stack;
                    int added = inputContainer.TryAdd(thing, stack, true);
                    remaining -= added;
                    if (added <= 0)
                    {
                        break;
                    }
                }
            }
        }

        private void DevAddWork(int amount)
        {
            if (!manufacturing)
            {
                if (!TryStartManufacture(out _))
                {
                    manufacturing = true;
                    workDone = 0;
                }
            }

            workDone = Mathf.Clamp(workDone + amount, 0, WorkRequired);
            if (workDone >= WorkRequired)
            {
                CompleteManufacture();
            }
        }

        private void DevCompleteManufacture()
        {
            manufacturing = true;
            workDone = WorkRequired;
            CompleteManufacture();
        }

        private void DevClearInput()
        {
            if (inputContainer.Any)
            {
                inputContainer.TryDropAll(parent.PositionHeld, parent.Map, ThingPlaceMode.Near, null, null, true);
            }
        }

        private void DevForceRelease()
        {
            List<Pawn> snapshot = GetStoredPawnsSnapshot();
            for (int i = 0; i < snapshot.Count; i++)
            {
                TryDeployPawn(snapshot[i], out _);
            }
        }

        private void DevDrainOwnedMechs()
        {
            List<Pawn> pawns = GetDeployedOwnedPawns();
            List<Pawn> stored = GetStoredPawnsSnapshot();
            for (int i = 0; i < stored.Count; i++)
            {
                pawns.Add(stored[i]);
            }

            for (int i = 0; i < pawns.Count; i++)
            {
                Need_MechEnergy? need = pawns[i].needs?.TryGetNeed<Need_MechEnergy>();
                if (need != null)
                {
                    need.CurLevel = 0f;
                }
            }
        }

        private bool HasRailAtInteractionCell(out RailCommand command)
        {
            command = default;
            if (!(parent is Building building) || parent.Map == null)
            {
                return false;
            }

            return RailGrid.TryGetCommand(parent.Map, building.InteractionCell, out command);
        }

        private bool PowerOn
        {
            get
            {
                CompPowerTrader? power = parent.GetComp<CompPowerTrader>();
                return power != null && power.PowerOn;
            }
        }

        private void UpdatePowerOutput()
        {
            CompPowerTrader? power = parent.GetComp<CompPowerTrader>();
            if (power == null)
            {
                return;
            }

            float desired = -(manufacturing ? Props.workPower : Props.idlePower);
            if (power.PowerOutput != desired)
            {
                power.PowerOutput = desired;
            }
        }

        private bool ConsumeIngredients()
        {
            List<ThingDefCountClass> costs = Props.manufactureCost;
            if (costs == null || costs.Count == 0)
            {
                return true;
            }

            for (int c = 0; c < costs.Count; c++)
            {
                ThingDefCountClass cost = costs[c];
                if (cost?.thingDef == null || cost.count <= 0)
                {
                    continue;
                }

                int remaining = cost.count;
                for (int i = inputContainer.Count - 1; i >= 0 && remaining > 0; i--)
                {
                    Thing thing = inputContainer[i];
                    if (thing.def != cost.thingDef)
                    {
                        continue;
                    }

                    int take = Mathf.Min(thing.stackCount, remaining);
                    Thing? removed = inputContainer.Take(thing, take);
                    if (removed != null)
                    {
                        remaining -= removed.stackCount;
                        removed.Destroy(DestroyMode.Vanish);
                    }
                }

                if (remaining > 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void RefundMaterials()
        {
            Map? map = parent.Map;
            if (map == null)
            {
                return;
            }

            RefundMaterials(map, parent.PositionHeld);
        }

        private void RefundMaterials(Map map, IntVec3 dropCell)
        {
            List<ThingDefCountClass> costs = Props.manufactureCost;
            if (costs == null)
            {
                return;
            }

            for (int c = 0; c < costs.Count; c++)
            {
                ThingDefCountClass cost = costs[c];
                if (cost?.thingDef == null || cost.count <= 0)
                {
                    continue;
                }

                int remaining = cost.count;
                while (remaining > 0)
                {
                    ThingDef? stuff = cost.thingDef.MadeFromStuff ? GenStuff.DefaultStuffFor(cost.thingDef) : null;
                    Thing thing = ThingMaker.MakeThing(cost.thingDef, stuff);
                    int stack = Mathf.Min(remaining, thing.def.stackLimit);
                    thing.stackCount = stack;

                    int added = inputContainer.TryAdd(thing, stack, true);
                    if (added < stack)
                    {
                        GenPlace.TryPlaceThing(thing, dropCell, map, ThingPlaceMode.Near);
                    }

                    remaining -= stack;
                }
            }
        }

        private void ReleaseAllOnDespawn(Map? map, DestroyMode mode)
        {
            if (map == null || mode == DestroyMode.WillReplace)
            {
                return;
            }

            if (manufacturing)
            {
                manufacturing = false;
                workDone = 0;
                RefundMaterials(map, parent.PositionHeld);
            }

            List<Pawn> toSpawn = GetStoredPawnsSnapshot();
            storedPawns.Clear();
            for (int i = 0; i < toSpawn.Count; i++)
            {
                Pawn? pawn = toSpawn[i];
                if (pawn == null || pawn.Destroyed || pawn.Dead)
                {
                    continue;
                }

                pawn.GetComp<CompRailUnitId>()?.SetHomeStation(null);
                SpawnPawnNear(pawn, map);
            }

            if (inputContainer.Any)
            {
                inputContainer.TryDropAll(parent.PositionHeld, map, ThingPlaceMode.Near, null, null, true);
            }

            int cleared = ClearDeployedHomeStations(map);
            repairProgress.Clear();

            if (cleared > 0)
            {
                Messages.Message(
                    "DMSNF_RailBaseStation_DestroyedUnowned".Translate(parent.LabelShortCap, cleared),
                    parent,
                    MessageTypeDefOf.NegativeEvent,
                    false);
            }
        }

        private int ClearDeployedHomeStations(Map map)
        {
            int cleared = 0;
            Building? self = parent as Building;
            if (self == null)
            {
                return 0;
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                CompRailUnitId? unitId = pawns[i].GetComp<CompRailUnitId>();
                if (unitId != null && unitId.IsHomeStation(self))
                {
                    unitId.SetHomeStation(null);
                    cleared++;
                }
            }

            return cleared;
        }

        private void SpawnPawnNear(Pawn pawn, Map map)
        {
            IntVec3 root = parent.PositionHeld;
            if (!root.IsValid)
            {
                root = map.Center;
            }

            IntVec3 cell = root;
            bool valid = cell.InBounds(map) && cell.Standable(map) && cell.GetFirstPawn(map) == null;
            if (!valid
                && !CellFinder.TryFindRandomCellNear(
                    root,
                    map,
                    6,
                    c => c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map) == null,
                    out cell))
            {
                cell = root;
            }

            GenSpawn.Spawn(pawn, cell, map, WipeMode.Vanish);
        }
    }
}
