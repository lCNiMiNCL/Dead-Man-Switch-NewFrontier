using Verse;

namespace DMSNF
{
    /// <summary>
    /// 半自动台（<see cref="Fortified.Building_WorkTableAutonomous"/>）在河姆渡侧的小工具。
    ///
    /// 这里只保留 Rail 自己的“是不是 Fortified 台 / 怎么推进”入口；
    /// 自动化改装门禁与 Tick / Effecter 反射统一委托给 Retrofit 侧的
    /// <c>DMS.NF.Retrofit.FortifiedBenchUtility</c>，避免两边各维护一份语义和反射缓存。
    /// </summary>
    internal static class FortifiedBenchOperator
    {
        /// <summary>替台子推一 tick 它的工作量账本（台子自己不跑时才需要，见调用处）。</summary>
        public static void TickBench(Fortified.Building_WorkTableAutonomous bench)
        {
            DMS.NF.Retrofit.FortifiedBenchUtility.TryAdvancePreparedBill(bench, 1);
        }

        /// <summary>放一次台子的工作特效，让它看起来在干活。</summary>
        public static void PlayBenchEffecter(Fortified.Building_WorkTableAutonomous bench)
        {
            DMS.NF.Retrofit.FortifiedBenchUtility.TryPlayEffecter(bench);
        }

        /// <summary>这台台子是不是装了「自动化改装」（装了的话它自己会跑）。</summary>
        public static bool HasAutomationRetrofit(Thing? bench)
        {
            return DMS.NF.Retrofit.FortifiedBenchUtility.HasAutomationRetrofit(bench);
        }

        /// <summary>
        /// 这台台子是否属于「可自动化改装」名单。名单内的台子必须先装自动化改装，
        /// 河姆渡才会自动操作它。
        /// </summary>
        public static bool RequiresAutomationRetrofit(Thing? bench)
        {
            return DMS.NF.Retrofit.FortifiedBenchUtility.RequiresAutomationRetrofit(bench);
        }

        /// <summary>
        /// 河姆渡是否允许把这台 Fortified 台当作「半自动台」操作：
        /// - DMS 原生 Fortified 生产设施：允许，它本来就需要操作员；
        /// - 名单内的可自动化工作台：只有已安装自动化改装才允许，否则拒绝派单。
        /// </summary>
        public static bool CanOperateAutomatically(Thing? bench)
        {
            return DMS.NF.Retrofit.FortifiedBenchUtility.CanOperateFortified(bench);
        }

        /// <summary>这台台子是不是 Fortified 的自动工作台（半自动台）。</summary>
        public static bool IsAutonomousBench(Thing? thing)
        {
            return thing is Fortified.Building_WorkTableAutonomous;
        }
    }
}
