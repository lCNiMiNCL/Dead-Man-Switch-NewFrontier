using System;

namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 征购物资表进度显示用纯逻辑。
    /// </summary>
    internal static class ProcurementProgressMath
    {
        internal static int Remaining(int required, int delivered)
        {
            return Math.Max(0, required - delivered);
        }
    }
}
