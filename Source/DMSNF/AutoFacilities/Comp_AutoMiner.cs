using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;
using Verse;
using DMS.NF.Retrofit;

namespace DMSNF
{
    public class CompAutoMiner : ThingComp
    {
        private const float WorkPerPortion = 10000f;
        private const float ScanRadius = 9f;

        private static AccessTools.FieldRef<CompDeepDrill, int> lastUsedTickRef = null!;
        private static bool lastUsedTickBound;

        private CompDeepDrill deepDrillComp = null!;
        private CompRefuelable refuelComp = null!;
        private CompPowerBuffer bufferComp = null!;
        private CompRetrofittable retrofitComp = null!;
        private float cachedWorkSpeedMult = 1f;
        private List<IntVec3> cachedScanCells = null!;

        private bool isWorking;
        private IntVec3 currentTargetCell = IntVec3.Invalid;

        private float portionProgress;
        private float portionYieldProgress;

        public CompProperties_AutoMiner Props => (CompProperties_AutoMiner)props;
        public bool IsWorkingNow => isWorking;

        static CompAutoMiner()
        {
            var fi = AccessTools.Field(typeof(CompDeepDrill), "lastUsedTick");
            if (fi == null || fi.FieldType != typeof(int))
            {
                Log.Error(
                    "[DMSNF] AutoMiner: CompDeepDrill.lastUsedTick (int) not found; RimWorld version may be incompatible; infestation/cooldown behavior may be wrong.");
                lastUsedTickBound = false;
                return;
            }

            try
            {
                lastUsedTickRef = AccessTools.FieldRefAccess<CompDeepDrill, int>(fi);
                lastUsedTickBound = true;
            }
            catch (System.Exception ex)
            {
                Log.Error($"[DMSNF] AutoMiner: FieldRefAccess(lastUsedTick) failed: {ex.Message}");
                lastUsedTickBound = false;
            }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);

            deepDrillComp = parent.GetComp<CompDeepDrill>();
            refuelComp = parent.GetComp<CompRefuelable>();
            bufferComp = parent.GetComp<CompPowerBuffer>();
            retrofitComp = parent.GetComp<CompRetrofittable>();
            ValidateParametersOnce();
            RecalculateWorkSpeedMult();

            if (deepDrillComp == null)
            {
                Log.Error($"[DMSNF] AutoMiner: {parent.Label} missing required CompDeepDrill.");
                return;
            }

            BuildScanCellCache();
            FindNewTarget();
        }

