using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>设施职责：发射台只展示飞行事件，试车台可以开始发动机试车。</summary>
    public enum AerospaceFacilityKind
    {
        LaunchPad = 0,
        TestStand = 1
    }

    public sealed class CompProperties_AerospaceFacility : CompProperties
    {
        public AerospaceFacilityKind kind = AerospaceFacilityKind.LaunchPad;

        public CompProperties_AerospaceFacility()
        {
            compClass = typeof(Comp_AerospaceFacility);
        }
    }
}
