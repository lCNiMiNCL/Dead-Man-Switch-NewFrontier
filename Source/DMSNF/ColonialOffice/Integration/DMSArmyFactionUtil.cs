using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class DMSArmyFactionUtil
	{
		internal const string DmsArmyDefName = "DMS_Army";

		private static FactionDef cachedDef = null!;

		internal static FactionDef DMSArmyFactionDef
		{
			get
			{
				if (cachedDef == null)
				{
					cachedDef = DefDatabase<FactionDef>.GetNamedSilentFail(DmsArmyDefName);
				}

				return cachedDef;
			}
		}

		internal static bool IsDMSArmyFaction(Faction faction)
		{
			return faction != null && faction.def != null && faction.def.defName == DmsArmyDefName;
		}

		internal static bool IsDMSArmyFactionDef(FactionDef def)
		{
			return def != null && def.defName == DmsArmyDefName;
		}

		internal static bool TryGetDMSArmyFaction(out Faction faction)
		{
			faction = null!;
			FactionDef def = DMSArmyFactionDef;
			if (def == null)
			{
				return false;
			}

			faction = Find.FactionManager.FirstFactionOfDef(def);
			return faction != null;
		}
	}
}
