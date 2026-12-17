using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice.Harmony
{
	/// <summary>
	/// 记录玩家运输仓成功发射的全局历史；当前不作为 CPCB SE 资质条件。
	/// TryLaunch 的拒绝分支也会正常返回，必须确认实际发射后的状态。
	/// </summary>
	[HarmonyPatch(typeof(CompLaunchable), nameof(CompLaunchable.TryLaunch))]
	public static class HarmonyPatch_CompLaunchable_RecordTransportPodLaunch
	{
		private static void Prefix(CompLaunchable __instance, out bool __state)
		{
			Faction playerFaction = Faction.OfPlayer;
			__state = playerFaction != null && __instance?.parent?.Faction == playerFaction
				&& __instance.parent.Spawned;
		}

		private static void Postfix(CompLaunchable __instance, bool __state)
		{
			// 1.7 成功路径更新发射 tick，并销毁运输仓或将穿梭机移入飞行容器。
			// 拒绝分支不移出地图；单独检查 tick 无法排除同一 tick 内的失败重试。
			if (!__state || __instance.parent.Spawned
				|| __instance.lastLaunchTick != Find.TickManager.TicksGame)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeCraftingHistory.TryGet()?.MarkTransportPodLaunched();
		}
	}
}
