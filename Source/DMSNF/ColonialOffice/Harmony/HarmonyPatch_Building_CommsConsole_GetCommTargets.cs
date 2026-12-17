using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice.Harmony
{
	[HarmonyPatch(typeof(Building_CommsConsole), nameof(Building_CommsConsole.GetCommTargets))]
	[HarmonyPriority(Priority.Last)]
	public static class HarmonyPatch_Building_CommsConsole_GetCommTargets
	{
		public static void Postfix(ref IEnumerable<ICommunicable> __result)
		{
			if (__result == null)
			{
				return;
			}

			__result = CommsTargetsFilter.FilterForDmsArmyHireDuplicates(__result).ToList();
		}
	}
}
