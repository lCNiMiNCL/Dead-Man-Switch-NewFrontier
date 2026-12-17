using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementColonyInventory
	{
		private static readonly List<Map> ScopeScratch = new List<Map>();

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
				Map map = ScopeScratch[m];
				if (map == null)
				{
					continue;
				}

				List<Thing> things = map.listerThings?.ThingsOfDef(def)!;
				if (things == null)
				{
					continue;
				}

				for (int i = 0; i < things.Count; i++)
				{
					Thing thing = things[i];
					if (IsEligibleProcurementStock(thing))
					{
						total += thing.stackCount;
					}
				}
			}

			return total;
		}

		internal static void BuildTransferablesForContract(IReadOnlyList<ProcurementItem> remainingLines, List<TransferableOneWay> transferables)
		{
			transferables.Clear();
			if (remainingLines == null)
			{
				return;
			}

			CollectScopeMaps();
			List<Thing> found = new List<Thing>();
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

				found.Clear();
				for (int m = 0; m < ScopeScratch.Count && need > 0; m++)
				{
					Map map = ScopeScratch[m];
					List<Thing> things = map?.listerThings?.ThingsOfDef(def)!;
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

						found.Add(thing);
						need -= thing.stackCount;
					}
				}

				if (found.Count == 0)
				{
					continue;
				}

				TransferableOneWay transferable = TransferableUtility.TransferableMatching(found[0], transferables, TransferAsOneMode.PodsOrCaravanPacking);
				if (transferable == null)
				{
					transferable = new TransferableOneWay();
					transferables.Add(transferable);
				}

				for (int fi = 0; fi < found.Count; fi++)
				{
					if (!transferable.things.Contains(found[fi]))
					{
						transferable.things.Add(found[fi]);
					}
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
