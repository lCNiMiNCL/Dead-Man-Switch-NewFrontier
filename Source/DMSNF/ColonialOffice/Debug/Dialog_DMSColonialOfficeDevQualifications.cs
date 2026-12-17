using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 开发者：派系全局 CPCB 档案认证/撤除（文案不绑定定居点；与正式 <see cref="GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGrantFirstTime"/> 同源）。
	/// </summary>
	internal sealed class Dialog_DMSColonialOfficeDevQualifications : Window
	{
		private Vector2 scrollPos;

		private const float Pad = 12f;

		private const float BtnH = 30f;

		private const float RowGap = 6f;

		private static readonly CpcbBranch[] BranchOrder =
		{
			CpcbBranch.BS,
			CpcbBranch.MN,
			CpcbBranch.SE,
			CpcbBranch.WP,
			CpcbBranch.PM
		};

		public Dialog_DMSColonialOfficeDevQualifications()
			: base(null)
		{
			doCloseX = true;
			forcePause = true;
			absorbInputAroundWindow = true;
			closeOnClickedOutside = true;
		}

		public override Vector2 InitialSize => new Vector2(500f, 560f);

		public override void DoWindowContents(Rect inRect)
		{
			if (!Prefs.DevMode)
			{
				Close();
				return;
			}

			GameFont saved = Text.Font;
			Rect inner = inRect.ContractedBy(Pad);
			Text.Font = GameFont.Medium;
			string title = "DMSNF_ColonialOffice_DevTools_Qual_Title".Translate();
			float titleH = Text.CalcHeight(title, inner.width);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, inner.y, inner.width, titleH), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			float y = inner.y + titleH + 8f;
			Text.Font = GameFont.Tiny;
			string banner = "DMSNF_ColonialOffice_DevTools_Qual_GlobalBanner".Translate();
			float bannerH = Text.CalcHeight(banner, inner.width);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, bannerH), banner, ColonialOfficeUIUtility.SpecAmber, GameFont.Tiny, TextAnchor.UpperLeft);
			y += bannerH + 10f;
			float scrollTop = y + 4f;
			Rect scrollOuter = new Rect(inner.x, scrollTop, inner.width, inner.yMax - scrollTop);
			float cw = Mathf.Max(60f, scrollOuter.width - 18f);
			GameComponent_DMSNFColonialOfficeCpcbQualifications qual = GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet();
			bool qualOk = qual != null;
			float contentH = qualOk ? 380f : 80f;
			float cy = 0f;
			Widgets.BeginScrollView(scrollOuter, ref scrollPos, new Rect(0f, 0f, scrollOuter.width - 16f, contentH));
			if (!qualOk)
			{
				Text.Font = GameFont.Small;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, cy, cw, 40f), "DMSNF_ColonialOffice_Qualification_NoGameState".Translate(), ColonialOfficeUIUtility.SpecAmber, GameFont.Small, TextAnchor.UpperLeft);
			}
			else
			{
				Text.Font = GameFont.Tiny;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, cy, cw, 18f), "DMSNF_ColonialOffice_DevTools_Qual_GrantSection".Translate(), ColonialOfficeUIUtility.SpecDivider, GameFont.Tiny, TextAnchor.MiddleLeft);
				cy += 22f;
				for (int i = 0; i < BranchOrder.Length; i++)
				{
					CpcbBranch branch = BranchOrder[i];
					bool has = qual!.Has(branch);
					Rect row = new Rect(0f, cy, cw, BtnH);
					string label = "DMSNF_ColonialOffice_DevTools_Qual_GrantRow".Translate(qual.BranchDisplayName(branch));
					if (ColonialOfficeUIUtility.DrawActionButton(row, label, !has))
					{
						if (qual.TryGrantFirstTime(branch))
						{
							Messages.Message("DMSNF_ColonialOffice_DevTools_Qual_GrantedMsg".Translate(qual.BranchDisplayName(branch)), MessageTypeDefOf.PositiveEvent, historical: false);
						}
					}

					if (has)
					{
						TooltipHandler.TipRegion(row, "DMSNF_ColonialOffice_DevTools_Qual_AlreadyHas".Translate());
					}

					cy += BtnH + RowGap;
				}

				cy += 10f;
				Text.Font = GameFont.Tiny;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, cy, cw, 18f), "DMSNF_ColonialOffice_DevTools_Qual_RevokeSection".Translate(), ColonialOfficeUIUtility.SpecDivider, GameFont.Tiny, TextAnchor.MiddleLeft);
				cy += 22f;
				for (int i = 0; i < BranchOrder.Length; i++)
				{
					CpcbBranch branch = BranchOrder[i];
					bool has = qual!.Has(branch);
					Rect row = new Rect(0f, cy, cw, BtnH);
					string label = "DMSNF_ColonialOffice_DevTools_Qual_RevokeRow".Translate(qual.BranchDisplayName(branch));
					if (ColonialOfficeUIUtility.DrawActionButton(row, label, has))
					{
						qual.Revoke(branch);
						Messages.Message("DMSNF_ColonialOffice_DevTools_Qual_RevokedMsg".Translate(qual.BranchDisplayName(branch)), MessageTypeDefOf.NeutralEvent, historical: false);
					}

					if (!has)
					{
						TooltipHandler.TipRegion(row, "DMSNF_ColonialOffice_DevTools_Qual_NotHeld".Translate());
					}

					cy += BtnH + RowGap;
				}
			}

			Widgets.EndScrollView();
			Text.Font = saved;
		}
	}
}
