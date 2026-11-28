using System;

namespace DMSNF.SpaceProject.EngineTesting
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
        NotLoaded = 5,
        Roofed = 6
    }

    public static class AerospaceProgramRules
    {
        /// <summary>
        /// 判断某个已选定的试车能否在操纵台下令开始。
        /// activityValid=false 表示还没有选定试车；fullyLoaded 表示工质已加注到需求值。
        /// </summary>
        public static AerospaceStartBlock GetStartBlock(
            bool activityValid,
            bool startable,
            bool operationRunning,
            bool researchFinished,
            bool roofed,
            bool fullyLoaded)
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

            if (roofed)
            {
                return AerospaceStartBlock.Roofed;
            }

            if (!fullyLoaded)
            {
                return AerospaceStartBlock.NotLoaded;
            }

            return AerospaceStartBlock.None;
        }

        /// <summary>本次试车需要加注的工质数量：基础消耗 × 装药，向上取整。</summary>
        public static int RequiredFuel(int fuelCost, float charge)
        {
            if (fuelCost <= 0)
            {
                return 0;
            }

            if (charge <= 0f)
            {
                return 0;
            }

            return (int)Math.Ceiling(fuelCost * charge - 0.0001f);
        }

        /// <summary>这一趟搬运多少：取剩余缺口与单趟上限的较小值，不会超过缺口。</summary>
        public static int TripAmount(int loaded, int required, int tripCap)
        {
            int missing = required - loaded;
            if (missing <= 0)
            {
                return 0;
            }

            if (tripCap <= 0)
            {
                return missing;
            }

            return Math.Min(missing, tripCap);
        }

        /// <summary>工质是否已加注到位。</summary>
        public static bool IsFullyLoaded(int loaded, int required)
        {
            return loaded >= required;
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
