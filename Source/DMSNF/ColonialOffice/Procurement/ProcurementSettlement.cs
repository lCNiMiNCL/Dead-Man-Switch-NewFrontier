using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementSettlement
	{
		internal static void PayBaseContract(GameComponent_DMSNFColonialOfficeProcurement proc, Map map)
		{
			if (proc == null || proc.IsCompleted || proc.RequiredItems == null || proc.RequiredItems.Count == 0)
			{
				return;
			}

			int totalQ = Mathf.RoundToInt(ProcurementEconomy.SumQuotaValue(proc.RequiredItems));
			GameComponent_DMSNFColonialOfficeProcurementSplit split = GameComponent_DMSNFColonialOfficeProcurementSplit.TryGet();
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

			if (qGain > 0)
			{
				GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
				materiel?.CreditQuotaPoints(qGain, "DMSNF_ColonialOffice_Procurement_Payout_Quota".Translate(qGain));
			}

			if (agGain > 0 && map != null)
			{
				Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
				silver.stackCount = agGain;
				IntVec3 cell = DropCellFinder.TradeDropSpot(map);
				if (!GenPlace.TryPlaceThing(silver, cell, map, ThingPlaceMode.Near))
				{
					GenPlace.TryPlaceThing(silver, map.Center, map, ThingPlaceMode.Near);
				}

				Messages.Message("DMSNF_ColonialOffice_Procurement_Payout_Silver".Translate(agGain), new TargetInfo(cell, map), MessageTypeDefOf.PositiveEvent);
			}

			if (mGain > 0 && DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dms))
			{
				Pawn favorPawn = ProcurementMilitaryRecipientUtility.ResolveForSettlement(split!, out Pawn invalidatedStored);
				if (invalidatedStored != null)
				{
					Messages.Message(
						"DMSNF_ColonialOffice_Contract_MilitaryRecipient_Invalid".Translate(invalidatedStored.LabelShort),
						MessageTypeDefOf.CautionInput);
				}

				if (favorPawn?.royalty != null)
				{
					favorPawn.royalty.GainFavor(dms, mGain);
					Messages.Message("DMSNF_ColonialOffice_Procurement_Payout_Military".Translate(mGain, dms.Name), MessageTypeDefOf.PositiveEvent);
				}
				else
				{
					Messages.Message("DMSNF_ColonialOffice_Procurement_Payout_MilitarySkipped".Translate(), MessageTypeDefOf.CautionInput);
				}
			}

			for (int i = 0; i < proc.RequiredItems.Count; i++)
			{
				ProcurementItem line = proc.RequiredItems[i];
				line.delivered = line.required;
			}

			proc.MarkCompleted();
		}
	}
}
