using RimWorld;
using Verse;
using UnityEngine;
using System.Reflection;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// 发射台和火箭相关工具类
    /// </summary>
    internal static class CenteredFuelingPortUtil
    {
        /// <summary>
        /// 检查是否为DMSNF发射台（小型或大型）
        /// </summary>
        internal static bool IsDMSNFLaunchpad(ThingDef def)
        {
            return def != null && (def.defName == "DMSNF_LaunchpadS" || def.defName == "DMSNF_LaunchpadL");
        }

        /// <summary>
        /// 检查是否为重型火箭（只能在大型发射台上发射）
        /// </summary>
        internal static bool IsHeavyRocket(string defName)
        {
            return defName == "DMSNF_Building_CV12R" ||
                   defName == "DMSNF_Building_CV8R" ||
                   defName == "DMSNF_Building_CV10R";
        }

        /// <summary>
        /// 检查是否为可回收火箭的第一级助推器（返回舱）
        /// </summary>
        internal static bool IsRocketReturnedFirstStage(string defName)
        {
            return defName == "DMSNF_Building_CV3R_Returned" ||
                   defName == "DMSNF_Building_CV8R_Returned" ||
                   defName == "DMSNF_Building_CV12R_Returned";
        }

        /// <summary>
        /// 获取返回舱对应的火箭defName
        /// </summary>
        internal static string GetRocketDefNameFromReturned(string returnedDefName)
        {
            return returnedDefName.Replace("_Returned", "");
        }

        /// <summary>
        /// 检查返回舱是否可以在指定发射台上重建
        /// CV-3可在S和L上重建，CV-8和CV-12只能在L上重建
        /// </summary>
        internal static bool CanRebuildOnPad(string returnedDefName, string launchpadDefName)
        {
            if (launchpadDefName == "DMSNF_LaunchpadL")
                return true; // 大型发射台支持所有
            if (launchpadDefName == "DMSNF_LaunchpadS")
                return returnedDefName == "DMSNF_Building_CV3R_Returned"; // 小型只支持CV-3
            return false;
        }

        /// <summary>
        /// 检查是否为DMSNF火箭
        /// </summary>
        internal static bool IsDMSNFRocket(string defName)
        {
            return defName.StartsWith("DMSNF_Building_CV") || 
                   defName == "DMSNF_TestRocket";
        }

        /// <summary>
        /// 检查是否为原版运输仓发射器
        /// </summary>
        internal static bool IsVanillaPodLauncher(ThingDef def)
        {
            return def?.building?.hasFuelingPort == true && 
                   !IsDMSNFLaunchpad(def);
        }

        /// <summary>
        /// 检查指定火箭是否可以在指定发射台上发射
        /// </summary>
        internal static bool CanLaunchFromPad(string rocketDefName, string launchpadDefName)
        {
            if (launchpadDefName == "DMSNF_LaunchpadS" && IsHeavyRocket(rocketDefName))
                return false;
            return true;
        }

        /// <summary>
        /// 获取燃料端口材质（用于幽灵绘制）
        /// </summary>
        internal static Material GetFuelingPortMat()
        {
            var field = typeof(PlaceWorker_FuelingPort).GetField("FuelingPortCellMaterial",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (field != null)
                return (field.GetValue(null) as Material)!;
            return SolidColorMaterials.SimpleSolidColorMaterial(new Color(1f, 0.8f, 0f, 0.5f));
        }
    }
}
