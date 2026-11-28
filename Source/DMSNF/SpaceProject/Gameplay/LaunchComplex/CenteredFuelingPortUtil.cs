using RimWorld;
using Verse;
using UnityEngine;
using System.Reflection;

namespace DMSNF.SpaceProject.LaunchComplex
{
    /// <summary>
    /// 发射台工具类：识别 DMSNF 发射台并取燃料口材质。
    /// 火箭建造入口已移交 PioneerFrameworkLite，本类不再包含火箭/回收舱判定与建造校验。
    /// </summary>
    internal static class CenteredFuelingPortUtil
    {
        /// <summary>
        /// 检查是否为 DMSNF 发射台（小型或大型）。
        /// </summary>
        internal static bool IsDMSNFLaunchPad(ThingDef def)
        {
            return def != null && (def.defName == "DMSNF_LaunchpadS" || def.defName == "DMSNF_LaunchpadL");
        }

        /// <summary>
        /// 获取燃料端口材质（用于发射台幽灵绘制）。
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
