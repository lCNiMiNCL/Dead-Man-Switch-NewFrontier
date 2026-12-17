using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 线路体检：按需扫描当前地图的轨道指令网格与小范围站点邻接，列出常见配置问题。
    /// 只在窗口打开/刷新时运行，不参与 tick；点击问题条目可跳转到对应格。
    /// </summary>
    public class Dialog_RailDiagnostics : Window
    {
        private const float DialogWidth = 620f;
        private const float Pad = 12f;
        private const float ListHeight = 420f;
        private const float RowHeight = 30f;
        private const float RowGap = 2f;
        private const float FooterGap = 10f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 28f;
        private const float ScrollbarWidth = 20f;

        private readonly List<Issue> issues = new List<Issue>();
        private Vector2 scrollPosition;

        private struct Issue
        {
            public IntVec3 cell;
            public string message;
        }

        public Dialog_RailDiagnostics()
        {
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
            Refresh();
        }

        public override Vector2 InitialSize => new Vector2(DialogWidth, MeasureContentHeight() + (2f * Pad) + (2f * Margin));

        private float MeasureContentHeight()
        {
            float height = Text.LineHeightOf(GameFont.Medium) + 8f;
            height += (3f * Text.LineHeightOf(GameFont.Tiny)) + 10f;
            height += ListHeight;
            height += FooterGap + ButtonHeight;
            return height;
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameFont savedFont = Text.Font;
            Rect inner = inRect.ContractedBy(Pad);
            float y = inner.y;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, Text.LineHeightOf(GameFont.Medium)),
                "DMSNF_RailDiag_Title".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Medium) + 8f;

            ColonialOfficeUIUtility.DrawBriefDescription(
                inner, ref y, "DMSNF_RailDiag_Hint".Translate(), GameFont.Tiny, 10f);

            DrawList(new Rect(inner.x, y, inner.width, ListHeight));
            y += ListHeight + FooterGap;

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.x, y, ButtonWidth, ButtonHeight),
                "DMSNF_RailDiag_Refresh".Translate(),
                enabled: true))
            {
                Refresh();
            }

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.xMax - ButtonWidth, y, ButtonWidth, ButtonHeight),
                "DMSNF_RailSwitch_Close".Translate(),
                enabled: true))
            {
                Close();
            }

            Text.Font = savedFont;
        }

        private void DrawList(Rect listRect)
        {
            if (issues.Count == 0)
            {
                ColonialOfficeUIUtility.DrawChannelEmptyState(listRect, "DMSNF_RailDiag_NoIssues".Translate());
                return;
            }

            float neededHeight = issues.Count * (RowHeight + RowGap);
            Rect viewRect = new Rect(0f, 0f, listRect.width - ScrollbarWidth, Mathf.Max(listRect.height, neededHeight));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

            float y = 0f;
            for (int i = 0; i < issues.Count; i++)
            {
                Issue issue = issues[i];
                if (ColonialOfficeUIUtility.DrawActionButton(
                    new Rect(viewRect.x, y, viewRect.width, RowHeight),
                    issue.message,
                    enabled: true))
                {
                    CameraJumper.TryJump(issue.cell, Find.CurrentMap);
                }

                y += RowHeight + RowGap;
            }

            Widgets.EndScrollView();
        }

        private void Refresh()
        {
            issues.Clear();
            Map? map = Find.CurrentMap;
            MapComponent_RailCommands? component = map?.GetComponent<MapComponent_RailCommands>();
            if (map == null || component == null)
            {
                return;
            }

            for (int i = 0; i < map.cellIndices.NumGridCells; i++)
            {
                IntVec3 cell = map.cellIndices.IndexToCell(i);
                if (!component.TryGet(cell, out RailCommand command))
                {
                    continue;
                }

                if (command.aux && component.TryGetAux(cell, out RailAuxNode node))
                {
                    if (node.Kind == RailAuxKind.Branch)
                    {
                        CheckBranch(map, component, cell, node);
                    }
                }
                else if (!command.inheritDirection)
                {
                    CheckDeadEnd(map, component, cell, command);
                }

                if (command.load)
                {
                    CheckLoadStation(map, cell);
                }

                if (command.unload)
                {
                    CheckUnloadStation(map, cell);
                }

                if (command.work)
                {
                    CheckWorkTile(map, cell);
                }
            }

            CheckBaseStations(map);
        }

        private void CheckBaseStations(Map map)
        {
            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Comp_RailBaseStation? station = buildings[i].GetComp<Comp_RailBaseStation>();
                if (station == null)
                {
                    continue;
                }

                IntVec3 dock = buildings[i].InteractionCell;
                if (!station.HasRailAtInteractionCellForUI(out _))
                {
                    AddIssue(dock.InBounds(map) ? dock : buildings[i].Position,
                        "DMSNF_RailDiag_BaseStationNoRail".Translate());
                }

                if (!station.HasValidManufactureCost)
                {
                    AddIssue(buildings[i].Position, "DMSNF_RailDiag_BaseStationBadCost".Translate());
                }

                if (!station.IsPoweredForUI)
                {
                    AddIssue(buildings[i].Position, "DMSNF_RailDiag_BaseStationNoPower".Translate());
                }

                if (station.CurrentOccupancy >= station.Capacity)
                {
                    AddIssue(buildings[i].Position, "DMSNF_RailDiag_BaseStationFull".Translate());
                }

                if (!station.AutoReleaseEnabled && station.StoredCount > 0)
                {
                    AddIssue(buildings[i].Position, "DMSNF_RailDiag_BaseStationAutoReleaseOff".Translate());
                }
            }
        }

        private void CheckDeadEnd(Map map, MapComponent_RailCommands component, IntVec3 cell, RailCommand command)
        {
            IntVec3 target = cell + command.direction.ToOffset();
            if (!target.InBounds(map) || !component.TryGet(target, out _))
            {
                AddIssue(cell, "DMSNF_RailDiag_DeadEnd".Translate());
            }
        }

        private void CheckBranch(Map map, MapComponent_RailCommands component, IntVec3 cell, RailAuxNode node)
        {
            for (int i = 0; i < RailBranch.SlotCount; i++)
            {
                RailDirection? direction = node.Slot(i);
                if (!direction.HasValue)
                {
                    continue;
                }

                IntVec3 target = cell + direction.Value.ToOffset();
                if (!target.InBounds(map) || !component.TryGet(target, out _))
                {
                    AddIssue(cell, "DMSNF_RailDiag_BranchEmptyExit".Translate(i));
                    return;
                }
            }
        }

        private void CheckLoadStation(Map map, IntVec3 cell)
        {
            if (!HasAdjacentPickupItem(map, cell))
            {
                AddIssue(cell, "DMSNF_RailDiag_LoadNoItems".Translate());
            }

            CompRailLoadFilter? loadFilter = CompRailLoadFilter.FindAt(map, cell);
            if (loadFilter != null && loadFilter.FilterEnabled && loadFilter.Filter.AllowedDefCount == 0)
            {
                AddIssue(cell, "DMSNF_RailDiag_LoadFilterEmpty".Translate());
            }
        }

        private void CheckUnloadStation(Map map, IntVec3 cell)
        {
            List<CompFeedContainer> feeds = AdjacentFeedContainers(map, cell);
            if (feeds.Count == 0)
            {
                AddIssue(cell, "DMSNF_RailDiag_UnloadNoContainer".Translate());
                return;
            }

            if (feeds.Count > 1)
            {
                int firstPriority = feeds[0].unloadPriority;
                bool allSame = true;
                for (int i = 1; i < feeds.Count; i++)
                {
                    if (feeds[i].unloadPriority != firstPriority)
                    {
                        allSame = false;
                        break;
                    }
                }

                if (allSame)
                {
                    AddIssue(cell, "DMSNF_RailDiag_UnloadSamePriority".Translate());
                }
            }
        }

        private void CheckWorkTile(Map map, IntVec3 cell)
        {
            List<IBillGiver> benches = AdjacentBenches(map, cell);
            if (benches.Count == 0)
            {
                AddIssue(cell, "DMSNF_RailDiag_WorkNoBench".Translate());
                return;
            }

            bool hasBill = false;
            bool hasContainer = false;
            bool needsAutomation = false;
            bool waitingFinish = false;
            bool notUsable = false;
            for (int i = 0; i < benches.Count; i++)
            {
                IBillGiver giver = benches[i];
                if (giver.BillStack != null && giver.BillStack.Count > 0)
                {
                    hasBill = true;
                }

                if (!giver.CurrentlyUsableForBills())
                {
                    notUsable = true;
                }

                if (giver is Thing thing)
                {
                    if (CompFeedContainer.FindFor(thing) != null)
                    {
                        hasContainer = true;
                    }

                    if (FortifiedBenchOperator.RequiresAutomationRetrofit(thing)
                        && !FortifiedBenchOperator.HasAutomationRetrofit(thing))
                    {
                        needsAutomation = true;
                    }

                    if (thing is Fortified.Building_WorkTableAutonomous fortBench
                        && fortBench.activeBill != null
                        && !fortBench.prepared)
                    {
                        waitingFinish = true;
                    }
                }
            }

            if (!hasBill)
            {
                AddIssue(cell, "DMSNF_RailDiag_WorkNoBill".Translate());
            }

            if (!hasContainer)
            {
                AddIssue(cell, "DMSNF_RailDiag_WorkNoContainer".Translate());
            }

            if (needsAutomation)
            {
                AddIssue(cell, "DMSNF_RailDiag_WorkNeedsAutomation".Translate());
            }

            if (waitingFinish)
            {
                AddIssue(cell, "DMSNF_RailDiag_WorkWaitingFinish".Translate());
            }

            if (notUsable)
            {
                AddIssue(cell, "DMSNF_RailDiag_WorkNotUsable".Translate());
            }
        }

        private static bool HasAdjacentPickupItem(Map map, IntVec3 center)
        {
            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = center + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (thing.def.category == ThingCategory.Item && thing.def.EverHaulable && thing.Spawned)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static List<CompFeedContainer> AdjacentFeedContainers(Map map, IntVec3 center)
        {
            List<CompFeedContainer> result = new List<CompFeedContainer>();
            HashSet<CompFeedContainer> seen = new HashSet<CompFeedContainer>();
            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = center + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    CompFeedContainer? feed = (things[j] as ThingWithComps)?.GetComp<CompFeedContainer>();
                    if (feed != null && seen.Add(feed))
                    {
                        result.Add(feed);
                    }
                }
            }

            return result;
        }

        private static List<IBillGiver> AdjacentBenches(Map map, IntVec3 center)
        {
            List<IBillGiver> result = new List<IBillGiver>();
            HashSet<Thing> seen = new HashSet<Thing>();
            for (int i = 0; i < AdjacentOffsets.Length; i++)
            {
                IntVec3 cell = center + AdjacentOffsets[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = cell.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing thing = things[j];
                    if (thing is IBillGiver giver && seen.Add(thing))
                    {
                        result.Add(giver);
                    }
                }
            }

            return result;
        }

        private void AddIssue(IntVec3 cell, string message)
        {
            issues.Add(new Issue { cell = cell, message = message });
        }

        private static readonly IntVec3[] AdjacentOffsets =
        {
            new IntVec3(0, 0, 0),
            new IntVec3(0, 0, 1),
            new IntVec3(0, 0, -1),
            new IntVec3(1, 0, 0),
            new IntVec3(-1, 0, 0)
        };
    }
}
