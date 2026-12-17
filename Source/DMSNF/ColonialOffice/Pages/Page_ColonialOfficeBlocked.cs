using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal sealed class Page_ColonialOfficeBlocked : IColonialOfficePage
	{
		private const float SideInset = 48f;
		private const float TopAlign = 64f;
		private const float LeftShare = 55f / (55f + 40f);
		private const float ActionBtnW = 200f;
		private const float ActionBtnH = 40f;
		private const float LinkRowGap = 16f;
		private const float InfoCardGap = 12f;
		private const float InfoCardPad = 16f;
		private const float InfoCardStripW = 3f;

		private bool contactExpanded;
		private Vector2 leftScrollPos;

		public string Title => "DMSNF_ColonialOffice_Blocked_Title".Translate();

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			Widgets.DrawBoxSolid(inRect, ColonialOfficeUIUtility.SpecPanelBg);
			ColonialOfficeUIUtility.DrawCornerLBrackets(inRect, ColonialOfficeUIUtility.SpecDanger);

			float contentW = inRect.width - 2f * SideInset;
			float leftW = contentW * LeftShare;
			float rightW = contentW - leftW - (contentW * 0.05f);
			float rightX = inRect.x + SideInset + leftW + (contentW - leftW - rightW);
			float contentY = inRect.y + TopAlign;
			float contentH = inRect.height - TopAlign - 16f;

			Rect leftCol = new Rect(inRect.x + SideInset, contentY, leftW, contentH);
			Rect rightCol = new Rect(rightX, contentY, rightW, contentH);

			DrawLeftColumn(leftCol, host);
			DrawRightColumn(rightCol);
		}

		private void DrawLeftColumn(Rect col, Dialog_DMSColonialOffice host)
		{
			float contentH = EstimateLeftContentHeight(col.width);
			bool needsScroll = contentH > col.height;
			Rect viewRect = needsScroll ? new Rect(0f, 0f, col.width - 16f, contentH) : new Rect(0f, 0f, col.width, col.height);

			Widgets.BeginGroup(col);
			if (needsScroll)
			{
				Widgets.BeginScrollView(new Rect(0f, 0f, col.width, col.height), ref leftScrollPos, viewRect);
			}

			float y = 0f;
			float w = viewRect.width;

			GameFont pf = Text.Font;
			Text.Font = GameFont.Medium;
			float titleH = Text.CalcHeight(Title, w);
			Text.Font = pf;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, y, w, titleH), Title, ColonialOfficeUIUtility.SpecDanger, GameFont.Medium, TextAnchor.UpperLeft);
			y += titleH + 12f;

			Color divDanger = new Color(ColonialOfficeUIUtility.SpecDanger.r, ColonialOfficeUIUtility.SpecDanger.g, ColonialOfficeUIUtility.SpecDanger.b, 0.6f);
			GUI.color = divDanger;
			Widgets.DrawLineHorizontal(0f, y, w);
			GUI.color = Color.white;
			y += 16f;

			string reason = "DMSNF_ColonialOffice_Blocked_Reason".Translate();
			bool ww = Text.WordWrap;
			Text.WordWrap = true;
			Text.Font = GameFont.Small;
			float reasonH = Text.CalcHeight(reason, w);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, y, w, reasonH), reason, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.UpperLeft);
			Text.WordWrap = ww;
			Text.Font = pf;
			y += reasonH + 32f;

			Rect contactBtn = new Rect(0f, y, ActionBtnW, ActionBtnH);
			if (ColonialOfficeUIUtility.DrawTintedActionButton(
				contactBtn,
				"DMSNF_ColonialOffice_Blocked_ContactBtn".Translate(),
				!contactExpanded,
				ColonialOfficeUIUtility.SpecWarmCopper,
				ColonialOfficeUIUtility.SpecWarmCopperHover,
				ColonialOfficeUIUtility.SpecDisabledBg,
				ColonialOfficeUIUtility.SpecDisabledBg))
			{
				contactExpanded = true;
			}

			y += ActionBtnH + LinkRowGap;
			Rect vanillaLink = new Rect(contactBtn.x, y, contactBtn.width * 0.5f, Text.LineHeight);
			Rect devLink = new Rect(contactBtn.xMax - contactBtn.width * 0.5f, y, contactBtn.width * 0.5f, Text.LineHeight);
			if (ColonialOfficeUIUtility.DrawTextLink(vanillaLink, "DMSNF_ColonialOffice_Blocked_SwitchVanilla".Translate(), ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Tiny))
			{
				host?.OpenVanillaCommsNegotiationAndClose();
			}

			if (Prefs.DevMode && ColonialOfficeUIUtility.DrawTextLink(devLink, "DMSNF_ColonialOffice_Blocked_DevMode".Translate(), ColonialOfficeUIUtility.SpecWarmCopper, ColonialOfficeUIUtility.SpecWarmCopperHover, GameFont.Tiny))
			{
				host?.OpenDeveloperToolsDialog();
			}

			y += Text.LineHeight + 24f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, y, w, Text.LineHeight), "DMSNF_ColonialOffice_Blocked_Footer".Translate(), ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.UpperLeft);
			y += Text.LineHeight + 14f;

			if (contactExpanded)
			{
				float replyH = Mathf.Max(120f, col.height - y - 8f);
				DrawAutoReply(new Rect(0f, y, w, replyH));
			}

			if (needsScroll)
			{
				Widgets.EndScrollView();
			}

			Widgets.EndGroup();
		}

		private float EstimateLeftContentHeight(float w)
		{
			float h = 0f;
			Text.Font = GameFont.Medium;
			h += Text.CalcHeight(Title, w) + 12f + 16f;
			Text.Font = GameFont.Small;
			bool ww = Text.WordWrap;
			Text.WordWrap = true;
			h += Text.CalcHeight("DMSNF_ColonialOffice_Blocked_Reason".Translate(), w) + 32f;
			Text.WordWrap = ww;
			h += ActionBtnH + LinkRowGap + Text.LineHeight + 24f + Text.LineHeight + 14f;
			if (contactExpanded)
			{
				h += 120f;
			}

			return h;
		}

		private void DrawRightColumn(Rect col)
		{
			float y = 0f;
			string lockdownId = ResolveLockdownId();
			string effectiveTime = ResolveEffectiveTime();

			y += DrawInfoCard(new Rect(col.x, col.y + y, col.width, 0f), "DMSNF_ColonialOffice_Blocked_Info_LockdownID".Translate(), lockdownId) + InfoCardGap;
			y += DrawInfoCard(new Rect(col.x, col.y + y, col.width, 0f), "DMSNF_ColonialOffice_Blocked_Info_EffectiveTime".Translate(), effectiveTime) + InfoCardGap;
			DrawInfoCard(new Rect(col.x, col.y + y, col.width, 0f), "DMSNF_ColonialOffice_Blocked_Info_Recovery".Translate(), "DMSNF_ColonialOffice_Blocked_Recovery_Body".Translate());
		}

		private static string ResolveLockdownId()
		{
			int key = ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs)
				? ColonialOfficeQuadrumUtility.ComputeQuadrumKey(abs)
				: 0;
			return "CF-WEB-LOCKDOWN-" + key;
		}

		private static string ResolveEffectiveTime()
		{
			if (!ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs))
			{
				return "-";
			}

			float longitude = ColonialOfficeQuadrumUtility.ResolveAuditLongitude();
			return GenDate.DateFullStringAt(abs, new Vector2(longitude, 0f));
		}

		private static float DrawInfoCard(Rect place, string cardTitle, string body)
		{
			float innerW = place.width - InfoCardPad * 2f - InfoCardStripW;
			bool ww = Text.WordWrap;
			Text.WordWrap = true;
			Text.Font = GameFont.Small;
			float bodyH = Text.CalcHeight(body, innerW);
			Text.WordWrap = ww;
			float cardH = InfoCardPad * 2f + Text.LineHeight + 8f + bodyH;
			Rect card = new Rect(place.x, place.y, place.width, cardH);

			Widgets.DrawBoxSolid(card, ColonialOfficeUIUtility.SpecBarBg);
			Color stripCol = new Color(ColonialOfficeUIUtility.SpecDivider.r, ColonialOfficeUIUtility.SpecDivider.g, ColonialOfficeUIUtility.SpecDivider.b, 0.4f);
			Widgets.DrawBoxSolid(new Rect(card.x, card.y, InfoCardStripW, card.height), stripCol);

			Rect inner = new Rect(card.x + InfoCardStripW + InfoCardPad, card.y + InfoCardPad, innerW, cardH - InfoCardPad * 2f);
			float y = inner.y;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), cardTitle, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += Text.LineHeight + 8f;
			Text.WordWrap = true;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, bodyH), body, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Small, TextAnchor.UpperLeft);
			Text.WordWrap = ww;

			return cardH;
		}

		private static void DrawAutoReply(Rect rect)
		{
			Widgets.DrawBoxSolid(rect, ColonialOfficeUIUtility.SpecBarBg);
			Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 3f, rect.height), ColonialOfficeUIUtility.SpecMilitaryButton);
			Rect inner = rect.ContractedBy(12f);
			float y = inner.y;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), "DMSNF_ColonialOffice_Blocked_AutoReply_Title".Translate(), ColonialOfficeUIUtility.SpecTextTitle, GameFont.Tiny, TextAnchor.UpperLeft);
			y += Text.LineHeight + 8f;
			string body = "DMSNF_ColonialOffice_Blocked_AutoReply_Body".Translate();
			Text.WordWrap = true;
			float bodyH = Text.CalcHeight(body, inner.width);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, bodyH), body, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
			y += bodyH + 8f;
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, Text.LineHeight), "DMSNF_ColonialOffice_Blocked_AutoReply_Footer".Translate(), ColonialOfficeUIUtility.SpecDisabledBg, GameFont.Tiny, TextAnchor.UpperLeft);
		}
	}
}
