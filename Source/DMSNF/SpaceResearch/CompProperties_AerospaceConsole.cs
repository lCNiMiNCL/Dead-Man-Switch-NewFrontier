using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>试车控制台：远程操作一台试车台（1:1 连线）。</summary>
    public sealed class CompProperties_AerospaceConsole : CompProperties
    {
        /// <summary>自动连线半径（格）：落地时找最近的空闲试车台。</summary>
        public float autoLinkRadius = 15f;

        public CompProperties_AerospaceConsole()
        {
            compClass = typeof(Comp_AerospaceConsole);
        }
    }
}
