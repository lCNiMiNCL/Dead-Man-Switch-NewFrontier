using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 殖民办公室制作记录：追踪玩家派系全局累计制作数（按 ThingDef + 品质），用于 CPCB 资质评定条件。
	/// </summary>
	public sealed class GameComponent_DMSNFColonialOfficeCraftingHistory : GameComponent
	{
		private Dictionary<string, CraftingRecord> craftingRecords = new Dictionary<string, CraftingRecord>();
		private bool transportPodLaunched;
		private int craftingVersion;

		public GameComponent_DMSNFColonialOfficeCraftingHistory(Game game)
		{
		}

		internal static GameComponent_DMSNFColonialOfficeCraftingHistory TryGet()
		{
			return Current.Game?.GetComponent<GameComponent_DMSNFColonialOfficeCraftingHistory>()!;
		}

		/// <summary>制作记录版本号（每次 RecordCrafted 递增），供条件缓存指纹失效。</summary>
		internal int CraftingVersion => craftingVersion;

		/// <summary>是否已发射过运输仓（全局历史）。</summary>
		internal bool HasTransportPodLaunched => transportPodLaunched;

		/// <summary>记录运输仓发射（由 Harmony Patch 调用）。</summary>
		internal void MarkTransportPodLaunched()
		{
			if (!transportPodLaunched)
			{
				transportPodLaunched = true;
			}
		}

		/// <summary>记录一次制作完成（由 Harmony Patch 调用）。</summary>
		internal void RecordCrafted(string defName, QualityCategory? quality)
		{
			RecordCrafted(defName, quality, 1);
		}

		/// <summary>记录一次制作完成（由 Harmony Patch 调用）；count 为本次产物实际件数/堆叠数。</summary>
		internal void RecordCrafted(string defName, QualityCategory? quality, int count)
		{
			if (defName.NullOrEmpty() || count < 1)
			{
				return;
			}

			if (!craftingRecords.TryGetValue(defName, out CraftingRecord rec))
			{
				rec = new CraftingRecord();
			}

			rec.totalCrafted += count;

			if (quality.HasValue)
			{
				if (quality.Value >= QualityCategory.Normal)
				{
					rec.qualifiedCount += count;
				}
				else
				{
					rec.unqualifiedCount += count;
				}
			}
			else
			{
				// 无品质的物品（如医药、零部件、CE 弹药），全部视为达标
				rec.qualifiedCount += count;
			}

			craftingRecords[defName] = rec;

			unchecked
			{
				craftingVersion++;
			}
		}

		/// <summary>获取指定 ThingDef 的累计制作记录。</summary>
		internal CraftingRecord GetCraftingRecord(string defName)
		{
			if (defName.NullOrEmpty() || !craftingRecords.TryGetValue(defName, out CraftingRecord rec))
			{
				return default;
			}

			return rec;
		}

		public override void ExposeData()
		{
			base.ExposeData();

			List<string> defNames = new List<string>();
			List<int> totalCounts = new List<int>();
			List<int> qualifiedCounts = new List<int>();
			List<int> unqualifiedCounts = new List<int>();

			if (Scribe.mode == LoadSaveMode.Saving)
			{
				foreach (KeyValuePair<string, CraftingRecord> kv in craftingRecords)
				{
					defNames.Add(kv.Key);
					totalCounts.Add(kv.Value.totalCrafted);
					qualifiedCounts.Add(kv.Value.qualifiedCount);
					unqualifiedCounts.Add(kv.Value.unqualifiedCount);
				}
			}

			Scribe_Collections.Look(ref defNames, "dmsnfCraftingDefNames", LookMode.Value);
			Scribe_Collections.Look(ref totalCounts, "dmsnfCraftingTotalCounts", LookMode.Value);
			Scribe_Collections.Look(ref qualifiedCounts, "dmsnfCraftingQualifiedCounts", LookMode.Value);
			Scribe_Collections.Look(ref unqualifiedCounts, "dmsnfCraftingUnqualifiedCounts", LookMode.Value);
			Scribe_Values.Look(ref transportPodLaunched, "dmsnfTransportPodLaunched", false);
			Scribe_Values.Look(ref craftingVersion, "dmsnfCraftingVersion", 0);

			// Value lists are restored in LoadingVars; PostLoadInit must preserve the loaded dictionary.
			if (Scribe.mode == LoadSaveMode.LoadingVars)
			{
				craftingRecords = new Dictionary<string, CraftingRecord>();
				if (defNames != null && totalCounts != null)
				{
					int count = defNames.Count;
					for (int i = 0; i < count; i++)
					{
						if (i >= totalCounts.Count)
						{
							break;
						}

						CraftingRecord rec = new CraftingRecord
						{
							totalCrafted = totalCounts[i],
							qualifiedCount = (qualifiedCounts != null && i < qualifiedCounts.Count) ? qualifiedCounts[i] : 0,
							unqualifiedCount = (unqualifiedCounts != null && i < unqualifiedCounts.Count) ? unqualifiedCounts[i] : 0
						};
						craftingRecords[defNames[i]] = rec;
					}
				}
			}
		}
	}

	/// <summary>某 ThingDef 的累计制作记录。</summary>
	internal struct CraftingRecord
	{
		internal int totalCrafted;
		internal int qualifiedCount;   // 品质达标（≥Normal）或无品质物品
		internal int unqualifiedCount; // 品质未达标（<Normal），仅品质物品有效
	}
}
