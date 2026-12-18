using System;
using System.Collections.Generic;
using Fortified;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// Fortified 互操作反射目标的运行时自检。
    /// 清单与升级检查项见 <c>Source/DMSNF/Docs/Fortified_Interop_Inventory.md</c>；
    /// 新增或删除任何 Fortified 反射目标时，必须同步更新该清单与本类的目标列表。
    /// </summary>
    internal static class FortifiedInteropCheck
    {
        internal const int ReflectionTargetCount = 12;

        internal static bool TryValidate(out string? error)
        {
            var missing = new List<string>();

            if (AccessTools.Method(typeof(Fortified.WorkGiver_DoAutonomousBill), "JobOnThing") == null)
            {
                missing.Add("Fortified.WorkGiver_DoAutonomousBill.JobOnThing");
            }
            if (AccessTools.Method(typeof(Fortified.WorkGiver_DoAutonomousBill), "HasJobOnThing") == null)
            {
                missing.Add("Fortified.WorkGiver_DoAutonomousBill.HasJobOnThing");
            }
            if (AccessTools.Method(typeof(Fortified.Building_WorkTableAutonomous), "Tick") == null)
            {
                missing.Add("Fortified.Building_WorkTableAutonomous.Tick");
            }
            if (AccessTools.Method(typeof(Fortified.Building_WorkTableAutonomous), "TickRare") == null)
            {
                missing.Add("Fortified.Building_WorkTableAutonomous.TickRare");
            }
            if (AccessTools.Method(typeof(Fortified.Building_WorkTableAutonomous), "Cancel") == null)
            {
                missing.Add("Fortified.Building_WorkTableAutonomous.Cancel");
            }
            if (AccessTools.Method(typeof(Fortified.Building_WorkTableAutonomous), "TickInterval") == null)
            {
                missing.Add("Fortified.Building_WorkTableAutonomous.TickInterval");
            }
            if (AccessTools.Method(typeof(Fortified.Building_WorkTableAutonomous), "PlayEffecter") == null)
            {
                missing.Add("Fortified.Building_WorkTableAutonomous.PlayEffecter");
            }

            if (AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "caller") == null)
            {
                missing.Add("RimWorld.RoyalTitlePermitWorker_Targeted.caller");
            }
            if (AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "map") == null)
            {
                missing.Add("RimWorld.RoyalTitlePermitWorker_Targeted.map");
            }
            if (AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "free") == null)
            {
                missing.Add("RimWorld.RoyalTitlePermitWorker_Targeted.free");
            }
            if (AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "targetingParameters") == null)
            {
                missing.Add("RimWorld.RoyalTitlePermitWorker_Targeted.targetingParameters");
            }
            if (AccessTools.Method(typeof(RoyalTitlePermitWorker), "AidDisabled_NewTemp") == null)
            {
                missing.Add("RimWorld.RoyalTitlePermitWorker.AidDisabled_NewTemp");
            }

            error = missing.Count == 0 ? null : string.Join("; ", missing);
            return missing.Count == 0;
        }
    }

    /// <summary>
    /// 启动时执行一次 Fortified 反射目标自检；目标缺失只记录错误，不阻止游戏启动。
    /// 升级 Fortified 后应先看这条日志，再按 <c>Fortified_Interop_Inventory.md</c> 做回归。
    /// </summary>
    [StaticConstructorOnStartup]
    internal static class FortifiedInteropStartupCheck
    {
        static FortifiedInteropStartupCheck()
        {
            if (FortifiedInteropCheck.TryValidate(out string? error))
            {
                Log.Message("[DMSNF] Fortified 互操作反射自检通过（" + FortifiedInteropCheck.ReflectionTargetCount + " 个目标）。");
            }
            else
            {
                Log.Error("[DMSNF] Fortified 互操作反射自检失败，缺少：" + error
                    + "。请按 Source/DMSNF/Docs/Fortified_Interop_Inventory.md 检查 Fortified 版本，更新 tools/rimworld-baseline.json 后重建 DMSNF。");
            }
        }
    }
}
