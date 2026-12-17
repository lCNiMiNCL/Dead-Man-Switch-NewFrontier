using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Sound;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 从 <see cref="MainTabWindow_Quests.AcceptQuestByInterface"/> 抽取的等价签收逻辑（不含任务面板私有状态）。
	/// </summary>
	internal static class ColonialOfficeQuestAcceptUtility
	{
		internal static void AcceptQuestByInterface(Quest selected, System.Action preAcceptAction = null!, bool requiresAccepter = false)
		{
			if (selected == null)
			{
				return;
			}

			if (!QuestUtility.CanAcceptQuest(selected))
			{
				Messages.Message("MessageCannotAcceptQuest".Translate(), MessageTypeDefOf.RejectInput, historical: false);
				return;
			}

			if (!requiresAccepter)
			{
				SoundDefOf.Quest_Accepted.PlayOneShotOnCamera();
				preAcceptAction?.Invoke();
				selected.Accept(null);
				SelectQuestInMainTab(selected);
				return;
			}

			List<FloatMenuOption> list = new List<FloatMenuOption>();
			foreach (Pawn p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists_NoSuspended)
			{
				if (!QuestUtility.CanPawnAcceptQuest(p, selected))
				{
					continue;
				}

				Pawn pLocal = p;
				string text = "AcceptWith".Translate(p);
				if (ColonialOfficeRoyaltyIntegration.IsRoyaltyActive && p.royalty != null && p.royalty.AllTitlesInEffectForReading.Any())
				{
					text = text + " (" + p.royalty.MostSeniorTitle.def.GetLabelFor(pLocal) + ")";
				}

				list.Add(new FloatMenuOption(text, delegate
				{
					if (!QuestUtility.CanPawnAcceptQuest(pLocal, selected))
					{
						return;
					}

					QuestPart_GiveRoyalFavor? questPart_GiveRoyalFavor = ColonialOfficeRoyaltyIntegration.IsRoyaltyActive
						? selected.PartsListForReading.OfType<QuestPart_GiveRoyalFavor>().FirstOrDefault()
						: null;
					if (questPart_GiveRoyalFavor != null && questPart_GiveRoyalFavor.giveToAccepter)
					{
						IEnumerable<Trait> conceitedTraits = RoyalTitleUtility.GetConceitedTraits(pLocal);
						IEnumerable<Trait> traitsAffectingPsylinkNegatively = RoyalTitleUtility.GetTraitsAffectingPsylinkNegatively(pLocal);
						bool totallyDisabled = pLocal.skills.GetSkill(SkillDefOf.Social).TotallyDisabled;
						bool flag = conceitedTraits.Any();
						bool flag2 = !pLocal.HasPsylink && traitsAffectingPsylinkNegatively.Any();
						if (totallyDisabled || flag || flag2)
						{
							NamedArgument arg = pLocal.Named("PAWN");
							NamedArgument arg2 = questPart_GiveRoyalFavor.faction.Named("FACTION");
							TaggedString taggedString = null;
							if (totallyDisabled)
							{
								taggedString = "RoyalIncapableOfSocial".Translate(arg, arg2);
							}

							TaggedString taggedString2 = null;
							if (flag)
							{
								taggedString2 = "RoyalWithConceitedTrait".Translate(arg, arg2, conceitedTraits.Select(t => t.Label).ToCommaList(useAnd: true));
							}

							TaggedString taggedString3 = null;
							if (flag2)
							{
								taggedString3 = "RoyalWithTraitAffectingPsylinkNegatively".Translate(arg, arg2, traitsAffectingPsylinkNegatively.Select(t => t.Label).ToCommaList(useAnd: true));
							}

							TaggedString text2 = "QuestGivesRoyalFavor".Translate(arg, arg2);
							if (totallyDisabled)
							{
								text2 += "\n\n" + taggedString;
							}

							if (flag)
							{
								text2 += "\n\n" + taggedString2;
							}

							if (flag2)
							{
								text2 += "\n\n" + taggedString3;
							}

							text2 += "\n\n" + "WantToContinue".Translate();
							Find.WindowStack.Add(new Dialog_MessageBox(text2, "Confirm".Translate(), AcceptAction, "GoBack".Translate()));
						}
						else
						{
							AcceptAction();
						}
					}
					else
					{
						AcceptAction();
					}
				}));

				void AcceptAction()
				{
					SoundDefOf.Quest_Accepted.PlayOneShotOnCamera();
					preAcceptAction?.Invoke();
					selected.Accept(pLocal);
					SelectQuestInMainTab(selected);
					Messages.Message("MessageQuestAccepted".Translate(pLocal, selected.name), pLocal, MessageTypeDefOf.TaskCompletion, historical: false);
				}
			}

			if (list.Count > 0)
			{
				Find.WindowStack.Add(new FloatMenu(list));
			}
			else
			{
				Messages.Message("MessageNoColonistCanAcceptQuest".Translate(Faction.OfPlayer.def.pawnsPlural), MessageTypeDefOf.RejectInput, historical: false);
			}
		}

		internal static void SelectQuestInMainTab(Quest quest)
		{
			if (MainButtonDefOf.Quests.TabWindow is MainTabWindow_Quests mq)
			{
				mq.Select(quest);
			}
		}

		internal static void OpenQuestsTabFocus(Quest selectQuestOrNull)
		{
			Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests);
			if (MainButtonDefOf.Quests.TabWindow is MainTabWindow_Quests mq)
			{
				mq.Select(selectQuestOrNull);
			}
		}
	}
}
