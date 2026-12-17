using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 委托板：展示 <see cref="CommissionBoard"/> 中的任务配方；发布时写入 <see cref="QuestManager"/>，不接受任务。
	/// </summary>
	internal sealed class Page_TaskUndertaking : IColonialOfficePage
	{
		private const float MainAxisInset = 24f;

		private const float ListColW = 220f;

		private const float DividerW = 1f;

		private const float TopBarH = 28f;

		private const float RowH = 70f;

		private const float ListInnerPad = 4f;

		private const float DetailPad = 16f;

		private const float DetailInnerPad = 12f;

		private const float BtnMargin = 12f;

		private const float PublishBtnW = 168f;

		private const float PublishBtnH = 36f;

		private const float SummaryMaxLines = 6f;

		private const float PublishAnimSeconds = 0.2f;

		private Vector2 listScroll;

		private int? selectedUid;

		// Dynamic task IDs belong to this page, never the shared UI animation cache.
		private readonly Dictionary<int, float> selectionAnimStates = new Dictionary<int, float>();
		private readonly List<int> expiredSelectionAnimUids = new List<int>();

		private CommissionEntry pendingPublishEntry = null!;

		private float pendingPublishStartRealtime = -1f;

		private int pendingPublishIndex = -1;

		private string cachedRefreshCountdownLabel = null!;
		private string cachedRefreshRestText = null!;
		private float cachedRefreshNumW;
		private float cachedRefreshRestW;

		private int? cachedDetailUid;
		private float cachedDetailIw;
		private float cachedDetailTitleH;
		private float cachedDetailDiscH;
		private readonly ColonialOfficeTextTruncationCache rowTextCache = new ColonialOfficeTextTruncationCache();

		public string Title => "DMSNF_ColonialOffice_Nav_TaskUndertaking".Translate();

		internal Page_TaskUndertaking()
		{
		}

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			CommissionBoard board = CommissionBoard.TryGet();
			if (board != null)
			{
				board.MaybeUpdateCountdownCache();
			}

			TickPublishPending(board!);
			FixSelectionAfterChange(board!);
			PruneSelectionAnimations(board!);

			float listX = inRect.x + MainAxisInset;
			Rect listCol = new Rect(listX, inRect.y, ListColW, inRect.height);
			float detailX = listCol.xMax + DividerW;
			Rect detailCol = new Rect(detailX, inRect.y, inRect.xMax - detailX - MainAxisInset, inRect.height);

			DrawVerticalDivider(new Rect(listCol.xMax, inRect.y, DividerW, inRect.height), ColonialOfficeUIUtility.SpecDivider, 0.25f);

			DrawLeftColumn(listCol, board!, host);
			DrawDetailPanel(detailCol, board!);
		}

		private void TickPublishPending(CommissionBoard board)
		{
			if (pendingPublishEntry == null)
			{
				return;
			}

			if (Time.realtimeSinceStartup - pendingPublishStartRealtime < PublishAnimSeconds)
			{
				return;
			}

			// 先消费本次点击，发布失败只能由用户主动再次尝试。
			CommissionEntry entry = pendingPublishEntry;
			pendingPublishEntry = null!;
			pendingPublishStartRealtime = -1f;
			pendingPublishIndex = -1;
			try
			{
				if (board == null)
				{
					throw new InvalidOperationException("Commission board became unavailable before publication.");
				}

				if (board.HasEntry(entry))
				{
					board.TryPublishCommission(entry);
				}
			}
			catch (Exception ex)
			{
				bool registered = board != null && !board.HasEntry(entry);
				Log.Error($"[DMSNF] Commission {entry.UniqueId} ({entry.ScriptDefName}) publish failed; registered={registered}: {ex}");
				string key = registered ? "DMSNF_ColonialOffice_Tasks_PublishRegisteredWithError" : "DMSNF_ColonialOffice_Tasks_PublishFailed";
				Messages.Message(key.Translate(), MessageTypeDefOf.RejectInput, historical: false);
			}
			finally
			{
				FixSelectionAfterChange(board!);
			}
		}

		private void FixSelectionAfterChange(CommissionBoard board)
		{
			if (board == null || board.Entries.Count == 0)
			{
				selectedUid = null;
				return;
			}

			if (selectedUid.HasValue)
			{
				foreach (CommissionEntry e in board.Entries)
				{
					if (e.UniqueId == selectedUid.Value)
					{
						return;
					}
				}
			}

			selectedUid = board.Entries[0].UniqueId;
		}

		private void PruneSelectionAnimations(CommissionBoard board)
		{
			if (board == null || board.Entries.Count == 0)
			{
				selectionAnimStates.Clear();
				return;
			}

			foreach (int uid in selectionAnimStates.Keys)
			{
				bool found = false;
				foreach (CommissionEntry entry in board.Entries)
				{
					if (entry.UniqueId == uid)
					{
						found = true;
						break;
					}
				}

				if (!found)
				{
					expiredSelectionAnimUids.Add(uid);
				}
			}

			foreach (int uid in expiredSelectionAnimUids)
			{
				selectionAnimStates.Remove(uid);
			}
			expiredSelectionAnimUids.Clear();
		}

		private static void DrawVerticalDivider(Rect r, Color rgb, float alpha)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			Color c = new Color(rgb.r, rgb.g, rgb.b, alpha);
			ColonialOfficeUIUtility.SetGuiColor(c);
			ColonialOfficeUIUtility.DrawBoxSolid(r, c);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
		}

		private void DrawLeftColumn(Rect listCol, CommissionBoard board, Dialog_DMSColonialOffice host)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			Rect topBar = new Rect(listCol.x, listCol.y, listCol.width, TopBarH);
			DrawTopRefreshBar(topBar, board);

			Rect scrollOuter = new Rect(listCol.x, topBar.yMax + 2f, listCol.width, listCol.yMax - topBar.yMax - 2f);
			if (board == null || board.Entries.Count == 0)
			{
				DrawListEmptyState(scrollOuter, board == null);
				return;
			}

			IReadOnlyList<CommissionEntry> list = board.Entries;
			float pubT = GetPublishAnimProgress();
			float easeOutShift = 1f - (1f - pubT) * (1f - pubT);
			float shiftUp = pendingPublishIndex >= 0 && pendingPublishEntry != null ? RowH * easeOutShift : 0f;
			float contentH = list.Count * RowH;
			Widgets.BeginScrollView(scrollOuter, ref listScroll, new Rect(0f, 0f, scrollOuter.width - 20f, Mathf.Max(scrollOuter.height, contentH)));
			for (int i = 0; i < list.Count; i++)
			{
				float yBase = i * RowH;
				if (pendingPublishIndex >= 0 && i > pendingPublishIndex)
				{
					yBase -= shiftUp;
				}

				Rect row = new Rect(ListInnerPad, yBase, scrollOuter.width - 20f - ListInnerPad * 2f, RowH);
				DrawCommissionRow(row, list[i], i);
				if (i < list.Count - 1)
				{
					ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.3f));
					float dashY = row.yMax;
					ColonialOfficeUIUtility.DrawDashedLineHorizontal(row.x, dashY, row.width, 4f, 4f);
					ColonialOfficeUIUtility.SetGuiColor(Color.white);
				}
			}

			Widgets.EndScrollView();
		}

		private void DrawTopRefreshBar(Rect topBar, CommissionBoard board)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			ColonialOfficeUIUtility.DrawBoxSolid(topBar, ColonialOfficeUIUtility.SpecBarBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(topBar.x, topBar.yMax - 1f, topBar.width, 1f), ColonialOfficeUIUtility.SpecDivider);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);

			int remainingTicks = 0;
			if (board != null && Find.TickManager != null && Find.TickManager.gameStartAbsTick != 0)
			{
				remainingTicks = Mathf.Max(0, board.NextRefreshAbsTick - Find.TickManager.TicksAbs);
			}

			bool urgentDay = remainingTicks > 0 && remainingTicks <= GenDate.TicksPerDay;
			float pulse = board != null ? board.RefreshHeaderPulse01() : 0f;
			Color numCol = urgentDay
				? Color.Lerp(ColonialOfficeUIUtility.SpecDanger, ColonialOfficeUIUtility.SpecTextMutedBlue, Mathf.PingPong(Time.realtimeSinceStartup, 1.5f) / 1.5f)
				: ColonialOfficeUIUtility.SpecAmber;
			if (pulse > 0.01f && !urgentDay)
			{
				numCol = Color.Lerp(numCol, ColonialOfficeUIUtility.SpecAmber, pulse * 0.35f);
			}

			Rect leftR = new Rect(topBar.x + 6f, topBar.y, topBar.width * 0.42f, topBar.height);
			Rect rightR = new Rect(topBar.x + topBar.width * 0.4f, topBar.y, topBar.width * 0.6f - 6f, topBar.height);
			ColonialOfficeUIUtility.DrawColoredLabel(leftR, "DMSNF_ColonialOffice_Tasks_BoardHeader".Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);

			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			string countdown = board != null ? board.CachedCountdownLabel : string.Empty;
			if (urgentDay)
			{
				Text.Anchor = TextAnchor.MiddleRight;
				ColonialOfficeUIUtility.SetGuiColor(Color.Lerp(ColonialOfficeUIUtility.SpecDanger, ColonialOfficeUIUtility.SpecTextMutedBlue, Mathf.PingPong(Time.realtimeSinceStartup, 1.5f) / 1.5f));
				Widgets.Label(rightR, "DMSNF_ColonialOffice_Tasks_NextRefresh".Translate(countdown).ToString());
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
				Text.Anchor = TextAnchor.UpperLeft;
			}
			else
			{
				DrawNextRefreshSplit(rightR, countdown, numCol);
			}

			Text.Font = pf;
		}

		private void DrawNextRefreshSplit(Rect rightR, string countdown, Color numberColor)
		{
			if (countdown != cachedRefreshCountdownLabel)
			{
				string full = "DMSNF_ColonialOffice_Tasks_NextRefresh".Translate(countdown).ToString();
				Text.Anchor = TextAnchor.MiddleRight;
				Text.Font = GameFont.Tiny;
				string numPart = countdown;
				Vector2 numSz = Text.CalcSize(numPart);
				string rest = full;
				if (full.EndsWith(numPart) && full.Length > numPart.Length)
				{
					rest = full.Substring(0, full.Length - numPart.Length);
				}
				else
				{
					rest = full.Replace(numPart, string.Empty);
				}

				Vector2 restSz = Text.CalcSize(rest);
				cachedRefreshCountdownLabel = countdown;
				cachedRefreshRestText = rest;
				cachedRefreshNumW = numSz.x;
				cachedRefreshRestW = restSz.x;
				Text.Anchor = TextAnchor.UpperLeft;
			}

			float xEnd = rightR.xMax;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(xEnd - cachedRefreshNumW, rightR.y, cachedRefreshNumW, rightR.height), countdown, numberColor, GameFont.Tiny, TextAnchor.MiddleRight);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(xEnd - cachedRefreshNumW - cachedRefreshRestW, rightR.y, cachedRefreshRestW, rightR.height), cachedRefreshRestText, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleRight);
		}

		private void DrawListEmptyState(Rect scrollOuter, bool noBoard)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			float fade = ColonialOfficeUIUtility.GetEaseTowardTarget("commEmptyFade", true, 0.3f);
			Color c1 = new Color(ColonialOfficeUIUtility.SpecTextMutedBlue.r, ColonialOfficeUIUtility.SpecTextMutedBlue.g, ColonialOfficeUIUtility.SpecTextMutedBlue.b, fade);
			Color c2 = new Color(ColonialOfficeUIUtility.SpecDisabledBg.r, ColonialOfficeUIUtility.SpecDisabledBg.g, ColonialOfficeUIUtility.SpecDisabledBg.b, fade);
			float midX = scrollOuter.x + scrollOuter.width * 0.5f;
			float midY = scrollOuter.y + scrollOuter.height * 0.5f;
			ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.45f * fade));
			float pinY = midY - 48f;
			Widgets.DrawLineHorizontal(midX - 18f, pinY, 36f);
			Widgets.DrawLineVertical(midX - 14f, pinY, 22f);
			Widgets.DrawLineHorizontal(midX - 10f, pinY + 18f, 28f);
			Widgets.DrawLineVertical(midX + 14f, pinY + 6f, 20f);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);

			string line1 = noBoard ? "DMSNF_ColonialOffice_Tasks_NoBoard".Translate() : "DMSNF_ColonialOffice_Tasks_EmptyTitle".Translate();
			string line2 = "DMSNF_ColonialOffice_Tasks_EmptyDesc".Translate();
			Text.Font = GameFont.Small;
			float h1 = Text.CalcHeight(line1.ToString(), scrollOuter.width - 8f);
			Text.Font = GameFont.Tiny;
			float h2 = Text.CalcHeight(line2.ToString(), scrollOuter.width - 8f);
			float y0 = midY - (h1 + h2 + 12f) * 0.5f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(scrollOuter.x + 4f, y0, scrollOuter.width - 8f, h1), line1.ToString(), c1, GameFont.Small, TextAnchor.UpperLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(scrollOuter.x + 4f, y0 + h1 + 10f, scrollOuter.width - 8f, h2), line2.ToString(), c2, GameFont.Tiny, TextAnchor.UpperLeft);
		}

		private float GetPublishAnimProgress()
		{
			if (pendingPublishEntry == null || pendingPublishStartRealtime < 0f)
			{
				return 0f;
			}

			return Mathf.Clamp01((Time.realtimeSinceStartup - pendingPublishStartRealtime) / PublishAnimSeconds);
		}

		private void DrawCommissionRow(Rect row, CommissionEntry e, int _indexInList)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			bool sel = selectedUid == e.UniqueId;
			selectionAnimStates.TryGetValue(e.UniqueId, out float previousSelT);
			float selT = ColonialOfficeUIUtility.GetEaseTowardTarget(previousSelT, sel, 0.15f);
			selectionAnimStates[e.UniqueId] = selT;
			bool isPublishing = pendingPublishEntry == e;
			float pubT = isPublishing ? GetPublishAnimProgress() : 0f;
			float easeIn = pubT * pubT;
			float offY = Mathf.Lerp(0f, -10f, easeIn);
			float alphaRow = Mathf.Lerp(1f, 0f, easeIn);
			Color mil = ColonialOfficeUIUtility.SpecMilitaryButton;
			float stripW = Mathf.Lerp(4f, 5f, selT);
			float stripA = Mathf.Lerp(0.45f, 1f, selT);
			Rect drawR = row;
			drawR.y += offY;
			using var rowAlpha = ColonialOfficeUIUtility.PushContentAlpha(alphaRow);

			if (!sel)
			{
				Color stripCol = new Color(mil.r, mil.g, mil.b, stripA);
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(drawR.x, drawR.y + 10f, stripW, RowH - 20f), stripCol);
			}
			else
			{
				ColonialOfficeUIUtility.DrawBoxSolid(drawR, ColonialOfficeUIUtility.SpecPanelBg);
				Color stripCol = new Color(mil.r, mil.g, mil.b, stripA);
				ColonialOfficeUIUtility.DrawBoxSolid(new Rect(drawR.x, drawR.y + 10f, stripW, RowH - 20f), stripCol);
				Color b = new Color(mil.r, mil.g, mil.b, 0.7f);
				ColonialOfficeUIUtility.SetGuiColor(b);
				Widgets.DrawBox(drawR, 1, null);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
			}

			float tx = drawR.x + stripW + 6f;
			string defName = e.ScriptDefName;
			string title = CommissionEntry.KeyedRowTitle(defName);
			string typeLine = CommissionEntry.KeyedRowType(defName);
			string diff = CommissionEntry.KeyedRowDifficulty(defName, e.ThreatPoints);
			float titleW = drawR.xMax - tx - 18f;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float ty = drawR.y + 8f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(tx, ty, titleW, Text.LineHeight), TruncateWithEllipsis(title, titleW), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.MiddleLeft);
			Text.Font = GameFont.Tiny;
			ty += Text.LineHeight + 2f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(tx, ty, titleW, Text.LineHeight), TruncateWithEllipsis(typeLine, titleW), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);
			ty += Text.LineHeight + 2f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(tx, ty, titleW, Text.LineHeight), TruncateWithEllipsis(diff, titleW), ColonialOfficeUIUtility.SpecWarmCopper, GameFont.Tiny, TextAnchor.MiddleLeft);
			Text.Font = pf;

			Color chev = new Color(ColonialOfficeUIUtility.SpecTextMutedBlue.r, ColonialOfficeUIUtility.SpecTextMutedBlue.g, ColonialOfficeUIUtility.SpecTextMutedBlue.b, 0.5f);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(drawR.xMax - 14f, drawR.y, 12f, drawR.height), ">", chev, GameFont.Small, TextAnchor.MiddleRight);

			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			if (Widgets.ButtonInvisible(drawR, false))
			{
				selectedUid = e.UniqueId;
			}
		}

		private void DrawDetailPanel(Rect detailCol, CommissionBoard board)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			ColonialOfficeUIUtility.DrawBoxSolid(detailCol, ColonialOfficeUIUtility.ColWindowBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(detailCol, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			ColonialOfficeUIUtility.DrawCornerLBrackets(detailCol, ColonialOfficeUIUtility.SpecDivider);

			Rect inner = detailCol.ContractedBy(DetailPad);
			ColonialOfficeUIUtility.DrawBoxSolid(inner, ColonialOfficeUIUtility.SpecPanelBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(inner, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);

			Rect body = inner.ContractedBy(DetailInnerPad);
			CommissionEntry sel = ResolveSelectedEntry(board);
			if (sel == null)
			{
				DrawDetailEmpty(body);
				return;
			}

			float y = body.y;
			float iw = body.width - 20f;

			Rect draftTag = new Rect(body.x + 8f, y, iw, 22f);
			ColonialOfficeUIUtility.DrawBoxSolid(draftTag, ColonialOfficeUIUtility.SpecBarBg);
			string draft = "DMSNF_ColonialOffice_Tasks_DraftLabel".Translate(sel.DraftOrderHex6()).ToString();
			ColonialOfficeUIUtility.DrawColoredLabel(draftTag.ContractedBy(4f), draft, ColonialOfficeUIUtility.SpecWarmCopper, GameFont.Tiny, TextAnchor.MiddleLeft);
			y = draftTag.yMax + 8f;

			Text.Font = GameFont.Medium;
			string title = CommissionEntry.KeyedRowTitle(sel.ScriptDefName);
			EnsureDetailHeightsCached(sel, iw);
			float titleH = cachedDetailTitleH;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(body.x + 8f, y, iw, titleH), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			y += titleH + 6f;

			Color deco = ColonialOfficeUIUtility.SpecMilitaryButton;
			ColonialOfficeUIUtility.SetGuiColor(deco);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(body.x + 8f, y, 30f, 2f), deco);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			y += 12f;

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(body.x + 8f, y, iw, Text.LineHeight), "DMSNF_ColonialOffice_Tasks_SummaryHeader".Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += Text.LineHeight + 6f;

			float lineH = Text.LineHeight;
			float summaryBlockH = lineH * SummaryMaxLines + 8f;
			Rect sumRect = new Rect(body.x + 8f, y, iw, summaryBlockH);
			Color gridCol = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.03f);
			ColonialOfficeUIUtility.DrawLightGrid(sumRect, gridCol, 14f);
			string summary = CommissionEntry.KeyedSummaryBody(sel.ScriptDefName, sel.ThreatPoints);
			Text.Font = GameFont.Small;
			GUI.BeginGroup(sumRect);
			Widgets.Label(new Rect(4f, 4f, sumRect.width - 8f, sumRect.height - 8f), summary);
			GUI.EndGroup();
			Text.Font = GameFont.Small;
			y += summaryBlockH + 10f;

			ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.35f));
			ColonialOfficeUIUtility.DrawDashedLineHorizontal(body.x + 8f, y, iw, 4f, 4f);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			y += 12f;

			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(body.x + 8f, y, iw, lineH), "DMSNF_ColonialOffice_Tasks_EstReward".Translate(), ColonialOfficeUIUtility.SpecWarmCopper, GameFont.Small, TextAnchor.UpperLeft);
			y += lineH + 4f;

			string est = CommissionEntry.KeyedEstReward(sel.ScriptDefName, sel.ThreatPoints);
			Vector2 estSz = Text.CalcSize(est);
			Rect estBox = new Rect(body.x + 8f, y, Mathf.Min(iw, estSz.x + 16f), estSz.y + 10f);
			ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecAmber.r, ColonialOfficeUIUtility.SpecAmber.g, ColonialOfficeUIUtility.SpecAmber.b, 0.3f));
			DrawDashedRectOutline(estBox, 4f, 4f);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			Text.Font = GameFont.Small;
			ColonialOfficeUIUtility.DrawColoredLabel(estBox.ContractedBy(6f), est, ColonialOfficeUIUtility.SpecAmber, GameFont.Small, TextAnchor.MiddleLeft);
			y = estBox.yMax + 12f;

			string publishLabel = "DMSNF_ColonialOffice_Tasks_PublishBtn".Translate().ToString();
			GameFont pfFooter = Text.Font;
			Text.Font = GameFont.Small;
			Vector2 publishSz = Text.CalcSize(publishLabel);
			float publishW = Mathf.Clamp(Mathf.Max(PublishBtnW, publishSz.x + 24f), PublishBtnW, body.width - BtnMargin * 2f);
			Rect publishRect = new Rect(body.xMax - publishW - BtnMargin, body.yMax - PublishBtnH - 8f, publishW, PublishBtnH);
			float discMaxY = publishRect.y - 8f;
			string discText = "DMSNF_ColonialOffice_Tasks_Disclaimer".Translate().ToString();
			Text.Font = GameFont.Tiny;
			float discH = Mathf.Max(0f, discMaxY - y);
			float discNeedH = cachedDetailDiscH;
			if (discH >= 12f)
			{
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(body.x + 8f, y, iw, Mathf.Min(discNeedH, discH)), discText, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			}

			Text.Font = pfFooter;
			if (ColonialOfficeUIUtility.DrawCommissionPublishButton(publishRect, publishLabel, "commissionPublishMain"))
			{
				OnPublishClicked(board, sel);
			}

			Text.Font = GameFont.Small;
			Text.Anchor = TextAnchor.UpperLeft;
		}

		private void EnsureDetailHeightsCached(CommissionEntry sel, float iw)
		{
			if (cachedDetailUid == sel.UniqueId && Mathf.Approximately(cachedDetailIw, iw))
			{
				return;
			}

			GameFont pf = Text.Font;
			Text.Font = GameFont.Medium;
			string title = CommissionEntry.KeyedRowTitle(sel.ScriptDefName);
			cachedDetailTitleH = Text.CalcHeight(title, iw);
			Text.Font = GameFont.Tiny;
			string discText = "DMSNF_ColonialOffice_Tasks_Disclaimer".Translate().ToString();
			cachedDetailDiscH = Text.CalcHeight(discText, iw);
			Text.Font = pf;
			cachedDetailUid = sel.UniqueId;
			cachedDetailIw = iw;
		}

		private static void DrawDashedRectOutline(Rect r, float seg, float gap)
		{
			Color saved = GUI.color;
			ColonialOfficeUIUtility.DrawDashedLineHorizontal(r.xMin, r.yMin, r.width, seg, gap);
			ColonialOfficeUIUtility.DrawDashedLineHorizontal(r.xMin, r.yMax - 1f, r.width, seg, gap);
			ColonialOfficeUIUtility.DrawDashedLineVertical(r.xMin, r.yMin, r.height, seg, gap);
			ColonialOfficeUIUtility.DrawDashedLineVertical(r.xMax - 1f, r.yMin, r.height, seg, gap);
			GUI.color = saved;
		}

		private void OnPublishClicked(CommissionBoard board, CommissionEntry sel)
		{
			if (board == null || sel == null)
			{
				Messages.Message("DMSNF_ColonialOffice_Tasks_PublishNoSelection".Translate(), MessageTypeDefOf.RejectInput, historical: false);
				return;
			}

			if (pendingPublishEntry != null)
			{
				return;
			}

			if (!board.HasEntry(sel))
			{
				Messages.Message("DMSNF_ColonialOffice_Tasks_PublishNoSelection".Translate(), MessageTypeDefOf.RejectInput, historical: false);
				return;
			}

			pendingPublishEntry = sel;
			pendingPublishStartRealtime = Time.realtimeSinceStartup;
			pendingPublishIndex = board.IndexOfEntry(sel);
		}

		private CommissionEntry ResolveSelectedEntry(CommissionBoard board)
		{
			if (board == null || !selectedUid.HasValue)
			{
				return null!;
			}

			foreach (CommissionEntry e in board.Entries)
			{
				if (e.UniqueId == selectedUid.Value)
				{
					return e;
				}
			}

			return null!;
		}

		private static void DrawDetailEmpty(Rect body)
		{
			string l1 = "DMSNF_ColonialOffice_Tasks_DetailSelectPrompt".Translate();
			string l2 = "DMSNF_ColonialOffice_Tasks_DetailSelectHint".Translate();
			Text.Font = GameFont.Small;
			float h1 = Text.CalcHeight(l1.ToString(), body.width - 16f);
			Text.Font = GameFont.Tiny;
			float h2 = Text.CalcHeight(l2.ToString(), body.width - 16f);
			float total = h1 + 10f + h2;
			float y0 = body.y + Mathf.Max(0f, (body.height - total) * 0.5f);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(body.x + 8f, y0, body.width - 16f, h1), l1.ToString(), ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Small, TextAnchor.UpperLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(body.x + 8f, y0 + h1 + 10f, body.width - 16f, h2), l2.ToString(), ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.UpperLeft);
		}

		private string TruncateWithEllipsis(string s, float maxWidth)
		{
			return rowTextCache.Get(s, maxWidth).Label;
		}
	}
}
