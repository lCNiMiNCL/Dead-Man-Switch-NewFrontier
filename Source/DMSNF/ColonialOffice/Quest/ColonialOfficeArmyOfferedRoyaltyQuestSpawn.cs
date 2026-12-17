using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// Royalty 策展根任务（见 <see cref="CuratedQuestScriptDefNames"/>）：默认在 Slate 中预填 <c>asker</c>（舰队领袖）与
	/// <see cref="ColonialOfficeQuestSlateDmsPatron"/>，约束 <c>Util_DecideRandomAsker</c> 仅从 <c>DMS_Army</c> 选委托人；生成后由
	/// <see cref="ColonialOfficeArmyOfferedVanillaQuestSpawn.EnsureDmsArmyInvolvedForOffice"/> 使任务进入殖民办公室列表（若尚未含 DMS）。
	/// <see cref="UsesVanillaPatronOnly"/> 的脚本不预填 DMS <c>asker</c>、不调用 <c>ApplyRandomAskerDmsOnlyConstraints</c>、发布后亦不调用 <c>EnsureDmsArmyInvolvedForOffice</c>：
	/// 当前仅各 <c>ThreatReward_*_Joiner</c>（原版无额外委托人派系）。
	/// 部分根节点可能在 <c>Util_DecideRandomAsker</c> 之外再改 asker，需按脚本单独验收。<b>ThreatReward_Infestation_*</b> 未纳入策展（见 <b>Docs/ColonialOffice.md</b> §4.2）。
	/// <see cref="ResolvedRoyalAutomaticBoardDefNames"/> 供 <see cref="CommissionBoard"/> 定时/强制刷新委托板：排除 <see cref="UsesVanillaPatronOnly"/>，使槽位仅出现可走 DMS 委托人 Slate 的剧本。
	/// </summary>
	internal static class ColonialOfficeArmyOfferedRoyaltyQuestSpawn
	{
		/// <summary>
		/// 策展内不走 DMS 委托人 Slate 的根脚本：各 <c>ThreatReward_*_Joiner</c>（原版委托人池）。
		/// </summary>
		private static readonly HashSet<string> NoDmsPatronInjectRoyalScriptDefs = new HashSet<string>
		{
			"ThreatReward_GameCondition_Joiner",
			"ThreatReward_Manhunters_Joiner",
			"ThreatReward_MysteryThreat_Joiner",
			"ThreatReward_RaidMultiFaction_Joiner",
			"ThreatReward_SiteThreat_Joiner"
		};

		internal static bool UsesVanillaPatronOnly(string defName)
		{
			return !string.IsNullOrEmpty(defName) && NoDmsPatronInjectRoyalScriptDefs.Contains(defName);
		}

		/// <summary>策展 Royal 根 <see cref="QuestScriptDef.defName"/> 固定顺序（委托板 Keyed 与文档对照用）。</summary>
		internal static readonly string[] CuratedQuestScriptDefNames =
		{
			"PawnLend",
			"Hospitality_Animals",
			"Hospitality_Joiners",
			"Hospitality_Prisoners",
			"Hospitality_Refugee",
			"ThreatReward_GameCondition_ItemPod",
			"ThreatReward_GameCondition_Joiner",
			"ThreatReward_Manhunters_ItemPod",
			"ThreatReward_Manhunters_Joiner",
			"ThreatReward_MechPods_MiscReward",
			"ThreatReward_MysteryThreat_Joiner",
			"ThreatReward_Raid_MiscReward",
			"ThreatReward_RaidMultiFaction_Joiner",
			"ThreatReward_SiteThreat_ItemPod",
			"ThreatReward_SiteThreat_Joiner",
			"BuildMonument_Basic",
			"BuildMonument_TimeProtect"
		};

		internal static bool IsCuratedRoyalDefName(string defName)
		{
			return CuratedQuestScriptDefNames.Contains(defName);
		}

		/// <summary>与 <see cref="CuratedQuestScriptDefNames"/> 同序，供文档/翻译清单列举（不校验 Def 是否存在）。</summary>
		internal static IEnumerable<string> AllCuratedRoyalDefNamesInOrder()
		{
			for (int i = 0; i < CuratedQuestScriptDefNames.Length; i++)
			{
				yield return CuratedQuestScriptDefNames[i];
			}
		}

		internal static IEnumerable<string> ResolvedCuratedDefNames()
		{
			if (!ModLister.CheckRoyalty("Colonial office royal quest pool"))
			{
				yield break;
			}

			for (int i = 0; i < CuratedQuestScriptDefNames.Length; i++)
			{
				string n = CuratedQuestScriptDefNames[i];
				if (DefDatabase<QuestScriptDef>.GetNamedSilentFail(n) != null)
				{
					yield return n;
				}
			}
		}

		/// <summary>
		/// <see cref="CommissionBoard"/> 自动刷新用的 Royal 根 <c>defName</c> 序列：与 <see cref="ResolvedCuratedDefNames"/> 相同顺序与 Royalty 检查，但跳过
		/// <see cref="UsesVanillaPatronOnly"/>（原版委托人池脚本，不应出现在仅 DMS 委托人刷新的承接栏）。
		/// 开发者选单等仍用 <see cref="ResolvedCuratedDefNames"/>。
		/// </summary>
		internal static IEnumerable<string> ResolvedRoyalAutomaticBoardDefNames()
		{
			if (!ModLister.CheckRoyalty("Colonial office royal board refresh pool"))
			{
				yield break;
			}

			for (int i = 0; i < CuratedQuestScriptDefNames.Length; i++)
			{
				string n = CuratedQuestScriptDefNames[i];
				if (UsesVanillaPatronOnly(n))
				{
					continue;
				}

				if (DefDatabase<QuestScriptDef>.GetNamedSilentFail(n) != null)
				{
					yield return n;
				}
			}
		}

		internal static Slate BuildArmyPatronSlate(QuestScriptDef script, float points, bool probeOnly, Map mapOrNull)
		{
			Slate slate = new Slate();
			Map map = mapOrNull ?? Find.CurrentMap;
			if (map != null)
			{
				slate.Set("map", map);
			}

			ColonialOfficeDevQuestSpawn.GetSlateValuesForPoints(script, slate, points);
			if (UsesVanillaPatronOnly(script?.defName!))
			{
				if (!probeOnly)
				{
					slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
				}

				return slate;
			}

			if (ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out Pawn asker, out _))
			{
				slate.Set("asker", asker);
			}

			ColonialOfficeQuestSlateDmsPatron.ApplyRandomAskerDmsOnlyConstraints(slate);

			if (!probeOnly)
			{
				slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
			}

			return slate;
		}

		internal static bool TryProbeCanRun(QuestScriptDef script, float points, Map mapOrNull)
		{
			Slate slate = BuildArmyPatronSlate(script, points, probeOnly: true, mapOrNull);
			return script.CanRun(slate, mapOrNull ?? (IIncidentTarget)ColonialOfficeDevQuestSpawn.CurrentMapOrWorld());
		}
	}
}
