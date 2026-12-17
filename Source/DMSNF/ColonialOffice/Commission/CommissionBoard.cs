using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 殖民办公室委托板：定期刷新可发布任务配方；发布时写入 <see cref="QuestManager"/>。
	/// </summary>
	public sealed class CommissionBoard : WorldComponent
	{
		private const int SlotsPerRefresh = 3;

		private const int MaxAttemptsPerSlot = 28;

		private List<CommissionEntry> entries = new List<CommissionEntry>();

		// 正数表示已安排过刷新；空板仍须等待该期限，非正数才需要首次初始化。
		private int nextRefreshAbsTick;

		private int nextEntryUid = 1;

		/// <summary>供 UI 做刷新脉冲；不存档。</summary>
		internal float LastRefreshCompletedRealtime { get; private set; } = -1f;

		internal int CachedCountdownForAbs = int.MinValue;

		internal string CachedCountdownLabel = string.Empty;

		public CommissionBoard(World world)
			: base(world)
		{
		}

		internal static CommissionBoard TryGet()
		{
			return Find.World?.GetComponent<CommissionBoard>()!;
		}

		public override void FinalizeInit(bool fromLoad)
		{
			base.FinalizeInit(fromLoad);
			ValidateEntries();
			// 加载时此阶段地图尚未恢复，首次填充和到期刷新统一留给地图可用后的 tick。
		}

		public override void WorldComponentTick()
		{
			base.WorldComponentTick();
			if (!TryGetStableTicksAbs(out int abs))
			{
				return;
			}

			if (nextRefreshAbsTick > 0 && abs < nextRefreshAbsTick)
			{
				return;
			}

			if (ResolveRefreshMap() == null)
			{
				return;
			}

			if (nextRefreshAbsTick <= 0 && entries.Count > 0)
			{
				// 旧存档缺少期限但已有委托时保留条目，只补建七日刷新期限。
				nextRefreshAbsTick = abs + GenDate.TicksPerDay * 7;
				CachedCountdownForAbs = int.MinValue;
			}
			else
			{
				RefreshBoard();
			}
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Collections.Look(ref entries, "entries", LookMode.Deep);
			Scribe_Values.Look(ref nextRefreshAbsTick, "nextRefreshAbs", 0);
			Scribe_Values.Look(ref nextEntryUid, "nextUid", 1);
			if (entries == null)
			{
				entries = new List<CommissionEntry>();
			}
		}

		internal IReadOnlyList<CommissionEntry> Entries => entries;

		internal int NextRefreshAbsTick => nextRefreshAbsTick;

		internal void MaybeUpdateCountdownCache()
		{
			if (!TryGetStableTicksAbs(out int abs))
			{
				return;
			}

			if (abs == CachedCountdownForAbs)
			{
				return;
			}

			CachedCountdownForAbs = abs;
			int remaining = Mathf.Max(0, nextRefreshAbsTick - abs);
			CachedCountdownLabel = remaining.ToStringTicksToPeriod(allowSeconds: false, shortForm: true, canUseDecimals: false);
		}

		internal float RefreshHeaderPulse01()
		{
			if (LastRefreshCompletedRealtime < 0f)
			{
				return 0f;
			}

			float dt = Time.realtimeSinceStartup - LastRefreshCompletedRealtime;
			if (dt >= 1f)
			{
				return 0f;
			}

			return Mathf.Abs(Mathf.Sin(dt * Mathf.PI * 2f));
		}

		internal void RemoveEntry(CommissionEntry e)
		{
			entries.Remove(e);
		}

		internal int IndexOfEntry(CommissionEntry e)
		{
			return entries.IndexOf(e);
		}

		internal bool HasEntry(CommissionEntry e)
		{
			return entries.Contains(e);
		}

		internal bool TryPublishCommission(CommissionEntry e)
		{
			if (e == null || !entries.Contains(e))
			{
				return false;
			}

			QuestScriptDef script = DefDatabase<QuestScriptDef>.GetNamedSilentFail(e.ScriptDefName);
			if (script == null)
			{
				Messages.Message("DMSNF_ColonialOffice_Tasks_PublishMissingDef".Translate(e.ScriptDefName), MessageTypeDefOf.RejectInput, historical: false);
				return false;
			}

			if (!TryBuildSlateForPublish(e, script, out Slate slate, out IIncidentTarget target, out string failKeyed))
			{
				if (!failKeyed.NullOrEmpty())
				{
					Messages.Message(failKeyed.Translate(), MessageTypeDefOf.RejectInput, historical: false);
				}

				return false;
			}

			if (!script.CanRun(slate, target))
			{
				Messages.Message("DMSNF_ColonialOffice_DevTools_QuestCanRunFalse".Translate(script.defName), MessageTypeDefOf.RejectInput, historical: false);
				return false;
			}

			QuestManager manager = Find.QuestManager;
			if (manager == null)
			{
				throw new InvalidOperationException("Cannot publish commission without a quest manager.");
			}

			// 与原版辅助方法保持相同的生成、登记顺序，但保留引用以识别部分登记成功。
			Quest quest = RimWorld.QuestGen.QuestGen.Generate(script, slate);
			if (quest == null)
			{
				throw new InvalidOperationException($"Quest generation returned null for {script.defName}.");
			}

			try
			{
				manager.Add(quest);
			}
			finally
			{
				// Add 在后续回调前写入列表；即使回调、派系注入或通知失败，也不能重发。
				if (manager.Contains(quest))
				{
					entries.Remove(e);
				}
			}

			if (!manager.Contains(quest))
			{
				throw new InvalidOperationException($"Quest {quest.id} was not registered for commission {e.UniqueId}.");
			}
			bool mayInjectDmsForOffice = (e.Kind == CommissionKind.BanditCamp || e.Kind == CommissionKind.RoyalArmyOffered || e.Kind == CommissionKind.PollutionDump)
				&& !ColonialOfficeArmyOfferedRoyaltyQuestSpawn.UsesVanillaPatronOnly(e.ScriptDefName);
			if (mayInjectDmsForOffice && DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dms))
			{
				ColonialOfficeArmyOfferedVanillaQuestSpawn.EnsureDmsArmyInvolvedForOffice(quest, dms);
			}

			if (!quest.hidden && quest.root != null && quest.root.sendAvailableLetter)
			{
				QuestUtility.SendLetterQuestAvailable(quest);
			}

			return true;
		}

		private void ValidateEntries()
		{
			for (int i = entries.Count - 1; i >= 0; i--)
			{
				CommissionEntry e = entries[i];
				if (string.IsNullOrEmpty(e.ScriptDefName))
				{
					entries.RemoveAt(i);
					continue;
				}

				if (DefDatabase<QuestScriptDef>.GetNamedSilentFail(e.ScriptDefName) == null)
				{
					entries.RemoveAt(i);
					continue;
				}

				if (e.Kind == CommissionKind.Promotion)
				{
					entries.RemoveAt(i);
					continue;
				}

				if (e.Kind == CommissionKind.RoyalArmyOffered && !ColonialOfficeArmyOfferedRoyaltyQuestSpawn.IsCuratedRoyalDefName(e.ScriptDefName))
				{
					entries.RemoveAt(i);
					continue;
				}

				if (e.Kind == CommissionKind.PollutionDump && e.ScriptDefName != ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump)
				{
					entries.RemoveAt(i);
					continue;
				}
			}
		}

		internal void DevForceRefreshBoard()
		{
			if (!TryGetStableTicksAbs(out int abs))
			{
				return;
			}

			nextRefreshAbsTick = abs + GenDate.TicksPerDay * 7;
			LastRefreshCompletedRealtime = Time.realtimeSinceStartup;
			CachedCountdownForAbs = int.MinValue;
			RefillEntriesCore();
		}

		/// <summary>开发者：向「任务承接」委托板左侧列表追加一条可发布配方（不直接生成原版任务）。</summary>
		internal bool DevTryAppendCommissionEntry(QuestScriptDef script, float threatPoints, CommissionKind kind, out string failKeyed)
		{
			failKeyed = null!;
			if (script == null)
			{
				failKeyed = "DMSNF_ColonialOffice_DevTools_QuestMissingDef";
				return false;
			}

			if (kind == CommissionKind.RoyalArmyOffered && !ColonialOfficeArmyOfferedRoyaltyQuestSpawn.IsCuratedRoyalDefName(script.defName))
			{
				failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
				return false;
			}

			if (kind == CommissionKind.PollutionDump && script.defName != ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump)
			{
				failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
				return false;
			}

			Map probeMap = ResolveRefreshMap();
			IIncidentTarget target = probeMap ?? (IIncidentTarget)ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
			switch (kind)
			{
				case CommissionKind.Document:
				{
					Slate slate = new Slate();
					ColonialOfficeDevQuestSpawn.GetSlateValuesForPoints(script, slate, threatPoints);
					slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
					if (!script.CanRun(slate, target))
					{
						failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
						return false;
					}

					break;
				}

				case CommissionKind.BanditCamp:
				{
					if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out string banditFail))
					{
						failKeyed = banditFail;
						return false;
					}

					Slate slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildBanditCampSlate(script, threatPoints, probeOnly: true, probeMap!);
					if (!script.CanRun(slate, target))
					{
						failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
						return false;
					}

					break;
				}

				case CommissionKind.RoyalArmyOffered:
				{
					if (!ModLister.CheckRoyalty("Colonial office dev commission append"))
					{
						failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
						return false;
					}

					if (!ColonialOfficeArmyOfferedRoyaltyQuestSpawn.UsesVanillaPatronOnly(script.defName))
					{
						if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out string royalFail))
						{
							failKeyed = royalFail;
							return false;
						}
					}

					if (!ColonialOfficeArmyOfferedRoyaltyQuestSpawn.TryProbeCanRun(script, threatPoints, probeMap!))
					{
						failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
						return false;
					}

					break;
				}

				case CommissionKind.PollutionDump:
				{
					if (!ModLister.CheckBiotech("Colonial office dev commission append PollutionDump"))
					{
						failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
						return false;
					}

					Slate slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildPollutionDumpSlate(script, threatPoints, probeOnly: true, probeMap!);
					if (!script.CanRun(slate, target))
					{
						failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
						return false;
					}

					break;
				}

				default:
					failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
					return false;
			}

			int seedBase = TryGetStableTicksAbs(out int abs) ? abs : world.ConstantRandSeed;
			int seed = Gen.HashCombineInt(seedBase, Gen.HashCombineInt(nextEntryUid, Gen.HashCombineInt(script.defName.GetHashCode(), Mathf.RoundToInt(threatPoints))));
			entries.Add(new CommissionEntry
			{
				UniqueId = nextEntryUid++,
				ScriptDefName = script.defName,
				Kind = kind,
				ThreatPoints = threatPoints,
				Seed = seed,
				MapTile = probeMap?.Tile ?? PlanetTile.Invalid,
				MapUniqueId = probeMap?.uniqueID ?? -1
			});
			return true;
		}

		private void RefreshBoard()
		{
			if (!TryGetStableTicksAbs(out int abs))
			{
				return;
			}

			nextRefreshAbsTick = abs + GenDate.TicksPerDay * 7;
			LastRefreshCompletedRealtime = Time.realtimeSinceStartup;
			CachedCountdownForAbs = int.MinValue;
			RefillEntriesCore();
		}

		private void RefillEntriesCore()
		{
			entries.Clear();
			List<CommissionKind> pool = BuildKindPool();
			if (pool.Count == 0)
			{
				return;
			}

			Map map = ResolveRefreshMap();
			int absBase = TryGetStableTicksAbs(out int absSeed) ? absSeed : world.ConstantRandSeed;
			for (int slot = 0; slot < SlotsPerRefresh; slot++)
			{
				for (int attempt = 0; attempt < MaxAttemptsPerSlot; attempt++)
				{
					int seed = Gen.HashCombineInt(absBase, Gen.HashCombineInt(slot, Gen.HashCombineInt(attempt, this.world.GetHashCode())));
					Rand.PushState(seed);
					CommissionKind kind;
					try
					{
						kind = pool[Rand.RangeInclusive(0, pool.Count - 1)];
					}
					finally
					{
						Rand.PopState();
					}

					if (TryCreateEntryForKind(kind, map, seed, out CommissionEntry created))
					{
						entries.Add(created);
						break;
					}
				}
			}
		}

		private static Map ResolveRefreshMap()
		{
			// 世界初始化早于地图列表就绪时，不访问依赖 Find.Maps 的属性。
			return Find.Maps == null ? null! : (Find.AnyPlayerHomeMap ?? Find.CurrentMap);
		}

		private List<CommissionKind> BuildKindPool()
		{
			List<CommissionKind> pool = new List<CommissionKind>();
			if (DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeDevQuestSpawn.QuestDefProcessDocuments) != null)
			{
				pool.Add(CommissionKind.Document);
			}

			if (DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefBanditCamp) != null)
			{
				pool.Add(CommissionKind.BanditCamp);
			}

			if (ModLister.CheckBiotech("Colonial office commission PollutionDump")
				&& DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump) != null)
			{
				pool.Add(CommissionKind.PollutionDump);
			}

			if (ColonialOfficeArmyOfferedRoyaltyQuestSpawn.ResolvedRoyalAutomaticBoardDefNames().Any())
			{
				pool.Add(CommissionKind.RoyalArmyOffered);
			}

			return pool;
		}

		private bool TryCreateRoyalArmyEntry(float pts, Map map, int seed, out CommissionEntry created)
		{
			created = null!;
			List<string> names = ColonialOfficeArmyOfferedRoyaltyQuestSpawn.ResolvedRoyalAutomaticBoardDefNames().ToList();
			if (names.Count == 0)
			{
				return false;
			}

			int idx = Mathf.Abs(Gen.HashCombineInt(seed, 0x7E11C001)) % names.Count;
			string pick = names[idx];
			QuestScriptDef script = DefDatabase<QuestScriptDef>.GetNamedSilentFail(pick);
			if (script == null)
			{
				return false;
			}

			if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out _))
			{
				return false;
			}

			if (!ColonialOfficeArmyOfferedRoyaltyQuestSpawn.TryProbeCanRun(script, pts, map))
			{
				return false;
			}

			created = new CommissionEntry
			{
				UniqueId = nextEntryUid++,
				ScriptDefName = pick,
				Kind = CommissionKind.RoyalArmyOffered,
				ThreatPoints = pts,
				Seed = seed,
				MapTile = map?.Tile ?? PlanetTile.Invalid,
				MapUniqueId = map?.uniqueID ?? -1
			};
			return true;
		}

		private bool TryCreateEntryForKind(CommissionKind kind, Map map, int seed, out CommissionEntry created)
		{
			created = null!;
			List<float> pointOptions = DebugActionsUtility.PointsOptions(extended: false).ToList();
			if (pointOptions.Count == 0)
			{
				return false;
			}

			Rand.PushState(seed);
			float pts;
			try
			{
				pts = pointOptions[Rand.RangeInclusive(0, pointOptions.Count - 1)];
			}
			finally
			{
				Rand.PopState();
			}

			switch (kind)
			{
				case CommissionKind.Document:
					return TryCreateDocumentEntry(pts, map, seed, out created);
				case CommissionKind.BanditCamp:
					return TryCreateBanditEntry(pts, map, seed, out created);
				case CommissionKind.PollutionDump:
					return TryCreatePollutionDumpEntry(pts, map, seed, out created);
				case CommissionKind.RoyalArmyOffered:
					return TryCreateRoyalArmyEntry(pts, map, seed, out created);
				default:
					return false;
			}
		}

		private bool TryCreateDocumentEntry(float pts, Map map, int seed, out CommissionEntry created)
		{
			created = null!;
			QuestScriptDef script = DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeDevQuestSpawn.QuestDefProcessDocuments);
			if (script == null)
			{
				return false;
			}

			Slate slate = new Slate();
			ColonialOfficeDevQuestSpawn.GetSlateValuesForPoints(script, slate, pts);
			slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
			IIncidentTarget target = ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
			if (!script.CanRun(slate, target))
			{
				return false;
			}

			created = new CommissionEntry
			{
				UniqueId = nextEntryUid++,
				ScriptDefName = script.defName,
				Kind = CommissionKind.Document,
				ThreatPoints = pts,
				Seed = seed,
				MapTile = map?.Tile ?? PlanetTile.Invalid,
				MapUniqueId = map?.uniqueID ?? -1
			};
			return true;
		}

		private bool TryCreateBanditEntry(float pts, Map map, int seed, out CommissionEntry created)
		{
			created = null!;
			QuestScriptDef script = DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefBanditCamp);
			if (script == null)
			{
				return false;
			}

			if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out _))
			{
				return false;
			}

			Slate slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildBanditCampSlate(script, pts, probeOnly: true, map);
			IIncidentTarget target = map ?? (IIncidentTarget)ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
			if (!script.CanRun(slate, target))
			{
				return false;
			}

			created = new CommissionEntry
			{
				UniqueId = nextEntryUid++,
				ScriptDefName = script.defName,
				Kind = CommissionKind.BanditCamp,
				ThreatPoints = pts,
				Seed = seed,
				MapTile = map?.Tile ?? PlanetTile.Invalid,
				MapUniqueId = map?.uniqueID ?? -1
			};
			return true;
		}

		private bool TryCreatePollutionDumpEntry(float pts, Map map, int seed, out CommissionEntry created)
		{
			created = null!;
			if (!ModLister.CheckBiotech("Colonial office commission PollutionDump"))
			{
				return false;
			}

			QuestScriptDef script = DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump);
			if (script == null)
			{
				return false;
			}

			Slate slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildPollutionDumpSlate(script, pts, probeOnly: true, map);
			IIncidentTarget target = map ?? (IIncidentTarget)ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
			if (!script.CanRun(slate, target))
			{
				return false;
			}

			created = new CommissionEntry
			{
				UniqueId = nextEntryUid++,
				ScriptDefName = script.defName,
				Kind = CommissionKind.PollutionDump,
				ThreatPoints = pts,
				Seed = seed,
				MapTile = map?.Tile ?? PlanetTile.Invalid,
				MapUniqueId = map?.uniqueID ?? -1
			};
			return true;
		}

		private static Map MapForEntry(CommissionEntry entry)
		{
			if (Find.Maps == null || entry.MapUniqueId < 0)
			{
				return null!;
			}

			// 唯一 ID 才是地图身份；地图迁移后 Tile 可变，不能凭旧格号选另一张地图。
			for (int i = 0; i < Find.Maps.Count; i++)
			{
				Map map = Find.Maps[i];
				if (map.uniqueID == entry.MapUniqueId)
				{
					return map;
				}
			}

			return null!;
		}

		/// <summary>
		/// 与委托板 <see cref="TryCreateBanditEntry"/> / <see cref="TryCreatePollutionDumpEntry"/> / <see cref="TryCreateRoyalArmyEntry"/> 的 Slate 探针用图一致（<see cref="ResolveRefreshMap"/>），供开发者选单 <c>CanRun</c> 与定时刷新对齐。
		/// </summary>
		internal static Map MapForSlateProbe()
		{
			return ResolveRefreshMap();
		}

		private bool TryBuildSlateForPublish(CommissionEntry e, QuestScriptDef script, out Slate slate, out IIncidentTarget target, out string failKeyed)
		{
			slate = null!;
			target = null!;
			failKeyed = null!;
			Map sourceMap = MapForEntry(e);
			if ((e.Kind == CommissionKind.BanditCamp || e.Kind == CommissionKind.RoyalArmyOffered || e.Kind == CommissionKind.PollutionDump)
				&& sourceMap == null)
			{
				failKeyed = "DMSNF_ColonialOffice_Tasks_PublishMapUnavailable";
				return false;
			}

			switch (e.Kind)
			{
				case CommissionKind.Document:
					slate = new Slate();
					ColonialOfficeDevQuestSpawn.GetSlateValuesForPoints(script, slate, e.ThreatPoints);
					slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
					target = ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
					return true;
				case CommissionKind.BanditCamp:
					if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out string banditFail))
					{
						failKeyed = banditFail;
						return false;
					}

					slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildBanditCampSlate(script, e.ThreatPoints, probeOnly: false, sourceMap);
					target = sourceMap;
					return true;
				case CommissionKind.RoyalArmyOffered:
					if (!ColonialOfficeArmyOfferedRoyaltyQuestSpawn.UsesVanillaPatronOnly(script.defName))
					{
						if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out string royalFail))
						{
							failKeyed = royalFail;
							return false;
						}
					}

					slate = ColonialOfficeArmyOfferedRoyaltyQuestSpawn.BuildArmyPatronSlate(script, e.ThreatPoints, probeOnly: false, sourceMap);
					target = sourceMap;
					return true;
				case CommissionKind.PollutionDump:
					if (!ModLister.CheckBiotech("Colonial office publish PollutionDump"))
					{
						failKeyed = "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse";
						return false;
					}

					slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildPollutionDumpSlate(script, e.ThreatPoints, probeOnly: false, sourceMap);
					target = sourceMap;
					return true;
				default:
					return false;
			}
		}

		private static bool TryGetStableTicksAbs(out int absTicks)
		{
			absTicks = 0;
			if (Find.TickManager == null || Find.TickManager.gameStartAbsTick == 0)
			{
				return false;
			}

			absTicks = Find.TickManager.TicksAbs;
			return true;
		}
	}
}
