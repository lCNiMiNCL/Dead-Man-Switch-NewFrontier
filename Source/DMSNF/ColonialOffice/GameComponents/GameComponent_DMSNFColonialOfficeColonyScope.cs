using System.Collections.Generic;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 殖民办公室「现场评定范围」：一个主定居点地图 + 玩家勾选的附加地图（口袋图/地下室等）。
	/// CPCB 证照仍为全局 <see cref="GameComponent_DMSNFColonialOfficeCpcbQualifications"/>；本组件只决定条件检测聚合哪些 <see cref="Map"/>。
	/// </summary>
	public sealed class GameComponent_DMSNFColonialOfficeColonyScope : GameComponent
	{
		private int primaryAuditMapUniqueId = -1;

		private List<int> annexMapUniqueIds = new List<int>();

		private bool hasSeenIndustrialAuditBaseIntro;

		public GameComponent_DMSNFColonialOfficeColonyScope(Game game)
		{
		}

		internal static GameComponent_DMSNFColonialOfficeColonyScope TryGet()
		{
			return Current.Game?.GetComponent<GameComponent_DMSNFColonialOfficeColonyScope>()!;
		}

		internal int PrimaryAuditMapUniqueId => primaryAuditMapUniqueId;

		internal IReadOnlyList<int> AnnexMapUniqueIds => annexMapUniqueIds;

		internal bool HasSeenIndustrialAuditBaseIntro => hasSeenIndustrialAuditBaseIntro;

		internal void MarkIndustrialAuditBaseIntroSeen()
		{
			hasSeenIndustrialAuditBaseIntro = true;
		}

		internal void SetPrimaryAuditMap(Map map)
		{
			if (map == null)
			{
				return;
			}

			primaryAuditMapUniqueId = map.uniqueID;
			annexMapUniqueIds.Remove(primaryAuditMapUniqueId);
		}

		internal bool IsAnnexIncluded(int mapUniqueId)
		{
			return annexMapUniqueIds.Contains(mapUniqueId);
		}

		internal void SetAnnexIncluded(int mapUniqueId, bool included)
		{
			if (mapUniqueId == primaryAuditMapUniqueId)
			{
				return;
			}

			if (included)
			{
				if (!annexMapUniqueIds.Contains(mapUniqueId))
				{
					annexMapUniqueIds.Add(mapUniqueId);
				}
			}
			else
			{
				annexMapUniqueIds.Remove(mapUniqueId);
			}
		}

		internal void PruneAnnexIds()
		{
			for (int i = annexMapUniqueIds.Count - 1; i >= 0; i--)
			{
				if (!ColonialOfficeColonyScopeUtility.MapExists(annexMapUniqueIds[i]))
				{
					annexMapUniqueIds.RemoveAt(i);
				}
			}
		}

		internal void CollectAuditScopeMaps(List<Map> into)
		{
			into.Clear();
			Map primary = ColonialOfficeColonyScopeUtility.ResolveMap(primaryAuditMapUniqueId);
			if (primary != null)
			{
				into.Add(primary);
			}

			PruneAnnexIds();
			for (int i = 0; i < annexMapUniqueIds.Count; i++)
			{
				Map annex = ColonialOfficeColonyScopeUtility.ResolveMap(annexMapUniqueIds[i]);
				if (annex != null && annex != primary && !into.Contains(annex))
				{
					into.Add(annex);
				}
			}

			if (into.Count == 0 && Find.CurrentMap != null)
			{
				into.Add(Find.CurrentMap);
			}
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref primaryAuditMapUniqueId, "dmsnfAuditPrimaryMapId", -1);
			Scribe_Collections.Look(ref annexMapUniqueIds, "dmsnfAuditAnnexMapIds", LookMode.Value);
			Scribe_Values.Look(ref hasSeenIndustrialAuditBaseIntro, "dmsnfSeenAuditBaseIntro", false);
			if (annexMapUniqueIds == null)
			{
				annexMapUniqueIds = new List<int>();
			}
		}
	}
}
