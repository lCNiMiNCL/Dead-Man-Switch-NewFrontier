using RimWorld;
using Verse;

namespace DMSNF.SpaceLaunch.LaunchPad
{
    /// <summary>
    /// 发射台重建流程所需 Def 引用。
    /// </summary>
    [DefOf]
    public static class DMSNFLaunchPadDefOf
    {
        public static JobDef DMSNF_RebuildRocket = null!;
        public static DesignationDef DMSNF_DesignateRebuildRocket = null!;

        static DMSNFLaunchPadDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DMSNFLaunchPadDefOf));
        }
    }
}
