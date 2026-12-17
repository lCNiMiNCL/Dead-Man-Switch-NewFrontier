namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 物资配给周期上限计算公式；在目录 XML 中于 <c>maxPerOrder</c> 下一行用 <c>allowanceFormula</c> 指定，与 <c>category</c> 解耦。
    /// </summary>
    public enum MaterielAllowanceFormula
    {
        /// <summary>① 大宗：中间值 = B × C</summary>
        Bulk,

        /// <summary>② 高价值：中间值 = ceil(B × (1 + (C−1) × highValueCertStep))</summary>
        HighValue,

        /// <summary>③ 小口径弹：中间值 = ceil(B × C × smallCaliberAllowanceFactor)</summary>
        SmallCaliberAmmo,

        /// <summary>④ 大口径炮弹：中间值 = ceil(B × C × largeCaliberShellAllowanceFactor)</summary>
        LargeCaliberShell
    }
}
