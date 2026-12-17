using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 轨道控制中心：统一入口，集中列出当前地图上的道岔、收料仓和河姆渡编号。
    /// 点击条目直接打开各自原有的配置窗口；不改变任何运行期逻辑。
    /// </summary>
    public class Dialog_RailControlHub : Window
    {
        private const float DialogWidth = 620f;
        private const float Pad = 12f;
        private const float ListHeight = 440f;
        private const float HeaderHeight = 22f;
        private const float RowHeight = 28f;
        private const float RowGap = 2f;
        private const float SectionGap = 8f;
        private const float FooterGap = 10f;
        private const float ToggleRowHeight = 28f;
        private const float ToggleRowGap = 8f;
        private const float ToggleButtonWidth = 220f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 28f;
        private const float ScrollbarWidth = 20f;

        private readonly List<Thing> branchThings = new List<Thing>();
        private readonly List<Thing> loadStationThings = new List<Thing>();
        private readonly List<Thing> containerThings = new List<Thing>();
        private readonly List<Thing> baseStationThings = new List<Thing>();
        private readonly List<Thing> mechThings = new List<Thing>();
        private Vector2 scrollPosition;

        public Dialog_RailControlHub()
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
            height += ToggleRowHeight + ToggleRowGap;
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
                "DMSNF_RailControl_Title".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.UpperLeft);
            y += Text.LineHeightOf(GameFont.Medium) + 8f;

            ColonialOfficeUIUtility.DrawBriefDescription(
                inner, ref y, "DMSNF_RailControl_Hint".Translate(), GameFont.Tiny, 10f);

            DrawOverlayToggle(new Rect(inner.x, y, inner.width, ToggleRowHeight));
            y += ToggleRowHeight + ToggleRowGap;

            DrawList(new Rect(inner.x, y, inner.width, ListHeight));
            y += ListHeight + FooterGap;

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.x, y, ButtonWidth, ButtonHeight),
                "DMSNF_RailControl_Refresh".Translate(),
                enabled: true))
            {
                Refresh();
            }

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.x + ButtonWidth + 8f, y, ButtonWidth, ButtonHeight),
                "DMSNF_RailDiag_Title".Translate(),
                enabled: true))
            {
                Find.WindowStack.Add(new Dialog_RailDiagnostics());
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

        private void DrawOverlayToggle(Rect row)
        {
            bool enabled = DMSNF_Mod.Settings?.railOverlayEnabled ?? false;
            string state = enabled
                ? "DMSNF_RailControl_On".Translate().ToString()
                : "DMSNF_RailControl_Off".Translate().ToString();

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(row.x, row.y, ToggleButtonWidth, row.height),
                "DMSNF_RailControl_Overlay".Translate(state),
                enabled: true))
            {
                if (DMSNF_Mod.Settings != null)
                {
                    DMSNF_Mod.Settings.railOverlayEnabled = !enabled;
                }
            }
        }

        private void DrawList(Rect listRect)
        {
            float neededHeight = MeasureListHeight();
            Rect viewRect = new Rect(0f, 0f, listRect.width - ScrollbarWidth, Mathf.Max(listRect.height, neededHeight));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

            float y = 0f;
            DrawSection(viewRect, ref y, "DMSNF_RailControl_Branches", branchThings, OpenBranch);
            DrawSection(viewRect, ref y, "DMSNF_RailControl_LoadStations", loadStationThings, OpenLoadStation, LoadStationLabel);
            DrawSection(viewRect, ref y, "DMSNF_RailControl_Containers", containerThings, OpenContainer, ContainerLabel);
            DrawSection(viewRect, ref y, "DMSNF_RailControl_BaseStations", baseStationThings, OpenBaseStation, BaseStationLabel);
            DrawSection(viewRect, ref y, "DMSNF_RailControl_Mechs", mechThings, OpenMech, MechLabel);

            Widgets.EndScrollView();
        }

        private void DrawSection(
            Rect viewRect,
            ref float y,
            string headerKey,
            List<Thing> items,
            System.Action<Thing> open,
            System.Func<Thing, string>? labelFormatter = null)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(viewRect.x, y, viewRect.width, HeaderHeight),
                headerKey.Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Small,
                TextAnchor.MiddleLeft);
            y += HeaderHeight;

            if (items.Count == 0)
            {
                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(viewRect.x, y, viewRect.width, RowHeight),
                    "DMSNF_RailControl_None".Translate(),
                    ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Tiny,
                    TextAnchor.MiddleLeft);
                y += RowHeight + RowGap + SectionGap;
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Thing thing = items[i];
                string label = labelFormatter != null ? labelFormatter(thing) : thing.LabelShortCap.ToString();
                if (ColonialOfficeUIUtility.DrawActionButton(
                    new Rect(viewRect.x, y, viewRect.width, RowHeight),
                    label,
                    enabled: true))
                {
                    open(thing);
                }

                y += RowHeight + RowGap;
            }

            y += SectionGap;
        }

        private float MeasureListHeight()
        {
            return MeasureSectionHeight(branchThings.Count)
                + MeasureSectionHeight(loadStationThings.Count)
                + MeasureSectionHeight(containerThings.Count)
                + MeasureSectionHeight(baseStationThings.Count)
                + MeasureSectionHeight(mechThings.Count);
        }

        private static float MeasureSectionHeight(int count)
        {
            return HeaderHeight + (Mathf.Max(1, count) * (RowHeight + RowGap)) + SectionGap;
        }

        private void Refresh()
        {
            branchThings.Clear();
            loadStationThings.Clear();
            containerThings.Clear();
            baseStationThings.Clear();
            mechThings.Clear();

            Map? map = Find.CurrentMap;
            if (map == null)
            {
                return;
            }

            List<Building> buildings = map.listerBuildings.allBuildingsColonist;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                if (building is ThingWithComps thingWithComps)
                {
                    if (thingWithComps.GetComp<CompRailBranch>() != null)
                    {
                        branchThings.Add(building);
                    }

                    if (thingWithComps.GetComp<CompFeedContainer>() != null)
                    {
                        containerThings.Add(building);
                    }

                    CompRailCommandSource? commandSource = thingWithComps.GetComp<CompRailCommandSource>();
                    if (commandSource != null && commandSource.Kind == RailCommandKind.LoadStation)
                    {
                        loadStationThings.Add(building);
                    }

                    if (thingWithComps.GetComp<Comp_RailBaseStation>() != null)
                    {
                        baseStationThings.Add(building);
                    }
                }
            }

            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn.GetComp<CompRailUnitId>() != null)
                {
                    mechThings.Add(pawn);
                }
            }
        }

        private static string LoadStationLabel(Thing thing)
        {
            CompRailLoadFilter? filter = (thing as ThingWithComps)?.GetComp<CompRailLoadFilter>();
            string state = filter == null || !filter.FilterEnabled
                ? "DMSNF_RailLoadFilter_Off".Translate().ToString()
                : "DMSNF_RailLoadFilter_On".Translate(filter.Filter.AllowedDefCount).ToString();
            return "DMSNF_RailControl_LoadStationRow".Translate(thing.LabelShortCap, state).ToString();
        }

        private static string ContainerLabel(Thing thing)
        {
            CompFeedContainer? feed = (thing as ThingWithComps)?.GetComp<CompFeedContainer>();
            if (feed == null)
            {
                return thing.LabelShortCap.ToString();
            }

            string bench = feed.BoundBench?.LabelShortCap.ToString()
                ?? "DMSNF_FeedContainer_None".Translate().ToString();
            return "DMSNF_RailControl_ContainerRow".Translate(
                thing.LabelShortCap,
                feed.TotalStored,
                feed.Props.capacity,
                feed.unloadPriority,
                bench).ToString();
        }

        private static string BaseStationLabel(Thing thing)
        {
            Comp_RailBaseStation? comp = (thing as ThingWithComps)?.GetComp<Comp_RailBaseStation>();
            if (comp == null)
            {
                return thing.LabelShortCap.ToString();
            }

            string power = comp.IsPoweredForUI
                ? "DMSNF_RailBaseStation_On".Translate().ToString()
                : "DMSNF_RailBaseStation_Off".Translate().ToString();
            string work = comp.IsManufacturing
                ? "DMSNF_RailControl_BaseStationWorking".Translate().ToString()
                : "DMSNF_RailControl_BaseStationIdle".Translate().ToString();

            return "DMSNF_RailControl_BaseStationRow".Translate(
                thing.LabelShortCap,
                comp.CurrentOccupancy,
                comp.Capacity,
                power,
                work).ToString();
        }

        private static string MechLabel(Thing thing)
        {
            Pawn? pawn = thing as Pawn;
            CompRailUnitId? unitId = pawn?.GetComp<CompRailUnitId>();
            if (unitId == null)
            {
                return thing.LabelShortCap.ToString();
            }

            string home = unitId.HomeStationComp?.parent.LabelShortCap.ToString()
                ?? "DMSNF_RailBaseStation_None".Translate().ToString();
            string cargo = pawn?.carryTracker?.CarriedThing != null
                ? pawn.carryTracker.CarriedThing.LabelShort.ToString()
                : "DMSNF_RailControl_None".Translate().ToString();
            return "DMSNF_RailControl_MechRow".Translate(
                pawn?.LabelShortCap.ToString() ?? thing.LabelShortCap.ToString(),
                unitId.UnitId,
                home,
                cargo).ToString();
        }

        private void OpenBranch(Thing thing)
        {
            CompRailBranch? comp = (thing as ThingWithComps)?.GetComp<CompRailBranch>();
            if (comp != null)
            {
                Find.WindowStack.Add(new Dialog_RailSwitch(comp));
            }
        }

        private void OpenLoadStation(Thing thing)
        {
            CompRailLoadFilter? comp = (thing as ThingWithComps)?.GetComp<CompRailLoadFilter>();
            if (comp != null)
            {
                Find.WindowStack.Add(new Dialog_RailLoadFilter(comp));
            }
        }

        private void OpenContainer(Thing thing)
        {
            CompFeedContainer? comp = (thing as ThingWithComps)?.GetComp<CompFeedContainer>();
            if (comp != null)
            {
                Find.WindowStack.Add(new Dialog_FeedFilter(comp));
            }
        }

        private void OpenBaseStation(Thing thing)
        {
            Comp_RailBaseStation? comp = (thing as ThingWithComps)?.GetComp<Comp_RailBaseStation>();
            if (comp != null)
            {
                Find.WindowStack.Add(new Dialog_RailBaseStation(comp));
            }
        }

        private void OpenMech(Thing thing)
        {
            CompRailUnitId? comp = (thing as Pawn)?.GetComp<CompRailUnitId>();
            if (comp != null)
            {
                Find.WindowStack.Add(new Dialog_RailUnitId(comp));
            }
        }
    }
}
