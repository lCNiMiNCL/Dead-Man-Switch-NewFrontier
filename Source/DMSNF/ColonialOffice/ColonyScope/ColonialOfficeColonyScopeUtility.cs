using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ColonialOfficeColonyScopeUtility
	{
		private static readonly List<int> AuditScopeFingerprintScratch = new List<int>();
		private static readonly List<int> PlayerSettlementFingerprintScratch = new List<int>();

		/// <summary>玩家定居点 Map uniqueID（排序后哈希），供顶栏 <c>playerHomeMapsCache</c> 刷新节流。</summary>
		internal static int ComputePlayerSettlementMapsFingerprint()
		{
			unchecked
			{
				int fp = 17;
				if (Find.Maps == null)
				{
					return fp;
				}

				PlayerSettlementFingerprintScratch.Clear();
				for (int i = 0; i < Find.Maps.Count; i++)
				{
					Map map = Find.Maps[i];
					if (map?.Parent is Settlement st && st.Faction == Faction.OfPlayer)
					{
						PlayerSettlementFingerprintScratch.Add(map.uniqueID);
					}
				}

				PlayerSettlementFingerprintScratch.Sort();
				for (int i = 0; i < PlayerSettlementFingerprintScratch.Count; i++)
				{
					fp = fp * 31 + PlayerSettlementFingerprintScratch[i];
				}

				return fp;
			}
		}

		/// <summary>主基地 + 已勾选附属地图 ID（排序后哈希），供特许采办库存 UI 缓存失效。</summary>
		internal static int ComputeAuditScopeFingerprint()
		{
			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			if (scope == null)
			{
				return Find.CurrentMap?.uniqueID ?? -1;
			}

			unchecked
			{
				int fp = scope.PrimaryAuditMapUniqueId;
				AuditScopeFingerprintScratch.Clear();
				IReadOnlyList<int> annexIds = scope.AnnexMapUniqueIds;
				for (int i = 0; i < annexIds.Count; i++)
				{
					int id = annexIds[i];
					if (id != scope.PrimaryAuditMapUniqueId)
					{
						AuditScopeFingerprintScratch.Add(id);
					}
				}

				AuditScopeFingerprintScratch.Sort();
				for (int i = 0; i < AuditScopeFingerprintScratch.Count; i++)
				{
					fp = fp * 31 + AuditScopeFingerprintScratch[i];
				}

				return fp;
			}
		}

		internal static Map ResolveMap(int uniqueId)
		{
			if (uniqueId < 0 || Find.Maps == null)
			{
				return null!;
			}

			for (int i = 0; i < Find.Maps.Count; i++)
			{
				Map map = Find.Maps[i];
				if (map != null && map.uniqueID == uniqueId)
				{
					return map;
				}
			}

			return null!;
		}

		internal static bool MapExists(int uniqueId)
		{
			return ResolveMap(uniqueId) != null;
		}

		internal static void RefreshPlayerSettlementMaps(List<Map> into)
		{
			into.Clear();
			if (Find.Maps == null)
			{
				return;
			}

			for (int i = 0; i < Find.Maps.Count; i++)
			{
				Map map = Find.Maps[i];
				if (map?.Parent is Settlement st && st.Faction == Faction.OfPlayer)
				{
					into.Add(map);
				}
			}

			into.Sort((a, b) => a.uniqueID.CompareTo(b.uniqueID));
		}

		internal static bool IsPocketStyleMap(Map map)
		{
			if (map?.Parent?.def == null)
			{
				return false;
			}

			return map.Parent.def.defName == "PocketMap";
		}

		internal static string MapScopeLabel(Map map)
		{
			if (map == null)
			{
				return "—";
			}

			if (map.Parent != null)
			{
				return map.Parent.LabelCap;
			}

			return map.Biome?.LabelCap ?? ("Map " + map.uniqueID);
		}

		internal static bool HasPlayerColonyPresence(Map map)
		{
			if (map == null)
			{
				return false;
			}

			if (map.mapPawns != null)
			{
				List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
				if (colonists != null && colonists.Count > 0)
				{
					return true;
				}
			}

			List<Thing> buildings = map.listerThings?.ThingsInGroup(ThingRequestGroup.BuildingArtificial)!;
			if (buildings != null)
			{
				for (int i = 0; i < buildings.Count; i++)
				{
					if (buildings[i]?.Faction == Faction.OfPlayer)
					{
						return true;
					}
				}
			}

			return false;
		}

		internal static bool IsAnnexCandidate(Map map, Map primary)
		{
			if (map == null || map == primary)
			{
				return false;
			}

			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			if (scope != null && scope.IsAnnexIncluded(map.uniqueID))
			{
				return true;
			}

			return HasPlayerColonyPresence(map);
		}

		internal static void CollectAnnexCandidates(Map primary, List<Map> into)
		{
			into.Clear();
			if (Find.Maps == null)
			{
				return;
			}

			for (int i = 0; i < Find.Maps.Count; i++)
			{
				Map map = Find.Maps[i];
				if (IsAnnexCandidate(map, primary))
				{
					into.Add(map);
				}
			}

			into.Sort((a, b) => string.Compare(MapScopeLabel(a), MapScopeLabel(b), System.StringComparison.Ordinal));
		}

		internal static void CollectAuditScopeMaps(List<Map> into)
		{
			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			if (scope != null)
			{
				scope.CollectAuditScopeMaps(into);
				return;
			}

			into.Clear();
			if (Find.CurrentMap != null)
			{
				into.Add(Find.CurrentMap);
			}
		}

		internal static void SyncPrimaryFromSettlementIndex(List<Map> settlements, int index)
		{
			if (settlements == null || settlements.Count == 0 || index < 0 || index >= settlements.Count)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			scope?.SetPrimaryAuditMap(settlements[index]);
		}

		internal static int FindSettlementIndexForPrimary(List<Map> settlements)
		{
			if (settlements == null || settlements.Count == 0)
			{
				return 0;
			}

			GameComponent_DMSNFColonialOfficeColonyScope scope = GameComponent_DMSNFColonialOfficeColonyScope.TryGet();
			if (scope == null)
			{
				return 0;
			}

			Map primary = ResolveMap(scope.PrimaryAuditMapUniqueId);
			if (primary == null)
			{
				return 0;
			}

			for (int i = 0; i < settlements.Count; i++)
			{
				if (settlements[i] == primary)
				{
					return i;
				}
			}

			return 0;
		}
	}
}
