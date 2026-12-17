using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 特许采办军事支援（Royal Favor）接收殖民者：候选池、默认链与结算解析。
	/// </summary>
	internal static class ProcurementMilitaryRecipientUtility
	{
		internal static bool IsEligible(Pawn pawn) =>
			pawn != null && !pawn.Dead && !pawn.Discarded && pawn.royalty != null;

		internal static IEnumerable<Pawn> EnumerateCandidates()
		{
			List<Pawn> colonists = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoSuspended;
			if (colonists == null)
			{
				yield break;
			}

			for (int i = 0; i < colonists.Count; i++)
			{
				Pawn pawn = colonists[i];
				if (IsEligible(pawn))
				{
					yield return pawn;
				}
			}
		}

		internal static Pawn ResolveDefault(Pawn negotiator)
		{
			if (IsEligible(negotiator))
			{
				return negotiator;
			}

			Pawn leader = Faction.OfPlayer?.leader!;
			if (IsEligible(leader!))
			{
				return leader;
			}

			foreach (Pawn pawn in EnumerateCandidates())
			{
				return pawn;
			}

			return null!;
		}

		/// <summary>结算用：已指定且有效 → 指定；否则默认链；<paramref name="invalidatedStored"/> 为失效的存档指定人。</summary>
		internal static Pawn ResolveForSettlement(GameComponent_DMSNFColonialOfficeProcurementSplit split, out Pawn invalidatedStored)
		{
			invalidatedStored = null!;
			Pawn stored = split?.FavorRecipient!;
			if (IsEligible(stored!))
			{
				return stored;
			}

			if (stored != null)
			{
				invalidatedStored = stored;
			}

			return ResolveDefault(split?.LastOfficeNegotiator!);
		}
	}
}
