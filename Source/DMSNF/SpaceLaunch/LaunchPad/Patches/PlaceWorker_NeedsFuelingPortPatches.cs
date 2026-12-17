using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using System.Collections.Generic;
using DMSNF.SpaceLaunch.LaunchPad;

namespace DMSNF.SpaceLaunch.LaunchPad.Patches
{
    /// <summary>
    /// PlaceWorker_NeedsFuelingPort相关补丁 - 火箭放置验证和幽灵绘制
    /// </summary>
    public static class PlaceWorker_NeedsFuelingPortPatches
    {
        /// <summary>
        /// 补丁6: 自定义火箭放置验证
        /// - 原版发射器：禁止所有DMSNF火箭和回收物
        /// - DMSNF发射台：
        ///   - DMSNF火箭：必须在中心位置，符合类型限制
        ///   - 回收的第一级助推器：必须在中心位置，符合发射台类型限制
        /// </summary>
        [HarmonyPatch(typeof(PlaceWorker_NeedsFuelingPort), "AllowsPlacing")]
        public static class AllowsPlacing_Patch
        {
            public static bool Prefix(BuildableDef def, IntVec3 center, Rot4 rot, Map map,
                Thing thingToIgnore, Thing thing, ref AcceptanceReport __result)
            {
                if (!(def is ThingDef thingDef))
                    return true;

                // 获取此位置的燃料端口提供方
                Building fuelingPortGiver = FuelingPortUtility.FuelingPortGiverAtFuelingPortCell(center, map);
                if (fuelingPortGiver == null)
                    return true; // 没有燃料端口，走原版逻辑

                // 情况1：原版运输仓发射器 - 禁止所有DMSNF火箭和回收物
                if (CenteredFuelingPortUtil.IsVanillaPodLauncher(fuelingPortGiver.def))
                {
                    if (CenteredFuelingPortUtil.IsDMSNFRocket(def.defName) ||
                        CenteredFuelingPortUtil.IsRocketReturnedFirstStage(def.defName))
                    {
                        __result = new AcceptanceReport("DMSNFRocketOnVanillaLauncherNotAllowed".Translate());
                        return false;
                    }
                    // 原版运输舱走原版逻辑
                    return true;
                }

                // 情况2：DMSNF发射台
                if (CenteredFuelingPortUtil.IsDMSNFLaunchpad(fuelingPortGiver.def))
                {
                    // 子情况2a：放置回收的第一级助推器
                    if (CenteredFuelingPortUtil.IsRocketReturnedFirstStage(def.defName))
                    {
                        // 强制要求放在发射台中心位置
                        if (center != fuelingPortGiver.Position)
                        {
                            __result = new AcceptanceReport("MustPlaceReturnedOnLaunchpadCenter".Translate());
                            return false;
                        }

                        // 检查发射台是否支持该回收物重建
                        if (!CenteredFuelingPortUtil.CanRebuildOnPad(def.defName, fuelingPortGiver.def.defName))
                        {
                            __result = new AcceptanceReport("ReturnedTooLargeForLaunchpad".Translate(def.label, fuelingPortGiver.Label));
                            return false;
                        }

                        // 检查发射台中心是否已被占用
                        List<Thing> thingsAtCell = map.thingGrid.ThingsListAt(center);
                        foreach (Thing t in thingsAtCell)
                        {
                            if (t is Building && t.def != def && 
                                (t.def.IsRocket() || CenteredFuelingPortUtil.IsRocketReturnedFirstStage(t.def.defName)))
                            {
                                __result = new AcceptanceReport("LaunchpadOccupied".Translate());
                                return false;
                            }
                        }

                        __result = true;
                        return false;
                    }

                    // 子情况2b：放置DMSNF火箭
                    if (CenteredFuelingPortUtil.IsDMSNFRocket(def.defName))
                    {
                        // 强制要求放在发射台中心位置
                        if (center != fuelingPortGiver.Position)
                        {
                            __result = new AcceptanceReport("MustPlaceOnLaunchpadCenter".Translate());
                            return false;
                        }

                        // 检查火箭类型限制（重型火箭不能上小型发射台）
                        if (!CenteredFuelingPortUtil.CanLaunchFromPad(def.defName, fuelingPortGiver.def.defName))
                        {
                            __result = new AcceptanceReport("RocketTooLargeForLaunchpad".Translate(def.label, fuelingPortGiver.Label));
                            return false;
                        }

                        // 检查发射台是否已被占用
                        List<Thing> thingsAtCell = map.thingGrid.ThingsListAt(center);
                        foreach (Thing t in thingsAtCell)
                        {
                            if (t is Building && t.def != def && 
                                (t.def.IsRocket() || CenteredFuelingPortUtil.IsRocketReturnedFirstStage(t.def.defName)))
                            {
                                __result = new AcceptanceReport("LaunchpadOccupied".Translate());
                                return false;
                            }
                        }

                        __result = true;
                        return false;
                    }

                    // 原版运输舱允许，走原版逻辑
                    return true;
                }

                // 其他燃料端口建筑：走游戏默认判定
                return true;
            }
        }

        /// <summary>
        /// 补丁7: 自定义火箭/回收物放置时的燃料端口位置提示
        /// 简化的视觉引导 - 只显示发射台中心点
        /// </summary>
        [HarmonyPatch(typeof(PlaceWorker_NeedsFuelingPort), "DrawGhost")]
        public static class DrawGhost_Patch
        {
            private static readonly Color ValidColor = new Color(0.2f, 1f, 0.2f, 0.5f);
            private static readonly Color InvalidColor = new Color(1f, 0.2f, 0.2f, 0.5f);

            public static bool Prefix(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null!)
            {
                try
                {
                    // 既不是火箭也不是回收物，走原版逻辑
                    if (!def.IsRocket() && !CenteredFuelingPortUtil.IsRocketReturnedFirstStage(def.defName))
                        return true;

                    Map map = Find.CurrentMap;
                    if (map == null) return true;

                    // 简化的绘制：只绘制当前位置的发射台标记
                    Building launchpadAtCenter = center.GetFirstBuilding(map);
                    if (launchpadAtCenter != null && CenteredFuelingPortUtil.IsDMSNFLaunchpad(launchpadAtCenter.def))
                    {
                        bool canPlace = false;
                        if (def.IsRocket())
                        {
                            canPlace = CenteredFuelingPortUtil.CanLaunchFromPad(def.defName, launchpadAtCenter.def.defName);
                        }
                        else if (CenteredFuelingPortUtil.IsRocketReturnedFirstStage(def.defName))
                        {
                            canPlace = CenteredFuelingPortUtil.CanRebuildOnPad(def.defName, launchpadAtCenter.def.defName);
                        }

                        // 只在中心位置绘制简单的标记
                        Color color = canPlace ? ValidColor : InvalidColor;
                        Vector3 drawPos = center.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
                        Material mat = SolidColorMaterials.SimpleSolidColorMaterial(color);
                        Graphics.DrawMesh(MeshPool.plane10, drawPos, Quaternion.identity, mat, 0);
                    }

                    return false;
                }
                catch
                {
                    // 发生错误时返回true，让原版处理
                    return true;
                }
            }
        }
    }
}
