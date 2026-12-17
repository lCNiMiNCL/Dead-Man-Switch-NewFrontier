using System;

namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 特许采办物资表进度显示用纯逻辑。
    /// </summary>
    internal static class ProcurementProgressMath
    {
        internal static int Remaining(int required, int delivered)
        {
            return Math.Max(0, required - delivered);
        }
    }
}
