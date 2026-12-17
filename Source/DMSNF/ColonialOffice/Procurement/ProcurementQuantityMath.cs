using UnityEngine;

namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 特许采办草案数量调量纯逻辑：保证调量后的 lines 数量不会低于 1。
    /// </summary>
    internal static class ProcurementQuantityMath
    {
        internal static int ReduceRequiredToFit(int required, float currentSum, int maxTarget, float quotaPerUnit)
        {
            if (required <= 1 || currentSum <= maxTarget || quotaPerUnit <= 0f)
            {
                return required;
            }

            int remove = Mathf.Max(1, Mathf.CeilToInt((currentSum - maxTarget) / quotaPerUnit));
            return Mathf.Max(1, required - remove);
        }
    }
}
