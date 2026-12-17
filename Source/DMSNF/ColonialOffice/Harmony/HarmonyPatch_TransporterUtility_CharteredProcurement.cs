using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice.Harmony
{
	/// <summary>
	/// 特许采办货柜复用原版 Dialog_LoadTransporters，但装载候选只允许封缄清单物品，
	/// 且不允许把殖民者装进这种专用货柜。只影响 DMSNF 特许采办货柜，不影响 DMS 补给货柜。
	/// </summary>
	[HarmonyPatch(typeof(TransporterUtility), nameof(TransporterUtility.AllSendableItems))]
	internal static class HarmonyPatch_TransporterUtility_CharteredProcurementItems
	{
		[HarmonyPostfix]
		private static void Postfix(List<CompTransporter> transporters, ref IEnumerable<Thing> __result)
		{
			CompCharteredProcurementPod? pod = FindCharteredPod(transporters);
			if (pod == null || __result == null)
			{
				return;
			}

			HashSet<string> allowedDefs = pod.GetRequiredThingDefNames();
			__result = __result.Where(thing =>
				thing != null && allowedDefs.Contains(thing.def.defName));
		}

		private static CompCharteredProcurementPod? FindCharteredPod(List<CompTransporter> transporters)
		{
			if (transporters == null || transporters.Count == 0)
			{
				return null;
			}

			for (int i = 0; i < transporters.Count; i++)
			{
				if (transporters[i]?.parent?.TryGetComp<CompCharteredProcurementPod>() == null)
				{
					return null;
				}
			}

			return transporters[0].parent.TryGetComp<CompCharteredProcurementPod>();
		}
	}

	[HarmonyPatch(typeof(TransporterUtility), nameof(TransporterUtility.AllSendablePawns))]
	internal static class HarmonyPatch_TransporterUtility_CharteredProcurementPawns
	{
		[HarmonyPostfix]
		private static void Postfix(List<CompTransporter> transporters, ref IEnumerable<Pawn> __result)
		{
			if (__result == null || !AllTransportersAreChartered(transporters))
			{
				return;
			}

			__result = Enumerable.Empty<Pawn>();
		}

		private static bool AllTransportersAreChartered(List<CompTransporter> transporters)
		{
			if (transporters == null || transporters.Count == 0)
			{
				return false;
			}

			for (int i = 0; i < transporters.Count; i++)
			{
				if (transporters[i]?.parent?.TryGetComp<CompCharteredProcurementPod>() == null)
				{
					return false;
				}
			}

			return true;
		}
	}
}
