using RimWorld;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// DMSNF DefOf 类 - 方便引用游戏定义
    /// </summary>
    [DefOf]
    public static class DMSNFDefOf
    {
        // JobDef
        public static JobDef DMSNF_RetrofitBuilding = null!;
        public static JobDef DMSNF_RetrofitUninstallBuilding = null!;

        static DMSNFDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DMSNFDefOf));
        }
    }
}
