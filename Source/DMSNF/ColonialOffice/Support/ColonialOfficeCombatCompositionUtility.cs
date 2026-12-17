using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal struct ColonialOfficeCompositionRow
	{
		internal string Name;
		internal string Role;
		internal string CountRange;
		internal bool RolePending;
	}

	internal sealed class ColonialOfficeCombatCompositionCache
	{
		internal Faction Faction = null!;
		internal ColonialOfficeSupportCombatGroup Group;
		internal ColonialOfficeSupportCombatTier Tier;
		internal List<ColonialOfficeCompositionRow> Rows = null!;
	}

	/// <summary>编成概要：读 SupportCombat makers + MaxPawnCost + 采样推算数量范围。</summary>
	internal static class ColonialOfficeCombatCompositionUtility
	{
		private const int SampleCount = 32;
		private const string RolePendingToken = "[待定义]";

		internal static List<ColonialOfficeCompositionRow> GetComposition(
			Faction faction,
			ColonialOfficeSupportCombatGroup group,
			ColonialOfficeSupportCombatTier tier,
			ref ColonialOfficeCombatCompositionCache cache)
		{
			if (cache != null && cache.Faction == faction && cache.Group == group && cache.Tier == tier && cache.Rows != null)
			{
				return cache.Rows;
			}

			List<ColonialOfficeCompositionRow> rows = BuildComposition(faction, group, tier);
			if (cache == null)
			{
				cache = new ColonialOfficeCombatCompositionCache();
			}

			cache.Faction = faction;
			cache.Group = group;
			cache.Tier = tier;
			cache.Rows = rows;
			return rows;
		}

		internal static void InvalidateCache(ref ColonialOfficeCombatCompositionCache cache)
		{
			cache = null!;
		}

		private static List<ColonialOfficeCompositionRow> BuildComposition(Faction faction, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			var rows = new List<ColonialOfficeCompositionRow>();
			if (faction == null)
			{
				rows.Add(EmptyRow());
				return rows;
			}

			PawnGroupKindDef kind = ColonialOfficeMilitaryAidUtility.ResolveGroupKindDef(group);
			if (kind == null)
			{
				rows.Add(EmptyRow());
				return rows;
			}

			float probe = ColonialOfficeSupportCombatTierUtility.GetProbePoints(tier);
			PawnGroupMakerParms probeParms = new PawnGroupMakerParms
			{
				faction = faction,
				groupKind = kind,
				points = probe
			};
			if (!PawnGroupMakerUtility.TryGetRandomPawnGroupMaker(probeParms, out PawnGroupMaker maker) || maker?.options == null || maker.options.Count == 0)
			{
				rows.Add(EmptyRow());
				return rows;
			}

			FloatRange pointsRange = ColonialOfficeSupportCombatTierUtility.GetPointsRange(tier);
			float minPoints = pointsRange.min;
			float maxPoints = pointsRange.max;

			for (int i = 0; i < maker.options.Count; i++)
			{
				PawnGenOption option = maker.options[i];
				if (option?.kind == null)
				{
					continue;
				}

				float maxCostMin = PawnGroupMakerUtility.MaxPawnCost(faction, minPoints, null, kind);
				float maxCostMax = PawnGroupMakerUtility.MaxPawnCost(faction, maxPoints, null, kind);
				if (option.Cost > maxCostMin && option.Cost > maxCostMax)
				{
					continue;
				}

				string role = ResolveRoleKeyed(group, kind, i);
				bool rolePending = role.NullOrEmpty() || role == RolePendingToken || role == "[TBD]";
				if (rolePending)
				{
					role = RolePendingToken;
				}

				CountRangeForKind(faction, group, kind, maker.options, option.kind, minPoints, maxPoints, out int countMin, out int countMax);
				string countStr = FormatCountRange(countMin, countMax);

				rows.Add(new ColonialOfficeCompositionRow
				{
					Name = option.kind.LabelCap,
					Role = role,
					CountRange = countStr,
					RolePending = rolePending
				});
			}

			if (rows.Count == 0)
			{
				rows.Add(EmptyRow());
			}

			return rows;
		}

		private static ColonialOfficeCompositionRow EmptyRow()
		{
			return new ColonialOfficeCompositionRow
			{
				Name = "DMSNF_ColonialOffice_Support_CompGroup_TableEmpty".Translate(),
				Role = string.Empty,
				CountRange = string.Empty,
				RolePending = false
			};
		}

		private static string ResolveRoleKeyed(ColonialOfficeSupportCombatGroup group, PawnGroupKindDef kind, int entryIndex)
		{
			string rolePrefix;
			switch (group)
			{
				case ColonialOfficeSupportCombatGroup.Assault:
					rolePrefix = "Assault";
					break;
				case ColonialOfficeSupportCombatGroup.DragoonSweep:
					rolePrefix = kind != null && kind.defName == "DMS_SupportCombat_DragoonSweep_Fallback"
						? "MobileFb"
						: "Mobile";
					break;
				case ColonialOfficeSupportCombatGroup.Heavy:
					rolePrefix = "Heavy";
					break;
				default:
					rolePrefix = "Line";
					break;
			}

			string key = "DMSNF_ColonialOffice_Support_CompGroup_" + rolePrefix + "_Entry_" + entryIndex + "_Role";
			string translated = key.Translate();
			if (translated == key || translated.NullOrEmpty())
			{
				return RolePendingToken;
			}

			return translated;
		}

		private static void CountRangeForKind(
			Faction faction,
			ColonialOfficeSupportCombatGroup group,
			PawnGroupKindDef kind,
			List<PawnGenOption> options,
			PawnKindDef targetKind,
			float minPoints,
			float maxPoints,
			out int countMin,
			out int countMax)
		{
			countMin = int.MaxValue;
			countMax = 0;
			int baseSeed = Gen.HashCombineInt(faction.GetHashCode(), Gen.HashCombineInt((int)group, targetKind.defName.GetHashCode()));

			SampleCounts(faction, kind, options, targetKind, minPoints, baseSeed, out int minAtLow, out int maxAtLow);
			SampleCounts(faction, kind, options, targetKind, maxPoints, baseSeed + 1000, out int minAtHigh, out int maxAtHigh);

			countMin = Mathf.Min(minAtLow, minAtHigh);
			countMax = Mathf.Max(maxAtLow, maxAtHigh);
			if (countMin == int.MaxValue)
			{
				countMin = 0;
			}
		}

		private static void SampleCounts(
			Faction faction,
			PawnGroupKindDef kind,
			List<PawnGenOption> options,
			PawnKindDef targetKind,
			float points,
			int seedBase,
			out int minCount,
			out int maxCount)
		{
			minCount = int.MaxValue;
			maxCount = 0;
			PawnGroupMakerParms parms = new PawnGroupMakerParms
			{
				faction = faction,
				groupKind = kind,
				points = points
			};

			for (int s = 0; s < SampleCount; s++)
			{
				Rand.PushState(Gen.HashCombineInt(seedBase, s));
				int n = 0;
				foreach (PawnGenOptionWithXenotype item in PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints(points, options, parms))
				{
					if (item.Option.kind == targetKind)
					{
						n++;
					}
				}

				Rand.PopState();
				if (n < minCount)
				{
					minCount = n;
				}

				if (n > maxCount)
				{
					maxCount = n;
				}
			}

			if (minCount == int.MaxValue)
			{
				minCount = 0;
			}
		}

		private static string FormatCountRange(int min, int max)
		{
			if (min <= 0 && max <= 0)
			{
				return "0";
			}

			if (min == max)
			{
				return min.ToString();
			}

			return min + "~" + max;
		}
	}
}
