using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using System.Collections.Generic;
using DMSNF.SpaceLaunch.LaunchPad;

namespace DMSNF.SpaceLaunch.LaunchPad.Patches
{
    /// <summary>
    /// 为第一级助推器（使用PlaceWorker_NotUnderRoof）添加发射台放置引导
    /// 注意：只添加简单的中心点标记，避免复杂的渲染操作
    /// </summary>
    public static class PlaceWorker_NotUnderRoof_DrawGhost_Patch
    {
        // 视觉标记颜色
        private static readonly Color ValidCenterColor = new Color(0f, 1f, 0.2f, 0.6f);      // 亮绿色-有效
        private static readonly Color InvalidCenterColor = new Color(1f, 0.2f, 0.2f, 0.6f);   // 红色-无效

        /// <summary>
        /// 修补 PlaceWorker.DrawGhost 基类方法
        /// </summary>
        [HarmonyPatch(typeof(PlaceWorker), "DrawGhost")]
        public static class PlaceWorker_DrawGhost_Patch
        {
            public static void Postfix(PlaceWorker __instance, ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null!)
            {
                try
                {
                    // 仅当是 PlaceWorker_NotUnderRoof 且是第一级助推器时绘制引导
                    if (!(__instance is PlaceWorker_NotUnderRoof))
                        return;

                    if (!CenteredFuelingPortUtil.IsRocketReturnedFirstStage(def.defName))
                        return;

                    // 安全检查：确保地图有效
                    if (Find.CurrentMap == null)
                        return;

                    // 只绘制简单的中心点标记，避免复杂的循环和线条绘制
                    DrawSimpleCenterMarker(def, center);
                }
                catch
                {
                    // 忽略任何绘制错误，避免崩溃
                }
            }
        }

        /// <summary>
        /// 绘制简单的中心标记 - 只在鼠标位置绘制一个标记
        /// </summary>
        private static void DrawSimpleCenterMarker(ThingDef def, IntVec3 center)
        {
            // 检查当前位置是否有发射台
            Building launchpad = center.GetFirstBuilding(Find.CurrentMap);
            if (launchpad == null)
                return;

            // 检查是否是DMSNF发射台
            if (!CenteredFuelingPortUtil.IsDMSNFLaunchpad(launchpad.def))
                return;

            // 检查发射台是否支持该回收物
            bool canPlace = CenteredFuelingPortUtil.CanRebuildOnPad(def.defName, launchpad.def.defName);
            
            // 在中心位置绘制简单的标记
            Color markerColor = canPlace ? ValidCenterColor : InvalidCenterColor;
            Vector3 drawPos = center.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
            
            // 简单的实心圆点
            Material mat = SolidColorMaterials.SimpleSolidColorMaterial(markerColor);
            Vector3 scale = new Vector3(1.0f, 1f, 1.0f);
            Matrix4x4 matrix = Matrix4x4.TRS(drawPos, Quaternion.identity, scale);
            Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
        }
    }
}
