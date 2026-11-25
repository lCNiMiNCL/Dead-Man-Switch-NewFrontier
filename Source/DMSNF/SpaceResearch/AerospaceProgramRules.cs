using System;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 试车台开始条件与工作量推进的纯逻辑。不引用 Verse，便于单元测试。
    /// </summary>
    public enum AerospaceStartBlock
    {
        None = 0,
        Invalid = 1,
        NotStartable = 2,
        Busy = 3,
        ResearchMissing = 4,
        FuelMissing = 5
    }

    public static class AerospaceProgramRules
    {
        /// <summary>
        /// 判断某个活动能否在试车台开始。
        /// activityValid=false 表示 Def 为空；startable 表示该活动是否属于试车台可开始类型。
        /// </summary>
        public static AerospaceStartBlock GetStartBlock(
            bool activityValid,
            bool startable,
            bool operationRunning,
            bool researchFinished,
            float fuel,
            float fuelCost)
        {
            if (!activityValid)
            {
                return AerospaceStartBlock.Invalid;
            }

            if (!startable)
            {
                return AerospaceStartBlock.NotStartable;
            }

            if (operationRunning)
            {
                return AerospaceStartBlock.Busy;
            }

            if (!researchFinished)
            {
                return AerospaceStartBlock.ResearchMissing;
            }

            if (fuel + 0.001f < fuelCost)
            {
                return AerospaceStartBlock.FuelMissing;
            }

            return AerospaceStartBlock.None;
        }

        /// <summary>已完成比例 0..1；totalWork 非法时视为已完成。</summary>
        public static float GetProgress01(float workLeft, float totalWork)
        {
            if (totalWork <= 0f || workLeft <= 0f)
            {
                return 1f;
            }

            if (workLeft >= totalWork)
            {
                return 0f;
            }

            return 1f - (workLeft / totalWork);
        }

        /// <summary>扣减工作量，不允许扣成负数。</summary>
        public static float ApplyWork(float workLeft, float amount)
        {
            if (amount <= 0f)
            {
                return workLeft;
            }

            return Math.Max(0f, workLeft - amount);
        }
    }
}
