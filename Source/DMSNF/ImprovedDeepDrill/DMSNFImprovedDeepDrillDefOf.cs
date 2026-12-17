using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 强化深钻（Improved Deep Drill）相关 Def 引用，替代硬编码 defName 字符串。
    /// </summary>
    [DefOf]
    public static class DMSNFImprovedDeepDrillDefOf
    {
        public static ThingDef DMSNF_Improved_Deep_Drill = null!;
        public static JobDef OperateImprovedDeepDrill = null!;

        static DMSNFImprovedDeepDrillDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DMSNFImprovedDeepDrillDefOf));
        }
    }
}
