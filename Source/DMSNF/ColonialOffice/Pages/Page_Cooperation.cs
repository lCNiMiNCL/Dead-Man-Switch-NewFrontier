using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>支援服务页 v3：左频道导航 164px + 右侧内容区居中卡片；无左栏监视。</summary>
	internal sealed class Page_Cooperation : IColonialOfficePage
	{
		private enum SupportChannel
		{
			Trade,
			Military,
			Logistics,
			External
		}

		private const float ChannelNavWidth = 164f;
		private const float ChannelNavGap = 24f;
		private const float ChannelNavRowH = 40f;
		private const float ChannelNavRowGap = 4f;
		private const float ChannelNavTopPad = 8f;
		private const float ScrollViewInnerWidthTrim = 20f;
		private const float TradePanelW = 880f;
		private const float MilitaryBriefW = 760f;
		private const float LogisticsCardW = 600f;
		private const float ExternalPanelW = 480f * 1.25f;
		private const float ExternalChannelTopOffset = ChannelNavRowH;
		private const float CardInnerPad = 16f;
		private const float OfferCardH = 112f;
		private const float OfferTopBarH = 2f;
		private const float SectionSubtitleH = 20f;
		private const float LogisticsTraderCardH = 36f;
		private const float TradePrimaryBtnW = 220f;
		private const float ActionBtnW = 168f;
		private const float ActionBtnH = 36f;
		private const float ExternalServiceRowH = 36f * 1.25f;
		private const float ExternalServiceRowGap = 4f * 1.25f;
		private const float ExternalContentPadV = 12f * 1.25f;
		private const float ExternalSectionGap = 8f * 1.25f;
		private const float ChannelAnimDuration = 0.18f;
		private const float BriefGap = 12f;
		private const float SegmentedRowH = 22f;
		private const float SegmentedCombatGroupW = 560f;
		private const float SegmentedTierW = 480f;
		private const float SegmentedFireW = 320f;
		private const float MilitaryBriefInnerPad = 20f;
		private const float MilitaryBriefContentTopPad = 16f;
		private const float MilitaryBriefContentBottomPad = 16f;
		private const float MilitaryBriefContentLeftPad = 10f;
		/// <summary>支援简报内容区左内边距（军事 / 外部雇佣等左对齐文案共用）。</summary>
		private const float SupportBriefContentLeftPad = MilitaryBriefContentLeftPad;
		private const float MilitarySectionGap = 10f;

		/// <summary>火力支援简报 UI 开关。Phase C-1 前端-only 占位模式打开。</summary>
		private static readonly bool FireSupportBriefUiEnabled = true;

		private const string WorkerPermitDefName = "DMS_WorkerTeam";

		private static bool LogisticsWorkerTeamAvailable =>
			ColonialOfficeRoyaltyIntegration.SupportsWorkerTeam
			&& DefDatabase<RoyalTitlePermitDef>.GetNamedSilentFail(WorkerPermitDefName) != null;

		private static readonly ColonialOfficeSupportCombatGroup[] CombatSegmentGroups =
		{
			ColonialOfficeSupportCombatGroup.Line,
			ColonialOfficeSupportCombatGroup.Assault,
			ColonialOfficeSupportCombatGroup.DragoonSweep,
			ColonialOfficeSupportCombatGroup.Heavy
		};

		private static readonly ColonialOfficeSupportCombatTier[] CombatTierOptions =
		{
			ColonialOfficeSupportCombatTier.Light,
			ColonialOfficeSupportCombatTier.Standard,
			ColonialOfficeSupportCombatTier.Heavy
		};

		private static readonly ColonialOfficeFireSupportKind[] FireSupportOptions =
		{
			ColonialOfficeFireSupportKind.Mortar,
			ColonialOfficeFireSupportKind.Artillery
		};

		private readonly List<TraderKindDef> logisticsKindsScratch = new List<TraderKindDef>();
		private readonly List<string> failScratch = new List<string>();
		private readonly List<string> militaryFailScratch = new List<string>();
		private readonly List<ColonialOfficeSupportConditionRow> conditionRowsScratch = new List<ColonialOfficeSupportConditionRow>();
		private readonly List<ColonialOfficeFireSupportEffectRow> fireEffectRowsScratch = new List<ColonialOfficeFireSupportEffectRow>();

		private Vector2 contentScroll;
		private SupportChannel selectedChannel = SupportChannel.Trade;
		private float channelAnimStart = -1000f;
		private TraderKindDef? selectedLogisticsTraderKind;
		private int combatGroupIndex;
		private int combatTierIndex = 1;
		private int fireSupportIndex;
		private int fireAmmoIndex;
		private string[]? cachedMortarAmmoLabels;
		private ColonialOfficeCombatCompositionCache compositionCache = null!;
		private int compositionCacheGroupIndex = -1;
		private int compositionCacheTierIndex = -1;

		public string Title => "DMSNF_ColonialOffice_Nav_FleetSupport".Translate();

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			Rect navRect = new Rect(inRect.x, inRect.y, ChannelNavWidth, inRect.height);
			Rect contentRect = new Rect(inRect.x + ChannelNavWidth + ChannelNavGap, inRect.y, inRect.width - ChannelNavWidth - ChannelNavGap, inRect.height);

			DrawChannelNav(navRect);
			ColonialOfficeUIUtility.DrawChannelNavEdgeLine(navRect);

			float contentAnimProgress = GetContentAnimProgress();
			bool contentInteractive = contentAnimProgress >= 1f - 1E-4f;

			ColonialOfficeUIUtility.GetChannelContentAnim(channelAnimStart, ChannelAnimDuration, out float alpha, out float yOff);
			Color prevColor = GUI.color;
			GUI.color = new Color(1f, 1f, 1f, alpha);

			bool prevGui = GUI.enabled;
			if (!contentInteractive)
			{
				GUI.enabled = false;
			}

			Rect animGroup = new Rect(contentRect.x, contentRect.y + yOff, contentRect.width, contentRect.height);
			GUI.BeginGroup(animGroup);
			Rect innerScroll = new Rect(0f, 0f, contentRect.width, contentRect.height);

			if (IsChannelEmpty(selectedChannel, host))
			{
				ColonialOfficeUIUtility.DrawChannelEmptyState(innerScroll, GetChannelEmptyMessage(selectedChannel));
			}
			else
			{
				float channelCardW = GetChannelCardWidth(selectedChannel);
				float contentHeight = MeasureChannelContentHeight(channelCardW, host);
				float scrollInnerW = Mathf.Max(contentRect.width - ScrollViewInnerWidthTrim, channelCardW);
				Widgets.BeginScrollView(innerScroll, ref contentScroll, new Rect(0f, 0f, scrollInnerW, Mathf.Max(innerScroll.height, contentHeight)));
				Rect contentArea = new Rect(0f, 0f, innerScroll.width, Mathf.Max(contentHeight, innerScroll.height));
				DrawChannelContent(contentArea, host, channelCardW);
				Widgets.EndScrollView();
			}

			GUI.EndGroup();
			GUI.enabled = prevGui;
			GUI.color = prevColor;
		}

		private float GetContentAnimProgress()
		{
			if (channelAnimStart <= -500f)
			{
				return 1f;
			}

			float t = ChannelAnimDuration <= 1E-4f ? 1f : Mathf.Clamp01((Time.realtimeSinceStartup - channelAnimStart) / ChannelAnimDuration);
			return t * (2f - t);
		}

		private void DrawChannelNav(Rect navRect)
		{
			int rowCount = VefColonialOfficeBridge.IsVefCoreActive() ? 4 : 3;
			float y = navRect.y + ChannelNavTopPad;
			for (int i = 0; i < rowCount; i++)
			{
				SupportChannel ch = IndexToChannel(i);
				Rect row = new Rect(navRect.x, y, navRect.width, ChannelNavRowH);
				string label = ChannelLabel(ch).Translate();
				Color accent = ChannelAccent(ch);
				if (ColonialOfficeUIUtility.DrawSupportChannelNavItem(row, label, selectedChannel == ch, accent, "coopNavStrip_" + ch))
				{
					if (selectedChannel != ch)
					{
						selectedChannel = ch;
						channelAnimStart = Time.realtimeSinceStartup;
						contentScroll = Vector2.zero;
					}
				}

				y += ChannelNavRowH + ChannelNavRowGap;
			}

			y += 8f;
			ColonialOfficeUIUtility.DrawChannelNavBottomDivider(navRect, y);
		}

		private static SupportChannel IndexToChannel(int i)
		{
			if (i == 0)
			{
				return SupportChannel.Trade;
			}

			if (i == 1)
			{
				return SupportChannel.Military;
			}

			if (i == 2)
			{
				return SupportChannel.Logistics;
			}

			return SupportChannel.External;
		}

		private static Color ChannelAccent(SupportChannel ch)
		{
			switch (ch)
			{
				case SupportChannel.Trade:
					return ColonialOfficeUIUtility.SpecWarmCopper;
				case SupportChannel.Logistics:
					return ColonialOfficeUIUtility.SpecColdCyan;
				default:
					return ColonialOfficeUIUtility.SpecMilitaryButton;
			}
		}

		private static string ChannelLabel(SupportChannel ch)
		{
			switch (ch)
			{
				case SupportChannel.Trade:
					return "DMSNF_ColonialOffice_Support_Channel_Trade";
				case SupportChannel.Military:
					return "DMSNF_ColonialOffice_Support_Channel_Military";
				case SupportChannel.Logistics:
					return "DMSNF_ColonialOffice_Support_Channel_Logistics";
				default:
					return "DMSNF_ColonialOffice_Support_Channel_External";
			}
		}

		private static float GetChannelCardWidth(SupportChannel ch)
		{
			switch (ch)
			{
				case SupportChannel.Trade:
					return TradePanelW;
				case SupportChannel.Logistics:
					return LogisticsCardW;
				case SupportChannel.External:
					return ExternalPanelW;
				default:
					return MilitaryBriefW;
			}
		}

		private static Rect CenteredCardRect(Rect area, float cardW, float y, float height)
		{
			float x = area.x + (area.width - cardW) * 0.5f;
			return new Rect(x, y, cardW, height);
		}

		private bool IsChannelEmpty(SupportChannel ch, Dialog_DMSColonialOffice host)
		{
			switch (ch)
			{
				case SupportChannel.Trade:
					ColonialOfficeCaravanRequestUtility.CollectRequestableTraderKinds(host.ContactFaction, logisticsKindsScratch);
					return logisticsKindsScratch.Count == 0;
				case SupportChannel.Logistics:
					return !LogisticsWorkerTeamAvailable;
				default:
					return false;
			}
		}

		private static string GetChannelEmptyMessage(SupportChannel ch)
		{
			switch (ch)
			{
				case SupportChannel.Trade:
					return "DMSNF_ColonialOffice_Support_Trade_Empty".Translate();
				case SupportChannel.Logistics:
					return "DMSNF_ColonialOffice_Support_Logistics_Empty".Translate();
				case SupportChannel.External:
					return "DMSNF_ColonialOffice_Support_External_Empty".Translate();
				default:
					return string.Empty;
			}
		}

		private float MeasureChannelContentHeight(float cardW, Dialog_DMSColonialOffice host)
		{
			switch (selectedChannel)
			{
				case SupportChannel.Trade:
					return MeasureTradeHeight(host);
				case SupportChannel.Military:
					return MeasureMilitaryHeight(host);
				case SupportChannel.Logistics:
					return LogisticsWorkerTeamAvailable
						? SectionSubtitleH + 4f + OfferCardH + 8f
						: SectionSubtitleH + 8f;
				case SupportChannel.External:
					return ExternalChannelTopOffset + MeasureExternalPortalHeight() + 8f;
				default:
					return 120f;
			}
		}

		private void DrawChannelContent(Rect area, Dialog_DMSColonialOffice host, float cardW)
		{
			switch (selectedChannel)
			{
				case SupportChannel.Trade:
					DrawTradeChannel(area, host, cardW);
					break;
				case SupportChannel.Military:
					DrawMilitaryChannel(area, host, cardW);
					break;
				case SupportChannel.Logistics:
					DrawLogisticsChannel(area, host, cardW);
					break;
				case SupportChannel.External:
					DrawExternalChannel(area, host, cardW);
					break;
			}
		}

		private float MeasureTradePanelFrameHeight(Dialog_DMSColonialOffice host)
		{
			Faction fac = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			Pawn negotiator = host.Negotiator;
			ColonialOfficeCaravanRequestUtility.CollectRequestableTraderKinds(fac, logisticsKindsScratch);

			const float frameContract = 28f;
			float h = 12f + Text.LineHeight + 12f;
			h += 3f * (Text.LineHeight + 4f) + 12f;

			failScratch.Clear();
			ColonialOfficeCaravanRequestUtility.AppendBlockingReasons(fac, map, negotiator, failScratch);
			if (selectedLogisticsTraderKind != null && failScratch.Count == 0 &&
				!ColonialOfficeCaravanRequestUtility.TitleAllowsTrade(fac, negotiator, selectedLogisticsTraderKind))
			{
				failScratch.Add("TradeCaravanRequestDeniedDueTitle".Translate(negotiator.Named("NEGOTIATOR"), selectedLogisticsTraderKind.TitleRequiredToTrade.GetLabelCapFor(negotiator).Named("TITLE"), fac.Named("FACTION")).Resolve());
			}

			if (failScratch.Count > 0)
			{
				h += 44f;
			}

			h += 4f;
			h += logisticsKindsScratch.Count * (LogisticsTraderCardH + 8f);
			h += 8f + ActionBtnH + CardInnerPad;
			return h + frameContract;
		}

		private float MeasureTradeHeight(Dialog_DMSColonialOffice host)
		{
			return 8f + MeasureTradePanelFrameHeight(host);
		}

		private void DrawTradeChannel(Rect area, Dialog_DMSColonialOffice host, float cardW)
		{
			float panelH = MeasureTradePanelFrameHeight(host);
			DrawTradeCaravanPanel(CenteredCardRect(area, cardW, area.y, panelH), host, cardW);
		}

		private void DrawTradeCaravanPanel(Rect frame, Dialog_DMSColonialOffice host, float cardW)
		{
			Faction faction = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			Pawn negotiator = host.Negotiator;
			ColonialOfficeCaravanRequestUtility.CollectRequestableTraderKinds(faction, logisticsKindsScratch);
			if (selectedLogisticsTraderKind == null && logisticsKindsScratch.Count > 0)
			{
				selectedLogisticsTraderKind = logisticsKindsScratch[0];
			}

			if (selectedLogisticsTraderKind != null && !logisticsKindsScratch.Contains(selectedLogisticsTraderKind))
			{
				selectedLogisticsTraderKind = logisticsKindsScratch.FirstOrDefault();
			}

			ColonialOfficeUIUtility.DrawCornerLBracketsTLBR(frame, ColonialOfficeUIUtility.SpecDivider, inset: 6f, arm: 12f);
			Rect card = frame.ContractedBy(14f);
			Widgets.DrawBoxSolid(card, ColonialOfficeUIUtility.SpecPanelBgHighlight);
			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawBox(card, 1, null);
			GUI.color = Color.white;

			float cy = card.y + 12f;
			float iw = card.width - 24f;
			float cx = card.x + 12f;

			string hdr = "DMSNF_ColonialOffice_Trade_Title".Translate(faction?.Name ?? string.Empty);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(cx, cy, iw, Text.LineHeight), hdr, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			cy += Text.LineHeight + 12f;

			bool ally = faction != null && faction.PlayerRelationKind == FactionRelationKind.Ally;
			bool tempOk = ColonialOfficeCaravanRequestUtility.TemperatureAllows(faction!, map);
			int cdTicks = ColonialOfficeCaravanRequestUtility.CooldownTicksRemaining(faction!);
			bool cdOk = cdTicks <= 0;

			DrawChecklistLine(new Rect(cx, cy, iw, Text.LineHeight), ally, "DMSNF_ColonialOffice_Logistics_Check_Ally".Translate().Resolve());
			cy += Text.LineHeight + 4f;
			DrawCooldownLine(new Rect(cx, cy, iw, Text.LineHeight), cdOk, cdTicks);
			cy += Text.LineHeight + 4f;
			DrawChecklistLine(new Rect(cx, cy, iw, Text.LineHeight), tempOk, "DMSNF_ColonialOffice_Logistics_Check_Temperature".Translate().Resolve());
			cy += Text.LineHeight + 12f;

			ColonialOfficeCaravanRequestUtility.AppendBlockingReasons(faction!, map, negotiator, failScratch);
			if (selectedLogisticsTraderKind != null && failScratch.Count == 0 &&
				!ColonialOfficeCaravanRequestUtility.TitleAllowsTrade(faction!, negotiator, selectedLogisticsTraderKind))
			{
				failScratch.Add("TradeCaravanRequestDeniedDueTitle".Translate(negotiator.Named("NEGOTIATOR"), selectedLogisticsTraderKind.TitleRequiredToTrade.GetLabelCapFor(negotiator).Named("TITLE"), faction.Named("FACTION")).Resolve());
			}

			if (failScratch.Count > 0)
			{
				DrawLogisticsErrorBanner(new Rect(cx, cy, iw, 36f), failScratch);
				cy += 44f;
			}

			cy += 4f;
			float cardY = cy;
			for (int i = 0; i < logisticsKindsScratch.Count; i++)
			{
				TraderKindDef tk = logisticsKindsScratch[i];
				bool sel = tk == selectedLogisticsTraderKind;
				Rect tr = new Rect(cx, cardY, iw, LogisticsTraderCardH);
				DrawTraderKindCard(tr, tk, sel, ColonialOfficeUIUtility.SpecWarmCopper);
				if (Widgets.ButtonInvisible(tr, false))
				{
					selectedLogisticsTraderKind = tk;
				}

				cardY += LogisticsTraderCardH + 8f;
			}

			bool canDispatch = ColonialOfficeCaravanRequestUtility.CanDispatchNow(faction!, map, negotiator, selectedLogisticsTraderKind!, failScratch);
			Rect btnRect = new Rect(card.xMax - CardInnerPad - TradePrimaryBtnW, card.yMax - CardInnerPad - ActionBtnH, TradePrimaryBtnW, ActionBtnH);
			string tipAll = BuildReasonsTooltip(failScratch);
			if (!canDispatch && Mouse.IsOver(btnRect) && !tipAll.NullOrEmpty())
			{
				TooltipHandler.TipRegion(btnRect, tipAll);
			}

			string btnLabel = canDispatch
				? "DMSNF_ColonialOffice_Logistics_BtnIssuePass".Translate()
				: "DMSNF_ColonialOffice_Logistics_BtnConditionsNotMet".Translate();
			if (ColonialOfficeUIUtility.DrawTintedActionButton(btnRect, btnLabel, canDispatch, ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover))
			{
				ColonialOfficeCaravanRequestUtility.QueueTraderCaravan(faction!, map, selectedLogisticsTraderKind!);
				Messages.Message("TraderSent".Translate(faction!.leader).CapitalizeFirst(), MessageTypeDefOf.PositiveEvent);
			}
		}

		private float MeasureMilitaryHeight(Dialog_DMSColonialOffice host)
		{
			float h = 8f;
			h += MeasureCombatAidBriefHeight(host);
			if (FireSupportBriefUiEnabled)
			{
				h += BriefGap;
				h += MeasureFireSupportBriefHeight(host);
			}

			return h;
		}

		private void DrawMilitaryChannel(Rect area, Dialog_DMSColonialOffice host, float cardW)
		{
			float cy = area.y + 8f;
			float combatH = MeasureCombatAidBriefHeight(host);
			DrawCombatAidBrief(CenteredCardRect(area, cardW, cy, combatH), host);
			if (FireSupportBriefUiEnabled)
			{
				cy += combatH + BriefGap;
				float fireH = MeasureFireSupportBriefHeight(host);
				DrawFireSupportBrief(CenteredCardRect(area, cardW, cy, fireH), host);
			}
		}

		private void EnsureCompositionCache(Dialog_DMSColonialOffice host)
		{
			if (compositionCacheGroupIndex != combatGroupIndex || compositionCacheTierIndex != combatTierIndex)
			{
				ColonialOfficeCombatCompositionUtility.InvalidateCache(ref compositionCache);
				compositionCacheGroupIndex = combatGroupIndex;
				compositionCacheTierIndex = combatTierIndex;
			}
		}

		private List<ColonialOfficeCompositionRow> GetCompositionRows(Dialog_DMSColonialOffice host)
		{
			EnsureCompositionCache(host);
			return ColonialOfficeCombatCompositionUtility.GetComposition(
				host.ContactFaction,
				CombatSegmentGroups[combatGroupIndex],
				CombatTierOptions[combatTierIndex],
				ref compositionCache);
		}

		private static Rect MilitaryBriefContentRect(Rect inner)
		{
			return SupportBriefContentRect(inner);
		}

		private static Rect SupportBriefContentRect(Rect inner)
		{
			return new Rect(inner.x + SupportBriefContentLeftPad, inner.y, inner.width - SupportBriefContentLeftPad, inner.height);
		}

		private static float MilitaryBriefContentWidth()
		{
			return MilitaryBriefW - MilitaryBriefInnerPad * 2f - SupportBriefContentLeftPad;
		}

		private static float ExternalBriefContentWidth()
		{
			return ExternalPanelW - ColonialOfficeUIUtility.MissionBriefInnerPad * 2f - SupportBriefContentLeftPad;
		}

		private float MeasureCombatAidBriefHeight(Dialog_DMSColonialOffice host)
		{
			Faction faction = host.ContactFaction;
			ColonialOfficeMilitaryAidUtility.BuildRaidFriendlyConditionRows(faction, host.PrimarySettlementMap, conditionRowsScratch);
			float innerW = MilitaryBriefContentWidth();
			int compRows = GetCompositionRows(host).Count;
			float h = MilitaryBriefContentTopPad;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureBriefDescriptionHeight("DMSNF_ColonialOffice_Support_Combat_Desc".Translate(), innerW, GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap + SegmentedRowH + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap + SegmentedRowH + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureThreeColumnTableHeight(compRows, GameFont.Small, GameFont.Tiny);
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.MeasureSupportConditionListHeight(conditionRowsScratch, innerW, GameFont.Small);
			h += ActionBtnH + MilitaryBriefContentBottomPad;
			return h + MilitaryBriefInnerPad * 2f;
		}

		private float MeasureFireSupportBriefHeight(Dialog_DMSColonialOffice host)
		{
			ColonialOfficeFireSupportKind kind = FireSupportOptions[fireSupportIndex];
			ColonialOfficeFireSupportAmmo ammo = CurrentFireAmmo();
			ColonialOfficeFireSupportEffectUtility.BuildEffectRows(kind, ammo, fireEffectRowsScratch);
			ColonialOfficeSupportPermitBridge.BuildFireSupportConditionRows(host.ContactFaction, host.PrimarySettlementMap, host.Negotiator, kind, conditionRowsScratch, ammo);
			float innerW = MilitaryBriefContentWidth();
			float h = MilitaryBriefContentTopPad;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureBriefDescriptionHeight("DMSNF_ColonialOffice_Support_FireSupport_Desc".Translate(), innerW, GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap + SegmentedRowH + MilitarySectionGap;
			if (kind == ColonialOfficeFireSupportKind.Mortar)
			{
				h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
				h += SegmentedRowH + MilitarySectionGap;
			}
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureKeyValueTableHeight(fireEffectRowsScratch.Count);
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.MeasureSupportConditionListHeight(conditionRowsScratch, innerW, GameFont.Small);
			h += ActionBtnH + MilitaryBriefContentBottomPad;
			return h + MilitaryBriefInnerPad * 2f;
		}

		private void DrawCombatAidBrief(Rect frame, Dialog_DMSColonialOffice host)
		{
			Faction faction = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			int permitLevel = ColonialOfficeSupportCombatPermitUtility.ResolveCurrentPermitLevel();
			ClampCombatSelectionToPermitAndFaction(faction, permitLevel);
			ColonialOfficeSupportCombatGroup selectedGroup = CombatSegmentGroups[combatGroupIndex];
			ColonialOfficeSupportCombatTier selectedTier = CombatTierOptions[combatTierIndex];
			Rect inner = ColonialOfficeUIUtility.BeginMissionBriefPanel(frame, MilitaryBriefInnerPad);
			Rect content = MilitaryBriefContentRect(inner);
			float y = content.y + MilitaryBriefContentTopPad;

			ColonialOfficeUIUtility.DrawBriefTitleRow(content, ref y,
				"DMSNF_ColonialOffice_Support_Combat_Title".Translate(), MilitarySectionGap);
			ColonialOfficeUIUtility.DrawBriefDescription(content, ref y, "DMSNF_ColonialOffice_Support_Combat_Desc".Translate(), GameFont.Small, MilitarySectionGap);
			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_CompGroup_PickerLabel".Translate());

			string[] groupLabels = GetCombatGroupSegmentLabels();
			bool[] groupEnabled = GetCombatGroupEnabledMask(faction, permitLevel, selectedTier);
			string[] groupTips = BuildCombatGroupDisabledTips(faction, selectedTier);
			int newGroup = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
				new Rect(content.x, y, SegmentedCombatGroupW, SegmentedRowH),
				groupLabels, combatGroupIndex, groupEnabled, "coopMilGrp", groupTips);
			if (newGroup != combatGroupIndex)
			{
				combatGroupIndex = newGroup;
				selectedGroup = CombatSegmentGroups[combatGroupIndex];
				ClampCombatTierIndexToEnabled(faction, permitLevel, selectedGroup);
				selectedTier = CombatTierOptions[combatTierIndex];
			}

			y += SegmentedRowH + MilitarySectionGap;

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_Tier_PickerLabel".Translate());

			string[] tierLabels = GetCombatTierSegmentLabels();
			bool[] tierEnabled = GetCombatTierEnabledMask(faction, permitLevel, selectedGroup);
			string[] tierTips = BuildCombatTierDisabledTips(faction, selectedGroup);
			int newTier = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
				new Rect(content.x, y, SegmentedTierW, SegmentedRowH),
				tierLabels, combatTierIndex, tierEnabled, "coopMilTier", tierTips);
			if (newTier != combatTierIndex)
			{
				combatTierIndex = newTier;
				selectedTier = CombatTierOptions[combatTierIndex];
				ClampCombatGroupIndexToEnabled(faction, permitLevel, selectedTier);
				selectedGroup = CombatSegmentGroups[combatGroupIndex];
			}

			y += SegmentedRowH + MilitarySectionGap;

			string selectionSummary = ColonialOfficeMilitaryAidUtility.GroupKeyedLabel(selectedGroup) + " · " + ColonialOfficeSupportCombatTierUtility.KeyedLabel(selectedTier);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(content.x, y, content.width, Text.LineHeight),
				"DMSNF_ColonialOffice_Support_CurrentSelection_Label".Translate(selectionSummary),
				ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_CompGroup_SummaryLabel".Translate());

			List<ColonialOfficeCompositionRow> compRows = GetCompositionRows(host);
			ColonialOfficeUIUtility.DrawThreeColumnTable(content, ref y,
				"DMSNF_ColonialOffice_Support_CompGroup_TableHeader_Name".Translate(),
				"DMSNF_ColonialOffice_Support_CompGroup_TableHeader_Role".Translate(),
				"DMSNF_ColonialOffice_Support_CompGroup_TableHeader_Count".Translate(),
				compRows, GameFont.Small, GameFont.Tiny);

			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);
			ColonialOfficeMilitaryAidUtility.BuildRaidFriendlyConditionRows(faction, map, conditionRowsScratch);
			ColonialOfficeUIUtility.DrawSupportConditionList(content, ref y, conditionRowsScratch, GameFont.Small);

			bool groupOk = ColonialOfficeMilitaryAidUtility.IsCombatCombinationAllowed(faction, selectedGroup, selectedTier);
			bool canRequest = ColonialOfficeMilitaryAidUtility.AllConditionsPassed(conditionRowsScratch) && groupOk;
			string tip = ColonialOfficeMilitaryAidUtility.BuildFailedConditionsTooltip(conditionRowsScratch);
			if (!groupOk)
			{
				string gTip = ColonialOfficeMilitaryAidUtility.BuildCombatCombinationDisabledTip(faction, selectedGroup, selectedTier);
				tip = tip.NullOrEmpty() ? gTip : tip + "\n" + gTip;
			}

			string combatCost = "DMSNF_ColonialOffice_Support_Combat_Cost".Translate();
			DrawBriefActionButton(inner, ref y, "DMSNF_ColonialOffice_Support_Btn_Request".Translate(), combatCost, canRequest, tip,
				() => TryRequestCombatAid(host, selectedGroup, selectedTier));
		}

		private void DrawFireSupportBrief(Rect frame, Dialog_DMSColonialOffice host)
		{
			Faction faction = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			Pawn negotiator = host.Negotiator;
			ColonialOfficeFireSupportKind fireKind = FireSupportOptions[fireSupportIndex];
			ColonialOfficeFireSupportAmmo selectedAmmo = CurrentFireAmmo();
			int quota = ColonialOfficeFireSupportEffectUtility.QuotaCost(fireKind, selectedAmmo);
			Rect inner = ColonialOfficeUIUtility.BeginMissionBriefPanel(frame, MilitaryBriefInnerPad);
			Rect content = MilitaryBriefContentRect(inner);
			float y = content.y + MilitaryBriefContentTopPad;

			ColonialOfficeUIUtility.DrawBriefTitleRow(content, ref y,
				"DMSNF_ColonialOffice_Support_FireSupport_Title".Translate(), MilitarySectionGap);
			ColonialOfficeUIUtility.DrawBriefDescription(content, ref y, "DMSNF_ColonialOffice_Support_FireSupport_Desc".Translate(), GameFont.Small, MilitarySectionGap);
			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_FireSupport_PickerLabel".Translate());

			string[] fireLabels = GetFireSupportSegmentLabels();
			int newFire = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
				new Rect(content.x, y, SegmentedFireW, SegmentedRowH),
				fireLabels, fireSupportIndex, null!, "coopMilFire");
			if (newFire != fireSupportIndex)
			{
				fireSupportIndex = newFire;
				fireKind = FireSupportOptions[fireSupportIndex];
				selectedAmmo = CurrentFireAmmo();
			}

			y += SegmentedRowH + MilitarySectionGap;

			if (fireKind == ColonialOfficeFireSupportKind.Mortar)
			{
				DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_FireSupport_Ammo_Label".Translate());

				string[] ammoLabels = GetMortarAmmoSegmentLabels();
				float ammoSegW = Mathf.Min(content.width, 640f);
				int newAmmo = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
					new Rect(content.x, y, ammoSegW, SegmentedRowH),
					ammoLabels, fireAmmoIndex, null!, "coopMilFireAmmo");
				if (newAmmo != fireAmmoIndex)
				{
					fireAmmoIndex = newAmmo;
					selectedAmmo = CurrentFireAmmo();
				}

				y += SegmentedRowH + MilitarySectionGap;
			}

			string selectionTitle = ColonialOfficeFireSupportEffectUtility.KeyedSelectionTitle(fireKind);
			if (fireKind == ColonialOfficeFireSupportKind.Mortar)
			{
				selectionTitle += " · " + ColonialOfficeFireSupportAmmoUtility.KeyedLabel(selectedAmmo);
			}

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(content.x, y, content.width, Text.LineHeight),
				selectionTitle,
				ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_FireSupport_EffectLabel".Translate());

			ColonialOfficeFireSupportEffectUtility.BuildEffectRows(fireKind, selectedAmmo, fireEffectRowsScratch);
			ColonialOfficeUIUtility.DrawKeyValueTable(content, ref y, fireEffectRowsScratch);

			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);
			ColonialOfficeSupportPermitBridge.BuildFireSupportConditionRows(faction, map, negotiator, fireKind, conditionRowsScratch, selectedAmmo);
			ColonialOfficeUIUtility.DrawSupportConditionList(content, ref y, conditionRowsScratch, GameFont.Small);

			bool canRequest = ColonialOfficeSupportPermitBridge.AllFireSupportConditionsPassed(conditionRowsScratch);
			string tip = ColonialOfficeSupportPermitBridge.BuildMortarFailedTooltip(conditionRowsScratch);
			string fireCost = "DMSNF_ColonialOffice_Support_FireSupport_Cost".Translate(quota).Resolve();

			DrawBriefActionButton(inner, ref y, "DMSNF_ColonialOffice_Support_Btn_RequestFire".Translate(), fireCost, canRequest, tip,
				() =>
				{
					if (ColonialOfficeSupportPermitBridge.TryBeginFireSupport(negotiator, map, faction, fireKind, failScratch, selectedAmmo))
					{
						host.CloseForMapInteraction();
					}
				});
		}

		private string[] GetCombatGroupSegmentLabels()
		{
			return new[]
			{
				"DMSNF_ColonialOffice_Support_CompGroup_Line_Short".Translate().Resolve(),
				"DMSNF_ColonialOffice_Support_CompGroup_Assault_Short".Translate().Resolve(),
				"DMSNF_ColonialOffice_Support_CompGroup_DragoonSweep_Short".Translate().Resolve(),
				"DMSNF_ColonialOffice_Support_CompGroup_Heavy_Short".Translate().Resolve()
			};
		}

		private void ClampCombatSelectionToPermitAndFaction(Faction faction, int permitLevel)
		{
			for (int pass = 0; pass < 2; pass++)
			{
				ClampCombatTierIndexToEnabled(faction, permitLevel, CombatSegmentGroups[combatGroupIndex]);
				ClampCombatGroupIndexToEnabled(faction, permitLevel, CombatTierOptions[combatTierIndex]);
			}
		}

		private void ClampCombatGroupIndexToEnabled(Faction faction, int permitLevel, ColonialOfficeSupportCombatTier tier)
		{
			bool[] mask = GetCombatGroupEnabledMask(faction, permitLevel, tier);
			if (mask.Length > 0 && combatGroupIndex < mask.Length && mask[combatGroupIndex])
			{
				return;
			}

			for (int i = 0; i < mask.Length; i++)
			{
				if (mask[i])
				{
					combatGroupIndex = i;
					return;
				}
			}
		}

		private void ClampCombatTierIndexToEnabled(Faction faction, int permitLevel, ColonialOfficeSupportCombatGroup group)
		{
			bool[] mask = GetCombatTierEnabledMask(faction, permitLevel, group);
			if (mask.Length > 0 && combatTierIndex < mask.Length && mask[combatTierIndex])
			{
				return;
			}

			for (int i = 0; i < mask.Length; i++)
			{
				if (mask[i])
				{
					combatTierIndex = i;
					return;
				}
			}
		}

		private string[] GetCombatTierSegmentLabels()
		{
			return new[]
			{
				ColonialOfficeSupportCombatTierUtility.KeyedLabel(ColonialOfficeSupportCombatTier.Light),
				ColonialOfficeSupportCombatTierUtility.KeyedLabel(ColonialOfficeSupportCombatTier.Standard),
				ColonialOfficeSupportCombatTierUtility.KeyedLabel(ColonialOfficeSupportCombatTier.Heavy)
			};
		}

		private string[] GetFireSupportSegmentLabels()
		{
			return new[]
			{
				"DMSNF_ColonialOffice_Support_FireSupport_Mortar".Translate().Resolve(),
				"DMSNF_ColonialOffice_Support_FireSupport_Artillery".Translate().Resolve()
			};
		}

		private ColonialOfficeFireSupportAmmo CurrentFireAmmo()
		{
			if (FireSupportOptions[fireSupportIndex] == ColonialOfficeFireSupportKind.Artillery)
			{
				return ColonialOfficeFireSupportAmmo.HighExplosive;
			}

			ColonialOfficeFireSupportAmmo[] options = ColonialOfficeFireSupportAmmoUtility.MortarAmmoOptions;
			if (fireAmmoIndex < 0 || fireAmmoIndex >= options.Length)
			{
				fireAmmoIndex = 0;
			}

			return options[fireAmmoIndex];
		}

		private string[] GetMortarAmmoSegmentLabels()
		{
			if (cachedMortarAmmoLabels != null)
			{
				return cachedMortarAmmoLabels;
			}

			ColonialOfficeFireSupportAmmo[] options = ColonialOfficeFireSupportAmmoUtility.MortarAmmoOptions;
			cachedMortarAmmoLabels = new string[options.Length];
			for (int i = 0; i < options.Length; i++)
			{
				cachedMortarAmmoLabels[i] = ColonialOfficeFireSupportAmmoUtility.KeyedLabel(options[i]);
			}

			return cachedMortarAmmoLabels;
		}

		private bool[] GetCombatGroupEnabledMask(Faction faction, int permitLevel, ColonialOfficeSupportCombatTier tier)
		{
			var mask = new bool[CombatSegmentGroups.Length];
			for (int i = 0; i < CombatSegmentGroups.Length; i++)
			{
				ColonialOfficeSupportCombatGroup group = CombatSegmentGroups[i];
				mask[i] = ColonialOfficeSupportCombatPermitUtility.IsCombinationUnlocked(permitLevel, group, tier)
					&& ColonialOfficeMilitaryAidUtility.CanUseCombatGroup(faction, group, tier);
			}

			return mask;
		}

		private bool[] GetCombatTierEnabledMask(Faction faction, int permitLevel, ColonialOfficeSupportCombatGroup group)
		{
			var mask = new bool[CombatTierOptions.Length];
			for (int i = 0; i < CombatTierOptions.Length; i++)
			{
				ColonialOfficeSupportCombatTier tier = CombatTierOptions[i];
				mask[i] = ColonialOfficeSupportCombatPermitUtility.IsCombinationUnlocked(permitLevel, group, tier)
					&& ColonialOfficeMilitaryAidUtility.CanUseCombatGroup(faction, group, tier);
			}

			return mask;
		}

		private string[] BuildCombatGroupDisabledTips(Faction faction, ColonialOfficeSupportCombatTier tier)
		{
			var tips = new string[CombatSegmentGroups.Length];
			for (int i = 0; i < CombatSegmentGroups.Length; i++)
			{
				tips[i] = ColonialOfficeMilitaryAidUtility.BuildCombatCombinationDisabledTip(faction, CombatSegmentGroups[i], tier);
			}

			return tips;
		}

		private string[] BuildCombatTierDisabledTips(Faction faction, ColonialOfficeSupportCombatGroup group)
		{
			var tips = new string[CombatTierOptions.Length];
			for (int i = 0; i < CombatTierOptions.Length; i++)
			{
				tips[i] = ColonialOfficeMilitaryAidUtility.BuildCombatCombinationDisabledTip(faction, group, CombatTierOptions[i]);
			}

			return tips;
		}

		private void TryRequestCombatAid(Dialog_DMSColonialOffice host, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			TryRequestRaidFriendlyAid(host, group, tier);
		}

		private void TryRequestRaidFriendlyAid(Dialog_DMSColonialOffice host, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			Faction faction = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			ColonialOfficeMilitaryAidUtility.BuildRaidFriendlyConditionRows(faction, map, conditionRowsScratch);
			if (!ColonialOfficeMilitaryAidUtility.AllConditionsPassed(conditionRowsScratch))
			{
				return;
			}

			if (!ColonialOfficeMilitaryAidUtility.IsCombatCombinationAllowed(faction, group, tier))
			{
				return;
			}

			if (ColonialOfficeMilitaryAidUtility.NeedsMutualEnemyConfirm(map, faction))
			{
				var enemies = ColonialOfficeMilitaryAidUtility.GetMutualEnemiesOnMap(map, faction).Distinct().ToList();
				string body = "MilitaryAidConfirmMutualEnemy".Translate(faction.Name, enemies.Select(fa => fa.Name).ToCommaList(useAnd: true));
				Find.WindowStack.Add(new Dialog_MessageBox(
					body,
					"CallConfirm".Translate(),
					delegate { ColonialOfficeMilitaryAidUtility.ExecuteMilitaryAid(map, faction, group, tier); },
					"CallCancel".Translate(),
					null,
					"DMSNF_ColonialOffice_Support_Confirm_Title".Translate()));
				return;
			}

			ColonialOfficeMilitaryAidUtility.ExecuteMilitaryAid(map, faction, group, tier);
		}

		private static void DrawMilitarySectionLabel(Rect inner, ref float y, string text)
		{
			float lineH = ColonialOfficeUIUtility.GetLineHeight(GameFont.Small);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, lineH),
				text, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.UpperLeft);
			y += lineH + MilitarySectionGap;
		}

		private const float BriefActionCostBtnGap = 8f;

		private void DrawBriefActionButton(Rect inner, ref float y, string label, string cost, bool enabled, string tooltip, System.Action onClick)
		{
			float btnY = inner.yMax - MilitaryBriefContentBottomPad - ActionBtnH;
			Rect btn = new Rect(inner.xMax - MilitaryBriefContentBottomPad - ActionBtnW, btnY, ActionBtnW, ActionBtnH);
			if (!cost.NullOrEmpty())
			{
				GameFont pf = Text.Font;
				Text.Font = GameFont.Tiny;
				float costW = Text.CalcSize(cost).x;
				Text.Font = pf;
				Rect costRect = new Rect(btn.x - BriefActionCostBtnGap - costW, btnY, costW, ActionBtnH);
				ColonialOfficeUIUtility.DrawColoredLabel(costRect, cost, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.MiddleRight);
			}

			if (!enabled && !tooltip.NullOrEmpty() && Mouse.IsOver(btn))
			{
				TooltipHandler.TipRegion(btn, tooltip);
			}

			if (ColonialOfficeUIUtility.DrawTintedActionButton(btn, label, enabled, ColonialOfficeUIUtility.SpecMilitaryButton, ColonialOfficeUIUtility.SpecMilitaryButtonHover, disabledTextColor: ColonialOfficeUIUtility.SpecDisabledBg))
			{
				onClick?.Invoke();
			}
		}

		private void DrawLogisticsChannel(Rect area, Dialog_DMSColonialOffice host, float cardW)
		{
			float cy = area.y;
			Rect sub = CenteredCardRect(area, cardW, cy, SectionSubtitleH);
			cy = DrawSectionSubtitle(sub, "DMSNF_ColonialOffice_Support_Section_Logistics");
			if (!LogisticsWorkerTeamAvailable)
			{
				return;
			}

			cy += 4f;
			DrawWorkerCard(CenteredCardRect(area, cardW, cy, OfferCardH), host);
		}

		private float MeasureExternalPortalHeight()
		{
			float innerW = ExternalBriefContentWidth();
			float h = ExternalContentPadV + Text.LineHeight + ExternalSectionGap;
			h += ColonialOfficeUIUtility.MeasureBriefDescriptionHeight("DMSNF_ColonialOffice_Support_External_Desc".Translate(), innerW) + ExternalSectionGap;
			h += Text.LineHeight + ExternalSectionGap;
			h += ExternalServiceRowH + ExternalServiceRowGap + ExternalServiceRowH + ExternalContentPadV;
			return h + ColonialOfficeUIUtility.MissionBriefInnerPad * 2f;
		}

		private void DrawExternalChannel(Rect area, Dialog_DMSColonialOffice host, float cardW)
		{
			float panelH = MeasureExternalPortalHeight();
			Rect frame = CenteredCardRect(area, cardW, area.y + ExternalChannelTopOffset, panelH);
			ColonialOfficeUIUtility.DrawCornerLBracketsTLBR(frame, ColonialOfficeUIUtility.SpecDivider, inset: 6f, arm: 12f);
			Rect inner = frame.ContractedBy(ColonialOfficeUIUtility.MissionBriefInnerPad);
			Widgets.DrawBoxSolid(inner, ColonialOfficeUIUtility.SpecPanelBg);
			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawBox(inner, 1, null);
			GUI.color = Color.white;

			Rect content = SupportBriefContentRect(inner);
			float y = content.y + ExternalContentPadV;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(content.x, y, content.width, Text.LineHeight),
				"DMSNF_ColonialOffice_Support_External_Title".Translate(),
				ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += Text.LineHeight + ExternalSectionGap;

			ColonialOfficeUIUtility.DrawBriefDescription(content, ref y, "DMSNF_ColonialOffice_Support_External_Desc".Translate());
			y += ExternalSectionGap - 8f; // DrawBriefDescription 固定 +8，对齐测高用的 ExternalSectionGap

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(content.x, y, content.width, Text.LineHeight),
				"DMSNF_ColonialOffice_Support_External_Services_Label".Translate(),
				ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += Text.LineHeight + ExternalSectionGap;

			bool hireOk = VefColonialOfficeBridge.IsHireServiceAvailable();
			Rect hireRow = new Rect(content.x, y, content.width, ExternalServiceRowH);
			ColonialOfficeUIUtility.DrawExternalServiceRow(hireRow,
				"DMSNF_ColonialOffice_Support_External_Service_Hire".Translate(),
				"DMSNF_ColonialOffice_Support_External_Service_HireDesc".Translate(),
				hireOk,
				() => VefColonialOfficeBridge.TryOpenDialogHire(host.Negotiator));
			y += ExternalServiceRowH + ExternalServiceRowGap;

			bool manageOk = VefColonialOfficeBridge.IsManageContractsServiceAvailable();
			Rect manageRow = new Rect(content.x, y, content.width, ExternalServiceRowH);
			ColonialOfficeUIUtility.DrawExternalServiceRow(manageRow,
				"DMSNF_ColonialOffice_Support_External_Service_Manage".Translate(),
				"DMSNF_ColonialOffice_Support_External_Service_ManageDesc".Translate(),
				manageOk,
				() => VefColonialOfficeBridge.TryOpenDialogContractInfo());
		}

		private static float DrawSectionSubtitle(Rect r, string key)
		{
			ColonialOfficeUIUtility.DrawColoredLabel(r, key.Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);
			return r.yMax;
		}

		private void DrawWorkerCard(Rect cardOuter, Dialog_DMSColonialOffice host)
		{
			Faction faction = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			Pawn negotiator = host.Negotiator;
			DrawOfferCardChrome(cardOuter, ColonialOfficeUIUtility.SpecColdCyan);
			Rect inner = cardOuter.ContractedBy(12f);
			inner.y += OfferTopBarH;
			float y = inner.y;

			string title = "DMSNF_ColonialOffice_Support_Worker_Title".Translate();
			string cost = "DMSNF_ColonialOffice_Support_Worker_Cost".Translate(ColonialOfficeSupportCosts.WorkerTeamQuota);
			DrawCardTitleCostRow(inner, ref y, title, cost);

			GameComponent_DMSNFColonialOfficeSupportDeployments dep = GameComponent_DMSNFColonialOfficeSupportDeployments.TryGet();
			if (dep != null && dep.HasActiveLaborers)
			{
				string rem = "DMSNF_ColonialOffice_Support_Worker_RemainingDays".Translate(dep.LaborerDaysRemaining.ToString("0.#"));
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), rem, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.UpperLeft);
				y += Text.LineHeight + 2f;
			}

			ColonialOfficeSupportPermitBridge.AppendWorkerBlockingReasons(faction, map, negotiator, failScratch);
			bool canRequest = failScratch.Count == 0;
			string tip = BuildReasonsTooltip(failScratch);
			Rect btn = new Rect(cardOuter.xMax - ActionBtnW - 12f, cardOuter.yMax - ActionBtnH - 10f, ActionBtnW, ActionBtnH);
			if (!canRequest && Mouse.IsOver(btn) && !tip.NullOrEmpty())
			{
				TooltipHandler.TipRegion(btn, tip);
			}

			if (ColonialOfficeUIUtility.DrawTintedActionButton(btn, "DMSNF_ColonialOffice_Support_Btn_Request".Translate(), canRequest, ColonialOfficeUIUtility.SpecColdCyan, ColonialOfficeUIUtility.SpecColdCyanHover, disabledTextColor: ColonialOfficeUIUtility.SpecDisabledBg, disabledBg: ColonialOfficeUIUtility.SpecColdCyanDisabled))
			{
				ColonialOfficeSupportPermitBridge.TryBeginWorkerTeam(negotiator, map, faction, failScratch);
			}
		}

		private static void DrawOfferCardChrome(Rect cardOuter, Color topBar)
		{
			Widgets.DrawBoxSolid(cardOuter, ColonialOfficeUIUtility.SpecPanelBg);
			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawBox(cardOuter, 1, null);
			GUI.color = Color.white;
			Widgets.DrawBoxSolid(new Rect(cardOuter.x, cardOuter.y, cardOuter.width, OfferTopBarH), topBar);
		}

		private static void DrawCardTitleCostRow(Rect inner, ref float y, string title, string cost)
		{
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float titleW = inner.width - 140f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, titleW, Text.LineHeight), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.xMax - 136f, y, 136f, Text.LineHeight), cost, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.MiddleRight);
			Text.Font = pf;
			y += Text.LineHeight + 4f;
		}

		private static string BuildReasonsTooltip(List<string> reasons)
		{
			if (reasons == null || reasons.Count == 0)
			{
				return string.Empty;
			}

			var sb = new StringBuilder();
			for (int i = 0; i < reasons.Count; i++)
			{
				if (i > 0)
				{
					sb.AppendLine();
				}

				sb.Append(reasons[i]);
			}

			return sb.ToString();
		}

		private static void DrawChecklistLine(Rect line, bool ok, string label)
		{
			string mark = ok ? "[√]" : "[✗]";
			Color markCol = ok ? ColonialOfficeUIUtility.SpecStatusGreen : ColonialOfficeUIUtility.SpecDisabledBg;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			Vector2 mw = Text.CalcSize(mark);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(line.x, line.y, mw.x + 4f, line.height), mark, markCol, GameFont.Tiny, TextAnchor.MiddleLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(line.x + mw.x + 6f, line.y, line.width - mw.x - 6f, line.height), label, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);
			Text.Font = pf;
		}

		private static void DrawCooldownLine(Rect line, bool cdOk, int cdTicks)
		{
			string labelOnly = cdOk
				? "DMSNF_ColonialOffice_Logistics_Check_CooldownReady".Translate()
				: "DMSNF_ColonialOffice_Logistics_Check_CooldownLine".Translate(cdTicks.ToStringTicksToPeriod());
			DrawChecklistLine(line, cdOk, labelOnly);
		}

		private static void DrawLogisticsErrorBanner(Rect r, List<string> reasons)
		{
			Widgets.DrawBoxSolid(r, ColonialOfficeUIUtility.SpecNearBlack);
			Widgets.DrawBoxSolid(new Rect(r.x, r.y, 2f, r.height), ColonialOfficeUIUtility.SpecDanger);
			string primary = reasons.Count > 0 ? reasons[0] : string.Empty;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(r.ContractedBy(4f), primary, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.MiddleLeft);
			Text.Font = pf;
		}

		private static void DrawTraderKindCard(Rect tr, TraderKindDef tk, bool selected, Color accent)
		{
			bool hover = Mouse.IsOver(tr);
			float hoverEase = ColonialOfficeUIUtility.GetEaseTowardTarget("tradeHover_" + tk.defName, hover, 0.08f);
			Color bg = selected
				? ColonialOfficeUIUtility.SpecPanelBgHighlight
				: Color.Lerp(ColonialOfficeUIUtility.SpecPanelBg, ColonialOfficeUIUtility.SpecPanelBgHighlight, hoverEase);
			Widgets.DrawBoxSolid(tr, bg);
			if (selected)
			{
				Widgets.DrawBoxSolid(new Rect(tr.x, tr.y, tr.width, 2f), accent);
				Widgets.DrawBoxSolid(new Rect(tr.x, tr.yMax - 2f, tr.width, 2f), accent);
			}

			GUI.color = ColonialOfficeUIUtility.SpecDivider;
			Widgets.DrawBox(tr, 1, null);
			GUI.color = Color.white;
			ColonialOfficeUIUtility.DrawColoredLabel(tr.ContractedBy(8f), tk.LabelCap, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleLeft);
		}

	}
}
