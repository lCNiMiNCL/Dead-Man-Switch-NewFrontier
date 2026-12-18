// =============================================================
// 开发者菜单：生成轨道自动化演示
// =============================================================
using DMS.NF.Retrofit;
using LudeonTK;
using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 开发者模式 → Actions → DMSNF：在鼠标位置搭一整套"河姆渡 + 工作台 + 收料仓 + 基站 + 环线"演示。
    /// 工作台固定为**切石桌**（原版普通工作台，<c>JobDriver_DoStagedBill</c> 路线，免电）。
    ///
    /// <b>为什么没有"机械加工台"入口</b>：机械加工台这类台子由本模组补丁静态转成
    /// <c>Fortified.Building_WorkTableAutonomous</c>，它的"自动化"必须由玩家自己装「自动化改装」才算数。
    /// 在一个没装改装的 Fortified 台上跑演示，会出现"没自动化却显示自动化文本、而且推不动"的假象
    /// （Fortified 的检视文本只看 `activeBill`，不看改装；而河姆渡每趟只能替它推进 4 秒工作量）。
    /// 正确用法是：玩家自己给台子装上自动化改装 → 台子自己跑 → 河姆渡路过时只"按按钮"。
    ///
    /// 放置方式：<c>ToolMap</c>——点菜单项后进入放置工具，**左键确定、右键取消**，放一次自动收手。
    /// 布局与搭建逻辑见 <see cref="RailDemoKit"/>。
    /// </summary>
    internal static class DmsnfDebugActions_RailDemo
    {
        [DebugAction("DMSNF", "DMSNF: 轨道反射自检", false, false, false, false, false, 0, false,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void RailReflectionSelfCheck()
        {
            if (!FortifiedBenchUtility.ValidateReflection(out string? error))
            {
                Log.Error("[DMSNF] 轨道反射自检失败：" + error
                    + "。Rail 与 Fortified/Retrofit 的兼容层可能已失效。");
                return;
            }

            Log.Message("[DMSNF] 轨道反射自检通过：Fortified 互操作 12 个反射目标 / TickInterval 委托 / TryFindBestBillIngredientsInSet 均可解析。");
        }

        [DebugAction("DMSNF", "DMSNF: 生成轨道自动化演示 (Rail demo)", false, false, true, false, false, 110, false,
            actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnRailDemoStonecutter()
        {
            Map? map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            IntVec3 anchor = RailDemoKit.ClampAnchor(map, UI.MouseCell());
            if (RailDemoKit.TryBuild(map, anchor, out string? error))
            {
                DebugTools.curTool = null;
                Messages.Message("DMSNF_RailDemo_Spawned".Translate(RailDemoKit.LastBenchLabel ?? "?").ToString(),
                    MessageTypeDefOf.TaskCompletion, false);
            }
            else
            {
                Messages.Message(error ?? "DMSNF_RailDemo_Failed".Translate().ToString(),
                    MessageTypeDefOf.RejectInput, false);
            }
        }
    }
}
