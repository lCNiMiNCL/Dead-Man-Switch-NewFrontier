using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 一级页「产业概况」骨架（IA §2.3 Development）。
	/// 本期只落页面标题、空状态与「基地范围」入口：五类生产方面与全派系能力状态尚未实装，
	/// 所有上屏文案取自 Keyed，不自拟业务说明。
	/// </summary>
	internal sealed class Page_IndustryOverview : IColonialOfficePage
	{
		/// <summary>D-01：标题 26 @ x=48，分界线其后，内容自 130 起（面板相对坐标）。</summary>
		private const float TitleInset = 16f;
		private const float TitleTop = 74f;
		private const float TitleH = 34f;
		private const float RuleGap = 6f;
		private const float ContentGap = 24f;
		private const float LinkH = 24f;

		public string Title => "DMSNF_ColonialOffice_Nav_Industry".Translate();

		public void Draw(Rect inRect, Dialog_DMSColonialOffice host)
		{
			float left = inRect.x + TitleInset;
			float textW = Mathf.Min(448f, inRect.width - 2f * TitleInset);
			ColonialOfficeUIUtility.DrawColoredLabel(
				new Rect(left, inRect.y + TitleTop, inRect.width - 2f * TitleInset, TitleH),
				Title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			float y = inRect.y + TitleTop + TitleH + RuleGap;
			ColonialOfficeUIUtility.DrawBoxSolid(new Rect(inRect.x, y, inRect.width, 1f), ColonialOfficeUIUtility.SpecDivider);
			y += 1f + ContentGap;
			ColonialOfficeUIUtility.DrawColoredLabel(
				new Rect(left, y, textW, LinkH),
				"DMSNF_ColonialOffice_Industry_EmptyTitle".Translate(),
				ColonialOfficeUIUtility.SpecTextBody, GameFont.Small, TextAnchor.UpperLeft);
			y += LinkH + 4f;
			ColonialOfficeUIUtility.DrawColoredLabel(
				new Rect(left, y, textW, LinkH),
				"DMSNF_ColonialOffice_Industry_EmptyBody".Translate(),
				ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.UpperLeft);

			// IA §3：基地范围说明 / 管理入口的主责页是产业概况（主页不再承载）。
			float linkY = inRect.yMax - 40f;
			Rect scopeLink = new Rect(left, linkY, 120f, LinkH);
			if (ColonialOfficeUIUtility.DrawTextLink(
				scopeLink,
				"DMSNF_ColonialOffice_Industry_ScopeLink".Translate(),
				ColonialOfficeUIUtility.SpecWarmCopper,
				ColonialOfficeUIUtility.SpecWarmCopperHover,
				GameFont.Small))
			{
				host.OpenColonyScopeManagementDialog();
			}

			if (host.PlayerHomeSettlementCount >= 2)
			{
				Rect switchLink = new Rect(scopeLink.xMax + 24f, linkY, 160f, LinkH);
				if (ColonialOfficeUIUtility.DrawTextLink(
					switchLink,
					"DMSNF_ColonialOffice_AuditBase_SwitchPrimary".Translate(),
					ColonialOfficeUIUtility.SpecWarmCopper,
					ColonialOfficeUIUtility.SpecWarmCopperHover,
					GameFont.Small))
				{
					host.OpenColonySwitcherFloatMenu();
				}
			}
		}
	}
}
