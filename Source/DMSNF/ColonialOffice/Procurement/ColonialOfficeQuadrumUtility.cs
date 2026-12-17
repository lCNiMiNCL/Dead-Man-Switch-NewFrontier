using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ColonialOfficeQuadrumUtility
	{
		internal static bool TryGetStableTicksAbs(out int absTicks)
		{
			absTicks = 0;
			if (Find.TickManager == null || Find.TickManager.gameStartAbsTick == 0)
			{
				return false;
			}

			absTicks = Find.TickManager.TicksAbs;
			return true;
		}

		internal static bool TryGetAuditLongitude(out float longitude)
		{
			longitude = 0f;
			return GameComponent_DMSNFColonialOfficeColonyScope.TryGet()?.TryGetAuditLongitude(out longitude) == true;
		}

		internal static bool TryComputeQuadrumKey(int absTick, out int key)
		{
			key = 0;
			if (!TryGetAuditLongitude(out float longitude))
			{
				return false;
			}

			key = GenDate.Year(absTick, longitude) * 10 + (int)GenDate.Quadrum(absTick, longitude);
			return true;
		}

		internal static bool TryGetCurrentQuadrumKey(out int key)
		{
			key = 0;
			if (!TryGetStableTicksAbs(out int abs))
			{
				return false;
			}

			return TryComputeQuadrumKey(abs, out key);
		}

		internal static bool TryGetDaysRemainingInQuadrum(int absTick, out int days)
		{
			days = 0;
			if (!TryGetAuditLongitude(out float longitude))
			{
				return false;
			}

			int day = GenDate.DayOfQuadrum(absTick, longitude);
			days = Mathf.Max(0, 14 - day);
			return true;
		}
	}
}
