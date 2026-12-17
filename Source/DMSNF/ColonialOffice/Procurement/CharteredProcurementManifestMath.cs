using System;
using System.Collections.Generic;

namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 特许采办清单的纯核验逻辑。
    /// 与匹配类别无关：每个条目都按精确 DefName 和数量判断，任一缺失即不满足。
    /// </summary>
    internal static class CharteredProcurementManifestMath
    {
        internal static bool IsSatisfied(
            IReadOnlyList<KeyValuePair<string, int>> requirements,
            Func<string, int> actualCount)
        {
            if (requirements == null || requirements.Count == 0 || actualCount == null)
            {
                return false;
            }

            for (int i = 0; i < requirements.Count; i++)
            {
                KeyValuePair<string, int> line = requirements[i];
                if (line.Key == null || line.Value <= 0 || actualCount(line.Key) < line.Value)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
