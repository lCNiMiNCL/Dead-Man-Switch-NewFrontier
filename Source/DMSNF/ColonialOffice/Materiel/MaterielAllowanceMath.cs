using DMSNF;

using UnityEngine;

using Verse;



namespace DMSNF.ColonialOffice

{

    /// <summary>

    /// 物资配给周期库存上限：<c>maxPerOrder</c> 为 B；<c>allowanceFormula</c> 指定公式（与 category 无关）。

    /// </summary>

    internal static class MaterielAllowanceMath

    {

        internal static int ComputePeriodCap(in MaterielCatalog.Offer offer, int obtainedBranchCount)

        {

            int baseAllowance = offer.MaxPerOrder;

            if (baseAllowance < 1)

            {

                return 0;

            }



            int effectiveCert = Mathf.Max(1, obtainedBranchCount);

            int bandResult;

            switch (offer.AllowanceFormula)

            {

                case MaterielAllowanceFormula.Bulk:

                    bandResult = baseAllowance * effectiveCert;

                    break;

                case MaterielAllowanceFormula.HighValue:

                    {

                        float certMultiplier = 1f + (effectiveCert - 1) * MaterielAllowanceTuning.HighValueCertStep;

                        bandResult = Mathf.Max(1, Mathf.CeilToInt(baseAllowance * certMultiplier));

                        break;

                    }

                case MaterielAllowanceFormula.SmallCaliberAmmo:

                    bandResult = Mathf.Max(

                        1,

                        Mathf.CeilToInt(baseAllowance * effectiveCert * MaterielAllowanceTuning.SmallCaliberAllowanceFactor));

                    break;

                case MaterielAllowanceFormula.LargeCaliberShell:

                    bandResult = Mathf.Max(

                        1,

                        Mathf.CeilToInt(baseAllowance * effectiveCert * MaterielAllowanceTuning.LargeCaliberShellAllowanceFactor));

                    break;

                default:

                    bandResult = baseAllowance * effectiveCert;

                    break;

            }



            return ApplyGlobalMultiplier(bandResult);

        }



        private static int ApplyGlobalMultiplier(int bandResult)

        {

            if (bandResult <= 0)

            {

                return 0;

            }



            float mult = DMSNF_ModSettings.ResolveMaterielAllowanceMultiplier();

            if (Mathf.Approximately(mult, 1f))

            {

                return bandResult;

            }



            return Mathf.Max(1, Mathf.CeilToInt(bandResult * mult));

        }

    }

}


