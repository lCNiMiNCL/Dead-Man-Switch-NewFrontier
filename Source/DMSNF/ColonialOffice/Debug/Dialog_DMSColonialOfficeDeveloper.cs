using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 主页「开发者」入口：好感仅 <see cref="DMSArmyFactionUtil.IsDMSArmyFaction"/>；配额；向「任务承接」委托板追加配方（<see cref="ColonialOfficeDevQuestSpawn.OpenDevQuestListInQuestsTab"/>）与委托板强制刷新（<see cref="CommissionBoard.DevForceRefreshBoard"/>）。
	/// </summary>
	internal sealed class Dialog_DMSColonialOfficeDeveloper : Window
	{
		private const float DevQuotaStep = 2000f;

		private Vector2 scrollPos;

		private readonly Dialog_DMSColonialOffice host;

		public Dialog_DMSColonialOfficeDeveloper(Dialog_DMSColonialOffice host)
			: base(null)
		{
			this.host = host;
			doCloseX = true;
			forcePause = true;
			absorbInputAroundWindow = true;
			closeOnClickedOutside = true;
		}

		public override Vector2 InitialSize => new Vector2(500f, 560f);

		public override void DoWindowContents(Rect inRect)
		{
			GameFont savedFont = Text.Font;
			Rect inner = inRect.ContractedBy(12f);
			Text.Font = GameFont.Medium;
			string title = "DMSNF_ColonialOffice_DevTools_Title".Translate();
			float titleW = inner.width - 8f;
			float titleH = Mathf.Max(Text.CalcHeight(title, titleW), ColonialOfficeUIUtility.GetLineHeight(GameFont.Medium));
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, inner.y, titleW, titleH), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			float headerBottom = inner.y + titleH + 10f;
			float scrollTop = headerBottom + 4f;
			Rect scrollOuter = new Rect(inner.x, scrollTop, inner.width, inner.yMax - scrollTop);
			float cw = Mathf.Max(60f, scrollOuter.width - 18f);

			float y = 0f;
			const float btnH = 32f;
			const float gap = 8f;
			const float secGap = 14f;

			void SectionHeader(string key)
			{
				Text.Font = GameFont.Tiny;
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(0f, y, cw, 18f), key.Translate(), ColonialOfficeUIUtility.SpecDivider, GameFont.Tiny, TextAnchor.MiddleLeft);
				y += 20f + gap * 0.5f;
			}

			bool hasDms = DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dmsFaction);
			bool canGw = hasDms && !dmsFaction.IsPlayer && dmsFaction.HasGoodwill && Faction.OfPlayer.CanChangeGoodwillFor(dmsFaction, 10) && Faction.OfPlayer.CanChangeGoodwillFor(dmsFaction, -10);

			const float scrollContentH = 720f;
			Text.Font = GameFont.Small;
			Widgets.BeginScrollView(scrollOuter, ref scrollPos, new Rect(0f, 0f, scrollOuter.width - 16f, Mathf.Max(scrollContentH, scrollOuter.height)));

			SectionHeader("DMSNF_ColonialOffice_DevTools_SectionGoodwill");
			Rect gwPlus = new Rect(0f, y, cw, btnH);
			if (ColonialOfficeUIUtility.DrawActionButton(gwPlus, "DMSNF_ColonialOffice_DevTools_GoodwillPlusDms".Translate(), canGw))
			{
				dmsFaction.TryAffectGoodwillWith(Faction.OfPlayer, 10, canSendMessage: true, canSendHostilityLetter: true, HistoryEventDefOf.DebugGoodwill);
			}

			y += btnH + gap;
			Rect gwMinus = new Rect(0f, y, cw, btnH);
			if (ColonialOfficeUIUtility.DrawActionButton(gwMinus, "DMSNF_ColonialOffice_DevTools_GoodwillMinusDms".Translate(), canGw))
			{
				dmsFaction.TryAffectGoodwillWith(Faction.OfPlayer, -10, canSendMessage: true, canSendHostilityLetter: true, HistoryEventDefOf.DebugGoodwill);
			}

			if (!canGw)
			{
				Rect gwTip = new Rect(0f, gwPlus.y, cw, gwMinus.yMax - gwPlus.y);
				TooltipHandler.TipRegion(gwTip, hasDms ? "DMSNF_ColonialOffice_DevTools_GoodwillDisabledTip".Translate() : "DMSNF_ColonialOffice_DevTools_NoDmsArmyFaction".Translate());
			}

			y += btnH + gap + secGap;
			SectionHeader("DMSNF_ColonialOffice_DevTools_SectionQuota");
			GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			bool quotaOk = materiel != null;
			Rect qTop = new Rect(0f, y, cw, btnH);
			if (ColonialOfficeUIUtility.DrawActionButton(qTop, "DMSNF_ColonialOffice_DevTools_QuotaPlus2000".Translate(), quotaOk))
			{
				materiel!.DevAdjustQuotaBalance((int)DevQuotaStep);
				Messages.Message("DMSNF_ColonialOffice_DevTools_QuotaAfterMsg".Translate(materiel.QuotaBalance), MessageTypeDefOf.NeutralEvent, historical: false);
			}

			y += btnH + gap;
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_QuotaMinus2000".Translate(), quotaOk))
			{
				materiel!.DevAdjustQuotaBalance(-(int)DevQuotaStep);
				Messages.Message("DMSNF_ColonialOffice_DevTools_QuotaAfterMsg".Translate(materiel.QuotaBalance), MessageTypeDefOf.NeutralEvent, historical: false);
			}

			y += btnH + gap;
			Rect qClear = new Rect(0f, y, cw, btnH);
			if (ColonialOfficeUIUtility.DrawActionButton(qClear, "DMSNF_ColonialOffice_DevTools_QuotaClear".Translate(), quotaOk))
			{
				materiel!.DevClearQuotaBalance();
				Messages.Message("DMSNF_ColonialOffice_DevTools_QuotaAfterMsg".Translate(materiel.QuotaBalance), MessageTypeDefOf.NeutralEvent, historical: false);
			}

			y += btnH + gap;
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_QuotaSeasonalPayout".Translate(), quotaOk))
			{
				materiel!.DevForceSeasonalCpcbQuotaPayout();
				Messages.Message("DMSNF_ColonialOffice_DevTools_QuotaAfterMsg".Translate(materiel.QuotaBalance), MessageTypeDefOf.NeutralEvent, historical: false);
			}

			y += btnH + gap;
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_MaterielRestock".Translate(), quotaOk))
			{
				materiel!.DevForceMaterielAllowanceRestock();
			}

			if (!quotaOk)
			{
				TooltipHandler.TipRegion(new Rect(0f, qTop.y, cw, y + btnH - qTop.y), "DMSNF_ColonialOffice_DevTools_QuotaNoComponent".Translate());
			}

			y += btnH + gap + secGap;
			SectionHeader("DMSNF_ColonialOffice_DevTools_SectionQuest");
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_SpawnFleetPublishedQuest".Translate(), true))
			{
				ColonialOfficeDevQuestSpawn.OpenDevQuestListInQuestsTab();
			}

			y += btnH + gap;
			CommissionBoard commissionBoard = CommissionBoard.TryGet();
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_RefreshCommissionBoard".Translate(), commissionBoard != null))
			{
				commissionBoard!.DevForceRefreshBoard();
				Messages.Message("DMSNF_ColonialOffice_DevTools_CommissionBoardRefreshed".Translate(), MessageTypeDefOf.PositiveEvent, historical: false);
			}

			if (commissionBoard == null)
			{
				TooltipHandler.TipRegion(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_Tasks_NoBoard".Translate());
			}

			y += btnH + gap + secGap;
			SectionHeader("DMSNF_ColonialOffice_DevTools_SectionProcurement");
			GameComponent_DMSNFColonialOfficeProcurement procurement = GameComponent_DMSNFColonialOfficeProcurement.TryGet();
			bool procOk = procurement != null;
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_ProcDraft".Translate(), procOk))
			{
				procurement!.DevForceDraft();
			}

			y += btnH + gap;
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_ProcDefault".Translate(), procOk))
			{
				procurement!.DevForceDefault();
			}

			y += btnH + gap;
			Rect settleBtn = new Rect(0f, y, cw, btnH);
			string settleTip = null!;
			bool canSettle = procOk && procurement!.CanDevSimulateSettlement(out settleTip);
			if (ColonialOfficeUIUtility.DrawActionButton(settleBtn, "DMSNF_ColonialOffice_DevTools_ProcSettle".Translate(), canSettle))
			{
				procurement!.DevSimulateSettlement();
			}

			if (!canSettle)
			{
				string tip = procOk ? settleTip! : "DMSNF_ColonialOffice_Procurement_NoComponent";
				if (!tip.NullOrEmpty())
				{
					TooltipHandler.TipRegion(settleBtn, tip.Translate());
				}
			}

			y += btnH + gap + secGap;
			SectionHeader("DMSNF_ColonialOffice_DevTools_SectionQual");
			bool qualDevOk = host != null && GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet() != null;
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_OpenQualDebug".Translate(), qualDevOk))
			{
				Find.WindowStack.Add(new Dialog_DMSColonialOfficeDevQualifications());
			}

			if (!qualDevOk)
			{
				TooltipHandler.TipRegion(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_Qualification_NoGameState".Translate());
			}

			y += btnH + gap;
			if (ColonialOfficeUIUtility.DrawActionButton(new Rect(0f, y, cw, btnH), "DMSNF_ColonialOffice_DevTools_ManageAuditBase".Translate(), host != null))
			{
				host!.OpenColonyScopeManagementDialog();
			}

			y += btnH + gap + 8f;

			Widgets.EndScrollView();
			Text.Font = savedFont;
		}
	}
}
