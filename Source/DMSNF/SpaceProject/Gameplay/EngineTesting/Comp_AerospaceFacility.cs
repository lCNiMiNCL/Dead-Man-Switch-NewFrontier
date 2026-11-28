using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using DMSNF.SpaceProject;
using DMSNF.SpaceProject.LaunchComplex;
using DMSNF.SpaceProject.Program;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>
    /// 空天计划设施。试车台分四步走：选定试车与装药 → 研究员加注工质 → 操纵台下令 → 试车推进。
    /// 发射台只展示 PFL/原版飞行事件产生的活动，不提供开始入口。
    /// 工质不留在建筑里：加注进来的是这一次试车的装药，试车结束或取消就没了。
    /// </summary>
    public sealed class Comp_AerospaceFacility : ThingComp
    {
        /// <summary>已选定、尚未点火的试车。</summary>
        private AerospaceActivityDef? stagedActivity;

        /// <summary>本次装药倍率（工质加入量）。</summary>
        private float stagedCharge = 1f;

        /// <summary>已加注进来的工质量。</summary>
        private int loadedFuel;

        /// <summary>已搬进台体的整备用钢（和工质一样：试车结束/取消即消失或掉回地面）。</summary>
        private int loadedSteel;

        /// <summary>已搬进台体的整备零部件。</summary>
        private int loadedComponents;

        /// <summary>进行中的试车；空表示没有在试车。</summary>
        private AerospaceActivityDef? activeActivity;

        /// <summary>进行中试车的装药倍率（开工时从 stagedCharge 抄过来）。</summary>
        private float activeCharge = 1f;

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

        /// <summary>已掷中、待兑现的事故类型。</summary>
        private EngineTestAccidentType pendingAccident = EngineTestAccidentType.None;

        /// <summary>事故兑现的 tick；-1 表示没有待兑现事故。</summary>
        private int accidentAtTick = -1;

        /// <summary>
        /// 特效与环境的持续窗口：从研究员第一次动手算 5000 tick（2 游戏小时）。
        /// 窗口内冒烟、注热、灼伤、循环轰鸣；窗口结束后全部关停，只剩研究员继续推进。
        /// </summary>
        private const int FxWindowTicks = 5000;

        public CompProperties_AerospaceFacility FacilityProps =>
            (CompProperties_AerospaceFacility)props;

        // ---------------------------------------------------------------- 状态

        public bool IsRunning => activeActivity != null;

        public AerospaceActivityDef? ActiveActivity => activeActivity;

        public float WorkLeft => workLeft;

        public float TotalWork => totalWork;

        public float Progress01 => AerospaceProgramRules.GetProgress01(workLeft, totalWork);

        /// <summary>已选定试车但还没点火。</summary>
        public bool IsStaged => stagedActivity != null;

        public AerospaceActivityDef? StagedActivity => stagedActivity;

        public float StagedCharge => stagedCharge;

        public int LoadedFuel => loadedFuel;

        /// <summary>已搬进台体的整备用钢。</summary>
        public int LoadedSteel => loadedSteel;

        /// <summary>已搬进台体的整备零部件。</summary>
        public int LoadedComponents => loadedComponents;

        /// <summary>本次试车需要的工质量；没有选定试车时为 0。</summary>
        public int RequiredFuel => stagedActivity == null
            ? 0
            : AerospaceProgramRules.RequiredFuel(stagedActivity.fuelCost, stagedCharge);

        /// <summary>工质与整备全部到位（或本次试车不需要）。</summary>
        public bool IsFullyLoaded => stagedActivity != null
            && AerospaceProgramRules.IsFullyLoaded(loadedFuel, RequiredFuel)
            && loadedSteel >= RequiredSteel
            && loadedComponents >= RequiredComponents;

        /// <summary>本次试车点火时要消耗的钢；没有选定试车时为 0。</summary>
        public int RequiredSteel => stagedActivity?.steelCost ?? 0;

        /// <summary>本次试车点火时要消耗的零部件；没有选定试车时为 0。</summary>
        public int RequiredComponents => stagedActivity?.componentCost ?? 0;

        /// <summary>某物料本次需要多少（工质 / 钢 / 零部件三种）。</summary>
        public int RequiredOf(ThingDef def)
        {
            if (def == FacilityProps.fuelDef)
            {
                return RequiredFuel;
            }

            if (def == ThingDefOf.Steel)
            {
                return RequiredSteel;
            }

            return def == ThingDefOf.ComponentIndustrial ? RequiredComponents : 0;
        }

        /// <summary>某物料已经装进台体多少。</summary>
        public int LoadedOf(ThingDef def)
        {
            if (def == FacilityProps.fuelDef)
            {
                return LoadedFuel;
            }

            if (def == ThingDefOf.Steel)
            {
                return LoadedSteel;
            }

            return def == ThingDefOf.ComponentIndustrial ? LoadedComponents : 0;
        }

        /// <summary>加注/整备总进度：工质、钢、零部件三者里最慢的那个。</summary>
        public float LoadProgress01
        {
            get
            {
                if (stagedActivity == null)
                {
                    return 0f;
                }

                float progress = 1f;
                if (RequiredFuel > 0)
                {
                    progress = Mathf.Min(progress, (float)loadedFuel / RequiredFuel);
                }

                if (RequiredSteel > 0)
                {
                    progress = Mathf.Min(progress, (float)loadedSteel / RequiredSteel);
                }

                if (RequiredComponents > 0)
                {
                    progress = Mathf.Min(progress, (float)loadedComponents / RequiredComponents);
                }

                return Mathf.Clamp01(progress);
            }
        }

        /// <summary>台体当前是否被屋顶覆盖（只在开始试车时检查一次）。</summary>
        public bool IsRoofed => parent != null
            && parent.Spawned
            && parent.Map != null
            && RoofUtility.IsAnyCellUnderRoof(parent);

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

        // ---------------------------------------------------------------- 准备阶段

        /// <summary>选定试车与装药。已有试车在跑或被延误时拒绝。</summary>
        public bool TryStage(AerospaceActivityDef activity, float charge, out string? reason)
        {
            reason = null;
            if (activity == null || FacilityProps.kind != AerospaceFacilityKind.TestStand)
            {
                reason = "DMSNF_AerospaceProgram_NotStartable".Translate().ToString();
                return false;
            }

            if (IsRunning || stagedActivity != null)
            {
                reason = "DMSNF_AerospaceProgram_Busy".Translate().ToString();
                return false;
            }

            if (activity.researchPrerequisite != null && !activity.researchPrerequisite.IsFinished)
            {
                reason = "DMSNF_AerospaceProgram_NeedResearch".Translate(
                    activity.researchPrerequisite.LabelCap).ToString();
                return false;
            }

            stagedActivity = activity;
            stagedCharge = EngineTestAccidentMath.SnapCharge(
                charge,
                FacilityProps.minCharge,
                FacilityProps.maxCharge,
                FacilityProps.chargeStep);
            loadedFuel = 0;
            loadedSteel = 0;
            loadedComponents = 0;
            return true;
        }

        /// <summary>取消准备：已搬进来的工质与整备件按堆掉回地面，可以捡回去。</summary>
        public void CancelStaging()
        {
            if (stagedActivity == null || IsRunning)
            {
                return;
            }

            DropLoadedSupplies();
            stagedActivity = null;
            loadedFuel = 0;
            loadedSteel = 0;
            loadedComponents = 0;
            stagedCharge = 1f;
            AerospaceNotices.StagingCancelled(parent);
        }

        /// <summary>把已装进台体的物料按堆落在台体旁边（工质、钢、零部件各掉各的）。</summary>
        private void DropLoadedSupplies()
        {
            DropLoadedStack(FacilityProps.fuelDef, loadedFuel);
            DropLoadedStack(ThingDefOf.Steel, loadedSteel);
            DropLoadedStack(ThingDefOf.ComponentIndustrial, loadedComponents);
            loadedFuel = 0;
            loadedSteel = 0;
            loadedComponents = 0;
        }

        private void DropLoadedStack(ThingDef? def, int amount)
        {
            if (def == null || amount <= 0 || parent == null || !parent.Spawned || parent.Map == null)
            {
                return;
            }

            int remaining = amount;
            int stackLimit = Mathf.Max(1, def.stackLimit);
            IntVec3 cell = parent.InteractionCell;
            Map map = parent.Map;
            while (remaining > 0)
            {
                int count = Mathf.Min(remaining, stackLimit);
                Thing stack = ThingMaker.MakeThing(def);
                stack.stackCount = count;
                if (!GenPlace.TryPlaceThing(stack, cell, map, ThingPlaceMode.Near))
                {
                    break;
                }

                remaining -= count;
            }
        }

        /// <summary>研究员装填一趟工质；返回实际收下的数量。</summary>
        public int AddLoadedFuel(int amount)
        {
            if (stagedActivity == null || amount <= 0)
            {
                return 0;
            }

            int missing = RequiredFuel - loadedFuel;
            if (missing <= 0)
            {
                return 0;
            }

            int accepted = Mathf.Min(amount, missing);
            bool wasLoaded = IsFullyLoaded;
            loadedFuel += accepted;

            if (!wasLoaded && IsFullyLoaded)
            {
                AerospaceNotices.FuelLoaded(parent, stagedActivity.LabelCap);
            }

            return accepted;
        }

        /// <summary>研究员搬进一趟钢；返回实际收下的数量。</summary>
        public int AddLoadedSteel(int amount)
        {
            if (stagedActivity == null || amount <= 0)
            {
                return 0;
            }

            int missing = RequiredSteel - loadedSteel;
            if (missing <= 0)
            {
                return 0;
            }

            int accepted = Mathf.Min(amount, missing);
            bool wasLoaded = IsFullyLoaded;
            loadedSteel += accepted;

            if (!wasLoaded && IsFullyLoaded)
            {
                AerospaceNotices.FuelLoaded(parent, stagedActivity.LabelCap);
            }

            return accepted;
        }

        /// <summary>研究员搬进一趟零部件；返回实际收下的数量。</summary>
        public int AddLoadedComponents(int amount)
        {
            if (stagedActivity == null || amount <= 0)
            {
                return 0;
            }

            int missing = RequiredComponents - loadedComponents;
            if (missing <= 0)
            {
                return 0;
            }

            int accepted = Mathf.Min(amount, missing);
            bool wasLoaded = IsFullyLoaded;
            loadedComponents += accepted;

            if (!wasLoaded && IsFullyLoaded)
            {
                AerospaceNotices.FuelLoaded(parent, stagedActivity.LabelCap);
            }

            return accepted;
        }

        /// <summary>
        /// 研究员搬进来的一整堆任意试车物料：工质、钢、零部件都走这里，
        /// 由物品 Def 分派到对应的计数上（搬运作业链只认「缺什么搬什么」）。
        /// </summary>
        public int AddLoadedSupply(Thing stack)
        {
            if (stack == null)
            {
                return 0;
            }

            ThingDef def = stack.def;
            if (def == FacilityProps.fuelDef)
            {
                return AddLoadedFuel(stack.stackCount);
            }

            if (def == ThingDefOf.Steel)
            {
                return AddLoadedSteel(stack.stackCount);
            }

            if (def == ThingDefOf.ComponentIndustrial)
            {
                return AddLoadedComponents(stack.stackCount);
            }

            return 0;
        }

        // ---------------------------------------------------------------- 开始与推进

        /// <summary>操纵台下令开始：检查研究、屋顶与加注状态。</summary>
        public bool TryStart(out string? reason)
        {
            reason = null;
            if (stagedActivity == null)
            {
                reason = "DMSNF_AerospaceProgram_NoStaged".Translate().ToString();
                return false;
            }

            if (!parent.Spawned || parent.Faction != Faction.OfPlayer)
            {
                reason = "DMSNF_AerospaceProgram_NotStartable".Translate().ToString();
                return false;
            }

            if (IsRunning)
            {
                reason = "DMSNF_AerospaceProgram_Busy".Translate().ToString();
                return false;
            }

            if (IsRoofed)
            {
                reason = "DMSNF_AerospaceProgram_Roofed".Translate().ToString();
                return false;
            }

            if (!IsFullyLoaded)
            {
                reason = loadedFuel < RequiredFuel
                    ? "DMSNF_AerospaceProgram_NotLoaded".Translate(loadedFuel, RequiredFuel).ToString()
                    : "DMSNF_AerospaceProgram_NotSupplied".Translate().ToString();
                return false;
            }

            activeActivity = stagedActivity;
            activeCharge = stagedCharge;
            totalWork = Mathf.Max(1f, activeActivity!.workAmount);
            workLeft = totalWork;
            smokeAccumulator = 0f;
            fxStartTick = -1;
            pendingAccident = EngineTestAccidentType.None;
            accidentAtTick = -1;

            // 工质与整备件都是搬进台体的实物：点火时清零，等于这一炉烧掉了。
            stagedActivity = null;
            loadedFuel = 0;
            loadedSteel = 0;
            loadedComponents = 0;
            stagedCharge = 1f;

            Messages.Message(
                "DMSNF_AerospaceProgram_Started".Translate(activeActivity.LabelCap),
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

            // 研究员第一次动手：从这里开始算 5000 tick 的特效窗口，放第一次点火爆发，并掷事故。
            if (fxStartTick < 0)
            {
                fxStartTick = Find.TickManager.TicksGame;
                if (FacilityProps.kind == AerospaceFacilityKind.TestStand
                    && parent.Spawned
                    && parent.Map != null)
                {
                    EngineTestHazardFx.SpawnIgnitionBurst(parent.Map, parent, activeActivity);
                    RollAccident();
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

            float charge = activeCharge;
            ClearRunningState();

            float awarded = AerospaceProgramUtility.CompleteActivity(activity, charge);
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

            if (parent.Spawned && parent.Map != null
                && FacilityProps.kind == AerospaceFacilityKind.LaunchPad
                && parent is Building building)
            {
                // 发射台有燃料口，可复用发射烟尘。
                parent.Map.GetComponent<MapComponent_DMSNFLaunchBlastFX>()?.ScheduleBlast(building);
            }
        }

        /// <summary>试车失败（控制台被拆/被毁、试车台被拆/被毁）：清零进度，工质不退、不发数据。</summary>
        public void FailTest(string failReasonKey)
        {
            if (activeActivity == null)
            {
                return;
            }

            string label = activeActivity.LabelCap;
            ClearRunningState();
            Messages.Message(
                failReasonKey.Translate(label),
                new LookTargets(parent),
                MessageTypeDefOf.NegativeEvent,
                historical: false);
        }

        /// <summary>玩家在窗口里取消进行中的试车。</summary>
        public void Cancel()
        {
            if (activeActivity == null)
            {
                return;
            }

            string label = activeActivity.LabelCap;
            ClearRunningState();
            Messages.Message(
                "DMSNF_AerospaceProgram_Cancelled".Translate(label),
                new LookTargets(parent),
                MessageTypeDefOf.NeutralEvent,
                historical: false);
        }

        private void ClearRunningState()
        {
            activeActivity = null;
            activeCharge = 1f;
            workLeft = 0f;
            totalWork = 0f;
            fxStartTick = -1;
            smokeAccumulator = 0f;
            pendingAccident = EngineTestAccidentType.None;
            accidentAtTick = -1;
            StopLoopSound();
        }

        // ---------------------------------------------------------------- 事故

        /// <summary>点火时掷一次：装药越高越容易出事。</summary>
        private void RollAccident()
        {
            EngineTestAccidentType type = EngineTestAccidentMath.RollAccident(Rand.Value, activeCharge);
            if (type == EngineTestAccidentType.None)
            {
                return;
            }

            pendingAccident = type;
            accidentAtTick = Find.TickManager.TicksGame + DelayForAccident(type);
        }

        private static int DelayForAccident(EngineTestAccidentType type)
        {
            switch (type)
            {
                case EngineTestAccidentType.Fire:
                    return Rand.RangeInclusive(60, 300);
                case EngineTestAccidentType.Explosion:
                    return Rand.RangeInclusive(300, 900);
                default:
                    return Rand.RangeInclusive(900, 1500);
            }
        }

        private void ResolvePendingAccident()
        {
            EngineTestAccidentType type = pendingAccident;
            pendingAccident = EngineTestAccidentType.None;
            accidentAtTick = -1;
            ApplyAccident(type);
        }

        /// <summary>兑现一次事故：表现 + 中断试车 + 信件。DevMode 按键也走这里。</summary>
        private void ApplyAccident(EngineTestAccidentType type)
        {
            if (type == EngineTestAccidentType.None || activeActivity == null)
            {
                return;
            }

            Map? map = parent.Spawned ? parent.Map : null;
            if (map == null)
            {
                ClearRunningState();
                return;
            }

            float charge = activeCharge;
            string label = activeActivity.LabelCap;
            switch (type)
            {
                case EngineTestAccidentType.Fire:
                    EngineTestAccidentFx.StartFire(map, parent);
                    break;
                case EngineTestAccidentType.Explosion:
                    EngineTestAccidentFx.Explode(map, parent, charge);
                    break;
                default:
                    EngineTestAccidentFx.Separate(map, parent, FacilityProps.wreckDef);
                    break;
            }

            ClearRunningState();
            AerospaceNotices.Accident(parent, label, type);
        }

        // ---------------------------------------------------------------- Tick

        public override void CompTick()
        {
            base.CompTick();

            if (parent == null || !parent.Spawned || parent.Map == null)
            {
                StopLoopSound();
                return;
            }

            int now = Find.TickManager.TicksGame;

            if (accidentAtTick >= 0 && now >= accidentAtTick)
            {
                ResolvePendingAccident();
            }

            if (activeActivity == null || FacilityProps.kind != AerospaceFacilityKind.TestStand)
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

            stagedActivity = null;
            loadedFuel = 0;
            loadedSteel = 0;
            loadedComponents = 0;

            Comp_AerospaceConsole? console = LinkedConsole;
            if (console != null && console.LinkedStand == this)
            {
                console.ClearStandLink();
            }

            linkedConsoleThing = null;
        }

        // ---------------------------------------------------------------- 存读档

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Defs.Look(ref stagedActivity, "dmsnfAerospaceStagedActivity");
            Scribe_Values.Look(ref stagedCharge, "dmsnfAerospaceStagedCharge", 1f);
            Scribe_Values.Look(ref loadedFuel, "dmsnfAerospaceLoadedFuel", 0);
            Scribe_Values.Look(ref loadedSteel, "dmsnfAerospaceLoadedSteel", 0);
            Scribe_Values.Look(ref loadedComponents, "dmsnfAerospaceLoadedComponents", 0);
            Scribe_Defs.Look(ref activeActivity, "dmsnfAerospaceActiveActivity");
            Scribe_Values.Look(ref activeCharge, "dmsnfAerospaceActiveCharge", 1f);
            Scribe_Values.Look(ref workLeft, "dmsnfAerospaceWorkLeft", 0f);
            Scribe_Values.Look(ref totalWork, "dmsnfAerospaceTotalWork", 0f);
            Scribe_References.Look(ref linkedConsoleThing, "dmsnfFacilityLinkedConsole");
            Scribe_Values.Look(ref fxStartTick, "dmsnfFxStartTick", -1);
            Scribe_Values.Look(ref pendingAccident, "dmsnfPendingAccident", EngineTestAccidentType.None);
            Scribe_Values.Look(ref accidentAtTick, "dmsnfAccidentAtTick", -1);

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

            if (stagedActivity == null)
            {
                loadedFuel = 0;
                loadedSteel = 0;
                loadedComponents = 0;
            }
        }

        // ---------------------------------------------------------------- 查询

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

        /// <summary>该设施是否允许玩家选定此活动。</summary>
        public bool CanStart(AerospaceActivityDef? activity)
        {
            return activity != null
                && FacilityProps.kind == AerospaceFacilityKind.TestStand
                && activity.source == AerospaceActivitySource.TestStand;
        }

        // ---------------------------------------------------------------- UI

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
            else if (stagedActivity != null)
            {
                builder.AppendLine("DMSNF_AerospaceProgram_InspectLoading".Translate(
                    stagedActivity.LabelCap,
                    loadedFuel,
                    RequiredFuel));

                if (RequiredSteel > 0 || RequiredComponents > 0)
                {
                    builder.AppendLine("DMSNF_AerospaceProgram_InspectFixture".Translate(
                        ThingDefOf.Steel.LabelCap,
                        loadedSteel,
                        RequiredSteel,
                        ThingDefOf.ComponentIndustrial.LabelCap,
                        loadedComponents,
                        RequiredComponents));
                }
            }

            if (FacilityProps.kind == AerospaceFacilityKind.TestStand)
            {
                Comp_AerospaceConsole? console = LinkedConsole;
                builder.AppendLine(console == null
                    ? "DMSNF_AerospaceProgram_InspectNoConsole".Translate().ToString()
                    : "DMSNF_AerospaceProgram_InspectConsole".Translate(console.parent.Label).ToString());
            }

            return builder.ToString().TrimEndNewlines();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer || !DebugSettings.ShowDevGizmos)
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

                yield return AccidentCommand("DEV: 火灾", EngineTestAccidentType.Fire);
                yield return AccidentCommand("DEV: 爆炸", EngineTestAccidentType.Explosion);
                yield return AccidentCommand("DEV: 脱落", EngineTestAccidentType.Separation);
            }

            if (stagedActivity != null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "DEV: 加满试车物料",
                    action = () =>
                    {
                        AddLoadedFuel(RequiredFuel);
                        AddLoadedSteel(RequiredSteel);
                        AddLoadedComponents(RequiredComponents);
                    }
                };
            }
        }

        private Command_Action AccidentCommand(string label, EngineTestAccidentType type)
        {
            return new Command_Action
            {
                defaultLabel = label,
                action = () => ApplyAccident(type)
            };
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
