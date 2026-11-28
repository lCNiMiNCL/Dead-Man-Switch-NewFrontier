using Verse;

namespace DMSNF.SpaceProject.EngineTesting
{
    /// <summary>试车控制台：远程操作一台试车台（1:1 连线）。</summary>
    public sealed class CompProperties_AerospaceConsole : CompProperties
    {
        public CompProperties_AerospaceConsole()
        {
            compClass = typeof(Comp_AerospaceConsole);
        }
    }
}
