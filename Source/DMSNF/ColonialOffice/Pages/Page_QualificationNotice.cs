using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 资质许可页：CPCB 五档评定（BS/MN/SE/WP/PM）。左栏评定记录 + 右栏详情；条件满足后申请写入存档（不消耗物资配额）。
	/// <see cref="GameComponent_DMSNFColonialOfficeCpcbQualifications"/>。左栏 `_LeftRowTitle`：`CPCB-XX` 为 <see cref="ColonialOfficeUIUtility.SpecWarmCopper"/>，后缀资质名为 <see cref="ColonialOfficeUIUtility.SpecTextTitle"/>；底栏使用收窄宽度常量并增加底部纵向余量。与物资配给/支援联动留待后续。
	/// </summary>
	internal sealed class Page_QualificationNotice : IColonialOfficePage
	{
		private const float MainAxisInset = 24f;
		private const float LeftColW = 240f;
		private const float ColGap = 16f;
		private const float ScrollViewInnerWidthTrim = 20f;
		private const float LeftHeaderH = 35f;
		private const float ListRowH = 65f;
		private const float StripWNormal = 4f;
		private const float StripWSelected = 5f;
		private const float BreathePeriod = 2.8f;
		private const float DetailAlphaDuration = 0.12f;
		private const float RowSelectDuration = 0.15f;
		private const float BtnHoverApproach = 0.12f;
		private const float PanelBracketInset = 6f;
		private const float PanelBracketArm = 12f;
		private const float BottomActionCornerPad = 10f;
		private const float BottomActionVerticalComfort = 36f;
		private const float BottomActionShiftRightTrimW = 168f;

		private Vector2 scrollLeft;
		private Vector2 scrollRight;

		private CpcbBranch selectedBranch = CpcbBranch.MN;

		private CpcbBranch prevSelectedForAnim = (CpcbBranch)(-1);
		private float selectionAnimStartRealtime;
		private float selectionAnimElapsed;

		private int lastSyncedObtainedMask = int.MinValue;

		private float breatheStartRealtime = -1f;
		private float breathePhase;

		private readonly List<Map> auditScopeMaps = new List<Map>();
		private readonly List<CpcbBranch> grantedBranchesScratch = new List<CpcbBranch>(5);
		private readonly List<CpcbBranch> pendingBranchesScratch = new List<CpcbBranch>(5);
		private readonly Dictionary<CpcbBranch, List<CpcbConditionRow>> conditionsCache = new Dictionary<CpcbBranch, List<CpcbConditionRow>>();
		private int conditionsCacheFingerprint = int.MinValue;

		private struct LeftRowTitleLayoutCache
		{
			internal GameFont RowFont;
			internal bool UseSplit;
			internal string CodeStr;
			internal string SuffixDraw;
			internal string DrawTitle;
		}

		private readonly LeftRowTitleLayoutCache[] leftRowTitleLayouts = new LeftRowTitleLayoutCache[5];
		private int leftRowTitleLayoutKey = int.MinValue;

		private static readonly CpcbBranch[] BranchOrder =
		{
			CpcbBranch.BS,
			CpcbBranch.MN,
			CpcbBranch.SE,
			CpcbBranch.WP,
			CpcbBranch.PM
		};

		public string Title => "DMSNF_ColonialOffice_Nav_QualificationLicense".Translate();

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp = GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet();
			// Use elapsed real seconds so pause and repeated GUI events cannot alter UI animation speed.
			float now = Time.realtimeSinceStartup;
			if (breatheStartRealtime < 0f)
			{
				breatheStartRealtime = now;
			}
			breathePhase = Mathf.Max(0f, now - breatheStartRealtime);
			TryShowIndustrialAuditBaseIntro(host);
			if (qualComp == null)
			{
				ColonialOfficeUIUtility.DrawColoredLabel(
					new Rect(inRect.x + MainAxisInset, inRect.y, inRect.width - 2f * MainAxisInset, 40f),
					"DMSNF_ColonialOffice_Qualification_NoGameState".Translate(),
					ColonialOfficeUIUtility.SpecAmber,
					GameFont.Small,
					TextAnchor.UpperLeft);
				return;
			}

			SyncSelectionWithMask(qualComp);
			if (prevSelectedForAnim != selectedBranch)
			{
				selectionAnimStartRealtime = now;
				prevSelectedForAnim = selectedBranch;
			}

			selectionAnimElapsed = Mathf.Max(0f, now - selectionAnimStartRealtime);
			ColonialOfficeColonyScopeUtility.CollectAuditScopeMaps(auditScopeMaps);
			// Refresh once per Draw so layout and rendering reuse the same current condition rows.
			EnsureConditionsCache(auditScopeMaps, qualComp);
			float listX = inRect.x + MainAxisInset;
			Rect leftCol = new Rect(listX, inRect.y, LeftColW, inRect.height);
			float detailX = leftCol.xMax + ColGap;
			Rect rightCol = new Rect(detailX, inRect.y, inRect.xMax - detailX - MainAxisInset, inRect.height);
			DrawLeftColumn(leftCol, qualComp, auditScopeMaps);
			DrawRightDetail(rightCol, qualComp, auditScopeMaps);
		}

		private static void TryShowIndustrialAuditBaseIntro(Dialog_DMSColonialOffice host)
		{
			if (host == null || host.PlayerHomeSettlementCount < 2)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			if (scope == null || scope.HasSeenIndustrialAuditBaseIntro)
			{
				return;
			}

			scope.MarkIndustrialAuditBaseIntroSeen();
			Find.WindowStack.Add(new Dialog_MessageBox(
				"DMSNF_ColonialOffice_AuditBase_Intro_Body".Translate(),
				"OK".Translate(),
				null,
				null,
				null,
				"DMSNF_ColonialOffice_AuditBase_Intro_Title".Translate()));
		}

		private void SyncSelectionWithMask(GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp)
		{
			if (qualComp.ObtainedMask == lastSyncedObtainedMask)
			{
				return;
			}

			lastSyncedObtainedMask = qualComp.ObtainedMask;
			if (AllBranchesGranted(qualComp))
			{
				selectedBranch = CpcbBranch.BS;
				return;
			}

			for (int i = 0; i < BranchOrder.Length; i++)
			{
				CpcbBranch b = BranchOrder[i];
				if (!qualComp.Has(b))
				{
					selectedBranch = b;
					return;
				}
			}
		}

		private static bool AllBranchesGranted(GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp)
		{
			for (int i = 0; i < BranchOrder.Length; i++)
			{
				if (!qualComp.Has(BranchOrder[i]))
				{
					return false;
				}
			}

			return true;
		}

		private void Partition(GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<CpcbBranch> granted, List<CpcbBranch> pending)
		{
			granted.Clear();
			pending.Clear();
			for (int i = 0; i < BranchOrder.Length; i++)
			{
				CpcbBranch b = BranchOrder[i];
				if (qualComp.Has(b))
				{
					granted.Add(b);
				}
				else
				{
					pending.Add(b);
				}
			}
		}

		private void DrawLeftColumn(Rect leftCol, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(leftCol.x, leftCol.y, leftCol.width, LeftHeaderH), ColonialOfficeUIUtility.SpecBarBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawLineHorizontal(leftCol.x, leftCol.y + LeftHeaderH - 1f, leftCol.width);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(leftCol.x + 8f, leftCol.y, leftCol.width - 16f, LeftHeaderH), "DMSNF_ColonialOffice_Qualification_RecordsHeader".Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.MiddleLeft);
			Rect scrollOuter = new Rect(leftCol.x, leftCol.y + LeftHeaderH, leftCol.width, leftCol.height - LeftHeaderH);
			Partition(qualComp, grantedBranchesScratch, pendingBranchesScratch);
			float sepBlockH = pendingBranchesScratch.Count > 0 && grantedBranchesScratch.Count > 0 ? 4f : 0f;
			float listContentH = grantedBranchesScratch.Count * ListRowH + sepBlockH + pendingBranchesScratch.Count * ListRowH + 8f;
			float viewH = scrollOuter.height;
			float leftRowTextW = scrollOuter.width - 20f - StripWSelected - 10f - 36f;
			EnsureLeftRowTitleLayouts(leftRowTextW);
			Widgets.BeginScrollView(scrollOuter, ref scrollLeft, new Rect(0f, 0f, scrollOuter.width - 20f, Mathf.Max(listContentH, viewH)));
			float y = 0f;
			for (int i = 0; i < grantedBranchesScratch.Count; i++)
			{
				DrawLeftRow(new Rect(0f, y, scrollOuter.width - 20f, ListRowH), grantedBranchesScratch[i], qualComp, scopeMaps);
				y += ListRowH;
			}

			if (pendingBranchesScratch.Count > 0 && grantedBranchesScratch.Count > 0)
			{
				y += sepBlockH;
			}

			for (int i = 0; i < pendingBranchesScratch.Count; i++)
			{
				DrawLeftRow(new Rect(0f, y, scrollOuter.width - 20f, ListRowH), pendingBranchesScratch[i], qualComp, scopeMaps);
				y += ListRowH;
			}

			Widgets.EndScrollView();
		}

		private void EnsureConditionsCache(List<Map> scopeMaps, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp)
		{
			unchecked
			{
				int fp = ColonialOfficeColonyScopeUtility.ComputeAuditScopeFingerprint();
				fp = fp * 31 + (qualComp?.ObtainedMask ?? 0);
				fp = fp * 31 + CpcbQualificationEvaluator.ComputeResearchAndScopeFingerprint(scopeMaps);
				if (fp == conditionsCacheFingerprint)
				{
					return;
				}

				conditionsCache.Clear();
				conditionsCacheFingerprint = fp;
			}
		}

		private List<CpcbConditionRow> GetCachedConditions(CpcbBranch branch, List<Map> scopeMaps)
		{
			if (!conditionsCache.TryGetValue(branch, out List<CpcbConditionRow>? rows))
			{
				rows = CpcbQualificationEvaluator.BuildConditions(branch, scopeMaps);
				conditionsCache[branch] = rows;
			}

			return rows;
		}

		private void EnsureLeftRowTitleLayouts(float textW)
		{
			unchecked
			{
				int key = textW.GetHashCode();
				key = key * 31 + (LanguageDatabase.activeLanguage?.FriendlyNameEnglish?.GetHashCode() ?? 0);
				if (key == leftRowTitleLayoutKey)
				{
					return;
				}

				for (int i = 0; i < BranchOrder.Length; i++)
				{
					CpcbBranch branch = BranchOrder[i];
					string fullTitle = LeftRowTitleKey(branch).Translate();
					GameFont rowFont = GameFont.Small;
					GameFont pf = Text.Font;
					Text.Font = rowFont;
					if (Text.CalcSize(fullTitle).x > textW)
					{
						rowFont = GameFont.Tiny;
						Text.Font = rowFont;
					}

					SplitLeftRowTitleForDraw(branch, fullTitle, out string codeStr, out string suffixRest);
					LeftRowTitleLayoutCache layout = default;
					layout.RowFont = rowFont;
					if (!codeStr.NullOrEmpty())
					{
						layout.UseSplit = true;
						layout.CodeStr = codeStr;
						float codeW = Text.CalcSize(codeStr).x;
						float suffixAvail = textW - codeW - 4f;
						string suffixDraw = suffixRest;
						if (suffixAvail > 8f && !suffixDraw.NullOrEmpty() && Text.CalcSize(suffixDraw).x > suffixAvail)
						{
							suffixDraw = TruncateToWidth(suffixDraw, suffixAvail, rowFont);
						}
						else if (suffixAvail <= 8f)
						{
							suffixDraw = "";
						}

						layout.SuffixDraw = suffixDraw;
					}
					else
					{
						layout.UseSplit = false;
						layout.DrawTitle = Text.CalcSize(fullTitle).x <= textW ? fullTitle : TruncateToWidth(fullTitle, textW, rowFont);
					}

					Text.Font = pf;
					leftRowTitleLayouts[(int)branch] = layout;
				}

				leftRowTitleLayoutKey = key;
			}
		}

		private void DrawLeftRow(Rect row, CpcbBranch branch, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			bool obtained = qualComp.Has(branch);
			List<CpcbConditionRow> conds = GetCachedConditions(branch, scopeMaps);
			bool allMet = CpcbQualificationEvaluator.AllMet(conds);
			bool applicable = !obtained && allMet;
			bool selected = selectedBranch == branch;
			float rowSelT = RowSelectEase();
			Color bg = selected ? ColonialOfficeUIUtility.SpecPanelBg : Color.clear;
			if (bg.a > 0.01f)
			{
				Color bgDraw = new Color(bg.r, bg.g, bg.b, Mathf.Lerp(0.65f, 1f, rowSelT));
				ColonialOfficeUIUtility.DrawBoxSolid(row, bgDraw);
			}

			if (selected)
			{
				float a = 0.7f * rowSelT;
				ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecMilitaryButton.r, ColonialOfficeUIUtility.SpecMilitaryButton.g, ColonialOfficeUIUtility.SpecMilitaryButton.b, a));
				Widgets.DrawBox(row, 1, null);
				ColonialOfficeUIUtility.SetGuiColor(Color.white);
			}

			float stripW = selected ? StripWSelected : StripWNormal;
			Color stripCol;
			float stripAlpha = 1f;
			if (obtained)
			{
				stripCol = ColonialOfficeUIUtility.SpecStatusGreen;
				stripAlpha = 1f;
			}
			else if (selected)
			{
				stripCol = ColonialOfficeUIUtility.SpecWarmCopper;
				stripAlpha = 1f;
			}
			else if (applicable)
			{
				stripCol = ColonialOfficeUIUtility.SpecAmber;
				float bt = Mathf.PingPong(breathePhase, BreathePeriod) / BreathePeriod;
				stripAlpha = Mathf.Lerp(0.7f, 1f, bt);
			}
			else
			{
				stripCol = ColonialOfficeUIUtility.SpecDivider;
				stripAlpha = 0.35f;
			}

			Color stripDraw = new Color(stripCol.r, stripCol.g, stripCol.b, stripCol.a * stripAlpha);
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(row.x, row.y + 6f, stripW, row.height - 12f), stripDraw);
			float textX = row.x + stripW + 10f;
			float textW = row.width - stripW - 36f;
			LeftRowTitleLayoutCache titleLayout = leftRowTitleLayouts[(int)branch];
			GameFont rowFont = titleLayout.RowFont;
			if (titleLayout.UseSplit)
			{
				GameFont pf = Text.Font;
				Text.Font = rowFont;
				float codeW = Text.CalcSize(titleLayout.CodeStr).x;
				Text.Font = pf;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(textX, row.y, codeW + 1f, row.height), titleLayout.CodeStr, ColonialOfficeUIUtility.SpecWarmCopper, rowFont, TextAnchor.MiddleLeft);
				if (!titleLayout.SuffixDraw.NullOrEmpty())
				{
					ColonialOfficeUIUtility.DrawColoredLabel(new Rect(textX + codeW + 4f, row.y, Mathf.Max(1f, textW - codeW - 4f), row.height), titleLayout.SuffixDraw, ColonialOfficeUIUtility.SpecTextTitle, rowFont, TextAnchor.MiddleLeft);
				}
			}
			else
			{
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(textX, row.y, textW, row.height), titleLayout.DrawTitle, ColonialOfficeUIUtility.SpecTextTitle, rowFont, TextAnchor.MiddleLeft);
			}
			if (obtained)
			{
				string tick = ColonialOfficeUIUtility.SafeSymbol("\u2713", "v");
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(row.xMax - 28f, row.y, 24f, row.height), tick, ColonialOfficeUIUtility.SpecStatusGreen, GameFont.Tiny, TextAnchor.MiddleRight);
			}

			if (Widgets.ButtonInvisible(row, false))
			{
				selectedBranch = branch;
			}
		}

		private static string BranchCode(CpcbBranch branch)
		{
			return "CPCB-" + branch;
		}

		private static void SplitLeftRowTitleForDraw(CpcbBranch branch, string translatedFull, out string codeStr, out string suffixRest)
		{
			string code = BranchCode(branch);
			if (!translatedFull.NullOrEmpty() && translatedFull.StartsWith(code))
			{
				codeStr = code;
				suffixRest = translatedFull.Substring(code.Length).TrimStart();
				return;
			}

			codeStr = "";
			suffixRest = translatedFull ?? "";
		}

		private static string LeftRowTitleKey(CpcbBranch branch)
		{
			return "DMSNF_ColonialOffice_Qualification_" + branch + "_LeftRowTitle";
		}

		private static void DrawQualCode(Rect r, string code)
		{
			ColonialOfficeUIUtility.DrawColoredLabel(r, code, ColonialOfficeUIUtility.SpecWarmCopper, GameFont.Tiny, TextAnchor.MiddleLeft);
		}

		private static string TruncateToWidth(string s, float maxW, GameFont font)
		{
			if (s.NullOrEmpty())
			{
				return s;
			}

			GameFont pf = Text.Font;
			Text.Font = font;
			if (Text.CalcSize(s).x <= maxW)
			{
				Text.Font = pf;
				return s;
			}

			string ell = "…";
			string t = s;
			while (t.Length > 0 && Text.CalcSize(t + ell).x > maxW)
			{
				t = t.Substring(0, t.Length - 1);
			}

			Text.Font = pf;
			return t + ell;
		}

		private float RowSelectEase()
		{
			float t = Mathf.Clamp01(selectionAnimElapsed / Mathf.Max(1e-5f, RowSelectDuration));
			return t * (2f - t);
		}

		private float DetailContentAlpha()
		{
			float t = Mathf.Clamp01(selectionAnimElapsed / Mathf.Max(1e-5f, DetailAlphaDuration));
			float e = t * (2f - t);
			return Mathf.Lerp(0.4f, 1f, e);
		}

		private void DrawRightDetail(Rect rightCol, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps)
		{
			float innerPad = 12f;
			float scrollInnerW = Mathf.Max(1f, rightCol.width - ScrollViewInnerWidthTrim);
			float contentW = scrollInnerW - innerPad * 2f;
			float measured = MeasureRightPanelHeight(selectedBranch, qualComp, scopeMaps, contentW);
			float viewH = rightCol.height;
			Widgets.BeginScrollView(rightCol, ref scrollRight, new Rect(0f, 0f, scrollInnerW, Mathf.Max(measured + innerPad * 2f, viewH)));
			try
			{
				GUI.BeginGroup(new Rect(innerPad, innerPad, contentW, measured));
				try
				{
					using var detailAlpha = ColonialOfficeUIUtility.PushContentAlpha(DetailContentAlpha());
					DrawRightPanelInner(new Rect(0f, 0f, contentW, measured), selectedBranch, qualComp, scopeMaps);
				}
				finally
				{
					GUI.EndGroup();
				}
			}
			finally
			{
				Widgets.EndScrollView();
			}
		}

		private float MeasureRightPanelHeight(CpcbBranch branch, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps, float w)
		{
			List<CpcbConditionRow> conds = GetCachedConditions(branch, scopeMaps);
			float lineSmall = LineHeight(GameFont.Small);
			float y = 0f;
			y += 18f + 8f;
			y += LineHeight(GameFont.Medium) + 6f + 2f + 8f;
			y += LineHeight(GameFont.Tiny) + 6f;
			string desc = ("DMSNF_ColonialOffice_Qualification_" + branch + "_Description").Translate();
			float descH = Mathf.Min(Text.CalcHeight(desc, w - 16f), lineSmall * 5f + 4f);
			y += descH + 16f;
			y += LineHeight(GameFont.Tiny) + 6f;
			for (int i = 0; i < conds.Count; i++)
			{
				y += MeasureConditionLineHeight(conds[i], w - 16f, lineSmall);
			}

			y += 10f + 12f + 2f;
			y += LineHeight(GameFont.Tiny) + 6f;
			string[] ben = BenefitKeys(branch);
			y += ben.Length * lineSmall + 16f;
			y += 1f + 12f;
			float actionW = BottomActionUsedWidth(w);
			y += MeasureBottomActionBlockHeight(branch, qualComp, scopeMaps, actionW);
			y += BottomActionVerticalComfort;
			y += 20f;
			return y;
		}

		private static float BottomActionMaxWidth(float panelInnerW)
		{
			float bracketClear = PanelBracketInset + PanelBracketArm;
			float maxW = panelInnerW - 8f - bracketClear - BottomActionCornerPad;
			return Mathf.Max(168f, Mathf.Min(380f, maxW));
		}

		private static float BottomActionUsedWidth(float panelInnerW)
		{
			float raw = BottomActionMaxWidth(panelInnerW);
			return Mathf.Max(168f, raw - BottomActionShiftRightTrimW);
		}

		private float MeasureBottomActionBlockHeight(CpcbBranch branch, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps, float actionW)
		{
			bool obtained = qualComp.Has(branch);
			GameFont pf = Text.Font;
			if (obtained)
			{
				string msg = "DMSNF_ColonialOffice_Qualification_GrantedNotice".Translate();
				Text.Font = GameFont.Small;
				float h = Text.CalcHeight(msg, actionW);
				Text.Font = pf;
				return Mathf.Max(h + 4f, 32f);
			}

			List<CpcbConditionRow> conds = GetCachedConditions(branch, scopeMaps);
			bool allMet = CpcbQualificationEvaluator.AllMet(conds);
			Text.Font = GameFont.Tiny;
			float h2 = 0f;
			if (!allMet)
			{
				string hint = "DMSNF_ColonialOffice_Qualification_ApplyHint_NotMet".Translate();
				h2 += Text.CalcHeight(hint, actionW) + 6f;
			}

			h2 += 36f;
			Text.Font = pf;
			return h2;
		}

		private static float LineHeight(GameFont font)
		{
			GameFont pf = Text.Font;
			Text.Font = font;
			float h = Text.LineHeight;
			Text.Font = pf;
			return h;
		}

		private void DrawRightPanelInner(Rect area, CpcbBranch branch, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			float w = area.width;
			ColonialOfficeUIUtility.DrawBoxSolid(area, ColonialOfficeUIUtility.SpecPanelBg);
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawBox(area, 1, null);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			ColonialOfficeUIUtility.DrawCornerLBrackets(area, ColonialOfficeUIUtility.SpecDivider, PanelBracketInset, PanelBracketArm);
			float x = 8f;
			float y = 10f;
			string code = BranchCode(branch);
			Rect tabR = new Rect(x, y, 140f, 18f);
			ColonialOfficeUIUtility.DrawBoxSolid(tabR, ColonialOfficeUIUtility.SpecBarBg);
			DrawQualCode(new Rect(tabR.x + 6f, tabR.y, tabR.width - 12f, tabR.height), code);
			y += tabR.height + 12f;
			string title = ("DMSNF_ColonialOffice_Qualification_" + branch + "_Name").Translate();
			float titleH = LineHeight(GameFont.Medium);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x, y, w * 0.72f, titleH + 4f), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			DrawStatusBadge(new Rect(x + w * 0.68f, y + 2f, w * 0.3f - 8f, titleH), branch, qualComp, scopeMaps);
			y += titleH + 6f;
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(x, y, 30f, 2f), ColonialOfficeUIUtility.SpecMilitaryButton);
			y += 10f;
			DrawDashedSeparatorFull(x, y, w);
			y += 12f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x, y, w - 16f, 18f), "DMSNF_ColonialOffice_Qualification_Section_Description".Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += LineHeight(GameFont.Tiny) + 6f;
			string desc = ("DMSNF_ColonialOffice_Qualification_" + branch + "_Description").Translate();
			float lineSmall = LineHeight(GameFont.Small);
			float descMaxH = lineSmall * 5f + 4f;
			float descH = Mathf.Min(Text.CalcHeight(desc, w - 16f), descMaxH);
			Rect descRect = new Rect(x, y, w - 16f, descH);
			Color gridCol = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.03f);
			ColonialOfficeUIUtility.DrawLightGrid(descRect, gridCol, 18f);
			ColonialOfficeUIUtility.DrawColoredLabel(descRect, desc, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			y += descH + 16f;
			DrawDashedSeparatorFull(x, y, w);
			y += 12f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x, y, w - 16f, 18f), "DMSNF_ColonialOffice_Qualification_Section_Requirements".Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += LineHeight(GameFont.Tiny) + 6f;
			List<CpcbConditionRow> conds = GetCachedConditions(branch, scopeMaps);
			for (int i = 0; i < conds.Count; i++)
			{
				float rowH = MeasureConditionLineHeight(conds[i], w - 16f, lineSmall);
				DrawConditionLine(new Rect(x, y, w - 16f, rowH), conds[i]);
				y += rowH;
			}

			y += 10f;
			DrawDashedSeparatorFull(x, y, w);
			y += 12f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x, y, w - 16f, 18f), "DMSNF_ColonialOffice_Qualification_Section_Benefits".Translate(), ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += LineHeight(GameFont.Tiny) + 6f;
			foreach (string benKey in BenefitKeys(branch))
			{
				string line = benKey.Translate();
				float bulletW = 14f;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x, y, bulletW, lineSmall), "\u203a", ColonialOfficeUIUtility.SpecWarmCopper, GameFont.Small, TextAnchor.UpperLeft);
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(x + bulletW, y, w - 16f - bulletW, lineSmall), line, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
				y += lineSmall + 2f;
			}

			y += 8f;
			ColonialOfficeUIUtility.SetGuiColor(ColonialOfficeUIUtility.SpecDivider);
			Widgets.DrawLineHorizontal(x, y, w - 16f);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
			y += 12f;
			float actionW = BottomActionUsedWidth(w);
			float bracketClear = PanelBracketInset + PanelBracketArm;
			float actionX = w - bracketClear - BottomActionCornerPad - actionW;
			if (actionX < x)
			{
				actionX = x;
				actionW = Mathf.Max(168f, w - bracketClear - BottomActionCornerPad - actionX);
			}

			float bottomBlockH = MeasureBottomActionBlockHeight(branch, qualComp, scopeMaps, actionW);
			DrawBottomAction(new Rect(actionX, y, actionW, bottomBlockH), branch, qualComp, scopeMaps, conds);
		}

		private void DrawDashedSeparatorFull(float x, float y, float w)
		{
			using var guiColor = ColonialOfficeUIUtility.PreserveGuiColor();
			float seg = 3f;
			float gap = 5f;
			float innerW = w * 0.8f;
			float x0 = x + w * 0.1f;
			ColonialOfficeUIUtility.SetGuiColor(new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.25f));
			ColonialOfficeUIUtility.DrawDashedLineHorizontal(x0, y, innerW, seg, gap);
			ColonialOfficeUIUtility.SetGuiColor(Color.white);
		}

		private void DrawStatusBadge(Rect r, CpcbBranch branch, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps)
		{
			bool obtained = qualComp.Has(branch);
			List<CpcbConditionRow> conds = GetCachedConditions(branch, scopeMaps);
			bool allMet = CpcbQualificationEvaluator.AllMet(conds);
			string text;
			Color col;
			if (obtained)
			{
				text = "DMSNF_ColonialOffice_Qualification_Status_Certified".Translate();
				col = ColonialOfficeUIUtility.SpecStatusGreen;
			}
			else if (allMet)
			{
				text = "DMSNF_ColonialOffice_Qualification_Status_PendingReview".Translate();
				float bt = Mathf.PingPong(breathePhase, BreathePeriod) / BreathePeriod;
				float a = Mathf.Lerp(0.7f, 1f, bt);
				col = new Color(ColonialOfficeUIUtility.SpecAmber.r, ColonialOfficeUIUtility.SpecAmber.g, ColonialOfficeUIUtility.SpecAmber.b, a);
			}
			else
			{
				text = "DMSNF_ColonialOffice_Qualification_Status_NotMet".Translate();
				col = ColonialOfficeUIUtility.SpecDisabledBg;
			}

			Text.Anchor = TextAnchor.MiddleRight;
			ColonialOfficeUIUtility.DrawColoredLabel(r, text, col, GameFont.Tiny, TextAnchor.MiddleRight);
			Text.Anchor = TextAnchor.UpperLeft;
		}

		private static float MeasureConditionLineHeight(CpcbConditionRow row, float width, float lineSmall)
		{
			const float prefixW = 40f;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float bodyH = Text.CalcHeight(row.BodyText, Mathf.Max(8f, width - prefixW));
			Text.Font = pf;
			return Mathf.Max(lineSmall, bodyH) + 2f;
		}

		private void DrawConditionLine(Rect r, CpcbConditionRow row)
		{
			string openB = ColonialOfficeUIUtility.SafeSymbol("[", "[");
			string closeB = ColonialOfficeUIUtility.SafeSymbol("]", "]");
			string tick = ColonialOfficeUIUtility.SafeSymbol("\u2713", "x");
			string inner = row.Met ? tick : "   ";
			GameFont pf = Text.Font;
			Text.Font = GameFont.Small;
			float ox = Text.CalcSize(openB).x;
			float ix = Text.CalcSize(inner).x;
			float cx = Text.CalcSize(closeB).x;
			float prefixW = ox + ix + cx + 4f;
			Color preCol = row.Met ? ColonialOfficeUIUtility.SpecStatusGreen : new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.5f);
			Color bodyCol = row.Met ? ColonialOfficeUIUtility.SpecTextTitle : ColonialOfficeUIUtility.SpecDisabledBg;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(r.x, r.y, ox, r.height), openB, preCol, GameFont.Small, TextAnchor.MiddleLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(r.x + ox, r.y, ix, r.height), inner, preCol, GameFont.Small, TextAnchor.MiddleLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(r.x + ox + ix, r.y, cx, r.height), closeB, preCol, GameFont.Small, TextAnchor.MiddleLeft);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(r.x + prefixW, r.y, r.width - prefixW, r.height), row.BodyText, bodyCol, GameFont.Small, TextAnchor.MiddleLeft);
			Text.Font = pf;
		}

		private void DrawBottomAction(Rect r, CpcbBranch branch, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp, List<Map> scopeMaps, List<CpcbConditionRow> conds)
		{
			bool obtained = qualComp.Has(branch);
			if (obtained)
			{
				ColonialOfficeUIUtility.DrawColoredLabel(r, "DMSNF_ColonialOffice_Qualification_GrantedNotice".Translate(), ColonialOfficeUIUtility.SpecStatusGreen, GameFont.Small, TextAnchor.UpperLeft);
				return;
			}

			bool allMet = CpcbQualificationEvaluator.AllMet(conds);
			float yy = r.y;
			GameFont pf = Text.Font;
			Text.Font = GameFont.Tiny;
			if (!allMet)
			{
				string hint = "DMSNF_ColonialOffice_Qualification_ApplyHint_NotMet".Translate();
				float hintH = Text.CalcHeight(hint, r.width);
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(r.x, yy, r.width, hintH), hint, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Tiny, TextAnchor.UpperLeft);
				yy += hintH + 6f;
			}

			Text.Font = pf;
			Rect btn = new Rect(r.x, yy, 168f, 36f);
			bool canApply = allMet;
			string btnLabel = allMet
				? "DMSNF_ColonialOffice_Qualification_ApplyButton".Translate()
				: "DMSNF_ColonialOffice_Qualification_ApplyButton_Blocked".Translate();

			float hoverT = ColonialOfficeUIUtility.GetEaseTowardTarget("cpcbApplyHover_" + branch, canApply && Mouse.IsOver(btn), BtnHoverApproach);
			if (canApply)
			{
				Color bg = Color.Lerp(ColonialOfficeUIUtility.SpecMilitaryButton, ColonialOfficeUIUtility.SpecStatusGreen, hoverT);
				ColonialOfficeUIUtility.DrawBoxSolid(btn, bg);
				Text.Anchor = TextAnchor.MiddleCenter;
				Text.Font = GameFont.Small;
				ColonialOfficeUIUtility.DrawColoredLabel(btn, btnLabel, ColonialOfficeUIUtility.SpecWarmWhite, GameFont.Small, TextAnchor.MiddleCenter);
				Text.Anchor = TextAnchor.UpperLeft;
				if (Widgets.ButtonInvisible(btn, false))
				{
					OpenApplyConfirm(branch, qualComp);
				}
			}
			else
			{
				ColonialOfficeUIUtility.DrawActionButton(btn, btnLabel, false, ColonialOfficeUIUtility.SpecTextTitle);
			}
		}

		private void OpenApplyConfirm(CpcbBranch branch, GameComponent_DMSNFColonialOfficeCpcbQualifications qualComp)
		{
			if (qualComp == null)
			{
				return;
			}

			string qualName = ("DMSNF_ColonialOffice_Qualification_" + branch + "_Name").Translate();
			string body = "DMSNF_ColonialOffice_Qualification_ConfirmApply_Body".Translate(qualName);
			void Confirm()
			{
				// The confirmation may outlive this Draw; recheck the current scope without the UI cache.
				List<Map> currentScopeMaps = new List<Map>();
				ColonialOfficeColonyScopeUtility.CollectAuditScopeMaps(currentScopeMaps);
				if (!CpcbQualificationEvaluator.AllMet(CpcbQualificationEvaluator.BuildConditions(branch, currentScopeMaps)))
				{
					Messages.Message("DMSNF_ColonialOffice_Qualification_ApplyHint_NotMet".Translate(), MessageTypeDefOf.RejectInput, false);
					return;
				}

				if (qualComp.TryGrantFirstTime(branch))
				{
					Messages.Message("DMSNF_ColonialOffice_Qualification_Msg_Applied".Translate(qualName), MessageTypeDefOf.PositiveEvent, false);
				}
			}

			Find.WindowStack.Add(new Dialog_MessageBox(
				body,
				"Confirm".Translate(),
				Confirm,
				"GoBack".Translate(),
				null,
				"DMSNF_ColonialOffice_Qualification_ConfirmApply_Title".Translate()));
		}

		private static string[] BenefitKeys(CpcbBranch branch)
		{
			switch (branch)
			{
				case CpcbBranch.BS:
					return new[]
					{
						"DMSNF_ColonialOffice_Qualification_BS_Benefit_01",
						"DMSNF_ColonialOffice_Qualification_BS_Benefit_02",
						"DMSNF_ColonialOffice_Qualification_BS_Benefit_03"
					};
				case CpcbBranch.MN:
					return new[]
					{
						"DMSNF_ColonialOffice_Qualification_MN_Benefit_01",
						"DMSNF_ColonialOffice_Qualification_MN_Benefit_02",
						"DMSNF_ColonialOffice_Qualification_MN_Benefit_03"
					};
				case CpcbBranch.SE:
					return new[]
					{
						"DMSNF_ColonialOffice_Qualification_SE_Benefit_01",
						"DMSNF_ColonialOffice_Qualification_SE_Benefit_02",
						"DMSNF_ColonialOffice_Qualification_SE_Benefit_03"
					};
				case CpcbBranch.WP:
					return new[]
					{
						"DMSNF_ColonialOffice_Qualification_WP_Benefit_01",
						"DMSNF_ColonialOffice_Qualification_WP_Benefit_02",
						"DMSNF_ColonialOffice_Qualification_WP_Benefit_03"
					};
				default:
					return new[]
					{
						"DMSNF_ColonialOffice_Qualification_PM_Benefit_01",
						"DMSNF_ColonialOffice_Qualification_PM_Benefit_02",
						"DMSNF_ColonialOffice_Qualification_PM_Benefit_03"
					};
			}
		}
	}
}
