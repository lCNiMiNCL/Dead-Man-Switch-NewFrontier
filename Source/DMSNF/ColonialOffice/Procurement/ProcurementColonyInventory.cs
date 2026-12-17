using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementColonyInventory
	{
		private static readonly List<Map> ScopeScratch = new List<Map>();

		// Audit-scope stock does not guarantee stock on the actual pod deployment map.
		internal static int GetStockCount(string thingDefName)
		{
			ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName);
			if (def == null)
			{
				return 0;
			}

			CollectScopeMaps();
			int total = 0;
			for (int m = 0; m < ScopeScratch.Count; m++)
			{
				total += GetStockCountOnMap(def, ScopeScratch[m]);
			}

			return total;
		}

		internal static int GetStockCountOnMap(string thingDefName, Map map)
		{
			ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(thingDefName);
			return def == null ? 0 : GetStockCountOnMap(def, map);
		}

		private static int GetStockCountOnMap(ThingDef def, Map map)
		{
			List<Thing> things = map?.listerThings?.ThingsOfDef(def)!;
			if (things == null)
			{
				return 0;
			}

			int total = 0;
			for (int i = 0; i < things.Count; i++)
			{
				Thing thing = things[i];
				if (IsEligibleProcurementStock(thing))
				{
					total += thing.stackCount;
				}
			}

			return total;
		}

		internal static void BuildTransferablesForContract(Map loadingMap, IReadOnlyList<ProcurementItem> remainingLines, List<TransferableOneWay> transferables)
		{
			transferables.Clear();
			if (loadingMap == null || remainingLines == null)
			{
				return;
			}

			for (int l = 0; l < remainingLines.Count; l++)
			{
				ProcurementItem line = remainingLines[l];
				int need = line.Remaining;
				if (need <= 0)
				{
					continue;
				}

				ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(line.thingDefName);
				if (def == null)
				{
					continue;
				}

				List<Thing> things = loadingMap.listerThings?.ThingsOfDef(def)!;
				if (things == null)
				{
					continue;
				}

				for (int i = 0; i < things.Count && need > 0; i++)
				{
					Thing thing = things[i];
					if (!IsEligibleProcurementStock(thing))
					{
						continue;
					}

					TransferableOneWay transferable = TransferableUtility.TransferableMatching(thing, transferables, TransferAsOneMode.PodsOrCaravanPacking);
					if (transferable == null)
					{
						transferable = new TransferableOneWay();
						transferables.Add(transferable);
					}

					if (!transferable.things.Contains(thing))
					{
						transferable.things.Add(thing);
					}

					// Share the line's remaining demand across all quality/stuff groups.
					int previousCount = transferable.CountToTransfer;
					int count = Math.Min(need, transferable.MaxCount - previousCount);
					transferable.AdjustTo(previousCount + count);
					need -= transferable.CountToTransfer - previousCount;
				}
			}
		}

		private static bool IsEligibleProcurementStock(Thing thing)
		{
			return thing != null && !thing.Destroyed && !thing.IsForbidden(Faction.OfPlayer);
		}

		private static void CollectScopeMaps()
		{
			ColonialOfficeColonyScopeUtility.CollectAuditScopeMaps(ScopeScratch);
		}
	}
}
