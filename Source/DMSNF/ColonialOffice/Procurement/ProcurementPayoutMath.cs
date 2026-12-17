using System;

namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 特许采办结算与 UI 预览共用的收益换算，避免预览与实际结算出现取整/保底差异。
    /// </summary>
    internal static class ProcurementPayoutMath
    {
        internal static long ComputeQuotaGain(int totalQ, int quotaPct)
        {
            return (long)totalQ * quotaPct / 100L;
        }

        internal static long ComputeSilverGain(int totalQ, int silverPct)
        {
            return (long)totalQ * silverPct / 100L;
        }

        internal static long ComputeMilitaryGain(int totalQ, int militaryPct, int quotaPerMilitaryPoint)
        {
            if (militaryPct <= 0 || quotaPerMilitaryPoint <= 0)
            {
                return 0L;
            }

            long raw = (long)totalQ * militaryPct / 100L / quotaPerMilitaryPoint;
            return Math.Max(1L, raw);
        }
    }
}
