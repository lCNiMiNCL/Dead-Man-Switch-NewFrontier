using Verse;

namespace DMSNF
{
    public class CompProperties_FoldableSolarArray : CompProperties
    {
        public string foldedDefName = "DMSNF_Foldable_SolarArray";
        public string unfoldedDefName = "DMSNF_Foldable_SolarArray_Unfolded";

        // 当前挂载到的 Def 是否处于“收起”状态。
        public bool isFolded = true;

        public CompProperties_FoldableSolarArray()
        {
            compClass = typeof(CompFoldableSolarArray);
        }
    }
}

