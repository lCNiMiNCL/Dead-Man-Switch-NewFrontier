// =============================================================
// 轨道基础设施小工具
// =============================================================
/// <summary>
/// 轨道系统的小工具：调试日志、读指令网格的统一入口、朝向→格偏移换算、界面用的 ± 步长。
/// </summary>
using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 界面 ± 步进的步长。**跟仓库既有的约定一致**，不自造一套：
    /// 无修饰键 ±1、Shift ±10、Ctrl（macOS 是 Command）±5；Shift 与 Ctrl 同时按下取较大档（±10），不叠加。
    /// 点击那一刻读 <c>Event.current</c>，与 RimWorld IMGUI 惯例一致
    /// （出处：<c>Docs/ColonialOffice.md</c> §2.5.4，实现在 <c>Page_MaterialAllocation</c> /
    /// <c>Page_ProcurementContract</c>——那两处是页面私有方法，所以这里是同一约定的第二份实现）。
    ///
    /// 只管"一次点多少"，不管钳制：各调用方按自己的量程夹取（减到边界就停、加只加得进的部分，不弹错）。
    /// </summary>
    public static class RailStepUtility
    {
        public const int SmallStep = 1;
        public const int MediumStep = 5;
        public const int LargeStep = 10;

        public static int DeltaFromModifiers()
        {
            Event? current = Event.current;
            if (current == null)
            {
                return SmallStep;
            }

            // 先判 Shift：两键同时按下时落到这一档（±10），即"取较大档"
            if (current.shift)
            {
                return LargeStep;
            }

            return current.control || current.command ? MediumStep : SmallStep;
        }
    }

    /// <summary>
    /// 轨道系统的调试日志：在模组设置里勾选"轨道调试日志"后才输出，默认关闭。
    /// 只在事件发生时打印（踏入站点、装卸完成、接到活、被挡住退避、机械体创建的未完成品等），
    /// 不做每 tick 打印，所以打开后日志量可控。排查"机械体不装卸 / 不干活"时打开它。
    /// </summary>
    public static class RailDebugLog
    {
        public static bool Enabled => DMSNF_Mod.Settings?.railDebugLogging ?? false;

        public static void Log(string message)
        {
            if (!Enabled)
            {
                return;
            }

            Verse.Log.Message("[DMSNF轨道] " + message);
        }
    }

    /// <summary>
    /// 机械体读取轨道指令的统一入口：查地图指令网格（由轨道建筑写入）。
    /// 每次调用就是一次数组索引，调用频率是"每踏入一格一次"，量级极小。
    /// </summary>
    public static class RailGrid
    {
        public static bool TryGetCommand(Map map, IntVec3 cell, out RailCommand command)
        {
            command = default;
            if (map == null || !cell.InBounds(map))
            {
                return false;
            }

            MapComponent_RailCommands? component = map.GetComponent<MapComponent_RailCommands>();
            return component != null && component.TryGet(cell, out command);
        }

        /// <summary>
        /// 读一格的附加层数据（道岔出口 / 充电节点种类）。只有主层指令带附加层标志的格子才需要读它，
        /// 所以调用方先看 <see cref="RailCommand.aux"/>，别对每格都查。
        /// </summary>
        public static bool TryGetAux(Map map, IntVec3 cell, out RailAuxNode node)
        {
            node = default;
            if (map == null || !cell.InBounds(map))
            {
                return false;
            }

            MapComponent_RailCommands? component = map.GetComponent<MapComponent_RailCommands>();
            return component != null && component.TryGetAux(cell, out node);
        }
    }

    public static class RailDirectionUtility
    {
        /// <summary>
        /// 轨道朝向对应的相邻格偏移（RimWorld 坐标系：+Z 为北，+X 为东）。
        /// </summary>
        public static IntVec3 ToOffset(this RailDirection direction)
        {
            switch (direction)
            {
                case RailDirection.North:
                    return new IntVec3(0, 0, 1);
                case RailDirection.South:
                    return new IntVec3(0, 0, -1);
                case RailDirection.West:
                    return new IntVec3(-1, 0, 0);
                default:
                    return new IntVec3(1, 0, 0);
            }
        }
    }
}
