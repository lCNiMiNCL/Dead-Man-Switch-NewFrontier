using System.Collections.Generic;
using System.Text;
using DMSNF.SpaceLaunch.LaunchPad;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 空天计划设施：发射台展示由 PFL/原版飞行事件产生的活动；试车台可以开始发动机试车，
    /// 由研究员通过 WorkGiver/JobDriver 推进工作量。
    /// </summary>
    public sealed class Comp_AerospaceFacility : ThingComp
    {
        private AerospaceActivityDef? activeActivity;
        private float workLeft;
        private float totalWork;

        public CompProperties_AerospaceFacility FacilityProps =>
            (CompProperties_AerospaceFacility)props;

        public bool IsRunning => activeActivity != null;

        public AerospaceActivityDef? ActiveActivity => activeActivity;

        public float WorkLeft => workLeft;

        public float TotalWork => totalWork;

        public float Progress01 => AerospaceProgramRules.GetProgress01(workLeft, totalWork);

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Defs.Look(ref activeActivity, "dmsnfAerospaceActiveActivity");
            Scribe_Values.Look(ref workLeft, "dmsnfAerospaceWorkLeft", 0f);
            Scribe_Values.Look(ref totalWork, "dmsnfAerospaceTotalWork", 0f);

            if (activeActivity == null)
            {
                workLeft = 0f;
                totalWork = 0f;
            }
            else if (totalWork <= 0f)
            {
                totalWork = Mathf.Max(1f, activeActivity.workAmount);
                workLeft = Mathf.Clamp(workLeft, 0f, totalWork);
            }
        }

        /// <summary>该设施是否展示此活动（试车台只看发动机试车，发射台只看飞行事件）。</summary>
        public bool CanHost(AerospaceActivityDef? activity)
        {
            if (activity == null)
            {
                return false;
            }

            return FacilityProps.kind == AerospaceFacilityKind.TestStand
                ? activity.source == AerospaceActivitySource.TestStand
                : activity.source == AerospaceActivitySource.External;
        }

        /// <summary>该设施是否允许玩家开始此活动。只有试车台的发动机试车可以开始。</summary>
        public bool CanStart(AerospaceActivityDef? activity)
        {
            return activity != null
                && FacilityProps.kind == AerospaceFacilityKind.TestStand
                && activity.source == AerospaceActivitySource.TestStand;
        }

        public AerospaceStartBlock GetStartBlock(AerospaceActivityDef? activity)
        {
            if (activity == null)
            {
                return AerospaceStartBlock.Invalid;
            }

            CompRefuelable? fuel = parent.GetComp<CompRefuelable>();
            bool researchFinished = activity.researchPrerequisite == null
                || activity.researchPrerequisite.IsFinished;
            return AerospaceProgramRules.GetStartBlock(
                activityValid: true,
                startable: CanStart(activity),
                operationRunning: IsRunning,
                researchFinished: researchFinished,
                fuel: fuel?.Fuel ?? 0f,
                fuelCost: activity.fuelCost);
        }

        public bool TryStart(AerospaceActivityDef activity, out string? reason)
        {
            reason = null;
            if (!parent.Spawned || parent.Faction != Faction.OfPlayer)
            {
                reason = "DMSNF_AerospaceProgram_NotStartable".Translate().ToString();
                return false;
            }

            AerospaceStartBlock block = GetStartBlock(activity);
            if (block != AerospaceStartBlock.None)
            {
                reason = GetBlockReason(block, activity);
                return false;
            }

            CompRefuelable? fuel = parent.GetComp<CompRefuelable>();
            if (fuel == null)
            {
                reason = "DMSNF_AerospaceProgram_NoFuelTank".Translate().ToString();
                return false;
            }

            fuel.ConsumeFuel(activity.fuelCost);
            activeActivity = activity;
            totalWork = Mathf.Max(1f, activity.workAmount);
            workLeft = totalWork;
            Messages.Message(
                "DMSNF_AerospaceProgram_Started".Translate(activity.LabelCap),
                new LookTargets(parent),
                MessageTypeDefOf.NeutralEvent,
                historical: false);
            return true;
        }

        public void DoWork(float amount)
        {
            if (activeActivity == null)
            {
                return;
            }

            workLeft = AerospaceProgramRules.ApplyWork(workLeft, amount);
        }

        public void Complete()
        {
            AerospaceActivityDef? activity = activeActivity;
            if (activity == null)
            {
                return;
            }

            activeActivity = null;
            workLeft = 0f;
            totalWork = 0f;

            float awarded = AerospaceProgramUtility.CompleteActivity(activity);
            int count = AerospaceProgramUtility.GetCompletionCount(activity);
            bool firstRecord = activity.grantsTestRecord && count == 1;
            string recordText = firstRecord
                ? "DMSNF_AerospaceProgram_RecordSuffix".Translate().ToString()
                : string.Empty;
            TaggedString text = "DMSNF_AerospaceProgram_CompletedLetterText".Translate(
                activity.LabelCap,
                awarded.ToString("0"),
                recordText);

            if (firstRecord)
            {
                Find.LetterStack.ReceiveLetter(
                    "DMSNF_AerospaceProgram_CompletedLetterLabel".Translate(activity.LabelCap),
                    text,
                    LetterDefOf.PositiveEvent,
                    new LookTargets(parent));
            }
            else
            {
                Messages.Message(
                    text,
                    new LookTargets(parent),
                    MessageTypeDefOf.PositiveEvent,
                    historical: false);
            }

            if (FacilityProps.kind == AerospaceFacilityKind.LaunchPad
                && parent is Building building
                && parent.Spawned
                && parent.Map != null)
            {
                // 发射台有燃料口，可复用发射烟尘；试车台没有燃料口，跳过该特效。
                parent.Map.GetComponent<MapComponent_DMSNFLaunchBlastFX>()?.ScheduleBlast(building);
            }
        }

        public void Cancel()
        {
            if (activeActivity == null)
            {
                return;
            }

            string label = activeActivity.LabelCap;
            activeActivity = null;
            workLeft = 0f;
            totalWork = 0f;
            Messages.Message(
                "DMSNF_AerospaceProgram_Cancelled".Translate(label),
                new LookTargets(parent),
                MessageTypeDefOf.NeutralEvent,
                historical: false);
        }

        public override string CompInspectStringExtra()
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("DMSNF_AerospaceProgram_InspectData".Translate(
                AerospaceProgramUtility.CurrentData.ToString("0")));
            builder.AppendLine("DMSNF_AerospaceProgram_InspectRecords".Translate(
                CountCompletedRecords(),
                CountTotalRecords()));

            if (activeActivity != null)
            {
                builder.AppendLine("DMSNF_AerospaceProgram_InspectActive".Translate(
                    activeActivity.LabelCap,
                    Progress01.ToStringPercent()));
            }

            return builder.ToString().TrimEndNewlines();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "DMSNF_AerospaceProgram_Gizmo".Translate(),
                defaultDesc = "DMSNF_AerospaceProgram_GizmoDesc".Translate(),
                icon = CompLaunchable.LaunchCommandTex,
                action = () => Find.WindowStack.Add(new Dialog_AerospaceProgram(this))
            };

            if (!DebugSettings.ShowDevGizmos)
            {
                yield break;
            }

            if (activeActivity != null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 立即完成当前试验",
                    action = Complete
                };
            }

            CompRefuelable? fuel = parent.GetComp<CompRefuelable>();
            if (fuel != null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 加满燃料",
                    action = () => fuel.Refuel(fuel.Props.fuelCapacity - fuel.Fuel)
                };
            }
        }

        private string GetBlockReason(AerospaceStartBlock block, AerospaceActivityDef activity)
        {
            switch (block)
            {
                case AerospaceStartBlock.Busy:
                    return "DMSNF_AerospaceProgram_Busy".Translate().ToString();
                case AerospaceStartBlock.ResearchMissing:
                    return "DMSNF_AerospaceProgram_NeedResearch".Translate(
                        activity.researchPrerequisite?.LabelCap ?? string.Empty).ToString();
                case AerospaceStartBlock.FuelMissing:
                    CompRefuelable? fuel = parent.GetComp<CompRefuelable>();
                    return "DMSNF_AerospaceProgram_NoFuel".Translate(
                        activity.fuelCost,
                        (fuel?.Fuel ?? 0f).ToString("0")).ToString();
                case AerospaceStartBlock.NotStartable:
                    return "DMSNF_AerospaceProgram_NotStartable".Translate().ToString();
                default:
                    return "DMSNF_AerospaceProgram_Invalid".Translate().ToString();
            }
        }

        private static int CountTotalRecords()
        {
            int total = 0;
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (activity.grantsTestRecord)
                {
                    total++;
                }
            }

            return total;
        }

        private static int CountCompletedRecords()
        {
            int completed = 0;
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (activity.grantsTestRecord && AerospaceProgramUtility.HasTestRecord(activity))
                {
                    completed++;
                }
            }

            return completed;
        }
    }
}
