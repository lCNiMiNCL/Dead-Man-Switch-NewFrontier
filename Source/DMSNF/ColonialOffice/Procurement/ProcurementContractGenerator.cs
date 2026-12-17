using System.Collections.Generic;
using DMSNF;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementContractGenerator
	{
		private const int ProcurementMaxMultiplier = 50;

		internal static List<ProcurementItem> GenerateDraft(int quadrumKey, out int contractSilverValue)
		{
			GameComponent_DMSNFColonialOfficeCpcbQualifications qual = GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet();
			if (qual == null || qual.ObtainedBranchCount == 0)
			{
				contractSilverValue = 0;
				return new List<ProcurementItem>();
			}

			CpcbBranch highest = ResolveHighestObtainedBranch(qual);
			float wealth = ResolvePrimaryWealth();
			float scale = DMSNF_Mod.Settings?.procurementContractScale ?? 1f;

			contractSilverValue = Mathf.RoundToInt(
				ProcurementEconomy.BaseSilverForBranch(highest)
				* ProcurementEconomy.WealthFactorForMap(wealth)
				* scale);

			int seed = quadrumKey ^ (Find.World?.info?.name?.GetHashCode() ?? 0);
			Rand.PushState(seed);
			try
			{
				List<ProcurementBundleSelector.PickedCatalogLine> picked = ProcurementBundleSelector.SelectAndFill(qual);
				if (picked.Count == 0)
				{
					contractSilverValue = 0;
					return new List<ProcurementItem>();
				}

				List<PoolEntry> poolEntries = ToPoolEntries(picked);
				List<ProcurementItem> draft = AllocateInitialQuantities(poolEntries, contractSilverValue);
				TuneToTargetAg(draft, contractSilverValue);
				return draft;
			}
			finally
			{
				Rand.PopState();
			}
		}

		private static CpcbBranch ResolveHighestObtainedBranch(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			for (int i = (int)CpcbBranch.PM; i >= 0; i--)
			{
				if (qual.Has((CpcbBranch)i))
				{
					return (CpcbBranch)i;
				}
			}

			return CpcbBranch.BS;
		}

		private static float ResolvePrimaryWealth()
		{
			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			Map? map = scope != null
				? ColonialOfficeColonyScopeUtility.ResolveMap(scope.PrimaryAuditMapUniqueId)
				: null;
			if (map == null)
			{
				map = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
			}

			return map?.wealthWatcher?.WealthTotal ?? 0f;
		}

		private readonly struct PoolEntry
		{
			internal readonly int CatalogIndex;
			internal readonly MaterielCatalog.Offer Offer;

			internal PoolEntry(int catalogIndex, MaterielCatalog.Offer offer)
			{
				CatalogIndex = catalogIndex;
				Offer = offer;
			}
		}

		private static List<PoolEntry> ToPoolEntries(List<ProcurementBundleSelector.PickedCatalogLine> picked)
		{
			List<PoolEntry> list = new List<PoolEntry>(picked.Count);
			for (int i = 0; i < picked.Count; i++)
			{
				ProcurementBundleSelector.PickedCatalogLine line = picked[i];
				list.Add(new PoolEntry(line.CatalogIndex, line.Offer));
			}

			return list;
		}

		private static List<ProcurementItem> AllocateInitialQuantities(List<PoolEntry> picked, int targetAg)
		{
			List<ProcurementItem> lines = new List<ProcurementItem>();
			float[] shares = new float[picked.Count];
			float sum = 0f;
			for (int i = 0; i < picked.Count; i++)
			{
				shares[i] = Rand.Range(0.4f, 1f);
				sum += shares[i];
			}

			int assignedAg = 0;
			for (int i = 0; i < picked.Count; i++)
			{
				PoolEntry entry = picked[i];
				float quota = Mathf.Max(0.1f, entry.Offer.QuotaPerUnit);
				int lineAg = i == picked.Count - 1
					? Mathf.Max(Mathf.CeilToInt(quota), targetAg - assignedAg)
					: Mathf.Max(Mathf.CeilToInt(quota), Mathf.RoundToInt(targetAg * (shares[i] / sum)));
				int qty = Mathf.Max(1, Mathf.FloorToInt(lineAg / quota));
				int cap = Mathf.Max(entry.Offer.MaxPerOrder, entry.Offer.MaxPerOrder * ProcurementMaxMultiplier / 10);
				qty = Mathf.Min(qty, cap);
				lines.Add(new ProcurementItem(entry.Offer.ThingDefName, qty));
				assignedAg += Mathf.RoundToInt(qty * quota);
			}

			return lines;
		}

		private static void TuneToTargetAg(List<ProcurementItem> lines, int targetAg)
		{
			if (lines.Count == 0)
			{
				return;
			}

			int minAg = Mathf.RoundToInt(targetAg * (1f - ProcurementEconomy.TargetToleranceFraction));
			int maxAg = Mathf.RoundToInt(targetAg * (1f + ProcurementEconomy.TargetToleranceFraction));
			ProcurementItem bulk = lines[0];
			for (int i = 1; i < lines.Count; i++)
			{
				if (ProcurementEconomy.QuotaPerUnitForDef(lines[i].thingDefName)
					< ProcurementEconomy.QuotaPerUnitForDef(bulk.thingDefName))
				{
					bulk = lines[i];
				}
			}

			int iterGuard = 0;
			while (ProcurementEconomy.SumQuotaValue(lines) < minAg && iterGuard++ < 10000)
			{
				bulk.required += Mathf.Max(1, Mathf.CeilToInt(
					(minAg - ProcurementEconomy.SumQuotaValue(lines)) / ProcurementEconomy.QuotaPerUnitForDef(bulk.thingDefName)));
			}

			iterGuard = 0;
			while (ProcurementEconomy.SumQuotaValue(lines) > maxAg && bulk.required > 1 && iterGuard++ < 10000)
			{
				int newRequired = ProcurementQuantityMath.ReduceRequiredToFit(
					bulk.required,
					ProcurementEconomy.SumQuotaValue(lines),
					maxAg,
					ProcurementEconomy.QuotaPerUnitForDef(bulk.thingDefName));
				if (newRequired >= bulk.required)
				{
					break;
				}

				bulk.required = newRequired;
			}
		}
	}
}
