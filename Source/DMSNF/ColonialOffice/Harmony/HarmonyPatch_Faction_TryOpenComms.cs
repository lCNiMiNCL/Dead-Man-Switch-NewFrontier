using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice.Harmony
{
	[HarmonyPatch(typeof(Faction), nameof(Faction.TryOpenComms))]
	public static class HarmonyPatch_Faction_TryOpenComms
	{
		public static bool Prefix(Faction __instance, Pawn negotiator)
		{
			if (!DMSArmyFactionUtil.IsDMSArmyFaction(__instance))
			{
				return true;
			}

			if (negotiator == null)
			{
				return true;
			}

			Find.WindowStack.Add(new Dialog_DMSColonialOffice(negotiator, __instance));
			return false;
		}
	}
}
