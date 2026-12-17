using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 物资配给：配额点数结余 + 周期库存（7 日补货 / 发证补货）；待投放订单仅在单次会话内存活（读档清空）。
	/// </summary>
	public sealed class GameComponent_DMSNFColonialOfficeMateriel : GameComponent
	{
		private float quotaBalance;

		private bool hasSeenBulkStepTip;

		private int lastPaidQuadrumKey;


		private int nextRestockAbsTick;

		private List<int> remainingAllowance = new List<int>();

		private List<MaterielPendingStack> pendingStacks = null!;

		private float pendingQuotaCost;

		private Map pendingMap = null!;

		private readonly List<MaterielPendingStack> pendingCartSnapshot = new List<MaterielPendingStack>();

		private readonly List<MaterielPendingStack> pendingDraftSnapshot = new List<MaterielPendingStack>();

		private bool pendingOrderCancelled;

		public GameComponent_DMSNFColonialOfficeMateriel(Game game)
		{
		}

		internal float QuotaBalance => quotaBalance;

		internal bool HasSeenBulkStepTip => hasSeenBulkStepTip;

		internal void MarkBulkStepTipSeen()
		{
			hasSeenBulkStepTip = true;
		}

		internal int NextRestockAbsTick => nextRestockAbsTick;

		internal void SetStartingQuotaBalance(int points)
		{
			quotaBalance = Mathf.Max(0, points);
		}

		internal void CreditQuotaPoints(int amount, TaggedString translatedMessage = default)
		{
			if (amount <= 0)
			{
				return;
			}

			quotaBalance += amount;
			if (!translatedMessage.NullOrEmpty())
			{
				Messages.Message(translatedMessage, MessageTypeDefOf.PositiveEvent, false);
			}
		}

		internal bool TrySpendQuota(float amount)
		{
			if (amount <= 0f)
			{
				return true;
			}

			if (quotaBalance < amount)
			{
				return false;
			}

			quotaBalance -= amount;
			return true;
		}

		internal void DevAdjustQuotaBalance(int delta)
		{
			if (!Prefs.DevMode)
			{
				return;
			}

			quotaBalance = Mathf.Max(0, quotaBalance + delta);
		}

		internal void DevClearQuotaBalance()
		{
			if (!Prefs.DevMode)
			{
				return;
			}

			quotaBalance = 0;
		}

		internal void ApplyProcurementDefaultPenalty(int amount)
		{
			if (amount <= 0)
			{
				return;
			}

			quotaBalance = Mathf.Max(0, quotaBalance - amount);
		}

		internal void DevForceSeasonalCpcbQuotaPayout()
		{
			if (!Prefs.DevMode)
			{
				return;
			}

			_ = PaySeasonalCpcbQuota(force: true);
		}

		internal void DevForceMaterielAllowanceRestock()
		{
			if (!Prefs.DevMode)
			{
				return;
			}

			if (TryGetStableTicksAbs(out int abs))
			{
				nextRestockAbsTick = abs + GenDate.TicksPerDay * MaterielEconomyRates.MaterielRestockIntervalDays;
			}

			RestockAllowanceFull(MaterielRestockReason.Dev, notify: true);
		}

		internal static GameComponent_DMSNFColonialOfficeMateriel TryGet()
		{
			return Current.Game?.GetComponent<GameComponent_DMSNFColonialOfficeMateriel>()!;
		}

		internal int GetRemainingAllowance(int catalogIndex)
		{
			EnsureAllowanceListSize();
			if (catalogIndex < 0 || catalogIndex >= remainingAllowance.Count)
			{
				return 0;
			}

			return Mathf.Max(0, remainingAllowance[catalogIndex]);
		}

		internal int GetPeriodCap(int catalogIndex)
		{
			if (catalogIndex < 0 || catalogIndex >= MaterielCatalog.OfferCount)
			{
				return 0;
			}

			GameComponent_DMSNFColonialOfficeCpcbQualifications qual = GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet();
			MaterielCatalog.Offer offer = MaterielCatalog.GetOffer(catalogIndex);
			if (!offer.QualificationRequirement.IsMet(qual))
			{
				return 0;
			}

			int certCount = qual?.ObtainedBranchCount ?? 0;
			return MaterielAllowanceMath.ComputePeriodCap(in offer, certCount);
		}

		internal int GetRestockCountdownTicks()
		{
			if (!TryGetStableTicksAbs(out int abs) || nextRestockAbsTick <= 0)
			{
				return 0;
			}

			return Mathf.Max(0, nextRestockAbsTick - abs);
		}

		internal void NotifyCpcbGranted()
		{
			RestockAllowanceFull(MaterielRestockReason.CertGranted, notify: true);
		}

		public override void StartedNewGame()
		{
			base.StartedNewGame();
			EnsureQuadrumTrackerInitialized();
			InitializeRestockSchedule(forceRestock: true, silentRestock: true);
		}

		public override void LoadedGame()
		{
			base.LoadedGame();
			ClearPending();
			EnsureQuadrumTrackerInitialized();
			if (remainingAllowance.Count != MaterielCatalog.OfferCount)
			{
				InitializeRestockSchedule(forceRestock: true, silentRestock: true);
			}
			else if (nextRestockAbsTick <= 0 && TryGetStableTicksAbs(out int abs))
			{
				nextRestockAbsTick = abs + GenDate.TicksPerDay * MaterielEconomyRates.MaterielRestockIntervalDays;
			}
		}

		private void InitializeRestockSchedule(bool forceRestock, bool silentRestock)
		{
			if (TryGetStableTicksAbs(out int abs))
			{
				nextRestockAbsTick = abs + GenDate.TicksPerDay * MaterielEconomyRates.MaterielRestockIntervalDays;
			}

			if (forceRestock)
			{
				RestockAllowanceFull(MaterielRestockReason.Initial, notify: !silentRestock);
			}
		}

		private void EnsureQuadrumTrackerInitialized()
		{
			if (lastPaidQuadrumKey != 0)
			{
				return;
			}

			if (TryGetStableTicksAbs(out int abs))
			{
				lastPaidQuadrumKey = ComputeQuadrumKey(abs);
			}
		}

		public override void GameComponentTick()
		{
			base.GameComponentTick();
			if (!TryGetStableTicksAbs(out int abs))
			{
				return;
			}

			TickMaterielAllowanceRestock(abs);
		}

		private void TickMaterielAllowanceRestock(int abs)
		{
			if (nextRestockAbsTick <= 0)
			{
				nextRestockAbsTick = abs + GenDate.TicksPerDay * MaterielEconomyRates.MaterielRestockIntervalDays;
				if (remainingAllowance == null || remainingAllowance.Count == 0)
				{
					RestockAllowanceFull(MaterielRestockReason.Initial, notify: false);
				}

				return;
			}

			if (abs < nextRestockAbsTick)
			{
				return;
			}

			nextRestockAbsTick = abs + GenDate.TicksPerDay * MaterielEconomyRates.MaterielRestockIntervalDays;
			if (!ColonialOfficeRelationUtility.IsServiceSuspended())
			{
				RestockAllowanceFull(MaterielRestockReason.Periodic, notify: true);
			}
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref quotaBalance, "dmsnfColonialOfficeQuotaBalance", (float)MaterielEconomyRates.DefaultQuotaBalance);
			Scribe_Values.Look(ref hasSeenBulkStepTip, "dmsnfSeenBulkStepTip", false);
			Scribe_Values.Look(ref lastPaidQuadrumKey, "dmsnfColonialOfficeLastPaidQuadrumKey", 0);
			Scribe_Values.Look(ref nextRestockAbsTick, "dmsnfColonialOfficeNextRestockAbsTick", 0);
			Scribe_Collections.Look(ref remainingAllowance, "dmsnfColonialOfficeRemainingAllowance", LookMode.Value);
			if (remainingAllowance == null)
			{
				remainingAllowance = new List<int>();
			}
		}

		private void RestockAllowanceFull(MaterielRestockReason reason, bool notify)
		{
			EnsureAllowanceListSize();
			GameComponent_DMSNFColonialOfficeCpcbQualifications qual = GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet();
			int certCount = qual?.ObtainedBranchCount ?? 0;

			for (int i = 0; i < MaterielCatalog.OfferCount; i++)
			{
				MaterielCatalog.Offer offer = MaterielCatalog.GetOffer(i);
				if (MaterielCatalog.ResolveDef(i) == null || !offer.QualificationRequirement.IsMet(qual!))
				{
					remainingAllowance[i] = 0;
					continue;
				}

				remainingAllowance[i] = MaterielAllowanceMath.ComputePeriodCap(in offer, certCount);
			}

			if (!notify)
			{
				return;
			}

			string key;
			switch (reason)
			{
				case MaterielRestockReason.CertGranted:
					key = "DMSNF_ColonialOffice_Materiel_Msg_RestockCertGrant";
					break;
				case MaterielRestockReason.Periodic:
					key = "DMSNF_ColonialOffice_Materiel_Msg_RestockPeriodic";
					break;
				case MaterielRestockReason.Dev:
					key = "DMSNF_ColonialOffice_Materiel_Msg_RestockDev";
					break;
				default:
					key = null!;
					break;
			}

			if (!key.NullOrEmpty())
			{
				Messages.Message(key.Translate(), MessageTypeDefOf.PositiveEvent, false);
			}
		}

		private void EnsureAllowanceListSize()
		{
			int n = MaterielCatalog.OfferCount;
			if (remainingAllowance.Count == n)
			{
				return;
			}

			while (remainingAllowance.Count < n)
			{
				remainingAllowance.Add(0);
			}

			if (remainingAllowance.Count > n)
			{
				remainingAllowance.RemoveRange(n, remainingAllowance.Count - n);
			}
		}

		private bool TryConsumeAllowance(IReadOnlyList<MaterielPendingStack> stacks)
		{
			if (stacks == null || stacks.Count == 0)
			{
				return false;
			}

			EnsureAllowanceListSize();
			for (int i = 0; i < stacks.Count; i++)
			{
				MaterielPendingStack st = stacks[i];
				if (st.CatalogIndex < 0 || st.CatalogIndex >= remainingAllowance.Count || st.Count <= 0)
				{
					return false;
				}

				if (remainingAllowance[st.CatalogIndex] < st.Count)
				{
					return false;
				}
			}

			for (int i = 0; i < stacks.Count; i++)
			{
				MaterielPendingStack st = stacks[i];
				remainingAllowance[st.CatalogIndex] -= st.Count;
			}

			return true;
		}

		internal void TryPaySeasonalCpcbQuotaAt(int absTick)
		{
			int key = ComputeQuadrumKey(absTick);
			if (key == lastPaidQuadrumKey)
			{
				return;
			}

			if (!PaySeasonalCpcbQuota(force: false))
			{
				return;
			}

			lastPaidQuadrumKey = key;
		}

		private bool PaySeasonalCpcbQuota(bool force)
		{
			if (!force && ColonialOfficeRelationUtility.IsServiceSuspended())
			{
				return false;
			}

			GameComponent_DMSNFColonialOfficeCpcbQualifications qual = GameComponent_DMSNFColonialOfficeCpcbQualifications.TryGet();
			int count = qual?.ObtainedBranchCount ?? 0;
			int amount = count * MaterielEconomyRates.SeasonalQuotaPointsPerCertificate;
			if (amount <= 0)
			{
				return false;
			}

			quotaBalance += amount;
			string msgKey = force
				? "DMSNF_ColonialOffice_Quota_Msg_SeasonalPayout_Dev"
				: "DMSNF_ColonialOffice_Quota_Msg_SeasonalPayout";
			Messages.Message(
				msgKey.Translate(
					amount,
					count,
					MaterielEconomyRates.SeasonalQuotaPointsPerCertificate),
				MessageTypeDefOf.PositiveEvent,
				false);
			return true;
		}

		private static int ComputeQuadrumKey(int absTick)
		{
			float longitude = ResolveAuditLongitude();
			return GenDate.Year(absTick, longitude) * 10 + (int)GenDate.Quadrum(absTick, longitude);
		}

		private static float ResolveAuditLongitude()
		{
			Map map = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
			if (map != null)
			{
				return Find.WorldGrid.LongLatOf(map.Tile).x;
			}

			return 0f;
		}

		private static bool TryGetStableTicksAbs(out int absTicks)
		{
			absTicks = 0;
			if (Find.TickManager == null || Find.TickManager.gameStartAbsTick == 0)
			{
				return false;
			}

			absTicks = Find.TickManager.TicksAbs;
			return true;
		}

		private void ClearPendingRuntime()
		{
			pendingStacks = null!;
			pendingQuotaCost = 0;
			pendingMap = null!;
		}

		private void ClearPending()
		{
			ClearPendingRuntime();
			pendingCartSnapshot.Clear();
			pendingDraftSnapshot.Clear();
			pendingOrderCancelled = false;
		}

		internal void CancelDropPlacement()
		{
			if (pendingStacks == null)
			{
				return;
			}

			pendingOrderCancelled = true;
			ClearPendingRuntime();
		}

		internal bool TryTakePendingRestore(out List<MaterielPendingStack> cartSnapshot, out List<MaterielPendingStack> draftSnapshot)
		{
			cartSnapshot = null!;
			draftSnapshot = null!;
			if (!pendingOrderCancelled)
			{
				return false;
			}

			cartSnapshot = new List<MaterielPendingStack>(pendingCartSnapshot);
			draftSnapshot = new List<MaterielPendingStack>(pendingDraftSnapshot);
			pendingCartSnapshot.Clear();
			pendingDraftSnapshot.Clear();
			pendingOrderCancelled = false;
			return true;
		}

		internal bool BeginDropPlacement(
			List<MaterielPendingStack> stacks,
			List<MaterielPendingStack> cartSnapshot,
			List<MaterielPendingStack> draftSnapshot,
			float quotaCost,
			Map map)
		{
			if (stacks == null || stacks.Count == 0 || map == null)
			{
				return false;
			}

			if (!CanFulfillAllowance(stacks))
			{
				Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_AllowanceMismatch".Translate(), MessageTypeDefOf.RejectInput, false);
				return false;
			}

			pendingStacks = stacks;
			pendingQuotaCost = quotaCost;
			pendingMap = map;
			pendingCartSnapshot.Clear();
			pendingDraftSnapshot.Clear();
			if (cartSnapshot != null)
			{
				pendingCartSnapshot.AddRange(cartSnapshot);
			}

			if (draftSnapshot != null)
			{
				pendingDraftSnapshot.AddRange(draftSnapshot);
			}

			pendingOrderCancelled = false;
			Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
			Find.DesignatorManager.Select(new Designator_DMSNFMaterielDropPod(this));
			Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_SelectDropSite".Translate(), MessageTypeDefOf.NeutralEvent, false);
			return true;
		}

		internal bool CanFulfillAllowance(IReadOnlyList<MaterielPendingStack> stacks)
		{
			if (stacks == null || stacks.Count == 0)
			{
				return false;
			}

			EnsureAllowanceListSize();
			for (int i = 0; i < stacks.Count; i++)
			{
				MaterielPendingStack st = stacks[i];
				if (st.CatalogIndex < 0 || st.CatalogIndex >= remainingAllowance.Count || st.Count <= 0)
				{
					return false;
				}

				if (remainingAllowance[st.CatalogIndex] < st.Count)
				{
					return false;
				}
			}

			return true;
		}

		internal bool ConfirmDropAt(IntVec3 cell)
		{
			if (pendingStacks == null || pendingMap == null)
			{
				return false;
			}

			if (!CanFulfillAllowance(pendingStacks))
			{
				Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_AllowanceMismatch".Translate(), MessageTypeDefOf.RejectInput, false);
				CancelDropPlacement();
				return false;
			}

			if (pendingQuotaCost > quotaBalance)
			{
				Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_QuotaMismatch".Translate(), MessageTypeDefOf.RejectInput, false);
				CancelDropPlacement();
				return false;
			}

			List<Thing> things = BuildThingsFromPending(pendingStacks);
			if (things.Count == 0)
			{
				Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_NoThingsResolved".Translate(), MessageTypeDefOf.RejectInput, false);
				CancelDropPlacement();
				return false;
			}

			if (!TryConsumeAllowance(pendingStacks))
			{
				Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_AllowanceMismatch".Translate(), MessageTypeDefOf.RejectInput, false);
				CancelDropPlacement();
				return false;
			}

			DropPodUtility.DropThingsNear(cell, pendingMap, things, 110, false, false, true, true, true, null);
			quotaBalance -= pendingQuotaCost;
			ClearPending();
			Messages.Message("DMSNF_ColonialOffice_Materiel_Msg_DropDispatched".Translate(), MessageTypeDefOf.PositiveEvent, false);
			return true;
		}

		private static List<Thing> BuildThingsFromPending(List<MaterielPendingStack> stacks)
		{
			List<Thing> result = new List<Thing>();
			for (int i = 0; i < stacks.Count; i++)
			{
				MaterielPendingStack st = stacks[i];
				ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(st.DefName);
				if (def == null)
				{
					continue;
				}

				AddThingsForStack(result, def, st.Count);
			}

			return result;
		}

		private static void AddThingsForStack(List<Thing> sink, ThingDef def, int totalCount)
		{
			int remaining = totalCount;
			while (remaining > 0)
			{
				int stack = Mathf.Min(remaining, def.stackLimit);
				ThingDef? stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
				Thing t = ThingMaker.MakeThing(def, stuff);
				FinalizeMaterielThing(t);
				t.stackCount = stack;
				sink.Add(t);
				remaining -= stack;
			}
		}

		/// <summary>书籍须 <see cref="CompQuality.SetQuality"/> 才会触发 <see cref="Book.GenerateBook"/>。</summary>
		private static void FinalizeMaterielThing(Thing t)
		{
			if (t is Book)
			{
				ThingSetMakerUtility.AssignQuality(t, QualityGenerator.Reward);
			}
		}
	}

	internal enum MaterielRestockReason
	{
		Initial,
		Periodic,
		CertGranted,
		Dev
	}

	internal struct MaterielPendingStack
	{
		internal int CatalogIndex;
		internal string DefName;
		internal int Count;

		internal MaterielPendingStack(int catalogIndex, string defName, int count)
		{
			CatalogIndex = catalogIndex;
			DefName = defName;
			Count = count;
		}
	}
}
