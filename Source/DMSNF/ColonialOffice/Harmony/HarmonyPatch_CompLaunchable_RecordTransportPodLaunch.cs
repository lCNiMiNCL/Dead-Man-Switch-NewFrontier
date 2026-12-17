using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice.Harmony
{
	/// <summary>
	/// Postfix on CompLaunchable.TryLaunch：记录运输仓发射（用于 CPCB SE 资质条件）。
	/// TryLaunch 为 void 方法；Postfix 仅在发射成功时运行（异常时不会执行）。
	/// </summary>
	[HarmonyPatch(typeof(CompLaunchable), nameof(CompLaunchable.TryLaunch))]
	public static class HarmonyPatch_CompLaunchable_RecordTransportPodLaunch
	{
		private static void Postfix(CompLaunchable __instance)
		{
			Faction playerFaction = Faction.OfPlayer;
			if (playerFaction == null || __instance?.parent?.Faction != playerFaction)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeCraftingHistory.TryGet()?.MarkTransportPodLaunched();
		}
	}
}
