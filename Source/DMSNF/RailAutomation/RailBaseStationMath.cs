// =============================================================
// 河姆渡基站纯逻辑
// =============================================================
/// <summary>
/// 基站里不依赖 Verse/Unity 的判定：容量、制造进度、自动放出条件。
/// 这些函数会被 <c>DMSNF.Tests</c> 直接链接，所以不要引用游戏类型。
/// </summary>
namespace DMSNF
{
    public static class RailBaseStationMath
    {
        public static bool HasCapacity(int currentOccupancy, int capacity)
        {
            return currentOccupancy < capacity;
        }

        public static int AccumulateWork(int workDone, int delta, int workRequired)
        {
            int next = workDone + delta;
            return next > workRequired ? workRequired : next;
        }

        public static bool IsWorkComplete(int workDone, int workRequired)
        {
            return workDone >= workRequired;
        }

        public static bool ShouldAutoRelease(
            bool autoReleaseEnabled,
            bool fullyRepaired,
            float energyFraction,
            float releaseThreshold)
        {
            return autoReleaseEnabled && fullyRepaired && energyFraction >= releaseThreshold;
        }

        /// <summary>
        /// 自动入库判定：默认只在需要维修或补电时入库；关闭“仅需维护时入库”则保持旧的全量入库行为。
        /// 自动放出关闭时，按需入库也会被禁用，避免河姆渡被收进去后无法自动放出。
        /// </summary>
        public static bool ShouldAutoDock(
            bool onlyWhenNeeded,
            bool autoReleaseEnabled,
            bool needsRepair,
            bool needsCharge)
        {
            if (!onlyWhenNeeded)
            {
                return true;
            }

            if (!autoReleaseEnabled)
            {
                return false;
            }

            return needsRepair || needsCharge;
        }

        public static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            if (value > 1f)
            {
                return 1f;
            }

            return value;
        }
    }
}
