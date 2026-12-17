using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 机动打击支队生成与编成预览：绕过原版「最贵单位权重曲线」。
	/// </summary>
	[HarmonyPatch(typeof(PawnGroupMakerUtility), nameof(PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints))]
	internal static class HarmonyPatch_ChoosePawnGenOptionsByPoints_ColonialOfficeFair
	{
		internal static bool Prefix(
			float pointsTotal,
			List<PawnGenOption> options,
			PawnGroupMakerParms groupParms,
			ref IEnumerable<PawnGenOptionWithXenotype> __result)
		{
			if (!ColonialOfficeFairPawnGroupFill.UsesFairFill(groupParms?.groupKind!))
			{
				return true;
			}

			__result = ColonialOfficeFairPawnGroupFill.ChoosePawnGenOptionsByPoints(pointsTotal, options, groupParms!);
			return false;
		}
	}
}
