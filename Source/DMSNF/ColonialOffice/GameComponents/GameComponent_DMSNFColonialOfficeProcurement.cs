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
		private bool hasCalledShuttleThisQuadrum;
		private bool defaulted;
		private string? defaultReason;
		private bool isCompleted;
		private int lastSignDay = -1;
		private int lastCheckedGameDay = int.MinValue;

		[Unsaved(false)]
		private TransportShip activeTransportShip = null!;

		[Unsaved(false)]
		private bool loadingInProgress;

		[Unsaved(false)]
		private bool awaitingDeparturePayout;

		[Unsaved(false)]
		private Map pendingMap = null!;

		public GameComponent_DMSNFColonialOfficeProcurement(Game game)
		{
		}

		internal int QuadrumKey => quadrumKey;
		internal bool IsSigned => isSigned;
		internal bool Defaulted => defaulted;
		internal string? DefaultReason => defaultReason;
		internal bool IsCompleted => isCompleted;
		internal bool HasCalledShuttleThisQuadrum => hasCalledShuttleThisQuadrum;
		internal bool LoadingInProgress => loadingInProgress;
		internal bool AwaitingShuttleDeparture => awaitingDeparturePayout;
		internal int ContractSilverValue => contractSilverValue;
		internal IReadOnlyList<ProcurementItem> RequiredItems => requiredItems;
		internal TransportShip ActiveTransportShip => activeTransportShip;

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
			ClearRuntimeShuttleState();
			EnsureQuadrumInitialized();
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref quadrumKey, "dmsnfProcQuadrumKey", 0);
			Scribe_Values.Look(ref isSigned, "dmsnfProcSigned", false);
			Scribe_Collections.Look(ref requiredItems, "dmsnfProcItems", LookMode.Deep);
			Scribe_Values.Look(ref contractSilverValue, "dmsnfProcAgValue", 0);
			Scribe_Values.Look(ref hasCalledShuttleThisQuadrum, "dmsnfProcShuttleCalled", false);
			Scribe_Values.Look(ref defaulted, "dmsnfProcDefaulted", false);
			Scribe_Values.Look(ref defaultReason, "dmsnfProcDefaultReason");
			Scribe_Values.Look(ref isCompleted, "dmsnfProcCompleted", false);
			Scribe_Values.Look(ref lastSignDay, "dmsnfProcLastSignDay", -1);
			Scribe_Values.Look(ref lastCheckedGameDay, "dmsnfProcLastCheckedDay", int.MinValue);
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

			TickShuttleSettlement();
			int gameDay = abs / GenDate.TicksPerDay;
			if (gameDay == lastCheckedGameDay)
			{
				return;
			}

			float longitude = ColonialOfficeQuadrumUtility.ResolveAuditLongitude();
			int startDay = lastCheckedGameDay == int.MinValue ? gameDay : lastCheckedGameDay + 1;
			for (int day = startDay; day <= gameDay; day++)
			{
				int absForDay = day * GenDate.TicksPerDay;
				int dayOfQuadrum = GenDate.DayOfQuadrum(absForDay, longitude);
				if (dayOfQuadrum == 0)
				{
					OnQuadrumFirstDay(absForDay);
					// 先完成季度切换与违约结算，再发放新季度配额，避免违约扣款抵消刚发放的配额。
					GameComponent_DMSNFColonialOfficeMateriel.TryGet()?.TryPaySeasonalCpcbQuotaAt(absForDay);
				}

				if (isSigned && !isCompleted && !defaulted && ColonialOfficeRelationUtility.IsDMSArmyHostile())
				{
					DefaultContract("DMSNF_ColonialOffice_Procurement_DefaultReason_Hostile");
				}

				// 季末最后一天仍允许交付与离图结算；跨季违约统一由 OnQuadrumFirstDay 处理。
			}

			lastCheckedGameDay = gameDay;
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

		internal bool CanCallShuttle(out string tip)
		{
			tip = null!;
			if (!isSigned || isCompleted || defaulted || hasCalledShuttleThisQuadrum)
			{
				if (hasCalledShuttleThisQuadrum)
				{
					tip = "DMSNF_ColonialOffice_Procurement_Shuttle_AlreadyCalled".Translate();
				}

				return false;
			}

			if (!HasSufficientStockForRemaining(out List<string> missing))
			{
				tip = "DMSNF_ColonialOffice_Procurement_Shuttle_InsufficientStock".Translate(string.Join("\n", missing));
				return false;
			}

			return true;
		}

		internal void BeginShuttleCall(Map map)
		{
			if (!CanCallShuttle(out _))
			{
				return;
			}

			pendingMap = map;
			Find.DesignatorManager.Select(ProcurementShuttleDelivery.CreateDesignator(this));
			Messages.Message("DMSNF_ColonialOffice_Procurement_Shuttle_SelectLanding".Translate(), MessageTypeDefOf.CautionInput);
		}

		internal void OnShuttleLanded(IntVec3 cell, Map map)
		{
			if (hasCalledShuttleThisQuadrum || map == null)
			{
				return;
			}

			if (!ProcurementShuttleDelivery.TrySpawnAndBeginLoading(this, cell, map, out TransportShip ship))
			{
				return;
			}

			activeTransportShip = ship;
			hasCalledShuttleThisQuadrum = true;
			loadingInProgress = true;
			awaitingDeparturePayout = false;
			pendingMap = map;
		}

		internal void MarkCompleted()
		{
			isCompleted = true;
			loadingInProgress = false;
		}

		internal void DevForceDraft()
		{
			if (!Prefs.DevMode)
			{
				return;
			}

			if (!ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs))
			{
				return;
			}

			quadrumKey = ColonialOfficeQuadrumUtility.ComputeQuadrumKey(abs);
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

			if (ColonialOfficeQuadrumUtility.TryGetStableTicksAbs(out int abs))
			{
				quadrumKey = ColonialOfficeQuadrumUtility.ComputeQuadrumKey(abs);
				if (requiredItems == null || requiredItems.Count == 0)
				{
					ResetForNewDraft(abs);
				}
			}
		}

		private void OnQuadrumFirstDay(int absTick)
		{
			int key = ColonialOfficeQuadrumUtility.ComputeQuadrumKey(absTick);
			if (key == quadrumKey)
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
			ClearRuntimeShuttleState();
			isSigned = false;
			isCompleted = false;
			defaulted = false;
			defaultReason = null;
			hasCalledShuttleThisQuadrum = false;
			lastSignDay = -1;
			requiredItems = ProcurementContractGenerator.GenerateDraft(quadrumKey, out contractSilverValue);
		}

		private void DefaultContract(string reasonKey)
		{
			if (defaulted)
			{
				return;
			}

			defaulted = true;
			defaultReason = reasonKey;
			loadingInProgress = false;
			ClearRuntimeShuttleState();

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
			hasCalledShuttleThisQuadrum = false;
			lastSignDay = -1;
			requiredItems = ProcurementContractGenerator.GenerateDraft(quadrumKey, out contractSilverValue);
		}

		private bool HasSufficientStockForRemaining(out List<string> missing)
		{
			missing = new List<string>();
			if (requiredItems == null)
			{
				return false;
			}

			for (int i = 0; i < requiredItems.Count; i++)
			{
				ProcurementItem line = requiredItems[i];
				int need = line.Remaining;
				if (need <= 0)
				{
					continue;
				}

				int stock = ProcurementColonyInventory.GetStockCount(line.thingDefName);
				if (stock < need)
				{
					ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(line.thingDefName);
					string label = def?.LabelCap ?? line.thingDefName;
					missing.Add(label + " " + stock + "/" + need);
				}
			}

			return missing.Count == 0;
		}

		private void TickShuttleSettlement()
		{
			if (activeTransportShip == null)
			{
				return;
			}

			Thing shuttleThing = activeTransportShip.shipThing;
			CompShuttle comp = shuttleThing?.TryGetComp<CompShuttle>()!;
			if (comp == null)
			{
				if (awaitingDeparturePayout && TryPayPendingContract(shuttleThing!))
				{
					return;
				}

				if (activeTransportShip != null && activeTransportShip.Disposed)
				{
					ClearRuntimeShuttleState();
				}

				return;
			}

			if (!awaitingDeparturePayout && comp.AllRequiredThingsLoaded)
			{
				awaitingDeparturePayout = true;
				loadingInProgress = false;
			}

			if (awaitingDeparturePayout && ShuttleHasLeftMap(shuttleThing!))
			{
				if (TryPayPendingContract(shuttleThing!))
				{
					return;
				}
			}

			if (activeTransportShip != null && activeTransportShip.Disposed && !awaitingDeparturePayout)
			{
				ClearRuntimeShuttleState();
			}
		}

		private bool ShuttleHasLeftMap(Thing shuttleThing)
		{
			if (activeTransportShip == null || activeTransportShip.Disposed)
			{
				return true;
			}

			return shuttleThing == null || shuttleThing.Destroyed || !shuttleThing.Spawned;
		}

		private bool TryPayPendingContract(Thing shuttleThing)
		{
			if (!awaitingDeparturePayout || isCompleted)
			{
				return false;
			}

			Map map = shuttleThing?.Map ?? pendingMap ?? Find.AnyPlayerHomeMap;
			ProcurementSettlement.PayBaseContract(this, map);
			awaitingDeparturePayout = false;
			ClearRuntimeShuttleState();
			return true;
		}

		private void ClearRuntimeShuttleState()
		{
			activeTransportShip = null!;
			loadingInProgress = false;
			awaitingDeparturePayout = false;
			pendingMap = null!;
		}
	}
}
