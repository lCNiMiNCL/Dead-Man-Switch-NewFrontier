using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace DMSNF.ColonialOffice
{
	/// <summary>对齐 <see cref="FactionDialogMaker.CallForAid"/>；B1′ <c>pawnGroupKind</c> + 规模档位。</summary>
	internal static class ColonialOfficeMilitaryAidUtility
	{
		internal const int MilitaryAidCooldownTicks = 60000;

		internal const string MobileDragoonPackageId = "Aoba.DeadManSwitch.MobileDragoon";

		private static readonly Dictionary<ColonialOfficeSupportCombatGroup, string> GroupKindDefNames = new Dictionary<ColonialOfficeSupportCombatGroup, string>
		{
			{ ColonialOfficeSupportCombatGroup.Line, "DMS_SupportCombat_Line" },
			{ ColonialOfficeSupportCombatGroup.Assault, "DMS_SupportCombat_Assault" },
			{ ColonialOfficeSupportCombatGroup.DragoonSweep, "DMS_SupportCombat_DragoonSweep" },
			{ ColonialOfficeSupportCombatGroup.Heavy, "DMS_SupportCombat_Heavy" }
		};

		private const string DragoonSweepFallbackDefName = "DMS_SupportCombat_DragoonSweep_Fallback";

		internal static bool IsMobileDragoonActive => ModsConfig.IsActive(MobileDragoonPackageId);

		internal static PawnGroupKindDef ResolveGroupKindDef(ColonialOfficeSupportCombatGroup group)
		{
			if (group == ColonialOfficeSupportCombatGroup.DragoonSweep && !IsMobileDragoonActive)
			{
				return DefDatabase<PawnGroupKindDef>.GetNamedSilentFail(DragoonSweepFallbackDefName);
			}

			if (!GroupKindDefNames.TryGetValue(group, out string? defName))
			{
				return null!;
			}

			return DefDatabase<PawnGroupKindDef>.GetNamedSilentFail(defName);
		}

		internal static PawnGroupKindDef GroupToKindDef(ColonialOfficeSupportCombatGroup group) => ResolveGroupKindDef(group);

		internal static bool CanUseCombatGroup(Faction faction, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			if (group == ColonialOfficeSupportCombatGroup.Heavy && tier == ColonialOfficeSupportCombatTier.Light)
			{
				return false;
			}

			float probePoints = ColonialOfficeSupportCombatTierUtility.GetProbePoints(tier);
			return CanUseCombatGroupAtKind(faction, ResolveGroupKindDef(group), probePoints);
		}

		internal static bool CanUseCombatGroup(Faction faction, ColonialOfficeSupportCombatGroup group, float probePoints)
		{
			return CanUseCombatGroupAtKind(faction, ResolveGroupKindDef(group), probePoints);
		}

		private static bool CanUseCombatGroupAtKind(Faction faction, PawnGroupKindDef kind, float probePoints)
		{
			if (kind == null || faction == null)
			{
				return false;
			}

			PawnGroupMakerParms parms = new PawnGroupMakerParms
			{
				groupKind = kind,
				faction = faction,
				points = probePoints
			};
			return PawnGroupMakerUtility.TryGetRandomPawnGroupMaker(parms, out _);
		}

		internal static string GetCombatGroupDisabledTip()
		{
			return "DMSNF_ColonialOffice_Support_CombatGroup_DisabledTip".Translate();
		}

		internal static bool IsCombatCombinationAllowed(Faction faction, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			int permitLevel = ColonialOfficeSupportCombatPermitUtility.ResolveCurrentPermitLevel();
			if (!ColonialOfficeSupportCombatPermitUtility.IsCombinationUnlocked(permitLevel, group, tier))
			{
				return false;
			}

			return CanUseCombatGroup(faction, group, tier);
		}

		internal static string BuildCombatCombinationDisabledTip(Faction faction, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			int permitLevel = ColonialOfficeSupportCombatPermitUtility.ResolveCurrentPermitLevel();
			bool permitOk = ColonialOfficeSupportCombatPermitUtility.IsCombinationUnlocked(permitLevel, group, tier);
			bool factionOk = CanUseCombatGroup(faction, group, tier);
			if (permitOk && factionOk)
			{
				return string.Empty;
			}

			string tip = string.Empty;
			if (!permitOk)
			{
				tip = ColonialOfficeSupportCombatPermitUtility.GetLockedTip(permitLevel, group, tier);
			}

			if (!factionOk)
			{
				string factionTip = GetCombatGroupDisabledTip();
				tip = tip.NullOrEmpty() ? factionTip : tip + "\n" + factionTip;
			}

			return tip;
		}

		internal static string GroupKeyedLabel(ColonialOfficeSupportCombatGroup group)
		{
			switch (group)
			{
				case ColonialOfficeSupportCombatGroup.Assault:
					return "DMSNF_ColonialOffice_Support_CompGroup_Assault".Translate();
				case ColonialOfficeSupportCombatGroup.DragoonSweep:
					return "DMSNF_ColonialOffice_Support_CompGroup_DragoonSweep".Translate();
				case ColonialOfficeSupportCombatGroup.Heavy:
					return "DMSNF_ColonialOffice_Support_CompGroup_Heavy".Translate();
				default:
					return "DMSNF_ColonialOffice_Support_CompGroup_Line".Translate();
			}
		}

		internal static string GroupKeyedShortLabel(ColonialOfficeSupportCombatGroup group)
		{
			switch (group)
			{
				case ColonialOfficeSupportCombatGroup.Assault:
					return "DMSNF_ColonialOffice_Support_CompGroup_Assault_Short".Translate();
				case ColonialOfficeSupportCombatGroup.DragoonSweep:
					return "DMSNF_ColonialOffice_Support_CompGroup_DragoonSweep_Short".Translate();
				case ColonialOfficeSupportCombatGroup.Heavy:
					return "DMSNF_ColonialOffice_Support_CompGroup_Heavy_Short".Translate();
				default:
					return "DMSNF_ColonialOffice_Support_CompGroup_Line_Short".Translate();
			}
		}

		internal static int MilitaryAidCooldownTicksRemaining(Faction faction)
		{
			if (faction == null)
			{
				return 0;
			}

			int rem = faction.lastMilitaryAidRequestTick + MilitaryAidCooldownTicks - Find.TickManager.TicksGame;
			return Mathf.Max(0, rem);
		}

		internal static void BuildRaidFriendlyConditionRows(Faction faction, Map map, List<ColonialOfficeSupportConditionRow> rows)
		{
			rows.Clear();

			bool factionOk = faction != null;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = factionOk,
				Label = factionOk
					? "DMSNF_ColonialOffice_Support_Cond_Faction_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Faction_Fail".Translate(),
				UrgentFail = !factionOk
			});

			bool allyOk = faction != null && faction.PlayerRelationKind == FactionRelationKind.Ally;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = allyOk,
				Label = allyOk
					? "DMSNF_ColonialOffice_Support_Cond_Ally_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Ally_Fail".Translate(),
				UrgentFail = !allyOk
			});

			bool mapOk = map != null;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = mapOk,
				Label = mapOk
					? "DMSNF_ColonialOffice_Support_Cond_Map_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Map_Fail".Translate(),
				UrgentFail = !mapOk
			});

			bool tempOk = faction != null && map != null &&
				faction.def.allowedArrivalTemperatureRange.ExpandedBy(-4f).Includes(map.mapTemperature.SeasonalTemp);
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = tempOk,
				Label = tempOk
					? "DMSNF_ColonialOffice_Support_Cond_Temp_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Temp_Fail".Translate(),
				UrgentFail = false
			});

			int cdTicks = MilitaryAidCooldownTicksRemaining(faction!);
			bool cdOk = cdTicks <= 0;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = cdOk,
				Label = cdOk
					? "DMSNF_ColonialOffice_Support_Cond_Cooldown_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Cooldown_Fail".Translate(cdTicks.ToStringTicksToPeriod()),
				UrgentFail = !cdOk
			});

			bool visitorsOk = map == null || faction == null || !NeutralGroupIncidentUtility.AnyBlockingHostileLord(map, faction);
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = visitorsOk,
				Label = visitorsOk
					? "DMSNF_ColonialOffice_Support_Cond_Visitors_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Visitors_Fail".Translate(),
				UrgentFail = false
			});
		}

		internal static bool AllConditionsPassed(List<ColonialOfficeSupportConditionRow> rows)
		{
			for (int i = 0; i < rows.Count; i++)
			{
				if (!rows[i].Passed)
				{
					return false;
				}
			}

			return true;
		}

		internal static string BuildFailedConditionsTooltip(List<ColonialOfficeSupportConditionRow> rows)
		{
			bool anyFail = false;
			for (int i = 0; i < rows.Count; i++)
			{
				if (!rows[i].Passed)
				{
					anyFail = true;
					break;
				}
			}

			if (!anyFail)
			{
				return string.Empty;
			}

			string header = "DMSNF_ColonialOffice_Support_BlockingHeader".Translate();
			var sb = new System.Text.StringBuilder();
			if (!header.NullOrEmpty())
			{
				sb.AppendLine(header);
			}

			for (int i = 0; i < rows.Count; i++)
			{
				if (rows[i].Passed)
				{
					continue;
				}

				if (sb.Length > 0)
				{
					sb.AppendLine();
				}

				sb.Append(rows[i].Label);
			}

			return sb.ToString();
		}

		internal static void AppendBlockingReasons(Faction faction, Map map, List<string> reasons)
		{
			reasons.Clear();
			var rows = new List<ColonialOfficeSupportConditionRow>();
			BuildRaidFriendlyConditionRows(faction, map, rows);
			for (int i = 0; i < rows.Count; i++)
			{
				if (!rows[i].Passed)
				{
					reasons.Add(rows[i].Label);
				}
			}
		}

		internal static bool CanRequestNow(Faction faction, Map map, List<string> reasons)
		{
			AppendBlockingReasons(faction, map, reasons);
			return reasons.Count == 0;
		}

		/// <summary>
		/// 【命名历史遗留】获取地图上对玩家殖民地敌对、但对指定 allyFaction（殖民地陆军）不敌对的派系。
		/// ⚠️ 方法名 "MutualEnemies"（共同敌人）与实际筛选逻辑相反：实际返回的是「玩家独有、盟友不视为敌对」的派系，
		/// 用于确认盟友抵达后是否需要先与这些派系确立敌对关系（经 NeedsMutualEnemyConfirm 检查）。
		/// 历史命名保留不改，避免影响引用处，详见 CR-M4（Docs/archive/TODO_CodeReview.md）。
		/// </summary>
		/// <param name="map">当前地图</param>
		/// <param name="allyFaction">盟友派系（通常为殖民地陆军 DMS_Army）</param>
		/// <returns>对玩家敌对、但对 allyFaction 不敌对的派系集合（可空）</returns>
		internal static IEnumerable<Faction> GetMutualEnemiesOnMap(Map map, Faction allyFaction)
		{
			if (map == null || allyFaction == null)
			{
				yield break;
			}

			foreach (Thing thing in map.attackTargetsCache.TargetsHostileToColony)
			{
				if (!(thing is IAttackTarget attackTarget))
				{
					continue;
				}

				Faction f = thing.Faction;
				if (f != null && !f.HostileTo(allyFaction) && GenHostility.IsActiveThreatToPlayer(attackTarget))
				{
					yield return f;
				}
			}
		}

		internal static bool NeedsMutualEnemyConfirm(Map map, Faction faction)
		{
			return GetMutualEnemiesOnMap(map, faction).Any();
		}

		internal static void ExecuteMilitaryAid(Map map, Faction faction, ColonialOfficeSupportCombatGroup group, ColonialOfficeSupportCombatTier tier)
		{
			if (map == null || faction == null)
			{
				return;
			}

			Faction.OfPlayer.TryAffectGoodwillWith(faction, -25, canSendMessage: false, canSendHostilityLetter: true, HistoryEventDefOf.RequestedMilitaryAid);
			IncidentParms incidentParms = new IncidentParms();
			incidentParms.target = map;
			incidentParms.faction = faction;
			incidentParms.raidArrivalModeForQuickMilitaryAid = true;
			incidentParms.points = ColonialOfficeSupportCombatTierUtility.GetFixedPoints(tier);
			PawnGroupKindDef kind = ResolveGroupKindDef(group);
			if (kind != null)
			{
				incidentParms.pawnGroupKind = kind;
			}

			faction.lastMilitaryAidRequestTick = Find.TickManager.TicksGame;
			IncidentDefOf.RaidFriendly.Worker.TryExecute(incidentParms);
		}
	}
}
