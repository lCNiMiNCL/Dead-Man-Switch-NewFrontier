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

		internal static float ResolveAuditLongitude()
		{
			Map map = Find.AnyPlayerHomeMap ?? Find.CurrentMap;
			if (map != null)
			{
				return Find.WorldGrid.LongLatOf(map.Tile).x;
			}

			return 0f;
		}

		internal static int ComputeQuadrumKey(int absTick)
		{
			float longitude = ResolveAuditLongitude();
			return GenDate.Year(absTick, longitude) * 10 + (int)GenDate.Quadrum(absTick, longitude);
		}

		internal static bool TryGetCurrentQuadrumKey(out int key)
		{
			key = 0;
			if (!TryGetStableTicksAbs(out int abs))
			{
				return false;
			}

			key = ComputeQuadrumKey(abs);
			return true;
		}

		internal static int DaysRemainingInQuadrum(int absTick)
		{
			float longitude = ResolveAuditLongitude();
			int day = GenDate.DayOfQuadrum(absTick, longitude);
			return Mathf.Max(0, 14 - day);
		}
	}
}
