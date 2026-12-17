using System.Collections.Generic;
using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 为走 <c>Util_DecideRandomAsker</c> 的 Royalty 根脚本预填 Slate：<c>excludeFactionDefs</c> 排除所有非 <c>DMS_Army</c> 的人类派系，
	/// 并将 <c>askerIsNullChance</c> 置 0，避免「无委托人」分支（原版默认 0.15 见 Royalty <c>Util_DecideRandomAsker</c>）。
	/// </summary>
	internal static class ColonialOfficeQuestSlateDmsPatron
	{
		internal static void ApplyRandomAskerDmsOnlyConstraints(Slate slate)
		{
			if (slate == null)
			{
				return;
			}

			List<FactionDef> exclude = new List<FactionDef>();
			foreach (FactionDef def in DefDatabase<FactionDef>.AllDefsListForReading)
			{
				if (def == null || !def.humanlikeFaction)
				{
					continue;
				}

				if (DMSArmyFactionUtil.IsDMSArmyFactionDef(def))
				{
					continue;
				}

				exclude.Add(def);
			}

			slate.Set("excludeFactionDefs", exclude);
			slate.Set("askerIsNullChance", 0f);
		}
	}
}
