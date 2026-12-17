using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	public sealed class GameComponent_DMSNFColonialOfficeProcurement : GameComponent
	{
		private int quadrumKey;
		private bool isSigned;
		private List<ProcurementItem> requiredItems = new List<ProcurementItem>();
		private int contractSilverValue;
		private bool hasDeployedCargoPodThisQuadrum;
		private bool defaulted;
		private string? defaultReason;
		private bool isCompleted;
		private int lastSignDay = -1;
		private int lastCheckedAuditDay = int.MinValue;

		private Thing activeCargoPod = null!;

		private int activeCargoPodId = -1;
		private bool podLoadingInProgress;
		private bool awaitingSettlement;
		private Map pendingMap = null!;
		private ProcurementPayoutState payout = null!;

		public GameComponent_DMSNFColonialOfficeProcurement(Game game)
		{
		}

		internal int QuadrumKey => quadrumKey;
		internal bool IsSigned => isSigned;
		internal bool Defaulted => defaulted;
		internal string? DefaultReason => defaultReason;
		internal bool IsCompleted => isCompleted;
		internal bool HasDeployedCargoPodThisQuadrum => hasDeployedCargoPodThisQuadrum;
		internal bool PodLoadingInProgress => podLoadingInProgress;
		internal bool AwaitingSettlement => awaitingSettlement;
		internal int ContractSilverValue => contractSilverValue;
		internal IReadOnlyList<ProcurementItem> RequiredItems => requiredItems;
		internal Thing ActiveCargoPod => activeCargoPod;
		internal ProcurementPayoutState Payout => payout;
		internal bool HasStartedPayout => payout != null;
		private bool HasPendingPayout => payout != null && !isCompleted;

		internal static GameComponent_DMSNFColonialOfficeProcurement TryGet()
		{
			return Current.Game?.GetComponent<GameComponent_DMSNFColonialOfficeProcurement>()!;
		}

		public override void StartedNewGame()
		{
			base.StartedNewGame();
			EnsureQuadrumInitialized();
		}

		public override void LoadedGame()
		{
			base.LoadedGame();
			RestoreCargoPodState();
			EnsureQuadrumInitialized();
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref quadrumKey, "dmsnfProcQuadrumKey", 0);
			Scribe_Values.Look(ref isSigned, "dmsnfProcSigned", false);
			Scribe_Collections.Look(ref requiredItems, "dmsnfProcItems", LookMode.Deep);
			Scribe_Values.Look(ref contractSilverValue, "dmsnfProcAgValue", 0);
			Scribe_Values.Look(ref hasDeployedCargoPodThisQuadrum, "dmsnfCharteredPodDeployed", false);
			Scribe_Values.Look(ref defaulted, "dmsnfProcDefaulted", false);
			Scribe_Values.Look(ref defaultReason, "dmsnfProcDefaultReason");
			Scribe_Values.Look(ref isCompleted, "dmsnfProcCompleted", false);
			Scribe_Values.Look(ref lastSignDay, "dmsnfProcLastSignDay", -1);
			// The old cursor counted absolute days; a missing local cursor starts at the current audit day.
			Scribe_Values.Look(ref lastCheckedAuditDay, "dmsnfProcLastCheckedAuditDay", int.MinValue);
			Scribe_Values.Look(ref activeCargoPodId, "dmsnfCharteredCargoPodId", -1);
			Scribe_Values.Look(ref podLoadingInProgress, "dmsnfCharteredPodLoading", false);
			Scribe_Values.Look(ref awaitingSettlement, "dmsnfCharteredAwaitingSettlement", false);
			Scribe_References.Look(ref activeCargoPod, "dmsnfCharteredCargoPod");
			Scribe_References.Look(ref pendingMap, "dmsnfProcPendingMap");
			Scribe_Deep.Look(ref payout, "dmsnfProcPayout");
			if (requiredItems == null)
			{
				requiredItems = new List<ProcurementItem>();
			}
		}

		public override void GameComponentTick()
		{
			base.GameComponentTick();
			if (!ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs))
			{
				return;
			}

			TickCargoPodAndSettlement();
			if (!ColonialOfficeQuadrumUtility.TryGetAuditLongitude(out float longitude))
			{
				return;
			}

			EnsureQuadrumInitialized();
			long offset = GenDate.LocalTicksOffsetFromLongitude(longitude);
			int auditDay = (int)Math.Floor((abs + offset) / (double)GenDate.TicksPerDay);
			int startDay = lastCheckedAuditDay == int.MinValue ? auditDay : lastCheckedAuditDay + 1;
			for (int day = startDay; day <= auditDay; day++)
			{
				int absForDay = (int)((long)day * GenDate.TicksPerDay - offset);
				// Also reconcile older saves first opened after a missed quarter boundary.
				OnQuadrumFirstDay(absForDay);
				int dayOfQuadrum = GenDate.DayOfQuadrum(absForDay, longitude);
				if (dayOfQuadrum == 0)
				{
					// 先完成季度切换与违约结算，再发放新季度配额，避免违约扣款抵消刚发放的配额。
					GameComponent_DMSNFColonialOfficeMateriel.TryGet()?.TryPaySeasonalCpcbQuotaAt(absForDay);
				}

				if (isSigned && !isCompleted && !defaulted && !HasPendingPayout && !awaitingSettlement && ColonialOfficeRelationUtility.IsDMSArmyHostile())
				{
					DefaultContract("DMSNF_ColonialOffice_Procurement_DefaultReason_Hostile");
				}

				// 季末最后一天仍允许交付与离图结算；跨季违约统一由 OnQuadrumFirstDay 处理。
			}

			lastCheckedAuditDay = auditDay;
			if (payout != null && isCompleted)
			{
				// Run after catch-up days so a deferred payout cannot move the draft back to an older quarter.
				OnQuadrumFirstDay(abs);
			}
		}

		internal bool HasAnyCpcb()
		{
			return (GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet()?.ObtainedBranchCount ?? 0) > 0;
		}

		internal bool IsDefaultedInCurrentQuadrum()
		{
			if (!defaulted)
			{
				return false;
			}

			if (!ColonialOfficeQuadrumUtility.TryGetCurrentQuadrumKey(out int currentKey))
			{
				return true;
			}

			return ProcurementSuspensionRules.IsDefaultActiveForQuadrum(defaulted, quadrumKey, currentKey);
		}

		internal bool CanSignContract()
		{
			return !ColonialOfficeRelationUtility.IsPortalAccessBlocked()
				&& !defaulted
				&& !isSigned
				&& HasAnyCpcb()
				&& requiredItems != null
				&& requiredItems.Count > 0;
		}

		internal void SignContract()
		{
			if (!CanSignContract())
			{
				return;
			}

			isSigned = true;
			isCompleted = false;
			contractSilverValue = Mathf.RoundToInt(ProcurementEconomy.SumQuotaValue(requiredItems));
			if (ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs))
			{
				lastSignDay = abs / GenDate.TicksPerDay;
			}

			Messages.Message("DMSNF_ColonialOffice_Procurement_Msg_Signed".Translate(contractSilverValue.ToString("N0")), MessageTypeDefOf.PositiveEvent);
		}

		internal bool CanDeployCargoPod(Map map, out string tip)
		{
			if (!CanDeployCargoPodForCurrentContract(out tip))
			{
				return false;
			}

			tip = GetInsufficientStockTipOnMap(map)!;
			return tip.NullOrEmpty();
		}

		// UI-only: stock display uses the page snapshot; deployment still rechecks the actual map.
		internal bool CanDeployCargoPodForUi(Map map, out string tip)
		{
			if (!CanDeployCargoPodForCurrentContract(out tip))
			{
				return false;
			}

			tip = GetInsufficientStockTipOnMap(map)!;
			return tip.NullOrEmpty();
		}

		private bool CanDeployCargoPodForCurrentContract(out string tip)
		{
			tip = null!;
			if (!isSigned || isCompleted || defaulted || hasDeployedCargoPodThisQuadrum || requiredItems == null || requiredItems.Count == 0)
			{
				if (hasDeployedCargoPodThisQuadrum)
				{
					tip = "DMSNF_ColonialOffice_CharteredProcurement_Pod_AlreadyDeployed".Translate();
				}

				return false;
			}

			if (ColonialOfficeRelationUtility.IsPortalAccessBlocked())
			{
				tip = "DMSNF_ColonialOffice_Support_FactionHostile".Translate();
				return false;
			}

			return true;
		}

		internal void BeginCharteredProcurementPodPlacement(Map map)
		{
			if (!CanDeployCargoPod(map, out string tip))
			{
				if (!tip.NullOrEmpty())
				{
					Messages.Message(tip, MessageTypeDefOf.RejectInput);
				}

				return;
			}

			if (Find.CurrentMap != map)
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_WrongMap".Translate(),
					MessageTypeDefOf.RejectInput);
				return;
			}

			Find.DesignatorManager.Select(new Designator_CharteredProcurementPodDrop(this, map));
			Messages.Message(
				"DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_SelectCell".Translate(),
				MessageTypeDefOf.CautionInput);
		}

		internal bool CanPlaceCharteredProcurementPodAt(Map map, IntVec3 cell, out string reason)
		{
			reason = null!;
			if (map == null || Find.CurrentMap != map)
			{
				reason = "DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_WrongMap".Translate();
				return false;
			}

			if (!CanDeployCargoPodForCurrentContract(out reason))
			{
				return false;
			}

			ThingDef podDef = DefDatabase<ThingDef>.GetNamedSilentFail(CharteredProcurementPodDelivery.PodDefName);
			if (podDef == null)
			{
				reason = "DMSNF_ColonialOffice_CharteredProcurement_Pod_DefMissing".Translate(
					CharteredProcurementPodDelivery.PodDefName);
				return false;
			}

			if (!DropCellFinder.SkyfallerCanLandAt(cell, map, podDef.Size, Faction.OfPlayer))
			{
				reason = "DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_InvalidCell".Translate();
				return false;
			}

			return true;
		}

		internal bool TryDeployCharteredProcurementPodAt(Map map, IntVec3 cell)
		{
			if (!CanPlaceCharteredProcurementPodAt(map, cell, out string reason))
			{
				if (!reason.NullOrEmpty())
				{
					Messages.Message(reason, MessageTypeDefOf.RejectInput);
				}

				return false;
			}

			if (!CanDeployCargoPod(map, out string stockTip))
			{
				if (!stockTip.NullOrEmpty())
				{
					Messages.Message(stockTip, MessageTypeDefOf.RejectInput);
				}

				return false;
			}

			if (!CharteredProcurementPodDelivery.TryDeploy(this, map, cell, out Thing pod))
			{
				return false;
			}

			activeCargoPod = pod;
			activeCargoPodId = pod.thingIDNumber;
			hasDeployedCargoPodThisQuadrum = true;
			podLoadingInProgress = false;
			awaitingSettlement = false;
			pendingMap = map;
			return true;
		}

		internal bool IsActiveCharteredCargoPod(Thing pod)
		{
			return pod != null && !pod.Destroyed && activeCargoPod != null
				&& ReferenceEquals(activeCargoPod, pod)
				&& activeCargoPodId == pod.thingIDNumber;
		}

		internal bool CanDeliverCharteredCargoPod(Thing pod)
		{
			return IsActiveCharteredCargoPod(pod)
				&& isSigned
				&& !isCompleted
				&& !defaulted
				&& !awaitingSettlement;
		}

		internal void OnCharteredCargoPodDelivered(Thing pod, Map map)
		{
			if (!CanDeliverCharteredCargoPod(pod))
			{
				return;
			}

			pendingMap = map ?? pendingMap;
			podLoadingInProgress = false;
			awaitingSettlement = true;
			activeCargoPod = null!;
			activeCargoPodId = -1;
		}

		internal void OnCharteredCargoPodLost(Thing pod)
		{
			if (!IsActiveCharteredCargoPod(pod))
			{
				return;
			}

			DefaultContract("DMSNF_ColonialOffice_CharteredProcurement_DefaultReason_PodLost");
		}

		internal void MarkCompleted()
		{
			isCompleted = true;
			podLoadingInProgress = false;
		}

		internal ProcurementPayoutState BeginPayout(int quota, int silver, int military, Map map)
		{
			pendingMap = map;
			return payout = new ProcurementPayoutState(quota, silver, military);
		}

		internal void DevForceDraft()
		{
			if (!Prefs.DevMode || HasPendingPayout)
			{
				return;
			}

			if (!ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs)
				|| !ColonialOfficeQuadrumUtility.TryComputeQuadrumKey(abs, out int key))
			{
				return;
			}

			quadrumKey = key;
			ResetForNewDraft(abs);
		}

		internal void DevForceDefault()
		{
			if (!Prefs.DevMode)
			{
				return;
			}

			DefaultContract("DMSNF_ColonialOffice_Procurement_DefaultReason_Time");
		}

		internal bool CanDevSimulateSettlement(out string disabledTipKey)
		{
			disabledTipKey = null!;
			if (!isSigned)
			{
				disabledTipKey = "DMSNF_ColonialOffice_DevTools_ProcSettleTip_NeedSign";
				return false;
			}

			if (isCompleted)
			{
				disabledTipKey = "DMSNF_ColonialOffice_DevTools_ProcSettleTip_Completed";
				return false;
			}

			if (defaulted)
			{
				disabledTipKey = "DMSNF_ColonialOffice_DevTools_ProcSettleTip_Defaulted";
				return false;
			}

			return true;
		}

		internal void DevSimulateSettlement()
		{
			if (!Prefs.DevMode || !CanDevSimulateSettlement(out _))
			{
				return;
			}

			Map map = pendingMap ?? Find.AnyPlayerHomeMap;
			ProcurementSettlement.PayBaseContract(this, map);
		}

		private void EnsureQuadrumInitialized()
		{
			if (quadrumKey != 0)
			{
				return;
			}

			if (ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs)
				&& ColonialOfficeQuadrumUtility.TryComputeQuadrumKey(abs, out int key))
			{
				quadrumKey = key;
				if (requiredItems == null || requiredItems.Count == 0)
				{
					ResetForNewDraft(abs);
				}
			}
		}

		private void OnQuadrumFirstDay(int absTick)
		{
			// Goods have left the colony; unpaid proceeds must survive the quarter boundary.
			if (HasPendingPayout || awaitingSettlement)
			{
				return;
			}

			if (!ColonialOfficeQuadrumUtility.TryComputeQuadrumKey(absTick, out int key) || key == quadrumKey)
			{
				return;
			}

			if (isSigned && !isCompleted)
			{
				DefaultContract("DMSNF_ColonialOffice_Procurement_DefaultReason_Time");
			}

			quadrumKey = key;
			ResetForNewDraft(absTick);
		}

		private void ResetForNewDraft(int absTick)
		{
			SendActiveCargoPodAway();
			ClearRuntimeCargoPodState();
			payout = null!;
			isSigned = false;
			isCompleted = false;
			defaulted = false;
			defaultReason = null;
			hasDeployedCargoPodThisQuadrum = false;
			lastSignDay = -1;
			requiredItems = ProcurementContractGenerator.GenerateDraft(quadrumKey, out contractSilverValue);
		}

		private void DefaultContract(string reasonKey)
		{
			if (defaulted || HasPendingPayout || awaitingSettlement)
			{
				return;
			}

			defaulted = true;
			defaultReason = reasonKey;
			podLoadingInProgress = false;
			SendActiveCargoPodAway();
			ClearRuntimeCargoPodState();

			GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			materiel?.ApplyProcurementDefaultPenalty(ProcurementEconomy.DefaultPenaltyQuota);

			if (DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dms))
			{
				dms.TryAffectGoodwillWith(Faction.OfPlayer, ProcurementEconomy.DefaultGoodwillDelta, canSendMessage: true, canSendHostilityLetter: true);
			}

			Messages.Message(reasonKey.Translate(ProcurementEconomy.DefaultPenaltyQuota), MessageTypeDefOf.NegativeEvent);
			RefreshDraftAfterDefault();
		}

		private void RefreshDraftAfterDefault()
		{
			isSigned = false;
			isCompleted = false;
			hasDeployedCargoPodThisQuadrum = false;
			lastSignDay = -1;
			requiredItems = ProcurementContractGenerator.GenerateDraft(quadrumKey, out contractSilverValue);
		}

		internal string? GetInsufficientStockTipOnMap(Map map)
		{
			if (map == null)
			{
				return "DMSNF_ColonialOffice_CharteredProcurement_Pod_NoMap".Translate().ToString();
			}

			List<string>? missing = null;
			if (requiredItems == null)
			{
				return null;
			}

			for (int i = 0; i < requiredItems.Count; i++)
			{
				ProcurementItem line = requiredItems[i];
				int need = line.Remaining;
				if (need <= 0)
				{
					continue;
				}

				int stock = ProcurementColonyInventory.GetStockCountOnMap(line.thingDefName, map);
				if (stock < need)
				{
					ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(line.thingDefName);
					string label = def?.LabelCap ?? line.thingDefName;
					missing ??= new List<string>();
					missing.Add(label + " " + stock + "/" + need);
				}
			}

			return missing == null ? null
				: "DMSNF_ColonialOffice_CharteredProcurement_Pod_InsufficientLandingStock".Translate(string.Join("\n", missing)).ToString();
		}

		private void RestoreCargoPodState()
		{
			if (HasPendingPayout)
			{
				podLoadingInProgress = false;
				return;
			}

			if (!isSigned || isCompleted || defaulted || !hasDeployedCargoPodThisQuadrum || activeCargoPodId < 0)
			{
				ClearRuntimeCargoPodState();
				return;
			}

			if (activeCargoPod == null || activeCargoPod.Destroyed)
			{
				activeCargoPod = FindCargoPodById(activeCargoPodId)!;
			}

			if (awaitingSettlement)
			{
				podLoadingInProgress = false;
			}
		}

		private void TickCargoPodAndSettlement()
		{
			if (HasPendingPayout)
			{
				TryPayPendingContract();
				return;
			}

			if (!isSigned || isCompleted || defaulted)
			{
				ClearRuntimeCargoPodState();
				return;
			}

			if (awaitingSettlement)
			{
				TryPayPendingContract();
				return;
			}

			if (activeCargoPod == null && hasDeployedCargoPodThisQuadrum && activeCargoPodId >= 0)
			{
				activeCargoPod = FindCargoPodById(activeCargoPodId)!;
			}

			if (activeCargoPod == null)
			{
				return;
			}

			if (activeCargoPod.Destroyed)
			{
				OnCharteredCargoPodLost(activeCargoPod);
				return;
			}

			if (!activeCargoPod.Spawned)
			{
				return;
			}

			if (!podLoadingInProgress && CharteredProcurementPodDelivery.TryBeginLoading(activeCargoPod))
			{
				podLoadingInProgress = true;
			}
		}

		private static Thing? FindCargoPodById(int thingId)
		{
			ThingDef podDef = DefDatabase<ThingDef>.GetNamedSilentFail(CharteredProcurementPodDelivery.PodDefName);
			if (podDef == null)
			{
				return null;
			}

			for (int m = 0; m < Find.Maps.Count; m++)
			{
				List<Thing> things = Find.Maps[m].listerThings.ThingsOfDef(podDef);
				for (int i = 0; i < things.Count; i++)
				{
					if (things[i].thingIDNumber == thingId)
					{
						return things[i];
					}
				}
			}

			return null;
		}

		private bool TryPayPendingContract()
		{
			if ((!awaitingSettlement && !HasPendingPayout) || isCompleted)
			{
				return false;
			}

			Map map = pendingMap;
			if (map == null || Find.Maps == null || !Find.Maps.Contains(map))
			{
				map = Find.AnyPlayerHomeMap;
			}

			if (!ProcurementSettlement.PayBaseContract(this, map))
			{
				return false;
			}

			awaitingSettlement = false;
			ClearRuntimeCargoPodState();
			return true;
		}

		private void SendActiveCargoPodAway()
		{
			if (activeCargoPod != null && !activeCargoPod.Destroyed)
			{
				activeCargoPod.TryGetComp<CompCharteredProcurementPod>()?.SendAway();
			}
		}

		private void ClearRuntimeCargoPodState()
		{
			activeCargoPod = null!;
			activeCargoPodId = -1;
			podLoadingInProgress = false;
			awaitingSettlement = false;
			pendingMap = null!;
		}
	}
}
