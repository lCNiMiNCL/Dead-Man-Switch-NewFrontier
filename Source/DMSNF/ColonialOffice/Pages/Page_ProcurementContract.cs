using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal enum ProcurementSplitSlot
	{
		Silver,
		Quota,
		Military
	}

	internal enum ProcurementUiStatus
	{
		Pending,
		Active,
		Completed
	}

	/// <summary>
	/// 合约特许采办页：左栏状态追踪 + 右栏收益分配。
	/// </summary>
	internal sealed class Page_ProcurementContract : IColonialOfficePage
	{
		private const float MainAxisInset = 24f;
		private const float ColumnGap = 24f;
		private const float LeftShare = 55f / (55f + 40f);
		private const float PanelInnerPad = 20f;
		private const int SplitStepPercent = 10;
		private const float SplitRowH = 44f;
		private const float MicroBarH = 4f;
		private const float StepBtn = 20f;
		private const float ActionBtnW = 168f;
		private const float ActionBtnH = 36f;
		private const float ItemRowH = 44f;
		private const float ItemIconSize = 32f;
		private const float QtyColumnW = 64f;
		private const float QtyRightInset = 10f;
		private const float StatusChipPadH = 8f;
		private const float StatusChipPadV = 4f;
		private const float RecipientRowH = 28f;
		private const int StockUiRefreshIntervalTicks = 30;

		private ColonialOfficeSection? lastNavSection;
		private int draftSilver = 50;
		private int draftQuota = 30;
		private int draftMilitary = 20;
		private int savedSilver = 50;
		private int savedQuota = 30;
		private int savedMilitary = 20;
		private Vector2 itemScrollPos;
		private readonly Dictionary<string, int> stockUiSnapshot = new Dictionary<string, int>();
		private int lastStockRefreshTick = -1;
		private int lastStockScopeFingerprint = int.MinValue;
		private int lastStockContractKey = int.MinValue;
		private Game? lastStockGame;
		private IReadOnlyList<ProcurementItem>? lastStockItems;
		private Map? lastStockMap;
		private readonly List<Map> stockUiMaps = new List<Map>();

		public string Title => "DMSNF_ColonialOffice_Nav_PeriodicProcurement".Translate();

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			if (ColonialOfficeRelationUtility.IsPortalAccessBlocked())
			{
				return;
			}

			MaybeResyncSplitFromGame(host);
			GameComponent_DMSNFColonialOfficeProcurement proc = GameComponent_DMSNFColonialOfficeProcurement.TryGet();

			float innerW = inRect.width - 2f * MainAxisInset;
			float innerX = inRect.x + MainAxisInset;
			float leftW = (innerW - ColumnGap) * LeftShare;
			float rightW = innerW - ColumnGap - leftW;
			Rect leftPanel = new Rect(innerX, inRect.y, leftW, inRect.height);
			Rect rightPanel = new Rect(innerX + leftW + ColumnGap, inRect.y, rightW, inRect.height);

			DrawMonitorPanel(leftPanel, proc, host);
			DrawSplitPanel(rightPanel, proc, host);
		}

		private void MaybeResyncSplitFromGame(Dialog_DMSColonialOffice host)
		{
			ColonialOfficeSection cur = host.CurrentSection;
			bool enteredProcurement = cur == ColonialOfficeSection.PeriodicProcurement
				&& (lastNavSection == null || lastNavSection != ColonialOfficeSection.PeriodicProcurement);
			lastNavSection = cur;
			if (!enteredProcurement)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeProcurementSplit comp = GameComponent_DMSNFColonialOfficeProcurementSplit.TryGet();
			draftSilver = comp?.SilverPercent ?? 50;
			draftQuota = comp?.QuotaPercent ?? 30;
			draftMilitary = comp?.MilitaryPercent ?? 20;
			ColonialOfficeRoyaltyIntegration.RedistributeMilitaryPercentToSilverQuota(ref draftSilver, ref draftQuota, ref draftMilitary);
			savedSilver = draftSilver;
			savedQuota = draftQuota;
			savedMilitary = draftMilitary;
			comp?.TryWarnInvalidStoredRecipient();
		}

		private static bool CanAdjustProcurementTerms(GameComponent_DMSNFColonialOfficeProcurement proc)
		{
			return proc != null && !proc.Defaulted && !proc.IsCompleted && !proc.HasStartedPayout;
		}

		private static void DrawPanelChrome(Rect outer)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			ColonialOfficeUIUtility.DrawBoxSolid(outer, ColonialOfficeUIUtility.SpecPanelBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(outer, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			ColonialOfficeUIUtility.DrawCornerLBrackets(outer, ColonialOfficeUIUtility.SpecDivider);
		}

		private static ProcurementUiStatus ResolveUiStatus(GameComponent_DMSNFColonialOfficeProcurement proc)
		{
			if (proc == null)
			{
				return ProcurementUiStatus.Pending;
			}

			if (proc.IsCompleted)
			{
				return ProcurementUiStatus.Completed;
			}

			if (proc.IsSigned)
			{
				return ProcurementUiStatus.Active;
			}

			return ProcurementUiStatus.Pending;
		}

		private void DrawMonitorPanel(Rect panel, GameComponent_DMSNFColonialOfficeProcurement proc, Dialog_DMSColonialOffice host)
		{
			DrawPanelChrome(panel);
			Rect inner = panel.ContractedBy(PanelInnerPad);

			ProcurementUiStatus uiStatus = ResolveUiStatus(proc);
			bool showActionBtn = uiStatus != ProcurementUiStatus.Completed;
			float footerBlockH = Text.LineHeight + 12f + 4f;
			if (showActionBtn)
			{
				footerBlockH += 16f + ActionBtnH;
			}

			float y = inner.y;
			DrawMonitorHeader(inner, ref y, uiStatus);

			if (proc == null)
			{
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), "DMSNF_ColonialOffice_Procurement_NoComponent".Translate(), ColonialOfficeUIUtility.SpecDanger, GameFont.Tiny, TextAnchor.UpperLeft);
				return;
			}

			bool showNoCpcb = !proc.HasAnyCpcb() && !proc.IsSigned;
			if (showNoCpcb)
			{
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), "DMSNF_ColonialOffice_Procurement_NoCpcb".Translate(), ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.UpperLeft);
				y += Text.LineHeight + 8f;
			}

			float listBottom = inner.yMax - footerBlockH;
			float listAreaH = Mathf.Max(44f, listBottom - y);
			Rect listRect = new Rect(inner.x, y, inner.width, listAreaH);
			DrawItemList(listRect, proc.RequiredItems, uiStatus == ProcurementUiStatus.Active, proc, host.PrimarySettlementMap ?? Find.CurrentMap);

			float footerY = listBottom + 12f;
			string agLine = proc.ContractSilverValue > 0
				? "DMSNF_ColonialOffice_Procurement_ContractAg".Translate(proc.ContractSilverValue.ToString("N0"))
				: "DMSNF_ColonialOffice_Procurement_ContractAgUnset".Translate();
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, footerY, inner.width, Text.LineHeight), agLine, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			footerY += Text.LineHeight + 16f;

			if (!showActionBtn)
			{
				return;
			}

			if (uiStatus == ProcurementUiStatus.Pending)
			{
				bool canSign = proc.CanSignContract();
				Rect signBtn = new Rect(inner.x + (inner.width - ActionBtnW) * 0.5f, footerY, ActionBtnW, ActionBtnH);
				if (ColonialOfficeUIUtility.DrawTintedActionButton(signBtn, "DMSNF_ColonialOffice_Procurement_SignBtn".Translate(), canSign, ColonialOfficeUIUtility.SpecMilitaryButton, ColonialOfficeUIUtility.SpecMilitaryButtonHover))
				{
					OpenSignConfirm(proc);
				}

				return;
			}

			Map targetMap = host.PrimarySettlementMap ?? Find.CurrentMap;
			bool canDeploy = proc.CanDeployCargoPodForUi(targetMap, out string tip);
			string btnLabel = proc.HasDeployedCargoPodThisQuadrum
				? "DMSNF_ColonialOffice_CharteredProcurement_Pod_AlreadyDeployed".Translate()
				: "DMSNF_ColonialOffice_Procurement_CallShuttleBtn".Translate();
			Rect deployBtn = new Rect(inner.x + (inner.width - ActionBtnW) * 0.5f, footerY, ActionBtnW, ActionBtnH);
			if (!tip.NullOrEmpty())
			{
				TooltipHandler.TipRegion(deployBtn, tip);
			}

			if (ColonialOfficeUIUtility.DrawTintedActionButton(deployBtn, btnLabel, canDeploy, ColonialOfficeUIUtility.SpecMilitaryButton, ColonialOfficeUIUtility.SpecMilitaryButtonHover))
			{
				if (targetMap != null)
				{
					host.CloseForMapInteraction();
					proc.BeginCharteredProcurementPodPlacement(targetMap);
				}
			}
		}

		private void DrawMonitorHeader(Rect inner, ref float y, ProcurementUiStatus uiStatus)
		{
			string title = "DMSNF_ColonialOffice_Contract_MonitorTitle".Translate();
			GameFont pf = Text.Font;
			Text.Font = GameFont.Medium;
			Vector2 titleSz = Text.CalcSize(title);
			Text.Font = pf;

			string statusLabel = StatusLabel(uiStatus);
			Text.Font = GameFont.Tiny;
			Vector2 chipSz = Text.CalcSize(statusLabel);
			float chipW = chipSz.x + StatusChipPadH * 2f;
			float chipH = chipSz.y + StatusChipPadV * 2f;
			Text.Font = pf;

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width - chipW - 8f, titleSz.y), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			DrawProcurementStatusChip(new Rect(inner.xMax - chipW, y + (titleSz.y - chipH) * 0.5f, chipW, chipH), uiStatus, statusLabel);
			y += titleSz.y + 10f;

			string daysLeft = ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs)
				&& ColonialOfficeQuadrumUtility.TryGetDaysRemainingInQuadrum(abs, out int days)
				? days.ToString() : "-";
			string cycleLine = "DMSNF_ColonialOffice_Procurement_DaysRemaining".Translate(daysLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), cycleLine, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += Text.LineHeight + 4f;
			string notice = "DMSNF_ColonialOffice_CharteredProcurement_Notice".Translate();
			Text.Font = GameFont.Tiny;
			float noticeH = Text.CalcHeight(notice, inner.width);
			Text.Font = pf;
			ColonialOfficeUIUtility.DrawColoredLabel(
				new Rect(inner.x, y, inner.width, noticeH),
				notice,
				ColonialOfficeUIUtility.SpecAmber,
				GameFont.Tiny,
				TextAnchor.UpperLeft);
			y += noticeH + 8f;
		}

		private static string StatusLabel(ProcurementUiStatus status)
		{
			switch (status)
			{
				case ProcurementUiStatus.Active:
					return "DMSNF_ColonialOffice_Procurement_StatusActive".Translate();
				case ProcurementUiStatus.Completed:
					return "DMSNF_ColonialOffice_Procurement_StatusCompleted".Translate();
				default:
					return "DMSNF_ColonialOffice_Procurement_StatusPending".Translate();
			}
		}

		private static void DrawProcurementStatusChip(Rect r, ProcurementUiStatus status, string label)
		{
			bool completed = status == ProcurementUiStatus.Completed;
			Color fg = completed ? ColonialOfficeUIUtility.SpecStatusGreen : ColonialOfficeUIUtility.SpecAmber;
			Color bg = new Color(fg.r, fg.g, fg.b, 0.1f);
			ColonialOfficeUIUtility.DrawBoxSolid(r, bg);
			ColonialOfficeUIUtility.DrawColoredLabel(r, label, fg, GameFont.Tiny, TextAnchor.MiddleCenter);
		}

		private void DrawItemList(Rect area, IReadOnlyList<ProcurementItem> lines, bool inProgress, GameComponent_DMSNFColonialOfficeProcurement proc, Map stockMap)
		{
			if (lines == null || lines.Count == 0)
			{
				ClearStockUiSnapshot();
				string emptyKey = proc != null && proc.HasAnyCpcb()
					? "DMSNF_ColonialOffice_Procurement_EmptyDraft_Failed"
					: "DMSNF_ColonialOffice_Procurement_EmptyDraft_NoQual";
				GameFont pf = Text.Font;
				Text.Font = GameFont.Small;
				float msgH = Text.CalcHeight(emptyKey.Translate(), area.width - 16f);
				Text.Font = pf;
				Rect msgRect = new Rect(area.x, area.y + (area.height - msgH) * 0.5f, area.width, msgH);
				ColonialOfficeUIUtility.DrawColoredLabel(msgRect, emptyKey.Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.MiddleCenter);
				return;
			}

			IReadOnlyDictionary<string, int> stockByDef = null!;
			if (inProgress)
			{
				EnsureStockUiSnapshot(lines, proc, stockMap);
				stockByDef = stockUiSnapshot;
			}
			else
			{
				ClearStockUiSnapshot();
			}

			const float scrollBarReserve = 18f;
			float innerW = area.width - scrollBarReserve;
			float contentH = lines.Count * ItemRowH;
			Rect viewRect = new Rect(0f, 0f, innerW, contentH);
			Widgets.BeginScrollView(area, ref itemScrollPos, viewRect);
			int firstRow = Mathf.Max(0, Mathf.FloorToInt(itemScrollPos.y / ItemRowH));
			int lastRow = Mathf.Min(lines.Count - 1, Mathf.CeilToInt((itemScrollPos.y + area.height) / ItemRowH));
			for (int i = firstRow; i <= lastRow; i++)
			{
				Rect row = new Rect(0f, i * ItemRowH, innerW, ItemRowH);
				DrawItemRow(row, lines[i], inProgress, stockByDef!);
			}

			Widgets.EndScrollView();
		}

		private void ClearStockUiSnapshot()
		{
			stockUiSnapshot.Clear();
			lastStockRefreshTick = -1;
			lastStockScopeFingerprint = int.MinValue;
			lastStockContractKey = int.MinValue;
			lastStockGame = null;
			lastStockItems = null;
			lastStockMap = null;
			stockUiMaps.Clear();
		}

		private void EnsureStockUiSnapshot(IReadOnlyList<ProcurementItem> lines, GameComponent_DMSNFColonialOfficeProcurement proc, Map stockMap)
		{
			if (lines == null || lines.Count == 0)
			{
				ClearStockUiSnapshot();
				return;
			}

			int scopeFingerprint = ColonialOfficeColonyScopeUtility.ComputeAuditScopeFingerprint();
			int contractKey = ComputeContractStockUiKey(proc, lines);
			int tick = Find.TickManager.TicksGame;
			if (stockUiSnapshot.Count > 0
				&& ReferenceEquals(lastStockGame, Current.Game)
				&& ReferenceEquals(lastStockItems, lines)
				&& ReferenceEquals(lastStockMap, stockMap)
				&& StockUiMapsMatch()
				&& scopeFingerprint == lastStockScopeFingerprint
				&& contractKey == lastStockContractKey
				&& tick >= lastStockRefreshTick
				&& tick - lastStockRefreshTick < StockUiRefreshIntervalTicks)
			{
				return;
			}

			stockUiSnapshot.Clear();
			for (int i = 0; i < lines.Count; i++)
			{
				string defName = lines[i].thingDefName;
				if (defName.NullOrEmpty() || stockUiSnapshot.ContainsKey(defName))
				{
					continue;
				}

				stockUiSnapshot[defName] = ProcurementColonyInventory.GetStockCountOnMap(defName, stockMap);
			}

			lastStockRefreshTick = tick;
			lastStockScopeFingerprint = scopeFingerprint;
			lastStockContractKey = contractKey;
			lastStockGame = Current.Game;
			lastStockItems = lines;
			lastStockMap = stockMap;
			stockUiMaps.Clear();
			if (Find.Maps != null)
			{
				stockUiMaps.AddRange(Find.Maps);
			}
		}

		private bool StockUiMapsMatch()
		{
			if (Find.Maps == null || stockUiMaps.Count != Find.Maps.Count)
			{
				return false;
			}

			for (int i = 0; i < stockUiMaps.Count; i++)
			{
				if (!ReferenceEquals(stockUiMaps[i], Find.Maps[i]))
				{
					return false;
				}
			}

			return true;
		}

		private static int ComputeContractStockUiKey(GameComponent_DMSNFColonialOfficeProcurement proc, IReadOnlyList<ProcurementItem> lines)
		{
			unchecked
			{
				int key = proc?.QuadrumKey ?? 0;
				key = key * 31 + (LanguageDatabase.activeLanguage?.FriendlyNameEnglish?.GetHashCode() ?? 0);
				key = key * 31 + (proc != null && proc.IsSigned ? 1 : 0);
				key = key * 31 + (proc != null && proc.IsCompleted ? 1 : 0);
				for (int i = 0; i < lines.Count; i++)
				{
					ProcurementItem line = lines[i];
					key = key * 31 + (line.thingDefName?.GetHashCode() ?? 0);
					key = key * 31 + line.required;
					key = key * 31 + line.delivered;
				}

				return key;
			}
		}

		private static void DrawItemRow(Rect row, ProcurementItem line, bool inProgress, IReadOnlyDictionary<string, int> stockByDef)
		{
			bool rowHover = Mouse.IsOver(row);
			if (rowHover)
			{
				ColonialOfficeUIUtility.DrawBoxSolid(row, ColonialOfficeUIUtility.SpecPanelBgHighlight);
			}

			ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(line.thingDefName);
			Rect iconR = new Rect(row.x, row.y + (row.height - ItemIconSize) * 0.5f, ItemIconSize, ItemIconSize);
			if (def != null)
			{
				ThingDef? stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
				ColonialOfficeUIUtility.DrawDefIcon(iconR, def, stuff);
			}

			float qtyBlockW = QtyColumnW + QtyRightInset;
			float nameX = iconR.xMax + 8f;
			Rect linkHit = new Rect(row.x, row.y, row.width - qtyBlockW, row.height);
			bool linkHover = Mouse.IsOver(linkHit);

			string label = def?.LabelCap ?? line.thingDefName;
			Color nameCol = linkHover ? ColonialOfficeUIUtility.SpecWarmCopper : ColonialOfficeUIUtility.SpecTextTitle;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(nameX, row.y, linkHit.xMax - nameX - 4f, row.height), label, nameCol, GameFont.Small, TextAnchor.MiddleLeft);

			if (def != null && Widgets.ButtonInvisible(linkHit, false))
			{
				Find.WindowStack.Add(new Dialog_InfoCard(def));
			}

			bool shortStock = inProgress
				&& stockByDef != null
				&& stockByDef.TryGetValue(line.thingDefName, out int stock)
				&& stock < ProcurementProgressMath.Remaining(line.required, line.delivered);
			Color qtyCol = shortStock ? ColonialOfficeUIUtility.SpecAmber : ColonialOfficeUIUtility.SpecTextMutedBlue;
			string qtyText = inProgress
				? "DMSNF_ColonialOffice_Procurement_ItemProgress".Translate(line.delivered, line.required)
				: "DMSNF_ColonialOffice_Procurement_ItemFormat".Translate(line.required);
			float qtyX = row.xMax - qtyBlockW;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(qtyX, row.y, QtyColumnW, row.height), qtyText, qtyCol, GameFont.Tiny, TextAnchor.MiddleRight);
		}

		private void DrawSplitPanel(Rect panel, GameComponent_DMSNFColonialOfficeProcurement proc, Dialog_DMSColonialOffice host)
		{
			DrawPanelChrome(panel);
			Rect inner = panel.ContractedBy(PanelInnerPad);
			float y = inner.y;

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), "DMSNF_ColonialOffice_Contract_SplitPanelTitle".Translate(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += Text.LineHeight + 12f;

			GameComponent_DMSNFColonialOfficeProcurementSplit comp = GameComponent_DMSNFColonialOfficeProcurementSplit.TryGet();
			bool canAdjust = comp != null && CanAdjustProcurementTerms(proc);

			DrawSplitRow(ref y, inner, canAdjust, ProcurementSplitSlot.Silver, "DMSNF_ColonialOffice_Contract_SilverGain".Translate(), draftSilver);
			DrawSplitRow(ref y, inner, canAdjust, ProcurementSplitSlot.Quota, "DMSNF_ColonialOffice_Contract_QuotaGain".Translate(), draftQuota);
			if (ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit)
			{
				DrawSplitRow(ref y, inner, canAdjust, ProcurementSplitSlot.Military, "DMSNF_ColonialOffice_Contract_MilitaryGain".Translate(), draftMilitary);
				DrawMilitaryRecipientRow(ref y, inner, canAdjust, host, comp!);
			}

			y += 16f;
			DrawSplitPreviewBlock(inner, ref y, proc);

			bool canConfirm = canAdjust
				&& (draftSilver != savedSilver || draftQuota != savedQuota || draftMilitary != savedMilitary);
			float btnW = Mathf.Min(260f, inner.width - 8f);
			Rect btn = new Rect(inner.x + (inner.width - btnW) * 0.5f, y, btnW, 36f);
			if (ColonialOfficeUIUtility.DrawActionButton(btn, "DMSNF_ColonialOffice_Contract_ConfirmSplit".Translate(), canConfirm, ColonialOfficeUIUtility.SpecDisabledBg))
			{
				OpenConfirmSplitDialog(comp!);
			}
		}

		private void DrawMilitaryRecipientRow(ref float y, Rect inner, bool canChange, Dialog_DMSColonialOffice host, GameComponent_DMSNFColonialOfficeProcurementSplit comp)
		{
			Rect row = new Rect(inner.x, y, inner.width, RecipientRowH);
			string label = "DMSNF_ColonialOffice_Contract_MilitaryRecipient_Label".Translate();
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			float labelW = Mathf.Min(Text.CalcSize(label).x + 8f, row.width * 0.55f);
			Text.Font = pf;

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(row.x, row.y, labelW, row.height), label, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);

			Pawn stored = comp?.FavorRecipient!;
			Pawn defaultPawn = ProcurementMilitaryRecipientUtility.ResolveDefault(host.Negotiator);
			bool hasStored = ProcurementMilitaryRecipientUtility.IsEligible(stored!);
			string valueLabel;
			Color valueColor;
			if (hasStored)
			{
				valueLabel = stored.LabelShort + " ▼";
				valueColor = ColonialOfficeUIUtility.SpecWarmCopper;
			}
			else if (defaultPawn != null)
			{
				valueLabel = defaultPawn.LabelShort + " " + "DMSNF_ColonialOffice_Contract_MilitaryRecipient_DefaultSuffix".Translate() + " ▼";
				valueColor = ColonialOfficeUIUtility.SpecTextMutedBlue;
			}
			else
			{
				valueLabel = "DMSNF_ColonialOffice_Contract_MilitaryRecipient_Unassigned".Translate() + " ▼";
				valueColor = ColonialOfficeUIUtility.SpecAmber;
			}

			if (!canChange)
			{
				valueColor = ColonialOfficeUIUtility.SpecTextMutedBlue;
				valueLabel = (hasStored ? stored.LabelShort : defaultPawn?.LabelShort ?? "DMSNF_ColonialOffice_Contract_MilitaryRecipient_Unassigned".Translate());
			}

			float linkW = row.width - labelW - 4f;
			Rect linkR = new Rect(row.x + labelW + 4f, row.y, linkW, row.height);
			if (canChange)
			{
				if (ColonialOfficeUIUtility.DrawTextLink(linkR, valueLabel, valueColor, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Small))
				{
					OpenMilitaryRecipientFloatMenu(comp!);
				}
			}
			else
			{
				ColonialOfficeUIUtility.DrawColoredLabel(linkR, valueLabel, valueColor, GameFont.Small, TextAnchor.MiddleRight);
			}

			TooltipHandler.TipRegion(row, "DMSNF_ColonialOffice_Contract_MilitaryRecipient_Tip".Translate());
			y += RecipientRowH + 6f;
		}

		private static void OpenMilitaryRecipientFloatMenu(GameComponent_DMSNFColonialOfficeProcurementSplit comp)
		{
			if (comp == null)
			{
				return;
			}

			List<FloatMenuOption> opts = new List<FloatMenuOption>();
			foreach (Pawn pawn in ProcurementMilitaryRecipientUtility.EnumerateCandidates())
			{
				Pawn local = pawn;
				string text = "AcceptWith".Translate(pawn);
				if (ColonialOfficeRoyaltyIntegration.IsRoyaltyActive
					&& pawn.royalty != null
					&& pawn.royalty.AllTitlesInEffectForReading.Any())
				{
					text = text + " (" + pawn.royalty.MostSeniorTitle.def.GetLabelFor(local) + ")";
				}

				opts.Add(new FloatMenuOption(text, delegate
				{
					comp.SetFavorRecipient(local);
				}));
			}

			if (opts.Count == 0)
			{
				opts.Add(new FloatMenuOption("DMSNF_ColonialOffice_Contract_MilitaryRecipient_NoEligible".Translate(), null));
			}

			Find.WindowStack.Add(new FloatMenu(opts));
		}

		private void DrawSplitPreviewBlock(Rect inner, ref float y, GameComponent_DMSNFColonialOfficeProcurement proc)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			int baseQ = proc != null && proc.RequiredItems != null && proc.RequiredItems.Count > 0
				? Mathf.RoundToInt(ProcurementEconomy.SumQuotaValue(proc.RequiredItems))
				: (proc?.ContractSilverValue ?? MaterielEconomyRates.BaseQuotaPerProcurementPeriod);
			long sv = ProcurementPayoutMath.ComputeSilverGain(baseQ, draftSilver);
			long qv = ProcurementPayoutMath.ComputeQuotaGain(baseQ, draftQuota);
			long mv = ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit
				? ProcurementPayoutMath.ComputeMilitaryGain(baseQ, draftMilitary, Mathf.RoundToInt(MaterielEconomyRates.MilitaryPerQuota))
				: 0L;

			Color divC = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.45f);
			ColonialOfficeUIUtility.SetGuiColor(divC);
			Widgets.DrawLineHorizontal(inner.x, y, inner.width);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			y += 12f;

			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			string hdr = "DMSNF_ColonialOffice_Contract_ExpectedHeader".Translate();
			float hdrH = Text.CalcHeight(hdr, inner.width);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, hdrH), hdr, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			Text.Font = pf;
			y += hdrH + 12f;

			DrawPreviewNumericRow(inner.x, inner.width, ref y, "DMSNF_ColonialOffice_Contract_PreviewRowSilver".Translate(), sv.ToString("N0"));
			DrawPreviewNumericRow(inner.x, inner.width, ref y, "DMSNF_ColonialOffice_Contract_PreviewRowQuota".Translate(), qv.ToString("N0"));
			if (ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit)
			{
				DrawPreviewNumericRow(inner.x, inner.width, ref y, "DMSNF_ColonialOffice_Contract_PreviewRowMilitary".Translate(), mv.ToString("N0"));
			}
		}

		private static void DrawPreviewNumericRow(float x, float w, ref float y, string caption, string monoDigits)
		{
			const float rowH = 22f;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			Vector2 capSz = Text.CalcSize(caption);
			float capW = Mathf.Min(capSz.x + 8f, w * 0.52f);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x, y, capW, rowH), caption, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);
			float monoX = x + capW + 6f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(monoX, y, x + w - monoX - 4f, rowH), monoDigits, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.MiddleRight);
			Text.Font = pf;
			y += rowH + 8f;
		}

		private void DrawSplitRow(ref float y, Rect inner, bool enabled, ProcurementSplitSlot slot, string label, int pct)
		{
			float x = inner.x;
			float w = inner.width;
			Rect rowTop = new Rect(x, y, w, SplitRowH - MicroBarH - 6f);
			float pctStrW = 52f;
			float btnGap = 6f;
			float btnTotal = StepBtn * 2f + btnGap;
			float labelMax = rowTop.width - pctStrW - btnTotal - 8f;

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(rowTop.x, rowTop.y, labelMax, rowTop.height), label, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleLeft);

			string pctText = pct + "%";
			Rect pctRect = new Rect(rowTop.xMax - pctStrW - btnTotal, rowTop.y, pctStrW, rowTop.height);
			ColonialOfficeUIUtility.DrawColoredLabel(pctRect, pctText, ColonialOfficeUIUtility.SpecAmber, GameFont.Small, TextAnchor.MiddleRight);

			Rect minusBtn = new Rect(rowTop.xMax - btnTotal, rowTop.y + (rowTop.height - StepBtn) * 0.5f, StepBtn, StepBtn);
			Rect plusBtn = new Rect(minusBtn.xMax + btnGap, minusBtn.y, StepBtn, StepBtn);
			if (ColonialOfficeUIUtility.DrawSmallStepButton(minusBtn, "−", enabled))
			{
				AdjustDraft(slot, -SplitStepPercent);
			}

			if (ColonialOfficeUIUtility.DrawSmallStepButton(plusBtn, "+", enabled))
			{
				AdjustDraft(slot, SplitStepPercent);
			}

			float microY = y + SplitRowH - MicroBarH - 2f;
			Rect microBg = new Rect(x, microY, w, MicroBarH);
			Color mbg = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.3f);
			ColonialOfficeUIUtility.DrawBoxSolid(microBg, mbg);
			if (pct > 0)
			{
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(microBg.x, microBg.y, microBg.width * (pct / 100f), microBg.height), ColonialOfficeUIUtility.SpecMilitaryButton);
			}

			y += SplitRowH + 4f;
		}

		private void AdjustDraft(ProcurementSplitSlot slot, int delta)
		{
			if (slot == ProcurementSplitSlot.Military && !ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit)
			{
				return;
			}

			int s = draftSilver;
			int q = draftQuota;
			int m = draftMilitary;
			switch (slot)
			{
				case ProcurementSplitSlot.Silver:
					ProcurementSplitMath.AdjustPrimary(ref s, ref q, ref m, delta);
					break;
				case ProcurementSplitSlot.Quota:
					ProcurementSplitMath.AdjustPrimary(ref q, ref s, ref m, delta);
					break;
				case ProcurementSplitSlot.Military:
					ProcurementSplitMath.AdjustPrimary(ref m, ref s, ref q, delta);
					break;
			}

			draftSilver = s;
			draftQuota = q;
			draftMilitary = m;
			if (!ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit)
			{
				ColonialOfficeRoyaltyIntegration.RedistributeMilitaryPercentToSilverQuota(ref draftSilver, ref draftQuota, ref draftMilitary);
			}
		}

		private static void OpenSignConfirm(GameComponent_DMSNFColonialOfficeProcurement proc)
		{
			string body = "DMSNF_ColonialOffice_Procurement_SignConfirmBody".Translate(
				ProcurementEconomy.DefaultPenaltyQuota.ToString("N0"),
				ProcurementEconomy.DefaultGoodwillDelta.ToString());
			Find.WindowStack.Add(new Dialog_MessageBox(
				body,
				"DMSNF_ColonialOffice_Procurement_SignConfirmOK".Translate(),
				proc.SignContract,
				"DMSNF_ColonialOffice_Contract_ConfirmSplitCancel".Translate(),
				null,
				"DMSNF_ColonialOffice_Procurement_SignConfirmTitle".Translate()));
		}

		private void OpenConfirmSplitDialog(GameComponent_DMSNFColonialOfficeProcurementSplit comp)
		{
			if (comp == null)
			{
				return;
			}

			string body = ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit
				? "DMSNF_ColonialOffice_Contract_ConfirmSplitBody".Translate(draftSilver.ToString(), draftQuota.ToString(), draftMilitary.ToString())
				: "DMSNF_ColonialOffice_Contract_ConfirmSplitBody_TwoWay".Translate(draftSilver.ToString(), draftQuota.ToString());
			Find.WindowStack.Add(new Dialog_MessageBox(
				body,
				"DMSNF_ColonialOffice_Contract_ConfirmSplitOK".Translate(),
				delegate
				{
					comp.SetSplitTriplet(draftSilver, draftQuota, draftMilitary);
					savedSilver = draftSilver;
					savedQuota = draftQuota;
					savedMilitary = draftMilitary;
				},
				"DMSNF_ColonialOffice_Contract_ConfirmSplitCancel".Translate(),
				null,
				"DMSNF_ColonialOffice_Contract_ConfirmSplitTitle".Translate()));
		}
	}
}
