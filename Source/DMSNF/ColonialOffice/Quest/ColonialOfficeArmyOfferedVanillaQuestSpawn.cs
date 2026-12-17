using System.Linq;
using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 策展 vanilla 根任务：<see cref="QuestDefBanditCamp"/> 在 Slate 预填 <c>asker</c>=<c>DMS_Army.leader</c>。
	/// <see cref="QuestDefPollutionDump"/>（Biotech）通过专用 Slate 标记限定办公室委托人覆盖；自然任务保持原版。
	/// 原版 <c>TradeRequest</c> 不在兼容清单（计划案排除）。
	/// </summary>
	internal static class ColonialOfficeArmyOfferedVanillaQuestSpawn
	{
		internal const string QuestDefBanditCamp = "OpportunitySite_BanditCamp";

		internal const string QuestDefPollutionDump = "PollutionDump";

		private const string OfficePollutionDumpSlateKey = "DMSNF_ColonialOffice_PollutionDump";

		internal static bool IsOfficePollutionDumpSlate(Slate slate)
		{
			return slate != null && slate.Get(OfficePollutionDumpSlateKey, false, isAbsoluteName: true);
		}

		internal static bool TryGetDMSArmyLeaderForPollutionDump(out Pawn asker)
		{
			if (!TryGetDMSArmyLeaderAsQuestAsker(out asker, out _))
			{
				return false;
			}

			Faction dms = asker.Faction;
			if (asker.Dead || dms.temporary || dms.HostileTo(Faction.OfPlayer) || dms.def.techLevel <= TechLevel.Neolithic)
			{
				asker = null!;
				return false;
			}

			return true;
		}

		internal static bool TryGetDMSArmyLeaderAsQuestAsker(out Pawn asker, out string failReasonKeyed)
		{
			asker = null!;
			failReasonKeyed = null!;
			if (!DMSArmyFactionUtil.TryGetDMSArmyFaction(out Faction dms))
			{
				failReasonKeyed = "DMSNF_ColonialOffice_DevTools_NoDmsArmyFaction";
				return false;
			}

			if (dms.defeated || dms.Hidden || dms.IsPlayer || !dms.def.humanlikeFaction)
			{
				failReasonKeyed = "DMSNF_ColonialOffice_ArmyOffered_FactionInvalid";
				return false;
			}

			Pawn leader = dms.leader;
			if (leader == null || leader.Destroyed || leader.Faction != dms || dms.leader != leader)
			{
				failReasonKeyed = "DMSNF_ColonialOffice_ArmyOffered_NoFactionLeader";
				return false;
			}

			if (leader.IsPrisoner)
			{
				failReasonKeyed = "DMSNF_ColonialOffice_ArmyOffered_LeaderPrisoner";
				return false;
			}

			asker = leader;
			failReasonKeyed = null!;
			return true;
		}

		internal static Slate BuildBanditCampSlate(QuestScriptDef script, float points, bool probeOnly, Map mapOrNull)
		{
			Slate slate = new Slate();
			Map map = mapOrNull ?? Find.CurrentMap;
			if (map != null)
			{
				slate.Set("map", map);
			}

			ColonialOfficeDevQuestSpawn.GetSlateValuesForPoints(script, slate, points);
			if (!TryGetDMSArmyLeaderAsQuestAsker(out Pawn asker, out _))
			{
				return slate;
			}

			slate.Set("asker", asker);
			if (!probeOnly)
			{
				slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
			}

			return slate;
		}

		/// <summary>
		/// 标记办公室污染倾倒探测/发布；DMS 不可用时拒绝，不回退其他委托派系。
		/// </summary>
		internal static Slate BuildPollutionDumpSlate(QuestScriptDef script, float points, bool probeOnly, Map mapOrNull)
		{
			Slate slate = new Slate();
			slate.Set(OfficePollutionDumpSlateKey, true, isAbsoluteName: true);
			Map map = mapOrNull ?? Find.CurrentMap;
			if (map != null)
			{
				slate.Set("map", map);
			}

			ColonialOfficeDevQuestSpawn.GetSlateValuesForPoints(script, slate, points);
			if (!probeOnly)
			{
				slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
			}

			return slate;
		}

		internal static void EnsureDmsArmyInvolvedForOffice(Quest quest, Faction dms)
		{
			if (quest == null || dms == null)
			{
				return;
			}

			if (ColonialOfficeQuestFilters.ShouldListInOffice(quest))
			{
				return;
			}

			if (quest.InvolvedFactions.Any(DMSArmyFactionUtil.IsDMSArmyFaction))
			{
				return;
			}

			QuestPart_InvolvedFactions part = new QuestPart_InvolvedFactions();
			part.factions.Add(dms);
			quest.AddPart(part);
		}
	}
}
