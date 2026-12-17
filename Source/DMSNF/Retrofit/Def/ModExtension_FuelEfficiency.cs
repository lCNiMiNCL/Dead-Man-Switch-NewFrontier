using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 为 RetrofitDef 提供燃料消耗倍率配置。
    /// 由 XML 中的 modExtensions 引用：
    /// <li Class="DMS.NF.Retrofit.ModExtension_FuelEfficiency">
    ///   <fuelConsumptionFactor>0.6</fuelConsumptionFactor>
    /// </li>
    /// </summary>
    public class ModExtension_FuelEfficiency : DefModExtension
    {
        /// <summary>
        /// 燃料消耗倍率（0.6 = 每次消耗量 *0.6，即 -40%）。
        /// </summary>
        public float fuelConsumptionFactor = 1f;
    }
}
