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

		private readonly List<string> failScratch = new List<string>();
		private readonly List<ColonialOfficeSupportConditionRow> conditionRowsScratch = new List<ColonialOfficeSupportConditionRow>();
		private readonly List<TraderKindDef> logisticsKindsScratch = new List<TraderKindDef>();
		private readonly List<string> tradeReasonsScratch = new List<string>();
		private readonly List<ColonialOfficeSupportConditionRow> combatDisplayConditionsScratch = new List<ColonialOfficeSupportConditionRow>();
		private readonly List<ColonialOfficeSupportConditionRow> fireDisplayConditionsScratch = new List<ColonialOfficeSupportConditionRow>();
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

		// Display data belongs to one Draw call. Selection events take effect on the next
		// GUI call so measurement and drawing always describe the same selection.
		private sealed class DrawSnapshot
		{
			internal List<TraderKindDef> TraderKinds = null!;
			internal List<string> TradeReasons = null!;
			internal TraderKindDef? TraderKind;
			internal bool TradeAlly;
			internal bool TradeTemperatureOk;
			internal int TradeCooldownTicks;
			internal bool CanDispatch;
			internal CombatEligibilitySnapshot Eligibility = null!;
			internal int GroupIndex;
			internal int TierIndex;
			internal string[] GroupLabels = null!;
			internal string[] TierLabels = null!;
			internal string CombatDescription = null!;
			internal List<ColonialOfficeCompositionRow> CompositionRows = null!;
			internal List<ColonialOfficeSupportConditionRow> CombatConditions = null!;
			internal int FireIndex;
			internal int AmmoIndex;
			internal ColonialOfficeFireSupportKind FireKind;
			internal ColonialOfficeFireSupportAmmo FireAmmo;
			internal string[] FireLabels = null!;
			internal string[] AmmoLabels = null!;
			internal string FireDescription = null!;
			internal List<ColonialOfficeFireSupportEffectRow> FireEffects = null!;
			internal List<ColonialOfficeSupportConditionRow> FireConditions = null!;
			internal float CombatHeight;
			internal float FireHeight;
		}

		private sealed class CombatEligibilitySnapshot
		{
			private readonly Faction faction;
			private readonly int permitLevel;
			private readonly bool?[,] factionAvailable = new bool?[CombatSegmentGroups.Length, CombatTierOptions.Length];
			private readonly string?[,] disabledTips = new string?[CombatSegmentGroups.Length, CombatTierOptions.Length];

			internal CombatEligibilitySnapshot(Faction faction, int permitLevel)
			{
				this.faction = faction;
				this.permitLevel = permitLevel;
			}

			private bool FactionAllows(int groupIndex, int tierIndex)
			{
				bool? available = factionAvailable[groupIndex, tierIndex];
				if (!available.HasValue)
				{
					available = ColonialOfficeMilitaryAidUtility.CanUseCombatGroup(faction, CombatSegmentGroups[groupIndex], CombatTierOptions[tierIndex]);
					factionAvailable[groupIndex, tierIndex] = available;
				}

				return available.Value;
			}

			internal bool IsAllowed(int groupIndex, int tierIndex)
			{
				return ColonialOfficeSupportCombatPermitUtility.IsCombinationUnlocked(permitLevel, CombatSegmentGroups[groupIndex], CombatTierOptions[tierIndex])
					&& FactionAllows(groupIndex, tierIndex);
			}

			internal string DisabledTip(int groupIndex, int tierIndex)
			{
				string? cached = disabledTips[groupIndex, tierIndex];
				if (cached != null)
				{
					return cached;
				}

				// Same presentation rules as BuildCombatCombinationDisabledTip, using
				// the qualification result already queried for this Draw.
				ColonialOfficeSupportCombatGroup group = CombatSegmentGroups[groupIndex];
				ColonialOfficeSupportCombatTier tier = CombatTierOptions[tierIndex];
				bool permitOk = ColonialOfficeSupportCombatPermitUtility.IsCombinationUnlocked(permitLevel, group, tier);
				string tip = permitOk ? string.Empty : ColonialOfficeSupportCombatPermitUtility.GetLockedTip(permitLevel, group, tier);
				if (!FactionAllows(groupIndex, tierIndex))
				{
					string factionTip = ColonialOfficeMilitaryAidUtility.GetCombatGroupDisabledTip();
					tip = tip.NullOrEmpty() ? factionTip : tip + "\n" + factionTip;
				}

				disabledTips[groupIndex, tierIndex] = tip;
				return tip;
			}
		}

		private DrawSnapshot BuildDrawSnapshot(Dialog_DMSColonialOffice host)
		{
			var snapshot = new DrawSnapshot();
			if (selectedChannel == SupportChannel.Trade)
			{
				snapshot.TraderKinds = logisticsKindsScratch;
				ColonialOfficeCaravanRequestUtility.CollectRequestableTraderKinds(host.ContactFaction, snapshot.TraderKinds);
				if (selectedLogisticsTraderKind == null || !snapshot.TraderKinds.Contains(selectedLogisticsTraderKind))
				{
					selectedLogisticsTraderKind = snapshot.TraderKinds.FirstOrDefault();
				}
				if (snapshot.TraderKinds.Count == 0)
				{
					return snapshot;
				}

				snapshot.TraderKind = selectedLogisticsTraderKind;
				snapshot.TradeReasons = tradeReasonsScratch;
				snapshot.CanDispatch = ColonialOfficeCaravanRequestUtility.CanDispatchNow(host.ContactFaction, host.PrimarySettlementMap, host.Negotiator, snapshot.TraderKind!, snapshot.TradeReasons);
				snapshot.TradeAlly = host.ContactFaction != null && host.ContactFaction.PlayerRelationKind == FactionRelationKind.Ally;
				snapshot.TradeTemperatureOk = ColonialOfficeCaravanRequestUtility.TemperatureAllows(host.ContactFaction!, host.PrimarySettlementMap);
				snapshot.TradeCooldownTicks = ColonialOfficeCaravanRequestUtility.CooldownTicksRemaining(host.ContactFaction!);
			}
			else if (selectedChannel == SupportChannel.Military)
			{
				snapshot.Eligibility = new CombatEligibilitySnapshot(host.ContactFaction, ColonialOfficeSupportCombatPermitUtility.ResolveCurrentPermitLevel());
				ClampCombatSelectionToPermitAndFaction(snapshot.Eligibility);
				snapshot.GroupIndex = combatGroupIndex;
				snapshot.TierIndex = combatTierIndex;
				snapshot.GroupLabels = GetCombatGroupSegmentLabels();
				snapshot.TierLabels = GetCombatTierSegmentLabels();
				snapshot.CombatDescription = "DMSNF_ColonialOffice_Support_Combat_Desc".Translate();
				snapshot.CompositionRows = GetCompositionRows(host);
				snapshot.CombatConditions = combatDisplayConditionsScratch;
				ColonialOfficeMilitaryAidUtility.BuildRaidFriendlyConditionRows(host.ContactFaction, host.PrimarySettlementMap, snapshot.CombatConditions);
				snapshot.CombatHeight = MeasureCombatAidBriefHeight(snapshot);
				if (FireSupportBriefUiEnabled)
				{
					snapshot.FireIndex = fireSupportIndex;
					snapshot.FireKind = FireSupportOptions[fireSupportIndex];
					snapshot.FireAmmo = CurrentFireAmmo();
					snapshot.AmmoIndex = fireAmmoIndex;
					snapshot.FireLabels = GetFireSupportSegmentLabels();
					if (snapshot.FireKind == ColonialOfficeFireSupportKind.Mortar)
					{
						snapshot.AmmoLabels = GetMortarAmmoSegmentLabels();
					}
					snapshot.FireDescription = "DMSNF_ColonialOffice_Support_FireSupport_Desc".Translate();
					snapshot.FireEffects = fireEffectRowsScratch;
					snapshot.FireConditions = fireDisplayConditionsScratch;
					ColonialOfficeFireSupportEffectUtility.BuildEffectRows(snapshot.FireKind, snapshot.FireAmmo, snapshot.FireEffects);
					ColonialOfficeSupportPermitBridge.BuildFireSupportConditionRows(host.ContactFaction, host.PrimarySettlementMap, host.Negotiator, snapshot.FireKind, snapshot.FireConditions, snapshot.FireAmmo);
					snapshot.FireHeight = MeasureFireSupportBriefHeight(snapshot);
				}
			}

			return snapshot;
		}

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
			using var contentAlpha = ColonialOfficeUIUtility.PushContentAlpha(alpha);

			bool prevGui = GUI.enabled;
			if (!contentInteractive)
			{
				GUI.enabled = false;
			}

			Rect animGroup = new Rect(contentRect.x, contentRect.y + yOff, contentRect.width, contentRect.height);
			GUI.BeginGroup(animGroup);
			try
			{
				Rect innerScroll = new Rect(0f, 0f, contentRect.width, contentRect.height);
				DrawSnapshot snapshot = BuildDrawSnapshot(host);
				if (IsChannelEmpty(selectedChannel, snapshot))
				{
					ColonialOfficeUIUtility.DrawChannelEmptyState(innerScroll, GetChannelEmptyMessage(selectedChannel));
				}
				else
				{
					float channelCardW = GetChannelCardWidth(selectedChannel);
					float contentHeight = MeasureChannelContentHeight(snapshot);
					float scrollInnerW = Mathf.Max(contentRect.width - ScrollViewInnerWidthTrim, channelCardW);
					Widgets.BeginScrollView(innerScroll, ref contentScroll, new Rect(0f, 0f, scrollInnerW, Mathf.Max(innerScroll.height, contentHeight)));
					try
					{
						Rect contentArea = new Rect(0f, 0f, innerScroll.width, Mathf.Max(contentHeight, innerScroll.height));
						DrawChannelContent(contentArea, host, channelCardW, snapshot);
					}
					finally
					{
						Widgets.EndScrollView();
					}
				}
			}
			finally
			{
				GUI.EndGroup();
				GUI.enabled = prevGui;
			}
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

		private bool IsChannelEmpty(SupportChannel ch, DrawSnapshot snapshot)
		{
			switch (ch)
			{
				case SupportChannel.Trade:
					return snapshot.TraderKinds.Count == 0;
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

		private float MeasureChannelContentHeight(DrawSnapshot snapshot)
		{
			switch (selectedChannel)
			{
				case SupportChannel.Trade:
					return 8f + MeasureTradePanelFrameHeight(snapshot);
				case SupportChannel.Military:
					return 8f + snapshot.CombatHeight + (FireSupportBriefUiEnabled ? BriefGap + snapshot.FireHeight : 0f);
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

		private void DrawChannelContent(Rect area, Dialog_DMSColonialOffice host, float cardW, DrawSnapshot snapshot)
		{
			switch (selectedChannel)
			{
				case SupportChannel.Trade:
					DrawTradeChannel(area, host, cardW, snapshot);
					break;
				case SupportChannel.Military:
					DrawMilitaryChannel(area, host, cardW, snapshot);
					break;
				case SupportChannel.Logistics:
					DrawLogisticsChannel(area, host, cardW);
					break;
				case SupportChannel.External:
					DrawExternalChannel(area, host, cardW);
					break;
			}
		}

		private float MeasureTradePanelFrameHeight(DrawSnapshot snapshot)
		{
			const float frameContract = 28f;
			float h = 12f + Text.LineHeight + 12f;
			h += 3f * (Text.LineHeight + 4f) + 12f;
			if (snapshot.TradeReasons.Count > 0)
			{
				h += 44f;
			}

			h += 4f;
			h += snapshot.TraderKinds.Count * (LogisticsTraderCardH + 8f);
			h += 8f + ActionBtnH + CardInnerPad;
			return h + frameContract;
		}

		private void DrawTradeChannel(Rect area, Dialog_DMSColonialOffice host, float cardW, DrawSnapshot snapshot)
		{
			float panelH = MeasureTradePanelFrameHeight(snapshot);
			DrawTradeCaravanPanel(CenteredCardRect(area, cardW, area.y, panelH), host, snapshot);
		}

		private void DrawTradeCaravanPanel(Rect frame, Dialog_DMSColonialOffice host, DrawSnapshot snapshot)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			Faction faction = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			Pawn negotiator = host.Negotiator;

			ColonialOfficeUIUtility.DrawCornerLBracketsTLBR(frame, ColonialOfficeUIUtility.SpecDivider, inset: 6f, arm: 12f);
			Rect card = frame.ContractedBy(14f);
			ColonialOfficeUIUtility.DrawBoxSolid(card, ColonialOfficeUIUtility.SpecPanelBgHighlight);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(card, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);

			float cy = card.y + 12f;
			float iw = card.width - 24f;
			float cx = card.x + 12f;

			string hdr = "DMSNF_ColonialOffice_Trade_Title".Translate(faction?.Name ?? string.Empty);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(cx, cy, iw, Text.LineHeight), hdr, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			cy += Text.LineHeight + 12f;

			DrawChecklistLine(new Rect(cx, cy, iw, Text.LineHeight), snapshot.TradeAlly, "DMSNF_ColonialOffice_Logistics_Check_Ally".Translate().Resolve());
			cy += Text.LineHeight + 4f;
			DrawCooldownLine(new Rect(cx, cy, iw, Text.LineHeight), snapshot.TradeCooldownTicks <= 0, snapshot.TradeCooldownTicks);
			cy += Text.LineHeight + 4f;
			DrawChecklistLine(new Rect(cx, cy, iw, Text.LineHeight), snapshot.TradeTemperatureOk, "DMSNF_ColonialOffice_Logistics_Check_Temperature".Translate().Resolve());
			cy += Text.LineHeight + 12f;

			if (snapshot.TradeReasons.Count > 0)
			{
				DrawLogisticsErrorBanner(new Rect(cx, cy, iw, 36f), snapshot.TradeReasons);
				cy += 44f;
			}

			cy += 4f;
			float cardY = cy;
			for (int i = 0; i < snapshot.TraderKinds.Count; i++)
			{
				TraderKindDef tk = snapshot.TraderKinds[i];
				bool sel = tk == snapshot.TraderKind;
				Rect tr = new Rect(cx, cardY, iw, LogisticsTraderCardH);
				DrawTraderKindCard(tr, tk, sel, ColonialOfficeUIUtility.SpecWarmCopper);
				if (Widgets.ButtonInvisible(tr, false))
				{
					selectedLogisticsTraderKind = tk;
				}

				cardY += LogisticsTraderCardH + 8f;
			}

			bool canDispatch = snapshot.CanDispatch;
			Rect btnRect = new Rect(card.xMax - CardInnerPad - TradePrimaryBtnW, card.yMax - CardInnerPad - ActionBtnH, TradePrimaryBtnW, ActionBtnH);
			string tipAll = BuildReasonsTooltip(snapshot.TradeReasons);
			if (!canDispatch && Mouse.IsOver(btnRect) && !tipAll.NullOrEmpty())
			{
				TooltipHandler.TipRegion(btnRect, tipAll);
			}

			string btnLabel = canDispatch
				? "DMSNF_ColonialOffice_Logistics_BtnIssuePass".Translate()
				: "DMSNF_ColonialOffice_Logistics_BtnConditionsNotMet".Translate();
			if (ColonialOfficeUIUtility.DrawTintedActionButton(btnRect, btnLabel, canDispatch, ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover))
			{
				// The display snapshot never authorizes dispatch.
				if (!ColonialOfficeCaravanRequestUtility.CanDispatchNow(faction!, map, negotiator, snapshot.TraderKind!, failScratch))
				{
					return;
				}

				ColonialOfficeCaravanRequestUtility.QueueTraderCaravan(faction!, map, snapshot.TraderKind!);
				Messages.Message("TraderSent".Translate(faction!.leader).CapitalizeFirst(), MessageTypeDefOf.PositiveEvent);
			}
		}

		private void DrawMilitaryChannel(Rect area, Dialog_DMSColonialOffice host, float cardW, DrawSnapshot snapshot)
		{
			float cy = area.y + 8f;
			DrawCombatAidBrief(CenteredCardRect(area, cardW, cy, snapshot.CombatHeight), host, snapshot);
			if (FireSupportBriefUiEnabled)
			{
				cy += snapshot.CombatHeight + BriefGap;
				DrawFireSupportBrief(CenteredCardRect(area, cardW, cy, snapshot.FireHeight), host, snapshot);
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

		private float MeasureCombatAidBriefHeight(DrawSnapshot snapshot)
		{
			float innerW = MilitaryBriefContentWidth();
			int compRows = snapshot.CompositionRows.Count;
			float h = MilitaryBriefContentTopPad;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureBriefDescriptionHeight(snapshot.CombatDescription, innerW, GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap + SegmentedRowH + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap + SegmentedRowH + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureThreeColumnTableHeight(compRows, GameFont.Small, GameFont.Tiny);
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.MeasureSupportConditionListHeight(snapshot.CombatConditions, innerW, GameFont.Small);
			h += ActionBtnH + MilitaryBriefContentBottomPad;
			return h + MilitaryBriefInnerPad * 2f;
		}

		private float MeasureFireSupportBriefHeight(DrawSnapshot snapshot)
		{
			ColonialOfficeFireSupportKind kind = snapshot.FireKind;
			float innerW = MilitaryBriefContentWidth();
			float h = MilitaryBriefContentTopPad;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureBriefDescriptionHeight(snapshot.FireDescription, innerW, GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap + SegmentedRowH + MilitarySectionGap;
			if (kind == ColonialOfficeFireSupportKind.Mortar)
			{
				h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
				h += SegmentedRowH + MilitarySectionGap;
			}
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;
			h += ColonialOfficeUIUtility.MeasureKeyValueTableHeight(snapshot.FireEffects.Count);
			h += ColonialOfficeUIUtility.MeasureDecorativeDividerHeight();
			h += ColonialOfficeUIUtility.MeasureSupportConditionListHeight(snapshot.FireConditions, innerW, GameFont.Small);
			h += ActionBtnH + MilitaryBriefContentBottomPad;
			return h + MilitaryBriefInnerPad * 2f;
		}

		private void DrawCombatAidBrief(Rect frame, Dialog_DMSColonialOffice host, DrawSnapshot snapshot)
		{
			ColonialOfficeSupportCombatGroup selectedGroup = CombatSegmentGroups[snapshot.GroupIndex];
			ColonialOfficeSupportCombatTier selectedTier = CombatTierOptions[snapshot.TierIndex];
			Rect inner = ColonialOfficeUIUtility.BeginMissionBriefPanel(frame, MilitaryBriefInnerPad);
			Rect content = MilitaryBriefContentRect(inner);
			float y = content.y + MilitaryBriefContentTopPad;

			ColonialOfficeUIUtility.DrawBriefTitleRow(content, ref y,
				"DMSNF_ColonialOffice_Support_Combat_Title".Translate(), MilitarySectionGap);
			ColonialOfficeUIUtility.DrawBriefDescription(content, ref y, snapshot.CombatDescription, GameFont.Small, MilitarySectionGap);
			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_CompGroup_PickerLabel".Translate());

			string[] groupLabels = snapshot.GroupLabels;
			bool[] groupEnabled = GetCombatGroupEnabledMask(snapshot.Eligibility, snapshot.TierIndex);
			string[] groupTips = BuildCombatGroupDisabledTips(snapshot.Eligibility, snapshot.TierIndex);
			int newGroup = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
				new Rect(content.x, y, SegmentedCombatGroupW, SegmentedRowH),
				groupLabels, snapshot.GroupIndex, groupEnabled, "coopMilGrp", groupTips);
			if (newGroup != snapshot.GroupIndex)
			{
				combatGroupIndex = newGroup;
				ClampCombatTierIndexToEnabled(snapshot.Eligibility, combatGroupIndex);
			}

			y += SegmentedRowH + MilitarySectionGap;

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_Tier_PickerLabel".Translate());

			string[] tierLabels = snapshot.TierLabels;
			bool[] tierEnabled = GetCombatTierEnabledMask(snapshot.Eligibility, snapshot.GroupIndex);
			string[] tierTips = BuildCombatTierDisabledTips(snapshot.Eligibility, snapshot.GroupIndex);
			int newTier = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
				new Rect(content.x, y, SegmentedTierW, SegmentedRowH),
				tierLabels, snapshot.TierIndex, tierEnabled, "coopMilTier", tierTips);
			if (newTier != snapshot.TierIndex)
			{
				combatTierIndex = newTier;
				ClampCombatGroupIndexToEnabled(snapshot.Eligibility, combatTierIndex);
			}

			y += SegmentedRowH + MilitarySectionGap;

			string selectionSummary = ColonialOfficeMilitaryAidUtility.GroupKeyedLabel(selectedGroup) + " · " + snapshot.TierLabels[snapshot.TierIndex];
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(content.x, y, content.width, Text.LineHeight),
				"DMSNF_ColonialOffice_Support_CurrentSelection_Label".Translate(selectionSummary),
				ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_CompGroup_SummaryLabel".Translate());

			List<ColonialOfficeCompositionRow> compRows = snapshot.CompositionRows;
			ColonialOfficeUIUtility.DrawThreeColumnTable(content, ref y,
				"DMSNF_ColonialOffice_Support_CompGroup_TableHeader_Name".Translate(),
				"DMSNF_ColonialOffice_Support_CompGroup_TableHeader_Role".Translate(),
				"DMSNF_ColonialOffice_Support_CompGroup_TableHeader_Count".Translate(),
				compRows, GameFont.Small, GameFont.Tiny);

			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);
			ColonialOfficeUIUtility.DrawSupportConditionList(content, ref y, snapshot.CombatConditions, GameFont.Small);

			bool groupOk = snapshot.Eligibility.IsAllowed(snapshot.GroupIndex, snapshot.TierIndex);
			bool canRequest = ColonialOfficeMilitaryAidUtility.AllConditionsPassed(snapshot.CombatConditions) && groupOk;
			string tip = ColonialOfficeMilitaryAidUtility.BuildFailedConditionsTooltip(snapshot.CombatConditions);
			if (!groupOk)
			{
				string gTip = snapshot.Eligibility.DisabledTip(snapshot.GroupIndex, snapshot.TierIndex);
				tip = tip.NullOrEmpty() ? gTip : tip + "\n" + gTip;
			}

			string combatCost = "DMSNF_ColonialOffice_Support_Combat_Cost".Translate();
			DrawBriefActionButton(inner, ref y, "DMSNF_ColonialOffice_Support_Btn_Request".Translate(), combatCost, canRequest, tip,
				() => TryRequestCombatAid(host, selectedGroup, selectedTier));
		}

		private void DrawFireSupportBrief(Rect frame, Dialog_DMSColonialOffice host, DrawSnapshot snapshot)
		{
			Faction faction = host.ContactFaction;
			Map map = host.PrimarySettlementMap;
			Pawn negotiator = host.Negotiator;
			ColonialOfficeFireSupportKind fireKind = snapshot.FireKind;
			ColonialOfficeFireSupportAmmo selectedAmmo = snapshot.FireAmmo;
			int quota = ColonialOfficeFireSupportEffectUtility.QuotaCost(fireKind, selectedAmmo);
			Rect inner = ColonialOfficeUIUtility.BeginMissionBriefPanel(frame, MilitaryBriefInnerPad);
			Rect content = MilitaryBriefContentRect(inner);
			float y = content.y + MilitaryBriefContentTopPad;

			ColonialOfficeUIUtility.DrawBriefTitleRow(content, ref y,
				"DMSNF_ColonialOffice_Support_FireSupport_Title".Translate(), MilitarySectionGap);
			ColonialOfficeUIUtility.DrawBriefDescription(content, ref y, snapshot.FireDescription, GameFont.Small, MilitarySectionGap);
			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_FireSupport_PickerLabel".Translate());

			string[] fireLabels = snapshot.FireLabels;
			int newFire = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
				new Rect(content.x, y, SegmentedFireW, SegmentedRowH),
				fireLabels, snapshot.FireIndex, null!, "coopMilFire");
			if (newFire != fireSupportIndex)
			{
				fireSupportIndex = newFire;
			}

			y += SegmentedRowH + MilitarySectionGap;

			if (fireKind == ColonialOfficeFireSupportKind.Mortar)
			{
				DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_FireSupport_Ammo_Label".Translate());

				string[] ammoLabels = snapshot.AmmoLabels;
				float ammoSegW = Mathf.Min(content.width, 640f);
				int newAmmo = ColonialOfficeUIUtility.DrawMissionSegmentedChoice(
					new Rect(content.x, y, ammoSegW, SegmentedRowH),
					ammoLabels, snapshot.AmmoIndex, null!, "coopMilFireAmmo");
				if (newAmmo != fireAmmoIndex)
				{
					fireAmmoIndex = newAmmo;
				}

				y += SegmentedRowH + MilitarySectionGap;
			}

			string selectionTitle = ColonialOfficeFireSupportEffectUtility.KeyedSelectionTitle(fireKind);
			if (fireKind == ColonialOfficeFireSupportKind.Mortar)
			{
				selectionTitle += " · " + snapshot.AmmoLabels[snapshot.AmmoIndex];
			}

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(content.x, y, content.width, Text.LineHeight),
				selectionTitle,
				ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += ColonialOfficeUIUtility.GetLineHeight(GameFont.Small) + MilitarySectionGap;

			DrawMilitarySectionLabel(content, ref y, "DMSNF_ColonialOffice_Support_FireSupport_EffectLabel".Translate());

			ColonialOfficeUIUtility.DrawKeyValueTable(content, ref y, snapshot.FireEffects);

			ColonialOfficeUIUtility.AdvanceDecorativeDivider(content, ref y);
			ColonialOfficeUIUtility.DrawSupportConditionList(content, ref y, snapshot.FireConditions, GameFont.Small);

			bool canRequest = ColonialOfficeSupportPermitBridge.AllFireSupportConditionsPassed(snapshot.FireConditions);
			string tip = ColonialOfficeSupportPermitBridge.BuildMortarFailedTooltip(snapshot.FireConditions);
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

		private void ClampCombatSelectionToPermitAndFaction(CombatEligibilitySnapshot eligibility)
		{
			for (int pass = 0; pass < 2; pass++)
			{
				ClampCombatTierIndexToEnabled(eligibility, combatGroupIndex);
				ClampCombatGroupIndexToEnabled(eligibility, combatTierIndex);
			}
		}

		private void ClampCombatGroupIndexToEnabled(CombatEligibilitySnapshot eligibility, int tierIndex)
		{
			if (eligibility.IsAllowed(combatGroupIndex, tierIndex))
			{
				return;
			}

			for (int i = 0; i < CombatSegmentGroups.Length; i++)
			{
				if (eligibility.IsAllowed(i, tierIndex))
				{
					combatGroupIndex = i;
					return;
				}
			}
		}

		private void ClampCombatTierIndexToEnabled(CombatEligibilitySnapshot eligibility, int groupIndex)
		{
			if (eligibility.IsAllowed(groupIndex, combatTierIndex))
			{
				return;
			}

			for (int i = 0; i < CombatTierOptions.Length; i++)
			{
				if (eligibility.IsAllowed(groupIndex, i))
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

		private bool[] GetCombatGroupEnabledMask(CombatEligibilitySnapshot eligibility, int tierIndex)
		{
			var mask = new bool[CombatSegmentGroups.Length];
			for (int i = 0; i < CombatSegmentGroups.Length; i++)
			{
				mask[i] = eligibility.IsAllowed(i, tierIndex);
			}

			return mask;
		}

		private bool[] GetCombatTierEnabledMask(CombatEligibilitySnapshot eligibility, int groupIndex)
		{
			var mask = new bool[CombatTierOptions.Length];
			for (int i = 0; i < CombatTierOptions.Length; i++)
			{
				mask[i] = eligibility.IsAllowed(groupIndex, i);
			}

			return mask;
		}

		private string[] BuildCombatGroupDisabledTips(CombatEligibilitySnapshot eligibility, int tierIndex)
		{
			var tips = new string[CombatSegmentGroups.Length];
			for (int i = 0; i < CombatSegmentGroups.Length; i++)
			{
				tips[i] = eligibility.DisabledTip(i, tierIndex);
			}

			return tips;
		}

		private string[] BuildCombatTierDisabledTips(CombatEligibilitySnapshot eligibility, int groupIndex)
		{
			var tips = new string[CombatTierOptions.Length];
			for (int i = 0; i < CombatTierOptions.Length; i++)
			{
				tips[i] = eligibility.DisabledTip(groupIndex, i);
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
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			float panelH = MeasureExternalPortalHeight();
			Rect frame = CenteredCardRect(area, cardW, area.y + ExternalChannelTopOffset, panelH);
			ColonialOfficeUIUtility.DrawCornerLBracketsTLBR(frame, ColonialOfficeUIUtility.SpecDivider, inset: 6f, arm: 12f);
			Rect inner = frame.ContractedBy(ColonialOfficeUIUtility.MissionBriefInnerPad);
			ColonialOfficeUIUtility.DrawBoxSolid(inner, ColonialOfficeUIUtility.SpecPanelBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(inner, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);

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
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			ColonialOfficeUIUtility.DrawBoxSolid(cardOuter, ColonialOfficeUIUtility.SpecPanelBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(cardOuter, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(cardOuter.x, cardOuter.y, cardOuter.width, OfferTopBarH), topBar);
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
			ColonialOfficeUIUtility.DrawBoxSolid(r, ColonialOfficeUIUtility.SpecNearBlack);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(r.x, r.y, 2f, r.height), ColonialOfficeUIUtility.SpecDanger);
			string primary = reasons.Count > 0 ? reasons[0] : string.Empty;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			ColonialOfficeUIUtility.DrawColoredLabel(r.ContractedBy(4f), primary, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.MiddleLeft);
			Text.Font = pf;
		}

		private static void DrawTraderKindCard(Rect tr, TraderKindDef tk, bool selected, Color accent)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			bool hover = Mouse.IsOver(tr);
			float hoverEase = ColonialOfficeUIUtility.GetEaseTowardTarget("tradeHover_" + tk.defName, hover, 0.08f);
			Color bg = selected
				? ColonialOfficeUIUtility.SpecPanelBgHighlight
				: Color.Lerp(ColonialOfficeUIUtility.SpecPanelBg, ColonialOfficeUIUtility.SpecPanelBgHighlight, hoverEase);
			ColonialOfficeUIUtility.DrawBoxSolid(tr, bg);
			if (selected)
			{
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(tr.x, tr.y, tr.width, 2f), accent);
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(tr.x, tr.yMax - 2f, tr.width, 2f), accent);
			}

			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(tr, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			ColonialOfficeUIUtility.DrawColoredLabel(tr.ContractedBy(8f), tk.LabelCap, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleLeft);
		}

	}
}
