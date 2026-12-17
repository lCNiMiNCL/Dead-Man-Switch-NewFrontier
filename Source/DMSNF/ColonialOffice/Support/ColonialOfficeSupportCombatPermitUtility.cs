using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>军事支援许可等级（0–5，由 CPCB 持有数量派生）与编队×规模解锁矩阵。</summary>
	internal static class ColonialOfficeSupportCombatPermitUtility
	{
		internal static int ResolveCurrentPermitLevel()
		{
			return GameComponent_DMSNFColonialOfficeCpcbQualifications.GetSupportCombatPermitLevelOrDefault();
		}

		internal static bool IsCombinationUnlocked(int permitLevel, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			return permitLevel >= GetRequiredPermitLevel(group, tier);
		}

		internal static int GetRequiredPermitLevel(ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			switch (group)
			{
				case ColonialOfficeSupportCombatGroup.Assault:
					switch (tier)
					{
						case ColonialOfficeSupportCombatTier.Light:
							return 1;
						case ColonialOfficeSupportCombatTier.Standard:
							return 2;
						default:
							return 3;
					}

				case ColonialOfficeSupportCombatGroup.DragoonSweep:
					switch (tier)
					{
						case ColonialOfficeSupportCombatTier.Light:
							return 2;
						case ColonialOfficeSupportCombatTier.Standard:
							return 3;
						default:
							return 4;
					}

				case ColonialOfficeSupportCombatGroup.Heavy:
					return tier == ColonialOfficeSupportCombatTier.Heavy ? 4 : int.MaxValue;

				default:
					switch (tier)
					{
						case ColonialOfficeSupportCombatTier.Light:
							return 1;
						case ColonialOfficeSupportCombatTier.Standard:
							return 2;
						default:
							return 3;
					}
			}
		}

		internal static string GetLockedTip(int currentPermitLevel, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			int required = GetRequiredPermitLevel(group, tier);
			if (required == int.MaxValue)
			{
				return "DMSNF_ColonialOffice_Support_CombatPermit_InvalidCombo".Translate();
			}

			if (currentPermitLevel >= required)
			{
				return string.Empty;
			}

			return "DMSNF_ColonialOffice_Support_CombatPermit_NeedLevel".Translate(required, currentPermitLevel);
		}
	}
}
