using Verse;

namespace DMSNF.SpaceProject.EngineTesting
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

        /// <summary>装药倍率下限（工质加入量的最小值）。</summary>
        public float minCharge = EngineTestAccidentMath.MinCharge;

        /// <summary>装药倍率上限。</summary>
        public float maxCharge = EngineTestAccidentMath.MaxCharge;

        /// <summary>条带吸附步长。</summary>
        public float chargeStep = 0.05f;

        /// <summary>单趟加注的上限；实际还会被工质堆叠上限压住。</summary>
        public int haulTripCap = 75;

        /// <summary>每趟装载的固定工时（tick）。</summary>
        public int loadTicksBase = 20;

        /// <summary>每装 1 单位工质的工时（tick）。</summary>
        public float loadTicksPerUnit = 2f;

        /// <summary>工质物品；为空表示该设施不需要加注。</summary>
        public ThingDef? fuelDef;

        /// <summary>脱落事故落地的残骸。</summary>
        public ThingDef? wreckDef;

        public CompProperties_AerospaceFacility()
        {
            compClass = typeof(Comp_AerospaceFacility);
        }
    }
}
