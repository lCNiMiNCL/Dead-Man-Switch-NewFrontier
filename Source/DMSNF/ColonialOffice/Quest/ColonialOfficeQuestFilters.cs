using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 任务列表与描述拼装：对齐 <see cref="MainTabWindow_Quests"/> 的 Available 过滤与 <c>DoDescription</c> 逻辑。
	/// </summary>
	internal static class ColonialOfficeQuestFilters
	{
		internal static bool ShouldListInOffice(Quest quest, bool showHiddenQuestsDebug = false)
		{
			if (quest == null)
			{
				return false;
			}

			if (quest.hidden && !showHiddenQuestsDebug)
			{
				return false;
			}

			if (quest.State != QuestState.NotYetAccepted || quest.dismissed || quest.hiddenInUI)
			{
				return false;
			}

			if (quest.root != null && quest.root.defName == "DMS_PromotionCeremony")
			{
				return false;
			}

			if (quest.root != null && ColonialOfficeArmyOfferedRoyaltyQuestSpawn.UsesVanillaPatronOnly(quest.root.defName))
			{
				return true;
			}

			return quest.InvolvedFactions.Any(DMSArmyFactionUtil.IsDMSArmyFaction);
		}

		internal static QuestPart_Choice FindQuestPartChoice(Quest quest)
		{
			if (quest == null)
			{
				return null!;
			}

			for (int i = 0; i < quest.PartsListForReading.Count; i++)
			{
				if (quest.PartsListForReading[i] is QuestPart_Choice ch)
				{
					return ch;
				}
			}

			return null!;
		}

		internal static bool BlocksOfficeAcceptDueToChoice(Quest quest)
		{
			return FindQuestPartChoice(quest) != null && !Prefs.DevMode;
		}

		/// <summary>等价于 MainTabWindow_Quests.DoDescription 字符串拼装（不含 Widgets）。</summary>
		internal static string BuildDescriptionLikeVanilla(Quest selected)
		{
			if (selected == null)
			{
				return string.Empty;
			}

			StringBuilder stringBuilder = new StringBuilder();
			if (!selected.description.RawText.NullOrEmpty())
			{
				stringBuilder.Append(selected.description.Resolve());
			}

			List<QuestPart> tmpQuestParts = new List<QuestPart>();
			tmpQuestParts.AddRange(selected.PartsListForReading);
			tmpQuestParts.SortBy(x =>
			{
				QuestPartActivable? qa = x as QuestPartActivable;
				return qa != null ? qa.EnableTick : 0;
			});
			for (int num = 0; num < tmpQuestParts.Count; num++)
			{
				QuestPartActivable? activable = tmpQuestParts[num] as QuestPartActivable;
				if (activable != null && activable.State != QuestPartState.Enabled)
				{
					continue;
				}

				string descriptionPart = tmpQuestParts[num].DescriptionPart;
				if (!descriptionPart.NullOrEmpty())
				{
					if (stringBuilder.Length != 0)
					{
						stringBuilder.AppendLine();
						stringBuilder.AppendLine();
					}

					stringBuilder.Append(descriptionPart);
				}
			}

			tmpQuestParts.Clear();
			return stringBuilder.ToString();
		}
	}
}
