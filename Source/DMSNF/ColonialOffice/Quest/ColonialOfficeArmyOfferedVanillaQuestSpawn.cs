using System.Linq;
using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 策展 vanilla 根任务：<see cref="QuestDefBanditCamp"/> 在 Slate 预填 <c>asker</c>=<c>DMS_Army.leader</c>。
	/// <see cref="QuestDefPollutionDump"/>（Biotech）根节点自行 <c>FindAsker</c>，委托板仅预填 <c>map</c>/<c>points</c>；发布后仍由 <see cref="EnsureDmsArmyInvolvedForOffice"/> 注入 DMS 参与派系以便办公室列表。
	/// 原版 <c>TradeRequest</c> 不在兼容清单（计划案排除）。
	/// </summary>
	internal static class ColonialOfficeArmyOfferedVanillaQuestSpawn
	{
		internal const string QuestDefBanditCamp = "OpportunitySite_BanditCamp";

		internal const string QuestDefPollutionDump = "PollutionDump";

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
		/// Biotech <c>PollutionDump</c>：<c>QuestNode_Root_PollutionDump</c> 的 <c>asker</c> 由 <c>HarmonyPatch_QuestNode_Root_PollutionDump_ForceDmsAsker</c> 强制为 <c>DMS_Army.leader</c>（与 <see cref="TryGetDMSArmyLeaderAsQuestAsker"/> 同条件）；此处 Slate 仍只设 <c>map</c>/<c>points</c>。
		/// </summary>
		internal static Slate BuildPollutionDumpSlate(QuestScriptDef script, float points, bool probeOnly, Map mapOrNull)
		{
			Slate slate = new Slate();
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
