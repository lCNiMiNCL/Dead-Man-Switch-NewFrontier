using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 对齐 <see cref="FactionDialogMaker.RequestTraderOption"/> 的商队申请判定与入队。
	/// </summary>
	internal static class ColonialOfficeCaravanRequestUtility
	{
		// 与原版 FactionDialogMaker.RequestTraderOption 的商队申请/到达/过期窗口对齐（GenDate.TicksPerDay = 60000）。
		private const int TraderRequestCooldownTicks = GenDate.TicksPerDay * 4; // 240000：申请冷却
		private const int TraderArrivalDelayTicks = GenDate.TicksPerDay * 2;    // 120000：到达延迟
		private const int TraderArrivalExpiryTicks = GenDate.TicksPerDay * 4;   // 240000：事件过期窗口

		internal static void CollectRequestableTraderKinds(Faction faction, List<TraderKindDef> dest)
		{
			dest.Clear();
			if (faction?.def?.caravanTraderKinds == null)
			{
				return;
			}

			for (int i = 0; i < faction.def.caravanTraderKinds.Count; i++)
			{
				TraderKindDef tk = faction.def.caravanTraderKinds[i];
				if (tk != null && tk.requestable)
				{
					dest.Add(tk);
				}
			}
		}

		internal static int CooldownTicksRemaining(Faction faction)
		{
			if (faction == null)
			{
				return 0;
			}

			int num = faction.lastTraderRequestTick + TraderRequestCooldownTicks - Find.TickManager.TicksGame;
			return Mathf.Max(0, num);
		}

		internal static bool TemperatureAllows(Faction faction, Map map)
		{
			if (faction == null || map == null)
			{
				return false;
			}

			return faction.def.allowedArrivalTemperatureRange.ExpandedBy(-4f).Includes(map.mapTemperature.SeasonalTemp);
		}

		internal static bool TitleAllowsTrade(Faction faction, Pawn negotiator, TraderKindDef tk)
		{
			if (tk?.TitleRequiredToTrade == null)
			{
				return true;
			}

			if (negotiator?.royalty == null)
			{
				return false;
			}

			return tk.TitleRequiredToTrade.seniority <= negotiator.GetCurrentTitleSeniorityIn(faction);
		}

		internal static void AppendBlockingReasons(Faction faction, Map map, Pawn negotiator, List<string> reasons)
		{
			reasons.Clear();
			if (faction == null)
			{
				reasons.Add("DMSNF_ColonialOffice_Logistics_NoFaction".Translate());
				return;
			}

			if (!faction.def.canRequestTraders)
			{
				reasons.Add("DMSNF_ColonialOffice_Logistics_CannotRequestTraders".Translate());
			}

			if (faction.PlayerRelationKind != FactionRelationKind.Ally)
			{
				reasons.Add("MustBeAlly".Translate().Resolve());
			}

			if (!TemperatureAllows(faction, map))
			{
				reasons.Add("BadTemperature".Translate().Resolve());
			}

			int cd = CooldownTicksRemaining(faction);
			if (cd > 0)
			{
				reasons.Add("WaitTime".Translate(cd.ToStringTicksToPeriod()).Resolve());
			}

			List<TraderKindDef> tmp = new List<TraderKindDef>();
			CollectRequestableTraderKinds(faction, tmp);
			if (tmp.Count == 0)
			{
				reasons.Add("DMSNF_ColonialOffice_Logistics_NoRequestableKinds".Translate());
			}
		}

		internal static bool CanDispatchNow(Faction faction, Map map, Pawn negotiator, TraderKindDef selectedKind, List<string> scratchReasons)
		{
			AppendBlockingReasons(faction, map, negotiator, scratchReasons);
			if (scratchReasons.Count > 0)
			{
				return false;
			}

			if (selectedKind == null)
			{
				scratchReasons.Add("DMSNF_ColonialOffice_Logistics_SelectTraderKind".Translate());
				return false;
			}

			if (!TitleAllowsTrade(faction, negotiator, selectedKind))
			{
				scratchReasons.Add("TradeCaravanRequestDeniedDueTitle".Translate(negotiator.Named("NEGOTIATOR"), selectedKind.TitleRequiredToTrade.GetLabelCapFor(negotiator).Named("TITLE"), faction.Named("FACTION")).Resolve());
				return false;
			}

			return true;
		}

		internal static void QueueTraderCaravan(Faction faction, Map map, TraderKindDef traderKind)
		{
			IncidentParms parms = new IncidentParms
			{
				target = map,
				faction = faction,
				traderKind = traderKind,
				forced = true
			};
			Find.Storyteller.incidentQueue.Add(IncidentDefOf.TraderCaravanArrival, Find.TickManager.TicksGame + TraderArrivalDelayTicks, parms, TraderArrivalExpiryTicks);
			faction.lastTraderRequestTick = Find.TickManager.TicksGame;
			Faction.OfPlayer.TryAffectGoodwillWith(faction, -15, canSendMessage: false, canSendHostilityLetter: true, HistoryEventDefOf.RequestedTrader);
		}
	}
}
