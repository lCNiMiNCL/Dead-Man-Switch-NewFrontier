namespace DMSNF.MechCharger
{
    /// <summary>
    /// 纯逻辑状态：跟踪充电站容器上一 tick 是否有内容，
    /// 用于在“容器从有内容变为空”时决定是否应清零污染进度。
    /// 不依赖 RimWorld，便于单元测试。
    /// </summary>
    public class MechChargerContainerState
    {
        private bool hadContents;

        /// <summary>
        /// 用当前 tick 的容器状态更新内部状态。
        /// </summary>
        /// <param name="hasContents">当前 tick 容器是否非空。</param>
        /// <param name="wasteProduced">当前污染进度。</param>
        /// <param name="stackLimit">当前充电站的一次完整污染周期上限。</param>
        /// <returns>
        /// 仅在“上一 tick 有内容、当前 tick 已空，并且污染进度已满”时返回 true，
        /// 表示应当把 wasteProduced 清零。
        /// </returns>
        public bool Update(bool hasContents, float wasteProduced, float stackLimit)
        {
            bool becameEmpty = hadContents && !hasContents;
            bool shouldReset = becameEmpty && wasteProduced >= stackLimit;
            hadContents = hasContents;
            return shouldReset;
        }

        /// <summary>
        /// 重置内部状态。可在容器被整体清空且不需要按 tick 继续跟踪时使用。
        /// </summary>
        public void Reset()
        {
            hadContents = false;
        }
    }
}
