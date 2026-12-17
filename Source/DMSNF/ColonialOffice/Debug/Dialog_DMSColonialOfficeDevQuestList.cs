using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 开发者：在「任务承接」页委托板左侧列表追加一条可发布配方（不直接写入原版任务标签页）。
	/// </summary>
	internal sealed class Dialog_DMSColonialOfficeDevQuestList : Window
	{
		private enum Screen
		{
			Roots,
			Points
		}

		private enum DevSpawnRoute
		{
			ProcessDocuments,
			BanditCamp,
			PollutionDump,
			RoyalCurated
		}

		private sealed class RootRow
		{
			internal string Label = null!;

			internal bool Available;

			internal QuestScriptDef Script = null!;

			internal DevSpawnRoute Route;
		}

		private readonly List<RootRow> roots = new List<RootRow>();

		private Screen screen;

		private RootRow selectedRoot = null!;

		private Vector2 scrollPos;

		private const float RowH = 32f;

		private const float Pad = 12f;

		public Dialog_DMSColonialOfficeDevQuestList()
		{
			doCloseX = true;
			forcePause = true;
			absorbInputAroundWindow = true;
			closeOnClickedOutside = true;
			BuildRootRows();
		}

		public override Vector2 InitialSize => new Vector2(520f, 520f);

		private void BuildRootRows()
		{
			roots.Clear();
			QuestScriptDef doc = DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeDevQuestSpawn.QuestDefProcessDocuments);
			if (doc != null)
			{
				roots.Add(new RootRow
				{
					Label = doc.defName,
					Available = true,
					Script = doc,
					Route = DevSpawnRoute.ProcessDocuments
				});
			}
			else
			{
				roots.Add(new RootRow
				{
					Label = "DMS_ProcessDocumentQuest (?)",
					Available = false,
					Script = null!,
					Route = DevSpawnRoute.ProcessDocuments
				});
			}

			QuestScriptDef bandit = DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefBanditCamp);
			if (bandit != null)
			{
				roots.Add(new RootRow
				{
					Label = bandit.defName,
					Available = true,
					Script = bandit,
					Route = DevSpawnRoute.BanditCamp
				});
			}
			else
			{
				roots.Add(new RootRow
				{
					Label = "OpportunitySite_BanditCamp (?)",
					Available = false,
					Script = null!,
					Route = DevSpawnRoute.BanditCamp
				});
			}

			if (ModLister.CheckBiotech("Colonial office dev quest list PollutionDump"))
			{
				QuestScriptDef pollutionDump = DefDatabase<QuestScriptDef>.GetNamedSilentFail(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump);
				if (pollutionDump != null)
				{
					roots.Add(new RootRow
					{
						Label = pollutionDump.defName,
						Available = true,
						Script = pollutionDump,
						Route = DevSpawnRoute.PollutionDump
					});
				}
				else
				{
					roots.Add(new RootRow
					{
						Label = "PollutionDump (?)",
						Available = false,
						Script = null!,
						Route = DevSpawnRoute.PollutionDump
					});
				}
			}

			if (ModLister.CheckRoyalty("Colonial office dev quest list"))
			{
				foreach (string defName in ColonialOfficeArmyOfferedRoyaltyQuestSpawn.ResolvedCuratedDefNames())
				{
					QuestScriptDef royal = DefDatabase<QuestScriptDef>.GetNamedSilentFail(defName);
					if (royal == null)
					{
						continue;
					}

					roots.Add(new RootRow
					{
						Label = royal.defName,
						Available = true,
						Script = royal,
						Route = DevSpawnRoute.RoyalCurated
					});
				}
			}
		}

		public override void DoWindowContents(Rect inRect)
		{
			// 首帧或未布局完成时 inRect 可能过小，BeginScrollView 会触发 NRE。
			if (inRect.width < 48f || inRect.height < 48f)
			{
				return;
			}

			Rect inner = inRect.ContractedBy(Pad);
			if (inner.width < 32f || inner.height < 32f)
			{
				return;
			}

			GameFont savedFont = Text.Font;
			Text.Font = GameFont.Medium;
			string title = "DMSNF_ColonialOffice_DevTools_DevQuestListTitle".Translate().ToString();
			float titleH = Text.CalcHeight(title, inner.width);
			ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, inner.y, inner.width, titleH), title, ColonialOfficeUIUtility.SpecTextTitle, GameFont.Medium, TextAnchor.UpperLeft);
			float y = inner.y + titleH + 8f;
			Text.Font = GameFont.Small;
			if (screen == Screen.Points && selectedRoot != null)
			{
				Rect backR = new Rect(inner.x, y, 140f, 28f);
				if (ColonialOfficeUIUtility.DrawActionButton(backR, "DMSNF_ColonialOffice_DevTools_DevQuestListBack".Translate().ToString(), true))
				{
					screen = Screen.Roots;
					selectedRoot = null!;
					scrollPos = Vector2.zero;
					Text.Font = savedFont;
					return;
				}

				y = backR.yMax + 8f;
				string sub = "DMSNF_ColonialOffice_DevTools_DevQuestListPickPoints".Translate(selectedRoot.Label ?? string.Empty).ToString();
				float subH = Text.CalcHeight(sub, inner.width);
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, subH), sub, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Small, TextAnchor.UpperLeft);
				y += subH + 8f;
				float listH = Mathf.Max(1f, inner.yMax - y);
				DrawPointsList(new Rect(inner.x, y, inner.width, listH));
			}
			else
			{
				string hint = "DMSNF_ColonialOffice_DevTools_DevQuestListHint".Translate().ToString();
				float hintH = Text.CalcHeight(hint, inner.width);
				ColonialOfficeUIUtility.DrawColoredLabel(new Rect(inner.x, y, inner.width, hintH), hint, ColonialOfficeUIUtility.SpecTextMutedBlue, GameFont.Tiny, TextAnchor.UpperLeft);
				y += hintH + 8f;
				float listH = Mathf.Max(1f, inner.yMax - y);
				DrawRootList(new Rect(inner.x, y, inner.width, listH));
			}

			Text.Font = savedFont;
		}

		private void DrawRootList(Rect area)
		{
			if (area.height < 1f || area.width < 1f)
			{
				return;
			}

			float contentH = roots.Count * (RowH + 4f);
			float viewW = Mathf.Max(1f, area.width - 20f);
			float viewH = Mathf.Max(area.height, contentH);
			Widgets.BeginScrollView(area, ref scrollPos, new Rect(0f, 0f, viewW, viewH));
			float y = 0f;
			for (int i = 0; i < roots.Count; i++)
			{
				RootRow row = roots[i];
				Rect rowR = new Rect(0f, y, Mathf.Max(1f, area.width - 24f), RowH);
				bool canClick = row.Available && row.Script != null;
				if (ColonialOfficeUIUtility.DrawActionButton(rowR, row.Label ?? string.Empty, canClick))
				{
					OnPickRoot(row);
				}

				if (!canClick && Mouse.IsOver(rowR))
				{
					TooltipHandler.TipRegion(rowR, "DMSNF_ColonialOffice_DevTools_DevQuestListUnavailable".Translate());
				}

				y += RowH + 4f;
			}

			Widgets.EndScrollView();
		}

		private void OnPickRoot(RootRow row)
		{
			if (!row.Available)
			{
				if (row.Route == DevSpawnRoute.ProcessDocuments)
				{
					Messages.Message("DMSNF_ColonialOffice_DevTools_QuestMissingDef".Translate(ColonialOfficeDevQuestSpawn.QuestDefProcessDocuments), MessageTypeDefOf.RejectInput, historical: false);
				}
				else if (row.Route == DevSpawnRoute.BanditCamp)
				{
					Messages.Message("DMSNF_ColonialOffice_DevTools_QuestMissingDef".Translate(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefBanditCamp), MessageTypeDefOf.RejectInput, historical: false);
				}
				else if (row.Route == DevSpawnRoute.PollutionDump)
				{
					Messages.Message("DMSNF_ColonialOffice_DevTools_QuestMissingDef".Translate(ColonialOfficeArmyOfferedVanillaQuestSpawn.QuestDefPollutionDump), MessageTypeDefOf.RejectInput, historical: false);
				}

				return;
			}

			if (row.Route == DevSpawnRoute.BanditCamp)
			{
				if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out string failKey))
				{
					Messages.Message(failKey.Translate(), MessageTypeDefOf.RejectInput, historical: false);
					return;
				}
			}

			if (row.Route == DevSpawnRoute.RoyalCurated && row.Script != null
				&& !ColonialOfficeArmyOfferedRoyaltyQuestSpawn.UsesVanillaPatronOnly(row.Script.defName))
			{
				if (!ColonialOfficeArmyOfferedVanillaQuestSpawn.TryGetDMSArmyLeaderAsQuestAsker(out _, out string failKey))
				{
					Messages.Message(failKey.Translate(), MessageTypeDefOf.RejectInput, historical: false);
					return;
				}
			}

			selectedRoot = row;
			screen = Screen.Points;
			scrollPos = Vector2.zero;
		}

		private void DrawPointsList(Rect area)
		{
			if (selectedRoot == null || selectedRoot.Script == null)
			{
				return;
			}

			if (area.height < 1f || area.width < 1f)
			{
				return;
			}

			IEnumerable<float> optsEnum = DebugActionsUtility.PointsOptions(extended: false);
			List<float> pointOpts = optsEnum != null ? optsEnum.ToList() : new List<float>();
			float contentH = pointOpts.Count * (RowH + 4f);
			float viewW = Mathf.Max(1f, area.width - 20f);
			float viewH = Mathf.Max(area.height, contentH);
			Widgets.BeginScrollView(area, ref scrollPos, new Rect(0f, 0f, viewW, viewH));
			float y = 0f;
			for (int i = 0; i < pointOpts.Count; i++)
			{
				float pts = pointOpts[i];
				string label = $"{pts:F0} pts";
				bool canRun = ProbeCanRun(selectedRoot.Script, pts, selectedRoot.Route);
				if (!canRun)
				{
					label += " [not now]";
				}

				Rect rowR = new Rect(0f, y, Mathf.Max(1f, area.width - 24f), RowH);
				if (ColonialOfficeUIUtility.DrawActionButton(rowR, label, canRun))
				{
					OnPickPoints(pts);
				}

				y += RowH + 4f;
			}

			Widgets.EndScrollView();
		}

		private static bool ProbeCanRun(QuestScriptDef script, float pts, DevSpawnRoute route)
		{
			Map slateProbeMap = CommissionBoard.MapForSlateProbe();
			IIncidentTarget target = ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
			switch (route)
			{
				case DevSpawnRoute.ProcessDocuments:
				{
					Slate slate = new Slate();
					ColonialOfficeDevQuestSpawn.GetSlateValuesForPoints(script, slate, pts);
					slate.Set("discoveryMethod", "QuestDiscoveredFromDebug".Translate());
					return script.CanRun(slate, target);
				}

				case DevSpawnRoute.BanditCamp:
				{
					Slate slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildBanditCampSlate(script, pts, probeOnly: true, slateProbeMap);
					IIncidentTarget banditTarget = slateProbeMap ?? (IIncidentTarget)ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
					return script.CanRun(slate, banditTarget);
				}

				case DevSpawnRoute.PollutionDump:
				{
					Slate slate = ColonialOfficeArmyOfferedVanillaQuestSpawn.BuildPollutionDumpSlate(script, pts, probeOnly: true, slateProbeMap);
					IIncidentTarget dumpTarget = slateProbeMap ?? (IIncidentTarget)ColonialOfficeDevQuestSpawn.CurrentMapOrWorld();
					return script.CanRun(slate, dumpTarget);
				}

				case DevSpawnRoute.RoyalCurated:
				default:
				{
					return ColonialOfficeArmyOfferedRoyaltyQuestSpawn.TryProbeCanRun(script, pts, slateProbeMap);
				}
			}
		}

		private void OnPickPoints(float pts)
		{
			if (selectedRoot == null || selectedRoot.Script == null)
			{
				return;
			}

			CommissionBoard board = CommissionBoard.TryGet();
			if (board == null)
			{
				Messages.Message("DMSNF_ColonialOffice_Tasks_NoBoard".Translate(), MessageTypeDefOf.RejectInput, historical: false);
				return;
			}

			CommissionKind kind = CommissionKind.Document;
			switch (selectedRoot.Route)
			{
				case DevSpawnRoute.ProcessDocuments:
					kind = CommissionKind.Document;
					break;
				case DevSpawnRoute.BanditCamp:
					kind = CommissionKind.BanditCamp;
					break;
				case DevSpawnRoute.PollutionDump:
					kind = CommissionKind.PollutionDump;
					break;
				case DevSpawnRoute.RoyalCurated:
					kind = CommissionKind.RoyalArmyOffered;
					break;
			}

			if (!board.DevTryAppendCommissionEntry(selectedRoot.Script, pts, kind, out string failKeyed))
			{
				if (!failKeyed.NullOrEmpty())
				{
					if (failKeyed == "DMSNF_ColonialOffice_DevTools_QuestCanRunFalse")
					{
						Messages.Message(failKeyed.Translate(selectedRoot.Script.defName), MessageTypeDefOf.RejectInput, historical: false);
					}
					else
					{
						Messages.Message(failKeyed.Translate(), MessageTypeDefOf.RejectInput, historical: false);
					}
				}

				return;
			}

			Messages.Message("DMSNF_ColonialOffice_DevTools_CommissionEntryAdded".Translate(selectedRoot.Script.defName, pts.ToString("F0")), MessageTypeDefOf.PositiveEvent, historical: false);
			Close(false);
		}
	}
}
