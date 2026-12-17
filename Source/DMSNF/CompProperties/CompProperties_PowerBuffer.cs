using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 通用蓄能缓冲参数（适用于 AutoFacilities 与 MechCharger）。
    /// </summary>
    public class CompProperties_PowerBuffer : CompProperties
    {
        /// <summary>未充满时每 60 tick 结算周期请求的耗电（瓦），写入 CompPowerTrader.PowerOutput 为负值。</summary>
        public int powerChargingWatts = 600;

        /// <summary>充满后维持耗电（瓦）。</summary>
        public int powerFullWatts = 400;

        /// <summary>
        /// 缓冲充满后是否继续按 <see cref="powerFullWatts"/> 请求耗电。
        /// false 时充满后功率输出为 0W。
        /// </summary>
        public bool consumePowerWhenFull = true;

        /// <summary>缓冲上限（charge ticks）。</summary>
        public int maxChargeTicks = 48 * (GenDate.TicksPerDay / 24);

        /// <summary>满足充电条件时，每 60 tick 增加的 charge。</summary>
        public int chargePerUpdate = 120;

        /// <summary>不满足充电条件时，每 60 tick 减少的 charge。</summary>
        public int drainPerUpdate = 60;

        /// <summary>
        /// 缓冲耗尽后，电网可用条件连续满足多少个更新周期才解锁。
        /// 0 表示保持当前严格逻辑：一旦满足即解锁。
        /// </summary>
        public int unlockGraceUpdates = 0;

        /// <summary>手动运行开启时 Gizmo 图标路径</summary>
        public string manualRunOnIconPath = "UI/PowerTurnOn";

        /// <summary>手动运行关闭时 Gizmo 图标路径</summary>
        public string manualRunOffIconPath = "UI/PowerTurnOff";

        public CompProperties_PowerBuffer()
        {
            compClass = typeof(CompPowerBuffer);
        }
    }
}
