using Verse;

namespace DMSNF.MechCharger
{
    /// <summary>
    /// Per-def tuning for mech charger behavior.
    /// </summary>
    public class ModExtension_MechChargerTuning : DefModExtension
    {
        // 1.0 = vanilla speed. 1.5 = 50% faster.
        public float chargeRateFactor = 1f;

        // 1.0 = vanilla waste relation to charge rate.
        public float wasteRateFactor = 1f;
    }
}
