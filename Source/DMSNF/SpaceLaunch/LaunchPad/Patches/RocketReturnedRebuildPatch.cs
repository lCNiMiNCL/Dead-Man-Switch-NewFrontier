using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using System.Collections.Generic;
using DMSNF.SpaceLaunch.LaunchPad;

namespace DMSNF.SpaceLaunch.LaunchPad.Patches
{
    /// <summary>
    /// 可回收火箭第一级助推器的重建按钮
    /// 按钮始终显示，但仅在发射台中心时可使用
    /// </summary>
    public static class RocketReturnedRebuildPatch
    {
        /// <summary>
        /// 为回收的助推器添加"重建火箭"按钮
        /// 按钮始终显示，无论位置如何
        /// </summary>
        [HarmonyPatch(typeof(Building), "GetGizmos")]
        public static class GetGizmos_Patch
        {
            public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Building __instance)
            {
                foreach (Gizmo gizmo in __result)
                    yield return gizmo;

                // 检查是否是回收的第一级助推器
                if (!CenteredFuelingPortUtil.IsRocketReturnedFirstStage(__instance.def.defName))
                    yield break;

                // 获取重建配方信息用于显示
                var cost = RocketRebuildCost.GetCost(__instance.def.defName);
                if (cost == null) yield break;

                // 检查当前是否在发射台中心
                LaunchpadStatus status = GetLaunchpadStatus(__instance);
                Designation rebuildDesignation = __instance.Map?.designationManager?.DesignationOn(__instance, DMSNFLaunchPadDefOf.DMSNF_DesignateRebuildRocket)!;

                if (rebuildDesignation == null)
                {
                    // 创建重建指定按钮
                    Command_Action rebuildCommand = new Command_Action
                    {
                        defaultLabel = "RebuildRocket".Translate(),
                        defaultDesc = GetButtonDescription(cost, status),
                        icon = ContentFinder<Texture2D>.Get("UI/Commands/LaunchReport", false) ?? BaseContent.BadTex,
                        action = delegate
                        {
                            Map map = __instance.Map!;
                            if (map!.designationManager.DesignationOn(__instance, DMSNFLaunchPadDefOf.DMSNF_DesignateRebuildRocket) != null)
                                return;
                            map.designationManager.AddDesignation(
                                new Designation(__instance, DMSNFLaunchPadDefOf.DMSNF_DesignateRebuildRocket));
                        }
                    };

                    // 如果不在正确的发射台位置，禁用按钮并显示原因
                    if (!status.IsValid)
                    {
                        rebuildCommand.Disable(status.DisableReason);
                    }

                    yield return rebuildCommand;
                }
                else
                {
                    // 创建取消重建指定按钮
                    yield return new Command_Action
                    {
                        defaultLabel = "Cancel".Translate(),
                        defaultDesc = "Cancel".Translate(),
                        icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"),
                        action = delegate
                        {
                            __instance!.Map!.designationManager.RemoveDesignation(rebuildDesignation);
                        }
                    };
                }
            }

            /// <summary>
            /// 获取发射台状态
            /// </summary>
            private static LaunchpadStatus GetLaunchpadStatus(Building returnedBuilding)
            {
                LaunchpadStatus status = new LaunchpadStatus();

                // 非玩家阵营时锁死重建（避免未占有状态下触发后续逻辑）
                if (returnedBuilding.Faction != Faction.OfPlayer)
                {
                    status.IsValid = false;
                    status.DisableReason = "RebuildRequiresClaim".Translate();
                    return status;
                }

                // 通过燃料端口系统检查是否在发射台上
                Building launchpad = FuelingPortUtility.FuelingPortGiverAtFuelingPortCell(returnedBuilding.Position, returnedBuilding.Map);

                // 情况1：不在任何燃料端口上
                if (launchpad == null)
                {
                    status.IsValid = false;
                    status.DisableReason = "NotOnLaunchpad".Translate();
                    return status;
                }

                // 情况2：在燃料端口上，但不是DMSNF发射台
                if (!CenteredFuelingPortUtil.IsDMSNFLaunchpad(launchpad.def))
                {
                    status.IsValid = false;
                    status.DisableReason = "NotOnDMSNFLaunchpad".Translate();
                    return status;
                }

                status.Launchpad = launchpad;

                // 情况3：在DMSNF发射台上，但不在中心位置
                if (returnedBuilding.Position != launchpad.Position)
                {
                    status.IsValid = false;
                    status.DisableReason = "NotOnLaunchpadCenter".Translate();
                    return status;
                }

                // 情况4：在中心位置，但发射台不支持该回收物
                if (!CenteredFuelingPortUtil.CanRebuildOnPad(returnedBuilding.def.defName, launchpad.def.defName))
                {
                    status.IsValid = false;
                    status.DisableReason = "LaunchpadTooSmallForRebuild".Translate(returnedBuilding.Label, launchpad.Label);
                    return status;
                }

                // 情况5：发射台中心已被占用（有其他火箭或回收物）
                List<Thing> thingsAtCell = returnedBuilding.Map.thingGrid.ThingsListAt(returnedBuilding.Position);
                foreach (Thing t in thingsAtCell)
                {
                    if (t is Building && t != returnedBuilding &&
                        (t.def.IsRocket() || CenteredFuelingPortUtil.IsRocketReturnedFirstStage(t.def.defName)))
                    {
                        status.IsValid = false;
                        status.DisableReason = "LaunchpadOccupied".Translate();
                        return status;
                    }
                }

                // 所有检查通过
                status.IsValid = true;
                return status;
            }

            /// <summary>
            /// 获取按钮描述文本
            /// </summary>
            private static string GetButtonDescription(RocketRebuildCost cost, LaunchpadStatus status)
            {
                string baseDesc = "RebuildRocketDesc".Translate(cost.GetDescription());

                if (!status.IsValid)
                {
                    baseDesc += "\n\n" + "RebuildDisabledReason".Translate(status.DisableReason);
                }

                return baseDesc;
            }

        }

        /// <summary>
        /// 发射台状态信息
        /// </summary>
        private struct LaunchpadStatus
        {
            public bool IsValid;
            public Building Launchpad;
            public string DisableReason;
        }
    }
}
