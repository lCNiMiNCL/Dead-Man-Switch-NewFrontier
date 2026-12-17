using UnityEngine;

using Verse;



namespace DMSNF.ColonialOffice

{

	internal enum ColonialOfficeSupportCombatTier

	{

		Light,

		Standard,

		Heavy

	}



	internal static class ColonialOfficeSupportCombatTierUtility

	{

		internal const float LightPoints = 1200f;

		internal const float StandardPoints = 4000f;

		internal const float HeavyPoints = 8000f;



		internal const float LightProbePoints = LightPoints;

		internal const float StandardProbePoints = StandardPoints;

		internal const float HeavyProbePoints = HeavyPoints;



		internal static float GetFixedPoints(ColonialOfficeSupportCombatTier tier)

		{

			switch (tier)

			{

				case ColonialOfficeSupportCombatTier.Light:

					return LightPoints;

				case ColonialOfficeSupportCombatTier.Heavy:

					return HeavyPoints;

				default:

					return StandardPoints;

			}

		}



		internal static FloatRange GetPointsRange(ColonialOfficeSupportCombatTier tier)

		{

			float p = GetFixedPoints(tier);

			return new FloatRange(p, p);

		}



		internal static float GetProbePoints(ColonialOfficeSupportCombatTier tier)

		{

			return GetFixedPoints(tier);

		}



		internal static string KeyedLabel(ColonialOfficeSupportCombatTier tier)

		{

			switch (tier)

			{

				case ColonialOfficeSupportCombatTier.Light:

					return "DMSNF_ColonialOffice_Support_Tier_Light".Translate();

				case ColonialOfficeSupportCombatTier.Heavy:

					return "DMSNF_ColonialOffice_Support_Tier_Heavy".Translate();

				default:

					return "DMSNF_ColonialOffice_Support_Tier_Standard".Translate();

			}

		}

	}

}

