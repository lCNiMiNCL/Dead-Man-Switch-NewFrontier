using LudeonTK;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 开发者模式 → Actions：仅调整玩家与 <c>DMS_Army</c> 的好感 ±10（与原版通讯 <see cref="FactionDialogMaker.DebugOptions"/> 同源：
	/// <see cref="Faction.TryAffectGoodwillWith"/> + <see cref="HistoryEventDefOf.DebugGoodwill"/>）。
	/// </summary>
	internal static class DmsnfDebugActionsFactionGoodwill
	{
		[DebugAction("General", "DMSNF: Goodwill +10 (DMS_Army)", false, false, false, false, false, 0, false, allowedGameStates = AllowedGameStates.PlayingOnMap)]
		private static void GoodwillPlus10DmsArmy()
		{
			ApplyGoodwill(10);
		}

		[DebugAction("General", "DMSNF: Goodwill -10 (DMS_Army)", false, false, false, false, false, 0, false, allowedGameStates = AllowedGameStates.PlayingOnMap)]
		private static void GoodwillMinus10DmsArmy()
		{
			ApplyGoodwill(-10);
		}

		private static void ApplyGoodwill(int delta)
		{
			if (!DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dms))
			{
				Messages.Message("DMSNF_ColonialOffice_DevTools_NoDmsArmyFaction".Translate(), MessageTypeDefOf.RejectInput, historical: false);
				return;
			}

			if (dms.IsPlayer || !dms.HasGoodwill || !Faction.OfPlayer.CanChangeGoodwillFor(dms, delta))
			{
				Messages.Message("DMSNF_ColonialOffice_DevTools_GoodwillDisabledTip".Translate(), MessageTypeDefOf.RejectInput, historical: false);
				return;
			}

			dms.TryAffectGoodwillWith(Faction.OfPlayer, delta, canSendMessage: true, canSendHostilityLetter: true, HistoryEventDefOf.DebugGoodwill);
		}
	}
}
