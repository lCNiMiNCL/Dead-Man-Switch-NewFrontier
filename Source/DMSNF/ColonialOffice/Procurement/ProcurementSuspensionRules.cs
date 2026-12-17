namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 特许采办违约暂停的纯逻辑判定：违约状态只在其发生的季度内生效。
    /// 独立成纯函数以便单元测试覆盖跨季状态残留回归。
    /// </summary>
    internal static class ProcurementSuspensionRules
    {
        internal static bool IsDefaultActiveForQuadrum(
            bool defaulted,
            int defaultQuadrumKey,
            int currentQuadrumKey)
        {
            return defaulted && defaultQuadrumKey == currentQuadrumKey;
        }
    }
}
