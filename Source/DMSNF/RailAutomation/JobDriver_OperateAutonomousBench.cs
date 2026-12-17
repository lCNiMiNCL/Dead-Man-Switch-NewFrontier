using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF
{
    /// <summary>
    /// 河姆渡「开动」半自动台（Fortified.Building_WorkTableAutonomous，DMS 全系生产设施）的驱动。
    ///
    /// 这套台子的工作模型是反编译 Fortified 后确认的，和原版工作台完全不同：
    /// - **启动开关是 `StartBill(bill, thing, handler)`**：设 activeBill、按 `bill.GetWorkAmount(thing)`
    ///   算出 totalWorkAmount、切一段到 curWorkAmount、`prepared = true`；
    /// - 之后**靠 tick 推进**：`TickInterval(delta)` 每 tick 扣 curWorkAmount。Fortified 自己的 Tick 没调
    ///   base.Tick()，所以没人推就不动——这也正是「自动化改装」的意义：装上之后由本 mod Retrofit 那边替它补 tick，
    ///   台子就自己跑，不需要人守着；
    /// - 一段跑完（curWorkAmount 归零）会 `prepared = false`，这时要有人调 `Finish(handler)`：还有下一段就
    ///   装载下一段继续跑，跑完最后一段才**真正产出**（品质看 handler 与连接设施，产品落在交互格）。
    ///
    /// 所以本驱动只干"开动"这件事：①把配料从收料仓直接转进台子（走它的 `Notify_HauledTo` 入口，不落地）
    /// → ②`StartBill` 启动 → ③**站着"演"几秒**（顺手替它推 tick / 放工作特效）→ ④走人。
    /// 装了自动化改装的台子会接着自己跑完；DMS 原生 Fortified 设施（不在自动化改装名单内）则靠机械体
    /// 反复路过时一段段往前推，段末的 `Finish` 也由下一次路过接手（台子上记着 `lastHandler` 就是这台机械体）。
    /// **可自动化改装名单内的台子必须先装自动化改装**：本驱动与 <see cref="Comp_RailWorker"/> 都有门禁，
    /// 没装时根本不会派这个任务，避免河姆渡替 Retrofit 把活干完。
    /// </summary>
    public class JobDriver_OperateAutonomousBench : JobDriver
    {
        private const TargetIndex BenchInd = TargetIndex.A;

        // "演"多久：开动之后站这段时间就走（约 4 秒）。
        // 这是设计常量，不是配方参数：它只影响"河姆渡陪台子几秒"，不参与存档，
        // 也不影响 Fortified/Retrofit 的真实工作量推进。默认 240 = 4 秒；改动时需同步 Research §8.2/§12.2。
        private const int StandTicks = 240;

        private Thing Bench => job.GetTarget(BenchInd).Thing;

        private int standUntilTick;
        private bool startedBill;
        private bool didFinishStage;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(job.GetTarget(BenchInd), job, 1, -1, null, errorOnFailed))
            {
                return false;
            }

            pawn.ReserveAsManyAsPossible(job.GetTargetQueue(TargetIndex.B), job, 1, -1, null);
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddEndCondition(() => job.bill == null || job.bill.DeletedOrDereferenced
                ? JobCondition.Incompletable
                : JobCondition.Ongoing);
            AddFailCondition(() => Bench.Destroyed || !Bench.Spawned);
            AddFailCondition(() => !FortifiedBenchOperator.CanOperateAutomatically(Bench));

            yield return Toils_Goto.GotoThing(BenchInd, PathEndMode.InteractionCell);

            Toil feed = ToilMaker.MakeToil("DMSNF_FeedAutonomousBench");
            feed.initAction = FeedBenchAndStartBill;
            feed.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return feed;

            Toil operate = ToilMaker.MakeToil("DMSNF_OperateAutonomousBench");
            operate.defaultCompleteMode = ToilCompleteMode.Never;
            operate.tickAction = OperateTick;
            yield return operate;
        }

        /// <summary>
        /// 入料 + 开动 Fortified 半自动台：走它的 `Notify_HauledTo` + `StartBill`。
        /// 台上已有 activeBill 时，这是“收尾 / 续推”任务，不重复开单、不转料。
        /// </summary>
        private void FeedBenchAndStartBill()
        {
            if (!(Bench is Fortified.Building_WorkTableAutonomous fortBench))
            {
                FinishKickOff();
                return;
            }

            standUntilTick = Find.TickManager.TicksGame + StandTicks;

            // 已有 activeBill：收尾 / 续推任务，不喂料、不重复开单。
            if (fortBench.activeBill != null)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("半自动台已在跑：" + fortBench.LabelShort + "（" + fortBench.activeBill.Label
                    + "），" + pawn.LabelShortCap + " 只推一程");
                }
                return;
            }

            if (!FortifiedBenchOperator.CanOperateAutomatically(fortBench))
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("半自动台未通过自动化门禁，放弃开动：" + fortBench.LabelShort);
                }
                FinishKickOff();
                return;
            }

            if (!(job.bill is Bill_Production bill))
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("半自动台开动失败：job.bill 不是 Bill_Production");
                }
                FinishKickOff();
                return;
            }

            Thing? dominant = null;
            List<ThingCount> chosen = new List<ThingCount>();
            List<LocalTargetInfo>? queue = job.GetTargetQueue(TargetIndex.B);
            if (queue != null)
            {
                for (int i = 0; i < queue.Count; i++)
                {
                    Thing? ingredient = queue[i].Thing;
                    if (ingredient == null || ingredient.Destroyed)
                    {
                        continue;
                    }

                    int count = job.countQueue != null && i < job.countQueue.Count
                        ? job.countQueue[i]
                        : ingredient.stackCount;
                    chosen.Add(new ThingCount(ingredient, count));
                    if (dominant == null)
                    {
                        dominant = ingredient;
                    }
                }
            }

            if (dominant == null || chosen.Count == 0)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("半自动台开动失败：没有可转入的配料");
                }
                FinishKickOff();
                return;
            }

            // 先把单开起来；StartBill 只读 thing 算工作量，不会消耗 innerContainer。
            // 确认 activeBill 真正建立后再转料，避免 StartBill 失败时把料困在台子里。
            fortBench.StartBill(bill, dominant, pawn);
            if (fortBench.activeBill != bill)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("半自动台开动失败：StartBill 未建立 activeBill");
                }
                FinishKickOff();
                return;
            }

            for (int i = 0; i < chosen.Count; i++)
            {
                // Notify_HauledTo 是台子自己的"被搬运入料"入口（内部往 innerContainer 转）。
                // 我们的料在收料仓里（不在图上），原版搬运拿不起来，所以这里直接转。
                fortBench.Notify_HauledTo(pawn, chosen[i].Thing, chosen[i].Count);
            }

            startedBill = true;
            if (RailDebugLog.Enabled)
            {
                RailDebugLog.Log("开动半自动台：" + pawn.LabelShortCap + " → " + fortBench.LabelShort
                + "（" + bill.recipe?.label + "，共 " + fortBench.totalWorkAmount.ToString("0") + " 工作量）");
            }
        }

        /// <summary>
        /// "演"的这几秒：DMS 原生 Fortified 设施自己不会跑时由我们替它推 `TickInterval`，
        /// 段末顺手 `Finish`；装了自动化改装的名单内工作台由 Retrofit 补 tick，站够就走。
        /// </summary>
        private void OperateTick()
        {
            int now = Find.TickManager.TicksGame;

            if (Bench is Fortified.Building_WorkTableAutonomous fortBench)
            {
                OperateFortifiedTick(fortBench, now);
                return;
            }

            FinishKickOff();
        }

        private void OperateFortifiedTick(Fortified.Building_WorkTableAutonomous bench, int now)
        {
            // 单子彻底做完（含台子自己的自动收尾）→ 收工
            if (bench.activeBill == null)
            {
                // 开发者模式：只报"我们开动过"的那些单，避免把路过看到的收尾也算进来
                if (Prefs.DevMode && startedBill)
                {
                    Log.Message("[DMSNF] 工序完成（半自动台）：" + bench.LabelShort);
                }

                FinishKickOff();
                return;
            }

            // 一段跑完：换下一段，或者最后一段 → 真正产出
            if (!bench.prepared)
            {
                if (RailDebugLog.Enabled)
                {
                    RailDebugLog.Log("收尾一段：" + pawn.LabelShortCap + " → " + bench.LabelShort
                    + "（剩余 " + bench.totalWorkAmount.ToString("0") + "）");
                }
                bench.Finish(pawn);
                didFinishStage = true;

                // 收尾后如果台子自己能跑，就没必要继续站着
                if (FortifiedBenchOperator.HasAutomationRetrofit(bench))
                {
                    FinishKickOff();
                }

                return;
            }

            bool selfRunning = FortifiedBenchOperator.HasAutomationRetrofit(bench);
            if (!selfRunning && FortifiedBenchOperator.RequiresAutomationRetrofit(bench))
            {
                // 名单内的自动化台没装改装：这是不应出现的状态（派单入口已有门禁）。
                // 旧存档里的任务直接收工，绝不由我们替它推工作量。
                FinishKickOff();
                return;
            }

            if (!selfRunning)
            {
                // DMS 原生 Fortified 设施：自己不会跑，这几秒由我们替它推进（"假装在干活"）
                FortifiedBenchOperator.TickBench(bench);
                if (now % 120 == 0)
                {
                    FortifiedBenchOperator.PlayBenchEffecter(bench);
                }
            }

            // 只有"我们确实干了点什么"才站满这几秒；纯粹路过一台自己在跑的台子就直接走
            bool hasSomethingToDo = startedBill || !selfRunning || didFinishStage;
            if (!hasSomethingToDo || now >= standUntilTick)
            {
                FinishKickOff();
            }
        }

        /// <summary>
        /// 收工：告诉干活地板"本格别再找活"，让轨道把机械体带走。
        /// 这是驱动这一版的全部意义——站完这一步就前进，而不是原地接着站起来。
        /// </summary>
        private void FinishKickOff()
        {
            pawn.GetComp<CompRailWorker>()?.NotifyKickOffFinished(pawn.Position);
            ReadyForNextToil();
        }
    }
}
