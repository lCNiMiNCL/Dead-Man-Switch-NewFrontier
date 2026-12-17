namespace DMSNF
{
    internal static class DMSNF_ModSettings
    {
        internal static float ResolveMaterielAllowanceMultiplier()
        {
            return 1f;
        }

        internal static int ResolveMaterielRestockIntervalDays()
        {
            return 7;
        }
    }

    internal static class MaterielAllowanceTuning
    {
        internal static float HighValueCertStep => 0.5f;
        internal static float SmallCaliberAllowanceFactor => 1.5f;
        internal static float LargeCaliberShellAllowanceFactor => 0.5f;
    }
}

namespace DMSNF.ColonialOffice
{
    internal static class MaterielCatalog
    {
        internal const int CatTechnicalDocuments = 0;
        internal const int CatFoodAndDrug = 1;
        internal const int CatRawMaterials = 2;
        internal const int CatFabric = 3;
        internal const int CatManufacturingEngineering = 4;
        internal const int CatWeapons = 5;
        internal const int CatAmmo = 6;

        internal const int CatWeaponsAndAmmo = CatWeapons;

        internal readonly struct Offer
        {
            internal readonly int MaxPerOrder;
            internal readonly MaterielAllowanceFormula AllowanceFormula;

            internal Offer(int maxPerOrder, MaterielAllowanceFormula allowanceFormula)
            {
                MaxPerOrder = maxPerOrder;
                AllowanceFormula = allowanceFormula;
            }
        }
    }
}
