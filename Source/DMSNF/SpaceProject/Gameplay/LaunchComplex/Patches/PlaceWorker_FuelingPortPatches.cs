using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using System.Collections.Generic;
using DMSNF.SpaceProject.LaunchComplex;
namespace DMSNF.SpaceProject.LaunchComplex.Patches
{
    /// <summary>
    /// PlaceWorker_FuelingPort相关补丁 - 发射台幽灵绘制
    /// </summary>
    public static class PlaceWorker_FuelingPortPatches
    {
        /// <summary>
        /// 补丁: 自定义发射台燃料端口幽灵绘制（显示在中心点）
        /// </summary>
        [HarmonyPatch(typeof(PlaceWorker_FuelingPort), "DrawGhost")]
        public static class DrawGhost_Patch
        {
            public static bool Prefix(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null!)
            {
                if (!CenteredFuelingPortUtil.IsDMSNFLaunchPad(def))
                    return true;

                Vector3 drawPos = center.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays);
                Material mat = CenteredFuelingPortUtil.GetFuelingPortMat();
                if (mat != null)
                {
                    Graphics.DrawMesh(MeshPool.plane10, drawPos, Quaternion.identity, mat, 0);
                }
                return false;
            }
        }
    }
}