        private void BuildScanCellCache()
        {
            if (parent.Map == null) return;
            cachedScanCells = GenRadial.RadialCellsAround(parent.Position, ScanRadius, useCenter: true)
                .Where(c => c.InBounds(parent.Map))
                .ToList();
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref isWorking, "isWorking", false);
            Scribe_Values.Look(ref currentTargetCell, "currentTargetCell", IntVec3.Invalid);
            Scribe_Values.Look(ref portionProgress, "portionProgress", 0f);
            Scribe_Values.Look(ref portionYieldProgress, "portionYieldProgress", 0f);
        }

        public override void ReceiveCompSignal(string signal)
        {
            base.ReceiveCompSignal(signal);
            if (signal == "retrofitted")
            {
                if (retrofitComp == null)
                    retrofitComp = parent.GetComp<CompRetrofittable>();
                RecalculateWorkSpeedMult();
            }
        }

        public override void CompTick()
        {
            base.CompTick();

            if (deepDrillComp == null || parent.Map == null)
                return;

            if (!CanWorkCheck())
            {
                isWorking = false;
                return;
            }

            MarkDeepDrillUsedThisTick();
            refuelComp?.Notify_UsedThisTick();

            isWorking = true;

            int interval = Mathf.Max(1, Props.tickInterval);
            if (GenTicks.TicksGame % interval == 0)
            {
                if (!IsTargetValid(currentTargetCell))
                    FindNewTarget();

                DoAutoWork(interval);
            }
        }

        private bool CanWorkCheck()
        {
            // 禁止即停机（原版钻井靠小人拒绝操作禁止钻井实现，自动矿机无小人需代码侧检查）；
            // 深钻耗尽后 OnDeepResourceDepleted 会自禁，玩家解除禁止后回退开采基岩。
            if (parent.IsForbidden(Faction.OfPlayer))
                return false;

            if (!HasBufferForWork())
                return false;

            if (refuelComp != null && !refuelComp.HasFuel)
                return false;

            return true;
        }

        /// <summary>蓄能缓冲大于 0 时才视为“有电”可工作（与电网瞬时 PowerOn 解耦）。</summary>
        private bool HasBufferForWork()
        {
            return bufferComp != null && bufferComp.AllowWork;
        }

        private void MarkDeepDrillUsedThisTick()
        {
            if (!lastUsedTickBound || deepDrillComp == null)
                return;
            lastUsedTickRef(deepDrillComp) = Find.TickManager.TicksGame;
        }

        private void DoAutoWork(int deltaTicks)
        {
            float workAmount = Props.autoWorkSpeed * cachedWorkSpeedMult * deltaTicks;
            float yieldPerWork = Props.yieldFactor / WorkPerPortion;

            portionProgress += workAmount;
            portionYieldProgress += workAmount * yieldPerWork;

            while (portionProgress >= WorkPerPortion)
            {
                TryProducePortionCustom();

                portionProgress -= WorkPerPortion;
                portionYieldProgress = Mathf.Max(0f, portionYieldProgress - Props.yieldFactor);
            }
        }

        private void RecalculateWorkSpeedMult()
        {
            float mult = 1f;

            if (retrofitComp != null)
            {
                float factor = retrofitComp.GetWorkSpeedFactor();
                mult = 1f + factor;
            }

            // 防止极端负向改造导致速度为 0 或负数
            if (mult < 0.1f)
                mult = 0.1f;

            cachedWorkSpeedMult = mult;
        }

        private void TryProducePortionCustom()
        {
            ThingDef resDef;
            int countPresent;
            IntVec3 cell;
            bool isDeepResource;

            if (!TryGetTargetResource(out resDef, out countPresent, out cell, out isDeepResource))
                return;

            int baseCount = isDeepResource
                ? Mathf.Min(countPresent, resDef.deepCountPerPortion)
                : resDef.deepCountPerPortion;

            float actualYield = Mathf.Clamp01(portionYieldProgress / Props.yieldFactor) * Props.yieldFactor;
            int stackCount = Mathf.Max(1, GenMath.RoundRandom(baseCount * actualYield));

            Thing thing = ThingMaker.MakeThing(resDef);
            thing.stackCount = stackCount;

            GenPlace.TryPlaceThing(
                thing,
                parent.Position,
                parent.Map,
                ThingPlaceMode.Near,
                null,
                (IntVec3 p) => p != parent.Position
            );

            if (isDeepResource && cell.InBounds(parent.Map))
            {
                int remaining = countPresent - baseCount;
                if (remaining > 0)
                    parent.Map.deepResourceGrid.SetAt(cell, resDef, remaining);
                else
                    parent.Map.deepResourceGrid.SetAt(cell, null, 0);
            }

            if (isDeepResource && !AnyDeepResourcePresent())
            {
                OnDeepResourceDepleted(cell);
            }
        }

        private bool IsTargetValid(IntVec3 cell)
        {
            if (!cell.IsValid || !cell.InBounds(parent.Map))
                return false;

            if (parent.Map.deepResourceGrid.ThingDefAt(cell) != null)
                return true;

            return DeepDrillUtility.GetBaseResource(parent.Map, parent.Position) != null;
        }

        private void FindNewTarget()
        {
            foreach (IntVec3 cell in ScanCellsByPriority())
            {
                if (!cell.InBounds(parent.Map)) continue;
                if (parent.Map.deepResourceGrid.ThingDefAt(cell) != null)
                {
                    currentTargetCell = cell;
                    return;
                }
            }

            currentTargetCell = parent.Position;
        }

        private IEnumerable<IntVec3> ScanCellsByPriority()
        {
            if (cachedScanCells == null)
                BuildScanCellCache();
            foreach (IntVec3 cell in cachedScanCells!)
                yield return cell;
        }

        private bool TryGetTargetResource(out ThingDef resDef, out int count,
            out IntVec3 cell, out bool isDeepResource)
        {
            if (currentTargetCell.IsValid && currentTargetCell.InBounds(parent.Map))
            {
                ThingDef deepDef = parent.Map.deepResourceGrid.ThingDefAt(currentTargetCell);
                if (deepDef != null)
                {
                    resDef = deepDef;
                    count = parent.Map.deepResourceGrid.CountAt(currentTargetCell);
                    cell = currentTargetCell;
                    isDeepResource = true;
                    return true;
                }
            }

            FindNewTarget();

            if (currentTargetCell.IsValid && currentTargetCell.InBounds(parent.Map))
            {
                ThingDef deepDef = parent.Map.deepResourceGrid.ThingDefAt(currentTargetCell);
                if (deepDef != null)
                {
                    resDef = deepDef;
                    count = parent.Map.deepResourceGrid.CountAt(currentTargetCell);
                    cell = currentTargetCell;
                    isDeepResource = true;
                    return true;
                }
            }

            resDef = DeepDrillUtility.GetBaseResource(parent.Map, parent.Position);
            count = int.MaxValue;
            cell = parent.Position;
            isDeepResource = false;
            return resDef != null;
        }

        public bool AnyDeepResourcePresent()
        {
            foreach (IntVec3 cell in ScanCellsByPriority())
            {
                if (cell.InBounds(parent.Map) &&
                    parent.Map.deepResourceGrid.ThingDefAt(cell) != null)
                    return true;
            }
            return false;
        }

        private void OnDeepResourceDepleted(IntVec3 depletedCell)
        {
            ThingDef baseRes = DeepDrillUtility.GetBaseResource(parent.Map, parent.Position);

            if (baseRes == null)
            {
                Messages.Message("DeepDrillExhaustedNoFallback".Translate(),
                    parent, MessageTypeDefOf.TaskCompletion);
            }
            else
            {
                Messages.Message("DeepDrillExhausted".Translate(
                    Find.ActiveLanguageWorker.Pluralize(baseRes.label)),
                    parent, MessageTypeDefOf.TaskCompletion);
            }

            foreach (IntVec3 c in GenRadial.RadialCellsAround(depletedCell, ScanRadius, useCenter: true))
            {
                if (!c.InBounds(parent.Map)) continue;

                ThingWithComps drill = c.GetFirstThingWithComp<CompDeepDrill>(parent.Map);
                if (drill != null)
                {
                    var dd = drill.GetComp<CompDeepDrill>();
                    if (dd != null && !dd.ValuableResourcesPresent())
                        drill.SetForbidden(true);
                }

                ThingWithComps autoMiner = c.GetFirstThingWithComp<CompAutoMiner>(parent.Map);
                if (autoMiner != null)
                {
                    var am = autoMiner.GetComp<CompAutoMiner>();
                    if (am != null && !am.AnyDeepResourcePresent())
                        autoMiner.SetForbidden(true);
                }
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
                yield return g;

            if (DebugSettings.godMode)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_AutoMiner_DevForceWork".Translate(),
                    action = () => DoAutoWork(60)
                };

                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_AutoMiner_DevCompleteBatch".Translate(),
                    action = () =>
                    {
                        portionProgress = WorkPerPortion;
                        portionYieldProgress = Props.yieldFactor;
                        DoAutoWork(1);
                    }
                };
            }
        }

        public override string CompInspectStringExtra()
        {
            if (!parent.Spawned || deepDrillComp == null)
                return null!;

            var sb = new StringBuilder(128);
            bool stoppedByPlayer = bufferComp != null && !bufferComp.ManualRunEnabled;

            if (stoppedByPlayer)
            {
                sb.AppendLine("DMSNF_AutoFacility_StoppedByPlayer".Translate().Colorize(Color.red));
            }
            else if (!CanWorkCheck())
            {
                bool hasBuffer = HasBufferForWork();
                bool hasFuel = refuelComp == null || refuelComp.HasFuel;

                if (!hasBuffer && !hasFuel)
                    sb.AppendLine("DMSNF_AutoFacility_IdleNoBufferAndFuel".Translate().Colorize(Color.red));
                else if (!hasBuffer)
                    sb.AppendLine("DMSNF_AutoFacility_IdleNoBuffer".Translate().Colorize(Color.red));
                else if (!hasFuel)
                    sb.AppendLine("DMSNF_AutoFacility_IdleNoFuel".Translate().Colorize(Color.red));
                else
                    sb.AppendLine("DMSNF_AutoMiner_Idle".Translate().Colorize(Color.red));
            }
            else
            {
                ThingDef resDef;
                int count;
                IntVec3 cell;
                bool isDeep;

                if (TryGetTargetResource(out resDef, out count, out cell, out isDeep)
                    && resDef != null)
                {
                    string status = isDeep
                        ? "DMSNF_AutoMiner_DrillingOre".Translate().Colorize(Color.green)
                        : "DMSNF_AutoMiner_DrillingRock".Translate().Colorize(Color.yellow);

                    string label = isDeep
                        ? "DMSNF_AutoMiner_ResourceParen".Translate(resDef.LabelCap, count.ToString())
                        : "DMSNF_AutoMiner_ResourceParen".Translate(
                            resDef.LabelCap,
                            "DMSNF_AutoMiner_Infinite".Translate());

                    sb.AppendLine(status);
                    sb.AppendLine("DMSNF_AutoMiner_TargetLine".Translate(label));

                    string rangeText = "DMSNF_AutoMiner_ScanRadius".Translate();
                    sb.AppendLine("DMSNF_AutoMiner_ScanLine".Translate(rangeText));
                }
                else
                {
                    sb.AppendLine("DMSNF_AutoMiner_NoMineable".Translate().Colorize(Color.red));
                }
            }

            sb.AppendLine("DMSNF_AutoMiner_Progress".Translate(
                (portionProgress / WorkPerPortion).ToStringPercent("F0")));

            return sb.ToString().TrimEnd();
        }

        private void ValidateParametersOnce()
        {
            if (Props.tickInterval <= 0 || Props.autoWorkSpeed <= 0f || Props.yieldFactor <= 0f)
            {
                Log.Warning(
                    $"[DMSNF] AutoMiner invalid props on {parent.def.defName}: tickInterval={Props.tickInterval}, " +
                    $"autoWorkSpeed={Props.autoWorkSpeed}, yieldFactor={Props.yieldFactor}. Runtime fallback clamps will apply.");
            }
        }
    }
}
