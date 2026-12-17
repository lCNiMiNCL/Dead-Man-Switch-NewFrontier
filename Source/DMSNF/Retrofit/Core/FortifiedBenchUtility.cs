using System;
using HarmonyLib;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// Rail 与 Retrofit 共用的 Fortified 半自动台门禁 / 推进工具。
    ///
    /// 门禁语义只在这里定义一次：
    /// - `RequiresAutomationRetrofit`：目标是否属于 AutomatableWorkbenchSettings 名单；
    /// - `HasAutomationRetrofit`：目标是否在 AutomatableBenches（已装自动化改装）；
    /// - `CanOperateFortified`：DMS 原生 Fortified 设施允许操作员路线；名单内工作台必须先装改装。
    ///
    /// Tick / Effecter 也集中在这里，Rail 不再自己维护一份反射缓存。
    /// </summary>
    internal static class FortifiedBenchUtility
    {
        public delegate void BenchAction(Fortified.Building_WorkTableAutonomous bench);

        private static BenchAction? playEffecter;
        private static bool playEffecterResolved;

        public static bool RequiresAutomationRetrofit(Thing? bench)
        {
            return bench != null
                && bench.def != null
                && Harmony.DMS_Operate_AutomationRetrofitHelper.IsAutomatableBenchDef(bench.def);
        }

        public static bool HasAutomationRetrofit(Thing? bench)
        {
            return bench != null
                && Harmony.DMS_Operate_AutomationRetrofitHelper.ShouldBlockDoBill(bench);
        }

        public static bool CanOperateFortified(Thing? bench)
        {
            return bench is Fortified.Building_WorkTableAutonomous
                && (!RequiresAutomationRetrofit(bench) || HasAutomationRetrofit(bench));
        }

        /// <summary>
        /// 发射前/升级后自检：确认 Rail + Fortified + Retrofit 依赖的反射入口都还在。
        /// 失败不会崩，但必须明确报错，避免"自动化看起来在工作、其实不推进"的静默退化。
        /// </summary>
        internal static bool ValidateReflection(out string? error)
        {
            error = null;

            if (Harmony.Patch_Fortified_WorkTableAutonomous_TickCallBase.TickIntervalAction == null)
            {
                error = "Fortified.Building_WorkTableAutonomous.TickInterval 委托未绑定";
                return false;
            }

            if (AccessTools.Method(typeof(Fortified.Building_WorkTableAutonomous), "PlayEffecter") == null)
            {
                error = "Fortified.Building_WorkTableAutonomous.PlayEffecter 未找到";
                return false;
            }

            if (!DMSNF.StagedBillIngredientMatcher.TryValidateForDiagnostics(out string? matcherError))
            {
                error = matcherError ?? "WorkGiver_DoBill.TryFindBestBillIngredientsInSet 未找到";
                return false;
            }

            return true;
        }

        /// <summary>推一 tick 台子自己的工作量账本；返回 false 表示 Retrofit 侧的 TickInterval 绑定不可用。</summary>
        public static bool TryAdvancePreparedBill(Fortified.Building_WorkTableAutonomous bench, int delta)
        {
            if (bench == null || delta <= 0)
            {
                return false;
            }

            var action = Harmony.Patch_Fortified_WorkTableAutonomous_TickCallBase.TickIntervalAction;
            if (action == null)
            {
                return false;
            }

            action(bench, delta);
            return true;
        }

        /// <summary>放一次台子的工作特效；反射失败时只告警一次并软失败。</summary>
        public static bool TryPlayEffecter(Fortified.Building_WorkTableAutonomous bench)
        {
            if (bench == null)
            {
                return false;
            }

            EnsurePlayEffecter();
            if (playEffecter == null)
            {
                return false;
            }

            playEffecter(bench);
            return true;
        }

        private static void EnsurePlayEffecter()
        {
            if (playEffecterResolved)
            {
                return;
            }

            playEffecterResolved = true;
            try
            {
                playEffecter = AccessTools.MethodDelegate<BenchAction>(
                    AccessTools.Method(typeof(Fortified.Building_WorkTableAutonomous), "PlayEffecter"));
            }
            catch (Exception ex)
            {
                playEffecter = null;
                Log.WarningOnce("[DMSNF] Fortified PlayEffecter 反射失败；"
                    + "河姆渡操作 DMS 原生设施时不会播放工作特效。" + ex.Message, 51731234);
            }
        }
    }
}
