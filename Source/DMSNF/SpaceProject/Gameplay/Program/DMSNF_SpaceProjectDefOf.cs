using RimWorld;
using Verse;

namespace DMSNF.SpaceProject.Program
{
    [DefOf]
    public static class DMSNF_SpaceProjectDefOf
    {
        public static JobDef DMSNF_AerospaceOperation = null!;

        public static JobDef DMSNF_HaulFuelToTestStand = null!;

        static DMSNF_SpaceProjectDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DMSNF_SpaceProjectDefOf));
        }
    }
}
