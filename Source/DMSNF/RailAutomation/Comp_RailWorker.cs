using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF
{
    public class CompProperties_RailWorker : CompProperties
    {
        public CompProperties_RailWorker()
        {
            compClass = typeof(CompRailWorker);
        }
    }

    /// <summary>
    /// 「干活地板」：命令式执行，不做周期扫描——只在"刚踏入一格"或"刚干完一票"时看活。
    /// 触发时若脚下是干活地板，就看相邻工作台有没有活：有就开工（开工后轨道让位、原地干完），
    /// 没有就什么都不做、继续被轨道带走。
    ///
    /// **两套派单方式，按台子类型与 Retrofit 门禁自动选**：
    /// ①普通工作台（原版/大多数 mod，以及未进自动化名单的普通台）：走 <see cref="JobDriver_DoStagedBill"/>——
    ///   配料只从绑定在这台台子上的收料仓（可多个）里取，不去地图上找料、也不搬运；凑不齐就不接这单。
    /// ②Fortified 半自动台（<see cref="Fortified.Building_WorkTableAutonomous"/>）：由
    ///   <see cref="JobDriver_OperateAutonomousBench"/> 喂料 + `StartBill`，再按台子自己的账本推进。
    ///   - DMS 原生生产设施（不在 AutomatableWorkbenchSettings 名单内）：允许，河姆渡替它推 tick；
    ///   - 被 XML 静态转成 Fortified 的自动化工作台（TableMachining / FabricationBench 等）：**必须
    ///     已安装自动化改装**；没装则直接拒绝派单，避免绕过 Retrofit 门禁。
    /// </summary>
    public class CompRailWorker : ThingComp
    {
        private static readonly IntVec3[] AdjacentOffsets =
        {
            new IntVec3(0, 0, 0),
            new IntVec3(0, 0, 1),
            new IntVec3(0, 0, -1),
            new IntVec3(1, 0, 0),
            new IntVec3(-1, 0, 0)
        };

        private IntVec3 lastCell;
        private bool hasLastCell;
        private bool hadJob;
        private string? lastFailReason;

        // 开发者模式下的失败原因播报：同一条原因只播一次，避免刷屏。
        // 这套系统出问题时机械体往往"绕开工作台转圈"，玩家看不到检视面板上的原因，只能靠日志。
        private string? lastLoggedFailReason;

        // "派了单又马上结束"的退避：同一台台子在这个窗口内被再次派单，说明任务起来就死了
        // （启动失败、立刻失败条件之类），继续派只会把机械体钉在原地反复"站立"。
        private const int DispatchLoopWindowTicks = 120;
        private const int DispatchBackoffTicks = 600;
        private Thing? lastDispatchBench;
        private int lastDispatchTick;
        private Thing? backedOffBench;
        private int backedOffUntilTick;

        // "开动一下就够"的任务（半自动台/自动化台）做完之后，机械体还站在同一格上；
        // 这时**不该**再原地找活，否则它会一份接一份地站起来（表现为"反复站立中"）。
        // 记下这次开动所在的格子，站完就闭嘴等轨道把它带走；踏入新格才算翻篇。
        private IntVec3 kickOffCell;
        private bool kickOffPending;

        /// <summary>驱动那边开动完一站，就通知这里"本格别再找活"，让轨道把机械体带走。</summary>
        public void NotifyKickOffFinished(IntVec3 cell)
        {
            kickOffCell = cell;
            kickOffPending = true;
        }

        public override void CompTick()
        {
            if (!(parent is Pawn pawn))
            {
                return;
            }

            if (!pawn.Spawned || pawn.Dead || pawn.Downed)
            {
                return;
            }

            IntVec3 cell = pawn.Position;
            bool enteredNewCell = !hasLastCell || cell != lastCell;
            lastCell = cell;
            hasLastCell = true;

            // 踏入新格 = 上一次开动翻篇（下一格要再看活就正常看）
            if (enteredNewCell)
            {
                kickOffPending = false;
            }

            bool hasJob = pawn.jobs != null && pawn.jobs.curJob != null;
            bool jobJustEnded = hadJob && !hasJob;
            hadJob = hasJob;

            // 刚开动完还杵在同一格：这次"干完一票"不算触发，让轨道把人带走（不再原地接活）
            if (jobJustEnded && kickOffPending && cell == kickOffCell)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("开动完毕：" + pawn.LabelShortCap + " 等轨道带走（" + cell + "）");
                }
                return;
            }

            // 只在"刚踏入一格"或"刚干完一票"时看活，不做周期性扫描
            if (!enteredNewCell && !jobJustEnded)
            {
                return;
            }

            if (hasJob)
            {
                return;
            }

            // 满手时不开工：手上拿着东西去干活，取料/放料的 toil 会出错
            if (pawn.carryTracker.CarriedThing != null)
            {
                lastFailReason = null;
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("跳过一次找活：" + pawn.LabelShortCap + " 手上还拿着东西");
                }
                return;
            }

            if (!RailGrid.TryGetCommand(pawn.Map, cell, out RailCommand command) || !command.work)
            {
                lastFailReason = null;
                return;
            }

            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("触发找活：" + pawn.LabelShortCap + " " + (jobJustEnded ? "刚干完一票" : "踏入新格") + " " + cell);
            }
            TryTakeJob(pawn);

            if (Prefs.DevMode && lastFailReason != null && lastFailReason != lastLoggedFailReason)
            {
                lastLoggedFailReason = lastFailReason;
                Log.Message("[DMSNF] 干活地板没派单：" + pawn.LabelShortCap + " @ " + cell + " —— " + lastFailReason);
            }
        }

        /// <summary>
        /// 选中机械体时显示"为什么没干活"，方便排查（只在它站在干活地板上时显示）。
        /// </summary>
        public override string CompInspectStringExtra()
        {
            if (lastFailReason == null || !(parent is Pawn pawn) || pawn.Map == null)
            {
                return null!;
            }

            if (!RailGrid.TryGetCommand(pawn.Map, pawn.Position, out RailCommand command) || !command.work)
            {
                return null!;
            }

            return "DMSNF_RailWorker_Idle".Translate(lastFailReason).ToString();
        }

        private void TryTakeJob(Pawn pawn)
        {
            Map map = pawn.Map;
            bool sawBench = false;
            string? failReason = null;
            int failPriority = -1;

            bool RememberFail(string? reason, int priority)
            {
                if (reason == null)
                {
                    return false;
                }

                if (failReason != null && priority <= failPriority)
                {
                    return false;
                }

                failReason = reason;
                failPriority = priority;
                return true;
            }

            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = pawn.Position + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    if (!(things[j] is IBillGiver giver))
                    {
                        continue;
                    }

                    sawBench = true;
                    string benchLabel = things[j].LabelShort;

                    // 退避：同一台台子刚派过单、又在这个窗口里被派到，说明任务起来就死了
                    // （启动失败/立刻触发失败条件），再派只会把它自己钉在原地反复"站立"。
                    int nowTick = Find.TickManager.TicksGame;
                    if (things[j] == backedOffBench && nowTick < backedOffUntilTick)
                    {
                        RememberFail("DMSNF_RailWorker_DispatchFailed".Translate(benchLabel).ToString(), 40);
                        continue;
                    }

                    if (things[j] == lastDispatchBench && nowTick - lastDispatchTick < DispatchLoopWindowTicks)
                    {
                        backedOffBench = things[j];
                        backedOffUntilTick = nowTick + DispatchBackoffTicks;
                        if (RailDebugLog.Enabled)
                        {
                            RailDebugLog.Log("派单退避：" + benchLabel + "（任务起来就结束了，先跳过 "
                            + (DispatchBackoffTicks / 60) + " 秒）");
                        }
                        RememberFail("DMSNF_RailWorker_DispatchFailed".Translate(benchLabel).ToString(), 40);
                        continue;
                    }

                    // 先确认这台台子能预约，再起任务——这正是原版工作流程的顺序（WorkGiver 里都先 CanReserve）。
                    // 我们直接 StartJob 的话，驱动者的 TryMakePreToilReservations 会失败：
                    // 原版打红字 "TryMakePreToilReservations() returned false for a non-queued job right after
                    // StartJob(). This should have been checked before."，任务还会带着半个状态跑（curToil = -1）。
                    // 半自动台尤其容易撞上：它常被小人占着（DMS_Operate → FFF_DoAutonomousBill）。
                    if (!pawn.CanReserve(things[j], 1, -1, null, false))
                    {
                        if (RememberFail("DMSNF_RailWorker_BenchBusy".Translate(benchLabel).ToString(), 80))
                        {
                            if (RailDebugLog.Enabled)
                            {
                                RailDebugLog.Log("没活：" + benchLabel + " 已被别人预约");
                            }
                        }

                        continue;
                    }

                    // Fortified 台分两类，不能只看类：
                    // ①可自动化改装的工作台（AutomatableWorkbenchSettings 名单内，如 TableMachining/FabricationBench）：
                    //    必须先由玩家安装「自动化改装」，否则河姆渡不碰它——XML 把这类台的 thingClass 静态改成了
                    //    Fortified 类，类本身不能作为"已自动化"的证据。
                    // ②DMS 原生 Fortified 生产设施（不在名单内）：没有改装门禁，河姆渡按操作员路线喂料 +
                    //    StartBill + 陪它几秒；它们自己不会 tick，由我们替它推账本。
                    if (FortifiedBenchOperator.IsAutonomousBench(things[j]))
                    {
                        if (!FortifiedBenchOperator.CanOperateAutomatically(things[j]))
                        {
                            if (RememberFail("DMSNF_RailWorker_NeedAutomation".Translate(benchLabel).ToString(), 100))
                            {
                                if (RailDebugLog.Enabled)
                                {
                                    RailDebugLog.Log("没活：" + benchLabel + " 没装自动化改装，河姆渡不操作");
                                }
                            }

                            continue;
                        }

                        if (things[j] is Fortified.Building_WorkTableAutonomous fortBench
                            && fortBench.activeBill != null)
                        {
                            // 台上已有单，按"这台现在需不需要河姆渡"分流：
                            // - 已装自动化改装且 prepared：台子自己跑，河姆渡让路；
                            // - 段末 !prepared：任何河姆渡都可以接手 Finish（装载下一段或产出）；
                            // - DMS 原生 Fortified 设施不会自跑：即使 prepared，也要河姆渡替它推 TickInterval。
                            bool selfRunning = FortifiedBenchOperator.HasAutomationRetrofit(things[j]);
                            if (selfRunning && fortBench.prepared)
                            {
                                RememberFail("DMSNF_RailWorker_FortifiedBusy".Translate(benchLabel).ToString(), 75);
                                continue;
                            }

                            if (TryTakeResumeAutonomousJob(pawn, things[j], fortBench, out Job? resumeJob, out string? resumeWhy))
                            {
                                lastFailReason = null;
                                MarkDispatched(things[j]);
                                pawn.jobs.StartJob(resumeJob, JobCondition.InterruptForced);
                                return;
                            }

                            if (RememberFail(resumeWhy, 60))
                            {
                                if (RailDebugLog.Enabled)
                                {
                                    RailDebugLog.Log("没活：" + benchLabel + " —— " + resumeWhy);
                                }
                            }

                            continue;
                        }

                        // 没有 activeBill：才需要从收料仓选一张新单并供料。
                        bool hasContainer = CompFeedContainer.FindAllFor(things[j]).Count > 0;
                        if (!hasContainer)
                        {
                            // 没绑收料仓 → 不派单。
                            //
                            // 早期这里会"退回 Fortified 原流程"，把派单整体交给它的 DMS_Operate 工种去算。
                            // 那套工单是给**小人**写的：机械体在轨道上动不了，接到 HaulToCell 这类任务只会
                            // 立刻失败/原地空转（实机日志：`操作员任务：河姆渡 1 → 机械加工台（HaulToCell，
                            // 无收料仓，走 Fortified 原流程）`）。
                            // 半自动台的料只能由收料仓供，所以这里明确拒绝并给出原因。
                            if (RememberFail("DMSNF_RailWorker_NoContainer".Translate().ToString(), 90))
                            {
                                if (RailDebugLog.Enabled)
                                {
                                    RailDebugLog.Log("没活：" + benchLabel + " 没绑收料仓（本 mod 不替它去地图上搬料）");
                                }
                            }

                            continue;
                        }

                        // 开新单前确认台子能做单（没通电、被暂停、损坏时别接）
                        if (!giver.CurrentlyUsableForBills())
                        {
                            if (RememberFail("DMSNF_RailWorker_BenchNotUsable".Translate(benchLabel).ToString(), 70))
                            {
                                if (RailDebugLog.Enabled)
                                {
                                    RailDebugLog.Log("没活：" + benchLabel + " 当前不可用于做单");
                                }
                            }

                            continue;
                        }

                        if (TryTakeAutonomousJob(pawn, things[j], giver, out Job? autonomousJob, out string? autonomousWhy))
                        {
                            lastFailReason = null;
                            MarkDispatched(things[j]);
                            pawn.jobs.StartJob(autonomousJob, JobCondition.InterruptForced);
                            return;
                        }

                        if (RememberFail(autonomousWhy, 60))
                        {
                            if (RailDebugLog.Enabled)
                            {
                                RailDebugLog.Log("没活：" + benchLabel + " —— " + autonomousWhy);
                            }
                        }

                        continue;
                    }

                    // 台子当前不可用于做单（等收尾、没通电、被暂停……）就别接，免得起了任务立刻被失败条件掐掉
                    if (!giver.CurrentlyUsableForBills())
                    {
                        if (RememberFail("DMSNF_RailWorker_BenchNotUsable".Translate(benchLabel).ToString(), 70))
                        {
                            if (RailDebugLog.Enabled)
                            {
                                RailDebugLog.Log("没活：" + benchLabel + " 当前不可用于做单");
                            }
                        }

                        continue;
                    }

                    if (TryTakeResumeJob(pawn, things[j], benchLabel))
                    {
                        lastFailReason = null;
                        MarkDispatched(things[j]);
                        return;
                    }

                    if (TryTakeStagedJob(pawn, things[j], giver, out Job? staged, out string? why))
                    {
                        lastFailReason = null;
                        MarkDispatched(things[j]);
                        pawn.jobs.StartJob(staged, JobCondition.InterruptForced);
                        return;
                    }

                    if (RememberFail(why, 60))
                    {
                        if (RailDebugLog.Enabled)
                        {
                            RailDebugLog.Log("没活：" + benchLabel + " —— " + why);
                        }
                    }
                }
            }

            lastFailReason = sawBench
                ? failReason
                : "DMSNF_RailWorker_NoBench".Translate().ToString();
            if (!sawBench)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("没活：干活地板周围没有工作台");
                }
            }
        }

        /// <summary>
        /// 续做被撂下的未完成品：原版只认"创建者本人"，所以只有同一台机械体能接着做。
        /// </summary>
        private bool TryTakeResumeJob(Pawn pawn, Thing bench, string benchLabel)
        {
            if (!(bench is IBillGiver giver) || giver.BillStack == null)
            {
                return false;
            }

            List<Bill> bills = giver.BillStack.Bills;
            for (int i = 0; i < bills.Count; i++)
            {
                if (!(bills[i] is Bill_ProductionWithUft uftBill) || uftBill.BoundUft == null)
                {
                    continue;
                }

                UnfinishedThing uft = uftBill.BoundUft;
                if (uft.Creator != pawn || uft.Destroyed || !uft.Spawned)
                {
                    continue;
                }

                Job job = JobMaker.MakeJob(DMSNF_RailDefOf.DMSNF_DoStagedBill, bench);
                job.bill = uftBill;
                job.SetTarget(TargetIndex.B, uft);
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("续做：" + pawn.LabelShortCap + " 在 " + benchLabel + " 接着做自己的未完成品");
                }
                pawn.jobs.StartJob(job, JobCondition.InterruptForced);
                return true;
            }

            return false;
        }

        /// <summary>记下"刚给这台台子派过单"，用于检测"派了单就秒结束"的循环。</summary>
        private void MarkDispatched(Thing bench)
        {
            lastDispatchBench = bench;
            lastDispatchTick = Find.TickManager.TicksGame;
        }

        /// <summary>
        /// Fortified 台已有 activeBill 时的"收尾 / 续推"任务：不再要求收料仓或新配料。
        /// - `!prepared`：任何河姆渡都可以接手 Finish，装载下一段或产出；
        /// - `prepared` 且台子不自跑（DMS 原生设施）：河姆渡替它推 TickInterval。
        /// </summary>
        private bool TryTakeResumeAutonomousJob(Pawn pawn, Thing bench,
            Fortified.Building_WorkTableAutonomous fortBench, out Job? job, out string? why)
        {
            job = null;
            why = null;
            if (fortBench.activeBill == null)
            {
                why = "DMSNF_RailWorker_NoDoable".Translate().ToString();
                return false;
            }

            Job operate = JobMaker.MakeJob(DMSNF_RailDefOf.DMSNF_OperateAutonomousBench, bench);
            operate.bill = fortBench.activeBill;

            string mode = fortBench.prepared ? "续推" : "收尾";
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log(mode + "半自动台：" + pawn.LabelShortCap + " → " + bench.LabelShort
                + "（" + (fortBench.activeBill.recipe?.label ?? "?") + "）");
            }
            if (Prefs.DevMode)
            {
                Log.Message("[DMSNF] 已派单（半自动台·" + mode + "）：" + pawn.LabelShortCap + " → "
                    + bench.LabelShort + "（" + (fortBench.activeBill.recipe?.label ?? "?") + "）");
            }

            job = operate;
            return true;
        }

        /// <summary>
        /// Fortified 半自动台：料从绑定收料仓直接转进台子，然后由我们自己的驱动启动并推进台子自己的账本
        /// （`StartBill` / `TickInterval` / `Finish`，见 <see cref="JobDriver_OperateAutonomousBench"/>）。
        /// 只用于 activeBill == null 的新单。
        /// </summary>
        private bool TryTakeAutonomousJob(Pawn pawn, Thing bench, IBillGiver giver, out Job? job, out string? why)
        {
            job = null;
            if (!TrySelectStagedBill(pawn, bench, giver, out Bill? bill, out List<ThingCount>? chosen, out why))
            {
                return false;
            }

            Job operate = JobMaker.MakeJob(DMSNF_RailDefOf.DMSNF_OperateAutonomousBench, bench);
            operate.bill = bill;
            FillIngredientQueue(operate, chosen!);

            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("操作员（收料仓供料）：" + bill!.recipe.label + " ← 收料仓，"
                + pawn.LabelShortCap + " 去操作 " + bench.LabelShort);
            }
            if (Prefs.DevMode)
            {
                Log.Message("[DMSNF] 已派单（半自动台）：" + pawn.LabelShortCap + " → " + bench.LabelShort
                    + "（" + bill!.recipe.label + "，料 " + chosen!.Count + " 项）");
            }

            job = operate;
            return true;
        }

        /// <summary>
        /// 新开一单（普通工作台）：配料必须能从这台台子绑定的收料仓（可多个）里凑齐，否则不接（不去地图上搬）。
        /// 配料只记账成"已就位"（job.placedThings），台子照旧走原版配方 toil。
        /// </summary>
        private bool TryTakeStagedJob(Pawn pawn, Thing bench, IBillGiver giver, out Job? job, out string? why)
        {
            job = null;
            if (!TrySelectStagedBill(pawn, bench, giver, out Bill? bill, out List<ThingCount>? chosen, out why))
            {
                return false;
            }

            Job staged = JobMaker.MakeJob(DMSNF_RailDefOf.DMSNF_DoStagedBill, bench);
            staged.bill = bill;

            // 配料可能来自多个收料仓；驱动的“配料还在位”检查直接看每件配料自己的 ParentHolder。
            FillIngredientQueue(staged, chosen!);

            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("配料齐备：" + bill!.recipe.label + " ← 收料仓（" + chosen!.Count + " 项），"
                + pawn.LabelShortCap + " 开工");
            }
            if (Prefs.DevMode)
            {
                Log.Message("[DMSNF] 已派单（普通台）：" + pawn.LabelShortCap + " → " + bench.LabelShort
                    + "（" + bill!.recipe.label + "，料 " + chosen!.Count + " 项）");
            }

            job = staged;
            return true;
        }

        /// <summary>
        /// 挑一张能做的单，并从这台台子绑定的所有收料仓里选出配料。两条派单路线共用这段挑选逻辑。
        /// </summary>
        private bool TrySelectStagedBill(Pawn pawn, Thing bench, IBillGiver giver,
            out Bill? bill, out List<ThingCount>? chosen, out string? why)
        {
            bill = null;
            chosen = null;
            why = null;

            if (giver.BillStack == null || giver.BillStack.Count == 0)
            {
                why = "DMSNF_RailWorker_NoBills".Translate().ToString();
                return false;
            }

            List<CompFeedContainer> containers = CompFeedContainer.FindAllFor(bench);
            if (containers.Count == 0)
            {
                why = "DMSNF_RailWorker_NoContainer".Translate().ToString();
                return false;
            }

            List<Thing> available = new List<Thing>();
            for (int c = 0; c < containers.Count; c++)
            {
                ThingOwner contents = containers[c].GetDirectlyHeldThings();
                for (int i = 0; i < contents.Count; i++)
                {
                    Thing stored = contents[i];
                    if (stored != null && !stored.Destroyed && stored.stackCount > 0 && !available.Contains(stored))
                    {
                        available.Add(stored);
                    }
                }
            }

            if (available.Count == 0)
            {
                why = "DMSNF_RailWorker_EmptyContainer".Translate().ToString();
                return false;
            }

            List<Bill> bills = giver.BillStack.Bills;
            bool sawDoable = false;
            for (int i = 0; i < bills.Count; i++)
            {
                // Bill_Mech 也继承 Bill_Production，但机械孕育的产物/收尾路径与普通生产不同，不送入普通台驱动。
                if (!(bills[i] is Bill_Production candidate)
                    || candidate is Bill_Mech
                    || candidate.recipe == null)
                {
                    continue;
                }

                if (!candidate.ShouldDoNow() || !candidate.recipe.AvailableNow || !candidate.PawnAllowedToStartAnew(pawn))
                {
                    continue;
                }

                if (candidate.recipe.FirstSkillRequirementPawnDoesntSatisfy(pawn) != null)
                {
                    continue;
                }

                // 已被别人绑着未完成品的单不抢
                if (candidate is Bill_ProductionWithUft uftBill && uftBill.BoundUft != null)
                {
                    continue;
                }

                sawDoable = true;

                List<ThingCount> picked = new List<ThingCount>();
                if (!StagedBillIngredientMatcher.TryFind(candidate, available, bench.Position, picked) || picked.Count == 0)
                {
                    continue;
                }

                bill = candidate;
                chosen = picked;
                return true;
            }

            why = sawDoable
                ? "DMSNF_RailWorker_MissingMaterials".Translate().ToString()
                : "DMSNF_RailWorker_NoDoable".Translate().ToString();
            return false;
        }

        private static void FillIngredientQueue(Job job, List<ThingCount> chosen)
        {
            job.targetQueueB = new List<LocalTargetInfo>(chosen.Count);
            job.countQueue = new List<int>(chosen.Count);
            for (int i = 0; i < chosen.Count; i++)
            {
                job.targetQueueB.Add(chosen[i].Thing);
                job.countQueue.Add(chosen[i].Count);
            }
        }
    }
}
