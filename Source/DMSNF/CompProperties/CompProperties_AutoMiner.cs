using Verse;

namespace DMSNF
{
    public class CompProperties_AutoMiner : CompProperties
    {
        // 自动工作效率（每tick工作量，原版工作基准总量是10000）
        public float autoWorkSpeed = 6.13f;

        // 产量系数（1.0 = 100%）
        public float yieldFactor = 0.9f;

        // 工作结算间隔（tick）
        public int tickInterval = 60;

        public CompProperties_AutoMiner()
        {
            compClass = typeof(CompAutoMiner);
        }
    }
}
