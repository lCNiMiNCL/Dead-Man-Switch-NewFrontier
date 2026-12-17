using RimWorld;
using Verse;

namespace DMSNF
{
    [DefOf]
    public static class DMSNF_DrillCommissionDefOf
    {
        public static JobDef DMSNF_DeliverDrillMaterial = null!;

        static DMSNF_DrillCommissionDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DMSNF_DrillCommissionDefOf));
        }
    }
}
