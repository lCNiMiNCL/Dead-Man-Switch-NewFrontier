using UnityEngine;

namespace DMSNF.ColonialOffice
{
    /// <summary>
    /// 殖民办公室经济母尺 v0.2：物资目录配额由 <see cref="MaterielCatalogEntryDef"/> XML 维护。
    /// </summary>
    internal static class MaterielEconomyRates
    {
        /// <summary>名义：1 配额点数 = 1 标准银当量（SE）；单件扣费 = round(MV × k)。</summary>
        internal const int QuotaPeriodIncomeDefault = 360;

        /// <summary>新游戏默认配额结余（Scenario ScenPart 可覆盖）。</summary>
        internal const int DefaultQuotaBalance = 0;

        /// <summary>玩家首次获得任一 CPCB 资质：殖民舰队后勤部即时奖励（全局始终只有一次）。</summary>
        internal const int CpcbFirstGrantBonusQuotaPoints = 500;

        /// <summary>每季度首日每持有一档 CPCB 资质发放的配额点数。</summary>
        internal const int SeasonalQuotaPointsPerCertificate = 500;

        /// <summary>物资配给周期补货间隔（天）；来自模组设置，改后于下次排期补货生效。</summary>
        internal static int MaterielRestockIntervalDays => DMSNF.DMSNF_ModSettings.ResolveMaterielRestockIntervalDays();

        internal const int BaseSilverPerProcurementPeriod = 10000;
        internal const int BaseQuotaPerProcurementPeriod = 1200;
        internal const int BaseMilitaryPerProcurementPeriod = 5;

        internal const float MilitaryPerQuota = 256f;
        internal const float SilverPerQuota = 1f;

        /// <summary>估算单件配额点数（策划填 XML 参考）：round(MV × k) 保留 1 位小数、最小 0.1。</summary>
        internal static float QuotaPerUnit(float marketValue, int categoryIndex, bool manufacturingRare = false)
        {
            float k = CategoryMultiplier(categoryIndex, manufacturingRare);
            return Mathf.Max(0.1f, Mathf.Round(marketValue * k * 10f) / 10f);
        }

        internal static int MaxPerOrder(int quotaPerUnit, int categoryIndex)
        {
            float alpha = CategoryPeriodShare(categoryIndex);
            int capQuota = Mathf.FloorToInt(QuotaPeriodIncomeDefault * alpha);
            int fromShare = quotaPerUnit > 0 ? capQuota / quotaPerUnit : 1;
            int hard = CategoryHardMax(categoryIndex);
            return Mathf.Clamp(fromShare, 1, hard);
        }

        private static float CategoryMultiplier(int categoryIndex, bool manufacturingRare)
        {
            switch (categoryIndex)
            {
                case MaterielCatalog.CatTechnicalDocuments:
                    return 1.1f;
                case MaterielCatalog.CatFoodAndDrug:
                    return 1.25f;
                case MaterielCatalog.CatRawMaterials:
                case MaterielCatalog.CatFabric:
                    return 1f;
                case MaterielCatalog.CatManufacturingEngineering:
                    return manufacturingRare ? 0.6f : 1.1f;
                case MaterielCatalog.CatWeaponsAndAmmo:
                    return 1.3f;
                case MaterielCatalog.CatAmmo:
                    return 1f;
                default:
                    return 1f;
            }
        }

        private static float CategoryPeriodShare(int categoryIndex)
        {
            // 七类份额之和必须为 1.0（归一化），否则单类配额上限偏高。
            switch (categoryIndex)
            {
                case MaterielCatalog.CatTechnicalDocuments:
                    return 0.08f;
                case MaterielCatalog.CatFoodAndDrug:
                    return 0.28f;
                case MaterielCatalog.CatRawMaterials:
                case MaterielCatalog.CatFabric:
                    return 0.22f;
                case MaterielCatalog.CatManufacturingEngineering:
                    return 0.14f;
                case MaterielCatalog.CatWeapons:
                    return 0.04f;
                case MaterielCatalog.CatAmmo:
                    return 0.02f;
                default:
                    return 0.2f;
            }
        }

        private static int CategoryHardMax(int categoryIndex)
        {
            switch (categoryIndex)
            {
                case MaterielCatalog.CatTechnicalDocuments:
                    return 2;
                case MaterielCatalog.CatFoodAndDrug:
                    return 40;
                case MaterielCatalog.CatRawMaterials:
                case MaterielCatalog.CatFabric:
                    return 200;
                case MaterielCatalog.CatManufacturingEngineering:
                    return 25;
                case MaterielCatalog.CatWeaponsAndAmmo:
                    return 2;
                case MaterielCatalog.CatAmmo:
                    return 500;
                default:
                    return 99;
            }
        }
    }
}
