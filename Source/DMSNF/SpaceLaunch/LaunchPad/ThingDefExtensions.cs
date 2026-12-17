using RimWorld;
using Verse;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// ThingDef扩展方法
    /// </summary>
    public static class ThingDefExtensions
    {
        /// <summary>
        /// 检查该ThingDef是否为DMSNF火箭（具有可发射组件、需要燃料端口且符合命名约定）
        /// 排除不需要燃料端口的远古/机械运输仓
        /// </summary>
        public static bool IsRocket(this ThingDef def)
        {
            if (def?.comps == null) return false;
            foreach (var comp in def.comps)
            {
                if (comp is CompProperties_Launchable_TransportPod launchable)
                {
                    // 排除不需要燃料端口的火箭（远古/机械运输仓）
                    if (!launchable.requiresFuelingPort)
                        return false;
                    return true;
                }
            }
            return def.defName.StartsWith("DMSNF_Building_CV") || def.defName == "DMSNF_TestRocket";
        }
    }
}
