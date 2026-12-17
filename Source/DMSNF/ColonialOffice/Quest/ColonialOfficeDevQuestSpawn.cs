using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 开发者：打开 <see cref="Dialog_DMSColonialOfficeDevQuestList"/>，向「任务承接」委托板追加配方（非直接 <see cref="QuestUtility.GenerateQuestAndMakeAvailable"/>）。
	/// </summary>
	internal static class ColonialOfficeDevQuestSpawn
	{
		internal const string QuestDefProcessDocuments = "DMS_ProcessDocumentQuest";

		/// <summary>打开本 Mod 内选单，向委托板追加条目（非 <c>Dialog_DebugOptionListLister</c>）。</summary>
		internal static void OpenDevQuestListInQuestsTab()
		{
			Find.WindowStack.Add(new Dialog_DMSColonialOfficeDevQuestList());
		}

		internal static IIncidentTarget CurrentMapOrWorld()
		{
			Map map = Find.CurrentMap;
			if (map != null)
			{
				return map;
			}

			return Find.World;
		}

		internal static void GetSlateValuesForPoints(QuestScriptDef script, Slate slate, float points)
		{
			if (script == null)
			{
				return;
			}

			if (script.IsRootDecree)
			{
				// 全员倒下/被俘时自由殖民者集合可能为空；空集合时跳过 Set，避免 null asker 写入 Slate。
				List<Pawn> colonists = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists;
				if (colonists.TryRandomElement(out Pawn asker))
				{
					slate.Set("asker", asker);
				}
			}

			if (script == QuestScriptDefOf.LongRangeMineralScannerLump)
			{
				slate.Set("targetMineableThing", ThingDefOf.Gold);
				slate.Set("targetMineable", ThingDefOf.MineableGold);
				slate.Set("worker", Enumerable.FirstOrDefault(PawnsFinder.AllMaps_FreeColonists));
			}

			slate.Set("points", points);
		}
	}
}
