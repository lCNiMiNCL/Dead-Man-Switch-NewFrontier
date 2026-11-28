using HarmonyLib;
using RimWorld;
using Verse;
using DMSNF.SpaceProject.LaunchComplex;
namespace DMSNF.SpaceProject.LaunchComplex.Patches
{
    /// <summary>
    /// FuelingPortUtility相关补丁 - 修改燃料端口位置计算逻辑
    /// </summary>
    public static class FuelingPortUtilityPatches
    {
        /// <summary>
        /// 补丁1: 修改建筑燃料端口位置计算，DMSNF发射台返回中心点而非前方偏移
        /// </summary>
        [HarmonyPatch(typeof(FuelingPortUtility), "GetFuelingPortCell", new[] { typeof(Building) })]
        public static class GetFuelingPortCell_Building_Patch
        {
            public static bool Prefix(Building podLauncher, ref IntVec3 __result)
            {
                if (CenteredFuelingPortUtil.IsDMSNFLaunchPad(podLauncher.def))
                {
                    __result = podLauncher.Position;
                    return false;
                }
                return true;
            }
        }

        /// <summary>
        /// 补丁2: 修改坐标+旋转的燃料端口位置计算（Postfix版本，更安全）
        /// 修复：使用Postfix避免在地图生成时Find.CurrentMap为null的问题
        /// </summary>
        [HarmonyPatch(typeof(FuelingPortUtility), "GetFuelingPortCell", new[] { typeof(IntVec3), typeof(Rot4) })]
        public static class GetFuelingPortCell_IntVec3Rot4_Patch
        {
            public static void Postfix(IntVec3 center, Rot4 rot, ref IntVec3 __result)
            {
                Map map = Find.CurrentMap;
                if (map == null) return;

                Building building = center.GetFirstBuilding(map);
                if (building != null && CenteredFuelingPortUtil.IsDMSNFLaunchPad(building.def))
                {
                    __result = building.Position;
                }
            }
        }

        /// <summary>
        /// 补丁3: 在燃料端口位置查找发射台建筑（用于燃料连接确认）
        /// </summary>
        [HarmonyPatch(typeof(FuelingPortUtility), "FuelingPortGiverAtFuelingPortCell")]
        public static class FuelingPortGiverAtFuelingPortCell_Patch
        {
            public static void Postfix(IntVec3 c, Map map, ref Building __result)
            {
                if (map == null || __result != null)
                {
                    return;
                }

                // 火箭/返回舱与发射台可能同格（GetFirstBuilding 只取首个 Building，可能是火箭）；
                // 遍历格子上的全部 Thing，按 def 过滤出发射台。
                foreach (Thing thing in map.thingGrid.ThingsListAt(c))
                {
                    if (thing is Building building && CenteredFuelingPortUtil.IsDMSNFLaunchPad(building.def))
                    {
                        __result = building;
                        return;
                    }
                }
            }
        }
    }
}
