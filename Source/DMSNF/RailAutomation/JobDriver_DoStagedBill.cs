// =============================================================
// 用仓里的料做单
// =============================================================
/// <summary>
/// 用收料仓里已备好的配料做单的驱动，以及给它挑料用的匹配器。
/// </summary>
using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;

namespace DMSNF
{
    /// <summary>
    /// 用收料仓里已备好的配料做单：不搬运，直接进入"配料已就位"（job.placedThings）的状态。
    ///
    /// 与走原版 DoBill 的区别只在第一步：原版是"去地图上找料 → 搬回工作台 → 放下 → 干活"，
    /// 我们把"找料/搬运"换成"从收料仓取料"，后面的造未完成品 / 干活 / 收尾**全部复用原版 toil**。
    /// 这样原版的那套假设都成立：
    /// - 配料留在仓里、只是被"记账为已就位"时，原版收尾会 SplitOff 出**新对象**给未完成品，余量留在仓里，
    ///   不会出现"同一件物品被容器和未完成品各持一份"（那正是之前读档报重复 id 的原因）；
    /// - 数量正好等于整叠时，我们先把那一叠**从仓里取出来**（解除容器持有）再记账，同样不会两处同时引用。
    ///
    /// 必须继承 JobDriver_DoBill：原版 Toils_Recipe 里多处把当前驱动者硬转换成 JobDriver_DoBill
    /// （DoRecipeWork 的 init/tick/进度条、FinishRecipeAndStartStoringProduct 都读它的 workLeft 等字段），
    /// 不继承就会在 DoRecipeWork 里抛 InvalidCastException。
    /// </summary>
    public class JobDriver_DoStagedBill : JobDriver_DoBill
    {
        private Thing Bench => job.GetTarget(TargetIndex.A).Thing;
        // 原版 FinishRecipeAndStartStoringProduct 的 initAction 引用；包装它以便临时改 storeMode。
        private Action? vanillaFinishInitAction;


        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(job.GetTarget(TargetIndex.A), job, 1, -1, null, errorOnFailed))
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
            AddFailCondition(() => !(Bench is IBillGiver giver) || !Bench.Spawned || !giver.CurrentlyUsableForBills());

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.InteractionCell);

            Toil stage = ToilMaker.MakeToil("DMSNF_StageIngredients");
            stage.initAction = StageIngredients;
            stage.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return stage;

            yield return Toils_Recipe.MakeUnfinishedThingIfNeeded();

            Toil work = Toils_Recipe.DoRecipeWork();
            work.FailOn(AnyStagedIngredientMissing);
            work.FailOnCannotTouch(TargetIndex.A, PathEndMode.InteractionCell);
            yield return work;
            yield return Toils_Recipe.CheckIfRecipeCanFinishNow();

            // 开发者模式：留一条“这一单真的做完了”的证据（验收时只看日志即可判断）
            string? doneLabel = job.bill?.recipe?.label;
            Toil finish = Toils_Recipe.FinishRecipeAndStartStoringProduct(TargetIndex.None);
            vanillaFinishInitAction = finish.initAction;
            finish.initAction = FinishRecipePreservingStoreMode;
            finish.AddFinishAction(() =>
            {
                // 这一单做完就先让轨道把人带走，别站在同一格接着开下一单。
                // 否则“切石桌 → 冲压机”串联时，河姆渡会一直留在第一个台子，后面的台子永远轮不到。
                pawn.GetComp<CompRailWorker>()?.NotifyKickOffFinished(pawn.Position);
                if (Prefs.DevMode)
                {
                    Log.Message("[DMSNF] 工序完成（普通台）：" + doneLabel);
                }
            });

            yield return finish;
        }

        /// <summary>
        /// 包装原版收尾 initAction：临时把账单改成 DropOnFloor，阻止原版创建 HaulToCell；
        /// 不论原版是正常结束、创建新 job 还是抛异常，finally 都会把玩家原来的 storeMode/storeGroup 还原。
        /// 只影响本次收尾的同步调用栈，不永久修改账单。
        /// </summary>
        private void FinishRecipePreservingStoreMode()
        {
            Bill_Production? bill = job.bill as Bill_Production;

            // Bill_Mech 也继承 Bill_Production，但机械孕育的产物/收尾路径与普通生产不同，这里不碰。
            if (bill == null || bill is Bill_Mech)
            {
                vanillaFinishInitAction?.Invoke();
                return;
            }

            BillStoreModeDef? originalMode = bill.GetStoreMode();

            // 本来就是 DropOnFloor，或坏数据为 null，原版会原地掉落，不需要临时改动。
            if (originalMode == null || originalMode == BillStoreModeDefOf.DropOnFloor)
            {
                vanillaFinishInitAction?.Invoke();
                return;
            }

            // 必须在临时改动前抓 group：SetStoreMode(DropOnFloor, null) 会覆盖 storeGroup。
            ISlotGroup? originalGroup = bill.GetSlotGroup();

            try
            {
                bill.SetStoreMode(BillStoreModeDefOf.DropOnFloor, null);
                vanillaFinishInitAction?.Invoke();
            }
            finally
            {
                RestoreBillStoreMode(bill, originalMode, originalGroup);
            }
        }

        private static void RestoreBillStoreMode(
            Bill_Production bill,
            BillStoreModeDef? mode,
            ISlotGroup? group)
        {
            if (mode == null)
            {
                return;
            }

            try
            {
                if (mode == BillStoreModeDefOf.SpecificStockpile && group != null)
                {
                    // 正常指定仓：精确还原 mode + group。
                    bill.SetStoreMode(mode, group);
                }
                else if (mode == BillStoreModeDefOf.SpecificStockpile)
                {
                    // 坏数据：Specific + null，按原版 ValidateSettings 的语义规范化为 DropOnFloor。
                    bill.SetStoreMode(BillStoreModeDefOf.DropOnFloor, null);
                }
                else
                {
                    // BestStockpile / 其它 mode：group 统一写回 null。
                    bill.SetStoreMode(mode, null);
                }
            }
            catch (Exception ex)
            {
                Log.Error("[DMSNF] 还原单据存放方式失败：" + ex);
            }
        }


        /// <summary>
        /// 配料还在不在——**替代原版的 <c>FailOnDespawnedNullOrForbiddenPlacedThings</c>**。
        ///
        /// 原版那条检查会读 <c>placedThings[i].thing.MapHeld</c>。而"躺在收料仓里（未 spawn）"的配料，
        /// 它的 <c>MapHeld</c> 要沿 <see cref="IThingHolder"/> 链追到 <c>Map</c> 才有值，
        /// 而 <c>ThingOwnerUtility.GetRootMap</c> **只认 Map**：收料仓挂在 ThingComp 上，
        /// 链子到父建筑（Thing）就断了，于是 MapHeld 恒为 null ⇒ 那条 fail 条件在"料在仓里"时必然成立。
        /// 实机表现：机械体每圈都派单、料却永不消耗、永远不出砖（任务刚起来就失败）。
        ///
        /// 这里换成等价但可行的判定：配料落地了、或者还躺在某个 ThingOwner 里。
        /// 若配料未 spawn 且没有父容器，它可能是 UFT 独占流程中被主动拿出来的；读档后无法区分，
        /// 因此这里不把这种情况报成缺失，真正的销毁由 <c>ingredient.Destroyed</c> 兜底。
        /// </summary>
        private bool AnyStagedIngredientMissing()
        {
            var placed = job.placedThings;
            if (placed == null)
            {
                return false;
            }

            // 配料可能来自多个收料仓，下面直接看每件配料自己的 ParentHolder。
            for (int i = 0; i < placed.Count; i++)
            {
                Thing? ingredient = placed[i].thing;
                if (ingredient == null || ingredient.Destroyed)
                {
                    return true;
                }

                if (ingredient.Spawned)
                {
                    continue;
                }

                if (ingredient.ParentHolder is ThingOwner owner && owner.Contains(ingredient))
                {
                    continue;
                }

                // 未 spawn 且无父容器：可能是 UFT 独占配料被主动拿出来；读档后无法区分，这里不误报。
                continue;
            }

            return false;
        }

        /// <summary>
        /// 把"要用的配料"记账成已就位（原版就是靠 job.placedThings 认定料已经搬好了）。
        /// 续做未完成品时不必记账——料已经在未完成品手里。
        /// </summary>
        private void StageIngredients()
        {
            if (job.GetTarget(TargetIndex.B).Thing is UnfinishedThing)
            {
                return;
            }

            List<LocalTargetInfo>? queue = job.GetTargetQueue(TargetIndex.B);
            if (queue == null || queue.Count == 0)
            {
                return;
            }

            // 配方会消耗成未完成品时，整叠要用完的那种必须先从收料仓取出来（否则仓和未完成品会同时引用同一件物品）
            bool needsExclusiveOwnership = job.RecipeDef != null && job.RecipeDef.UsesUnfinishedThing;
            Thing? lastIngredient = null;

            for (int i = 0; i < queue.Count; i++)
            {
                Thing? ingredient = queue[i].Thing;
                if (ingredient == null)
                {
                    continue;
                }

                int count = job.countQueue != null && i < job.countQueue.Count
                    ? job.countQueue[i]
                    : ingredient.stackCount;

                if (needsExclusiveOwnership && count >= ingredient.stackCount
                    && ingredient.ParentHolder is ThingOwner owner)
                {
                    owner.Remove(ingredient);
                }

                HaulAIUtility.UpdateJobWithPlacedThings(job, ingredient, count);
                lastIngredient = ingredient;
            }

            job.targetQueueB = null;
            job.countQueue = null;

            // 原版流程里 B 会停在最后一件配料上（各类 toil 会读它，例如取 WorkAmount），这里保持一致
            if (lastIngredient != null)
            {
                job.SetTarget(TargetIndex.B, lastIngredient);
            }
        }
    }

    /// <summary>
    /// 从"收料仓里现有的东西"里挑出某条台账需要的配料。
    ///
    /// 直接复用原版 WorkGiver_DoBill 的私有匹配器 `TryFindBestBillIngredientsInSet`
    /// （反射调用，和 Fortified 的做法一致）：配料过滤、数量换算（按 stuff 类别/营养值等）、
    /// 混料规则、优先顺序全部沿用原版，我们只换掉"可选范围"——不是整张地图，而是这一个仓。
    /// 反射失败就软失败并告警，机械体最多是不干活，不会崩。
    /// </summary>
    internal static class StagedBillIngredientMatcher
    {
        private const string MethodName = "TryFindBestBillIngredientsInSet";

        private static MethodInfo? method;
        private static bool resolved;

        public static bool TryFind(Bill bill, List<Thing> available, IntVec3 rootCell, List<ThingCount> chosen)
        {
            chosen.Clear();
            MethodInfo? target = Resolve();
            if (target == null)
            {
                return false;
            }

            List<IngredientCount> missing = new List<IngredientCount>();
            object? result = target.Invoke(null, new object[] { available, bill, chosen, rootCell, true, missing });
            return result is bool found && found;
        }

        internal static bool TryValidateForDiagnostics(out string? error)
        {
            error = null;
            if (Resolve() != null)
            {
                return true;
            }

            error = "WorkGiver_DoBill.TryFindBestBillIngredientsInSet 未找到";
            return false;
        }

        private static MethodInfo? Resolve()
        {
            if (resolved)
            {
                return method;
            }

            resolved = true;
            method = typeof(WorkGiver_DoBill).GetMethod(
                MethodName,
                BindingFlags.Static | BindingFlags.NonPublic);
            if (method == null)
            {
                Log.Warning("[DMSNF] WorkGiver_DoBill." + MethodName
                    + " not found; rail drones cannot stage bill ingredients and will not work.");
            }

            return method;
        }
    }
}
