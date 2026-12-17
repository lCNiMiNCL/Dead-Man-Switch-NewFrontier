using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementSettlement
	{
		internal static bool PayBaseContract(GameComponent_DMSNFColonialOfficeProcurement proc, Map map)
		{
			if (proc == null || !proc.IsSigned || proc.Defaulted || proc.IsCompleted
				|| proc.RequiredItems == null || proc.RequiredItems.Count == 0)
			{
				return false;
			}

			GameComponent_DMSNFColonialOfficeProcurementSplit split = GameComponent_DMSNFColonialOfficeProcurementSplit.TryGet();
			ProcurementPayoutState payout = proc.Payout;
			if (payout == null)
			{
				int totalQ = Mathf.RoundToInt(ProcurementEconomy.SumQuotaValue(proc.RequiredItems));
				int silverPct = split?.SilverPercent ?? 50;
				int quotaPct = split?.QuotaPercent ?? 30;
				int militaryPct = ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit
					? split?.MilitaryPercent ?? 20
					: 0;

				int qGain = (int)ProcurementPayoutMath.ComputeQuotaGain(totalQ, quotaPct);
				int agGain = (int)ProcurementPayoutMath.ComputeSilverGain(totalQ, silverPct);
				int mGain = ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit
					? (int)ProcurementPayoutMath.ComputeMilitaryGain(totalQ, militaryPct, Mathf.RoundToInt(MaterielEconomyRates.MilitaryPerQuota))
					: 0;
				// Terms remain adjustable until settlement starts, then retries use this same obligation.
				payout = proc.BeginPayout(qGain, agGain, mGain, map);
			}

			if (payout.deliveryInProgress != null)
			{
				return false;
			}

			try
			{
				if (payout.quotaRemaining > 0)
				{
					GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
					if (materiel != null)
					{
						int gain = payout.quotaRemaining;
						payout.deliveryInProgress = "quota";
						// Commit before notification: a message failure must never credit the balance again.
						materiel.CreditQuotaPoints(gain);
						payout.quotaRemaining = 0;
						payout.deliveryInProgress = null;
						Messages.Message("DMSNF_ColonialOffice_Procurement_Payout_Quota".Translate(gain), MessageTypeDefOf.PositiveEvent, false);
					}
				}

				PaySilver(payout, map);

				if (payout.militaryRemaining > 0 && payout.quotaRemaining == 0 && payout.silverRemaining == 0
					&& DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dms))
				{
					Pawn favorPawn = ProcurementMilitaryRecipientUtility.ResolveForSettlement(split!, out Pawn invalidatedStored);
					if (invalidatedStored != null)
					{
						Messages.Message(
							"DMSNF_ColonialOffice_Contract_MilitaryRecipient_Invalid".Translate(invalidatedStored.LabelShort),
							MessageTypeDefOf.CautionInput);
					}

					if (ColonialOfficeRoyaltyIntegration.SupportsMilitaryPayoutSplit && favorPawn?.royalty != null)
					{
						int gain = payout.militaryRemaining;
						payout.deliveryInProgress = "military";
						favorPawn.royalty.GainFavor(dms, gain);
						payout.militaryRemaining = 0;
						payout.deliveryInProgress = null;
						Messages.Message("DMSNF_ColonialOffice_Procurement_Payout_Military".Translate(gain, dms.Name), MessageTypeDefOf.PositiveEvent);
					}
					else
					{
						// Preserve the documented no-recipient skip; it is not a failed delivery to retry.
						payout.militaryRemaining = 0;
						Messages.Message("DMSNF_ColonialOffice_Procurement_Payout_MilitarySkipped".Translate(), MessageTypeDefOf.CautionInput);
					}
				}
			}
			catch
			{
				if (payout.deliveryInProgress != null)
				{
					Log.Error("[DMSNF] Procurement payout interrupted during " + payout.deliveryInProgress
						+ ". Delivery may be partial; automatic retry is blocked, including after loading."
						+ " Reconcile delivered resources before resolving this saved payout. Recorded remaining Q/Ag/M: "
						+ payout.quotaRemaining + "/" + payout.silverRemaining + "/" + payout.militaryRemaining + ".");
				}

				throw;
			}

			if (!payout.IsPaid)
			{
				return false;
			}

			for (int i = 0; i < proc.RequiredItems.Count; i++)
			{
				ProcurementItem line = proc.RequiredItems[i];
				line.delivered = line.required;
			}

			proc.MarkCompleted();
			return true;
		}

		private static void PaySilver(ProcurementPayoutState payout, Map map)
		{
			if (payout.silverRemaining <= 0 || map == null || !Find.Maps.Contains(map))
			{
				return;
			}

			int remainingBefore = payout.silverRemaining;
			Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
			silver.stackCount = remainingBefore;
			IntVec3 cell = DropCellFinder.TradeDropSpot(map);
			payout.deliveryInProgress = "silver";
			// Near can deliver several stacks and still return false. Count each confirmed placement.
			Action<Thing, int> placed = (_, count) => payout.silverRemaining -= count;
			bool fullyPlaced = GenPlace.TryPlaceThing(silver, cell, map, ThingPlaceMode.Near, placed);
			if (!fullyPlaced && payout.silverRemaining > 0)
			{
				fullyPlaced = GenPlace.TryPlaceThing(silver, map.Center, map, ThingPlaceMode.Near, placed);
			}

			if (payout.silverRemaining < 0 || (fullyPlaced && payout.silverRemaining != 0))
			{
				throw new InvalidOperationException("Procurement silver placement result disagrees with confirmed delivery counts.");
			}

			payout.deliveryInProgress = null;
			int delivered = remainingBefore - payout.silverRemaining;
			if (delivered > 0)
			{
				Messages.Message("DMSNF_ColonialOffice_Procurement_Payout_Silver".Translate(delivered), new TargetInfo(cell, map), MessageTypeDefOf.PositiveEvent);
			}
		}
	}
}
