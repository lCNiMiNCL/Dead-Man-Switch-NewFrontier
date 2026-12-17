using System;
using Verse;

namespace DMSNF.ColonialOffice
{
    /// <summary>Frozen settlement obligation, remaining balances, and any uncertain delivery stage.</summary>
    internal sealed class ProcurementPayoutState : IExposable
    {
        internal int quotaRemaining;
        internal int silverRemaining;
        internal int militaryRemaining;

        // A side effect that threw may already have delivered resources. Never retry it automatically.
        internal string? deliveryInProgress;

        public ProcurementPayoutState()
        {
        }

        internal ProcurementPayoutState(int quota, int silver, int military)
        {
            quotaRemaining = Math.Max(0, quota);
            silverRemaining = Math.Max(0, silver);
            militaryRemaining = Math.Max(0, military);
        }

        internal bool IsPaid => quotaRemaining == 0 && silverRemaining == 0 && militaryRemaining == 0
            && deliveryInProgress == null;

        public void ExposeData()
        {
            Scribe_Values.Look(ref quotaRemaining, "quotaRemaining", 0);
            Scribe_Values.Look(ref silverRemaining, "silverRemaining", 0);
            Scribe_Values.Look(ref militaryRemaining, "militaryRemaining", 0);
            Scribe_Values.Look(ref deliveryInProgress, "deliveryInProgress");
        }
    }
}
