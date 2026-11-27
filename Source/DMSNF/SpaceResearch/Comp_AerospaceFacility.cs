using System.Collections.Generic;
using System.Text;
using DMSNF.SpaceLaunch.LaunchPad;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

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

        /// <summary>烟团累积器（不足 1 团时留到下一 tick）；纯表现，不存盘。</summary>
        private float smokeAccumulator;

        /// <summary>试车轰鸣的循环音（原版 sustainer）；不存盘，读档后按需重建。</summary>
        private Sustainer? loopSound;

        /// <summary>连线中的试车控制台（仅试车台使用）；与控制台侧双向保存。</summary>
        private Thing? linkedConsoleThing;

        /// <summary>特效与环境影响的起始 tick（研究员第一次动手时记下）；-1 表示本次试车还没开工。</summary>
        private int fxStartTick = -1;

        /// <summary>诊断用：CompTick 被调用的次数（不存盘，验收后随诊断行一起删）。</summary>
        private int devTickCount;

        /// <summary>
        /// 特效与环境的持续窗口：从研究员第一次动手算 5000 tick（2 游戏小时）。
        /// 窗口内冒烟、注热、灼伤、循环轰鸣；窗口结束后全部关停，只剩研究员继续推进。
        /// </summary>
        private const int FxWindowTicks = 5000;

        /// <summary>是否处在特效窗口内（有人开始推进后的前 5000 tick）。</summary>
        public bool FxWindowActive
        {
            get
            {
                if (activeActivity == null || fxStartTick < 0 || Find.TickManager == null)
                {
                    return false;
                }

                return Find.TickManager.TicksGame - fxStartTick < FxWindowTicks;
            }
        }

        /// <summary>窗口剩余 tick；未开工返回 -1，用于检视与调试。</summary>
        public int FxWindowTicksLeft
        {
            get
            {
                if (activeActivity == null || fxStartTick < 0 || Find.TickManager == null)
                {
                    return -1;
                }

                return Mathf.Max(0, FxWindowTicks - (Find.TickManager.TicksGame - fxStartTick));
            }
        }

        public CompProperties_AerospaceFacility FacilityProps =>
            (CompProperties_AerospaceFacility)props;

        public bool IsRunning => activeActivity != null;

        public AerospaceActivityDef? ActiveActivity => activeActivity;

        public float WorkLeft => workLeft;

        public float TotalWork => totalWork;

        public float Progress01 => AerospaceProgramRules.GetProgress01(workLeft, totalWork);

        /// <summary>连线中的试车控制台；未连线或已销毁返回 null。</summary>
        public Comp_AerospaceConsole? LinkedConsole
        {
            get
            {
                if (linkedConsoleThing == null || linkedConsoleThing.Destroyed)
                {
                    return null;
                }

                return linkedConsoleThing.TryGetComp<Comp_AerospaceConsole>();
            }
        }

        /// <summary>由控制台侧写入/清空连线。</summary>
        internal void SetConsoleLink(Thing? console)
        {
            linkedConsoleThing = console;
        }

        /// <summary>试车失败（控制台被拆/被毁、试车台被拆/被毁）：清零进度，燃料不退、不发数据。</summary>
        public void FailTest(string failReasonKey)
        {
            if (activeActivity == null)
            {
                return;
            }

            string label = activeActivity.LabelCap;
            activeActivity = null;
            workLeft = 0f;
            totalWork = 0f;
            StopLoopSound();
            smokeAccumulator = 0f;
            fxStartTick = -1;
            Messages.Message(
                failReasonKey.Translate(label),
                new LookTargets(parent),
                MessageTypeDefOf.NegativeEvent,
                historical: false);
        }


        /// <summary>
        /// 特效只走"研究员第一次动手后的前 5000 tick"。窗口内冒烟、注热、灼伤、播轰鸣；
        /// 窗口结束（或还没开工）就全部停掉，进度仍由 JobDriver 继续推进。
        /// </summary>
        public override void CompTick()
        {
            base.CompTick();
            devTickCount++;

            if (activeActivity == null || FacilityProps.kind != AerospaceFacilityKind.TestStand)
            {
                StopLoopSound();
                return;
            }

            if (parent == null || !parent.Spawned || parent.Map == null)
            {
                StopLoopSound();
                return;
            }

            if (!FxWindowActive)
            {
                StopLoopSound();
                return;
            }

            AerospaceActivityDef activity = activeActivity;
            Map map = parent.Map;
            float progress = Progress01;

            if (activity.testStandSmokeIntensity > 0f)
            {
                smokeAccumulator += EngineTestHazardMath.SmokeRateAt(
                    progress,
                    activity.testStandSmokeIntensity * EngineTestHazardFx.SmokePuffsPerTickAtFullIntensity);
                int puffs = (int)smokeAccumulator;
                if (puffs > 0)
                {
                    smokeAccumulator -= puffs;
                    EngineTestHazardFx.ThrowRunningExhaust(map, parent, activity, progress, puffs);
                }
            }

            if (activity.testStandHeatRadius > 0f && parent.IsHashIntervalTick(EngineTestHazardFx.HeatIntervalTicks))
            {
                EngineTestHazardFx.ApplyHeatHazard(map, parent, activity);
            }

            MaintainLoopSound();
        }

        private void MaintainLoopSound()
        {
            if (loopSound != null && !loopSound.Ended)
            {
                loopSound.Maintain();
                return;
            }

            loopSound = SoundDefOf.Gravship_RetroThruster_Loop.TrySpawnSustainer(
                SoundInfo.InMap(new TargetInfo(parent.Position, parent.Map)));
            loopSound?.Maintain();
        }

        private void StopLoopSound()
        {
            if (loopSound == null)
            {
                return;
            }

            loopSound.End();
            loopSound = null;
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            StopLoopSound();
            HandleStandLost();
        }

        public override void PostDestroy(DestroyMode mode, Map previousMap)
        {
            base.PostDestroy(mode, previousMap);
            StopLoopSound();
            HandleStandLost();
        }

        /// <summary>试车台被拆/被毁：正在试车则判失败，并清掉控制台侧的引用。</summary>
        private void HandleStandLost()
        {
            if (activeActivity != null)
            {
                FailTest("DMSNF_AerospaceProgram_TestFailedStand");
            }

            Comp_AerospaceConsole? console = LinkedConsole;
            if (console != null && console.LinkedStand == this)
            {
                console.ClearStandLink();
            }

            linkedConsoleThing = null;
        }


        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Defs.Look(ref activeActivity, "dmsnfAerospaceActiveActivity");
            Scribe_Values.Look(ref workLeft, "dmsnfAerospaceWorkLeft", 0f);
            Scribe_Values.Look(ref totalWork, "dmsnfAerospaceTotalWork", 0f);
            Scribe_References.Look(ref linkedConsoleThing, "dmsnfFacilityLinkedConsole");
            Scribe_Values.Look(ref fxStartTick, "dmsnfFxStartTick", -1);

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
            smokeAccumulator = 0f;
            fxStartTick = -1;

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

            // 研究员第一次动手：从这里开始算 5000 tick 的特效窗口，并放第一次点火爆发。
            if (fxStartTick < 0)
            {
                fxStartTick = Find.TickManager.TicksGame;
                if (FacilityProps.kind == AerospaceFacilityKind.TestStand
                    && parent.Spawned
                    && parent.Map != null)
                {
                    EngineTestHazardFx.SpawnIgnitionBurst(parent.Map, parent, activeActivity);
                }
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
            fxStartTick = -1;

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

            StopLoopSound();
            smokeAccumulator = 0f;

            if (parent.Spawned && parent.Map != null)
            {
                if (FacilityProps.kind == AerospaceFacilityKind.LaunchPad && parent is Building building)
                {
                    // 发射台有燃料口，可复用发射烟尘。
                    parent.Map.GetComponent<MapComponent_DMSNFLaunchBlastFX>()?.ScheduleBlast(building);
                }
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
            StopLoopSound();
            smokeAccumulator = 0f;
            fxStartTick = -1;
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

            if (FacilityProps.kind == AerospaceFacilityKind.TestStand)
            {
                Comp_AerospaceConsole? console = LinkedConsole;
                builder.AppendLine(console == null
                    ? "DMSNF_AerospaceProgram_InspectNoConsole".Translate().ToString()
                    : "DMSNF_AerospaceProgram_InspectConsole".Translate(console.parent.Label).ToString());
            }

            if (DebugSettings.ShowDevGizmos && activeActivity != null)
            {
                // 临时诊断：确认 CompTick 是否进了特效窗口（验收后删除）。
                builder.AppendLine("DEV: fxStart=" + fxStartTick + " / left=" + FxWindowTicksLeft
                    + " / compTicks=" + devTickCount);
            }

            return builder.ToString().TrimEndNewlines();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            // 试车台的「空天计划」入口移到控制台上（人不在台边操作），发射台保留只读窗口。
            if (FacilityProps.kind == AerospaceFacilityKind.LaunchPad)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DMSNF_AerospaceProgram_Gizmo".Translate(),
                    defaultDesc = "DMSNF_AerospaceProgram_GizmoDesc".Translate(),
                    icon = CompLaunchable.LaunchCommandTex,
                    action = () => Find.WindowStack.Add(new Dialog_AerospaceProgram(this))
                };
            }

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
