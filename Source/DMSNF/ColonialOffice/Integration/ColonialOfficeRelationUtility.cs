using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ColonialOfficeRelationUtility
	{
		internal static bool IsDMSArmyHostile()
		{
			if (!DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dms))
			{
				return false;
			}

			return dms.HostileTo(Faction.OfPlayer);
		}

		internal static bool IsPortalAccessBlocked() => IsDMSArmyHostile();

		internal static bool IsServiceSuspended()
		{
			if (IsPortalAccessBlocked())
			{
				return true;
			}

			GameComponent_DMSNFColonialOfficeProcurement proc = GameComponent_DMSNFColonialOfficeProcurement.TryGet();
			return proc != null && proc.IsDefaultedInCurrentQuadrum();
		}

		internal static TaggedString ServiceSuspendedReason()
		{
			if (IsPortalAccessBlocked())
			{
				return "DMSNF_ColonialOffice_Support_FactionHostile".Translate();
			}

			if (GameComponent_DMSNFColonialOfficeProcurement.TryGet()?.IsDefaultedInCurrentQuadrum() == true)
			{
				return "DMSNF_ColonialOffice_Procurement_DefaultPenalty_Short".Translate();
			}

			return TaggedString.Empty;
		}
	}
}
