using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementEconomy
	{
		internal const int DefaultPenaltyQuota = 1500;
		internal const int DefaultGoodwillDelta = -10;
		internal const int ShuttleCallsPerQuadrum = 1;
		internal const float TargetToleranceFraction = 0.15f;

		internal static int BaseSilverForBranch(CpcbBranch branch)
		{
			switch (branch)
			{
				case CpcbBranch.BS:
					return 400;
				case CpcbBranch.MN:
					return 800;
				case CpcbBranch.SE:
					return 1200;
				case CpcbBranch.WP:
				case CpcbBranch.PM:
					return 1600;
				default:
					return 400;
			}
		}

		internal static float WealthFactorForMap(float wealthTotal)
		{
			if (wealthTotal < 50000f)
			{
				return 0.5f;
			}

			if (wealthTotal < 150000f)
			{
				return 1f;
			}

			if (wealthTotal < 300000f)
			{
				return 1.5f;
			}

			return 2f;
		}

		internal static float QuotaPerUnitForDef(string thingDefName)
		{
			if (thingDefName.NullOrEmpty())
			{
				return 1f;
			}

			if (QuotaCache.TryGetValue(thingDefName, out float quota))
			{
				return quota;
			}

			ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName);
			if (def != null)
			{
				return Mathf.Max(0.1f, Mathf.Round(def.BaseMarketValue * 10f) / 10f);
			}

			return 1f;
		}

		// 目录内配额按 ThingDef 缓存；CE 激活态变化时目录重建，缓存同指纹失效（与 MaterielCatalog.Offers 惰性重建模式一致）。
		private static bool? cachedQuotaCeActive;
		private static Dictionary<string, float> quotaCache = null!;

		private static Dictionary<string, float> QuotaCache
		{
			get
			{
				bool ce = CombatExtendedIntegration.IsActive;
				if (quotaCache == null || cachedQuotaCeActive != ce)
				{
					cachedQuotaCeActive = ce;
					var dict = new Dictionary<string, float>(MaterielCatalog.OfferCount);
					for (int i = 0; i < MaterielCatalog.OfferCount; i++)
					{
						MaterielCatalog.Offer offer = MaterielCatalog.GetOffer(i);
						dict[offer.ThingDefName] = offer.QuotaPerUnit;
					}

					quotaCache = dict;
				}

				return quotaCache;
			}
		}

		internal static float SumQuotaValue(IReadOnlyList<ProcurementItem> items)
		{
			float sum = 0f;
			if (items == null)
			{
				return 0f;
			}

			for (int i = 0; i < items.Count; i++)
			{
				ProcurementItem line = items[i];
				sum += line.required * QuotaPerUnitForDef(line.thingDefName);
			}

			return sum;
		}
	}
}
