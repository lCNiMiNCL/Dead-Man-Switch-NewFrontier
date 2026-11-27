using RimWorld;
using Verse;

namespace DMSNF.SpaceResearch
{
    [DefOf]
    public static class DMSNF_SpaceResearchDefOf
    {
        public static JobDef DMSNF_AerospaceOperation = null!;

        public static JobDef DMSNF_HaulFuelToTestStand = null!;

        static DMSNF_SpaceResearchDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DMSNF_SpaceResearchDefOf));
        }
    }
}
