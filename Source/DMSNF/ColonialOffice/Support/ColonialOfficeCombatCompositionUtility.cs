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

		private sealed class KindCountRange
		{
			internal int Min = int.MaxValue;
			internal int Max;
			internal int Count;
		}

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
			float maxCostMin = PawnGroupMakerUtility.MaxPawnCost(faction, minPoints, null, kind);
			float maxCostMax = PawnGroupMakerUtility.MaxPawnCost(faction, maxPoints, null, kind);
			var countsByKind = new Dictionary<PawnKindDef, KindCountRange>();
			int baseSeed = 0;
			for (int i = 0; i < maker.options.Count; i++)
			{
				PawnGenOption option = maker.options[i];
				if (option?.kind == null || (option.Cost > maxCostMin && option.Cost > maxCostMax))
				{
					continue;
				}

				if (countsByKind.Count == 0)
				{
					// 共用首个可显示兵种原有的固定 seed，两端仍各采样 32 次。
					baseSeed = Gen.HashCombineInt(faction.GetHashCode(), Gen.HashCombineInt((int)group, option.kind.defName.GetHashCode()));
				}

				if (!countsByKind.ContainsKey(option.kind))
				{
					countsByKind.Add(option.kind, new KindCountRange());
				}
			}

			if (countsByKind.Count > 0)
			{
				SampleCounts(faction, kind, maker.options, countsByKind, minPoints, baseSeed);
				SampleCounts(faction, kind, maker.options, countsByKind, maxPoints, baseSeed + 1000);
			}

			for (int i = 0; i < maker.options.Count; i++)
			{
				PawnGenOption option = maker.options[i];
				if (option?.kind == null)
				{
					continue;
				}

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

				KindCountRange counts = countsByKind[option.kind];
				string countStr = FormatCountRange(counts.Min, counts.Max);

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

		private static void SampleCounts(
			Faction faction,
			PawnGroupKindDef kind,
			List<PawnGenOption> options,
			Dictionary<PawnKindDef, KindCountRange> countsByKind,
			float points,
			int seedBase)
		{
			PawnGroupMakerParms parms = new PawnGroupMakerParms
			{
				faction = faction,
				groupKind = kind,
				points = points
			};

			for (int s = 0; s < SampleCount; s++)
			{
				foreach (KindCountRange counts in countsByKind.Values)
				{
					counts.Count = 0;
				}

				Rand.PushState(Gen.HashCombineInt(seedBase, s));
				try
				{
					foreach (PawnGenOptionWithXenotype item in PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints(points, options, parms))
					{
						if (item.Option.kind != null && countsByKind.TryGetValue(item.Option.kind, out KindCountRange? counts) && counts != null)
						{
							counts.Count++;
						}
					}
				}
				finally
				{
					Rand.PopState();
				}

				// 每份完整编队样本同时统计所有兵种，未抽中的兵种也记录零。
				foreach (KindCountRange counts in countsByKind.Values)
				{
					counts.Min = Mathf.Min(counts.Min, counts.Count);
					counts.Max = Mathf.Max(counts.Max, counts.Count);
				}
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
