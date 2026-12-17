using RimWorld;
using Verse;

namespace DMSNF
{
    /// <summary>轨道自动化系统用到的 Def 引用。</summary>
    [DefOf]
    public static class DMSNF_RailDefOf
    {
        public static JobDef DMSNF_DoStagedBill = null!;

        public static JobDef DMSNF_OperateAutonomousBench = null!;

        static DMSNF_RailDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DMSNF_RailDefOf));
        }
    }
}
