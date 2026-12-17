using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF
{
    /// <summary>
    /// 河姆渡基站管理窗口：状态、归属河姆渡、制造、自动维护设置。
    /// 只读/写 Comp_RailBaseStation 的公开状态，不直接改轨道网格。
    /// </summary>
    public class Dialog_RailBaseStation : Window
    {
        private const float DialogWidth = 640f;
        private const float Pad = 12f;
        private const float HeaderHeight = 24f;
        private const float StatusHeight = 58f;
        private const float SectionGap = 10f;
        private const float RowHeight = 30f;
        private const float RowGap = 4f;
        private const float ButtonHeight = 28f;
        private const float ButtonWidth = 140f;
        private const float SmallButtonWidth = 70f;
        private const float ProgressHeight = 18f;
        private const float CostRowHeight = 22f;
        private const float HintHeight = 18f;

        private readonly Comp_RailBaseStation station;

        public Dialog_RailBaseStation(Comp_RailBaseStation station)
        {
            this.station = station;
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(DialogWidth, MeasureContentHeight() + (2f * Pad) + (2f * Margin));

        private float MeasureContentHeight()
        {
            int costRows = station.Props.manufactureCost?.Count ?? 0;
            float height = HeaderHeight + StatusHeight + SectionGap;
            height += HeaderHeight;
            height += Mathf.Max(2, station.Capacity) * (RowHeight + RowGap);
            height += SectionGap;
            height += HeaderHeight + HintHeight + (costRows * CostRowHeight) + ProgressHeight + ButtonHeight + 8f;
            height += SectionGap;
            height += (RowHeight * 4f) + (RowGap * 3f) + 8f + ButtonHeight;
            return height;
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameFont savedFont = Text.Font;
            Rect inner = inRect.ContractedBy(Pad);
            float y = inner.y;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(inner.x, y, inner.width, HeaderHeight),
                "DMSNF_RailBaseStation_Title".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Medium,
                TextAnchor.MiddleLeft);
            y += HeaderHeight;

            DrawStatus(new Rect(inner.x, y, inner.width, StatusHeight));
            y += StatusHeight + SectionGap;

            DrawOwnedSection(new Rect(inner.x, y, inner.width, Mathf.Max(2, station.Capacity) * (RowHeight + RowGap)));
            y += Mathf.Max(2, station.Capacity) * (RowHeight + RowGap) + SectionGap;

            float manufactureHeight = HeaderHeight + HintHeight + ((station.Props.manufactureCost?.Count ?? 0) * CostRowHeight)
                + ProgressHeight + ButtonHeight + 8f;
            DrawManufactureSection(new Rect(inner.x, y, inner.width, manufactureHeight));
            y += manufactureHeight + SectionGap;

            float maintenanceHeight = (RowHeight * 4f) + (RowGap * 3f);
            DrawMaintenanceSection(new Rect(inner.x, y, inner.width, maintenanceHeight));
            y += maintenanceHeight + 8f;

            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(inner.xMax - ButtonWidth, y, ButtonWidth, ButtonHeight),
                "DMSNF_RailSwitch_Close".Translate(),
                enabled: true))
            {
                Close();
            }

            Text.Font = savedFont;
        }

        private void DrawStatus(Rect rect)
        {
            int occupancy = station.CurrentOccupancy;
            string power = station.IsPoweredForUI
                ? "DMSNF_RailBaseStation_On".Translate().ToString()
                : "DMSNF_RailBaseStation_Off".Translate().ToString();

            string line1 = "DMSNF_RailBaseStation_StatusLine".Translate(occupancy, station.Capacity, power);
            string line2 = station.IsManufacturing
                ? "DMSNF_RailBaseStation_ManufacturingLine".Translate(station.WorkDone, station.WorkRequired).ToString()
                : "DMSNF_RailBaseStation_Idle".Translate().ToString();
            string line3 = station.HasRailAtInteractionCellForUI(out string dockReason)
                ? "DMSNF_RailBaseStation_DockReady".Translate().ToString()
                : dockReason;

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y, rect.width, Text.LineHeightOf(GameFont.Tiny)),
                line1,
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y + Text.LineHeightOf(GameFont.Tiny), rect.width, Text.LineHeightOf(GameFont.Tiny)),
                line2,
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y + (2f * Text.LineHeightOf(GameFont.Tiny)), rect.width, Text.LineHeightOf(GameFont.Tiny)),
                line3,
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);
        }

        private void DrawOwnedSection(Rect rect)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y, rect.width, HeaderHeight),
                "DMSNF_RailBaseStation_OwnedHeader".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Small,
                TextAnchor.MiddleLeft);

            float y = rect.y + HeaderHeight;
            List<Pawn> deployed = station.GetDeployedOwnedPawns();
            List<Pawn> stored = station.GetStoredPawnsSnapshot();

            if (deployed.Count == 0 && stored.Count == 0)
            {
                ColonialOfficeUIUtility.DrawChannelEmptyState(new Rect(rect.x, y, rect.width, RowHeight), "DMSNF_RailBaseStation_NoOwned".Translate());
                return;
            }

            for (int i = 0; i < deployed.Count; i++)
            {
                DrawPawnRow(new Rect(rect.x, y, rect.width, RowHeight), deployed[i], stored: false);
                y += RowHeight + RowGap;
            }

            for (int i = 0; i < stored.Count; i++)
            {
                DrawPawnRow(new Rect(rect.x, y, rect.width, RowHeight), stored[i], stored: true);
                y += RowHeight + RowGap;
            }
        }

        private void DrawPawnRow(Rect row, Pawn pawn, bool stored)
        {
            CompRailUnitId? unitId = pawn.GetComp<CompRailUnitId>();
            Need_MechEnergy? need = pawn.needs?.TryGetNeed<Need_MechEnergy>();
            string energy = need != null ? need.CurLevelPercentage.ToStringPercent() : "n/a";
            string hp = pawn.health?.summaryHealth?.SummaryHealthPercent.ToStringPercent() ?? "n/a";
            string status = stored
                ? "DMSNF_RailBaseStation_StatusStored".Translate().ToString()
                : "DMSNF_RailBaseStation_StatusDeployed".Translate().ToString();

            string label = "DMSNF_RailBaseStation_PawnRow".Translate(
                pawn.LabelShortCap,
                unitId?.UnitId ?? 0,
                status,
                energy,
                hp).ToString();

            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(row.x, row.y, row.width - SmallButtonWidth - 8f, row.height),
                label,
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);

            Rect buttonRect = new Rect(row.xMax - SmallButtonWidth, row.y + ((row.height - ButtonHeight) * 0.5f), SmallButtonWidth, ButtonHeight);
            if (stored)
            {
                bool canDeploy = station.CanDeploy(pawn, out string reason);
                if (ColonialOfficeUIUtility.DrawActionButton(buttonRect, "DMSNF_RailBaseStation_Deploy".Translate(), canDeploy)
                    && station.TryDeployPawn(pawn, out string deployReason))
                {
                    return;
                }

                if (!canDeploy)
                {
                    TooltipHandler.TipRegion(buttonRect, reason);
                }
            }
            else
            {
                bool canStore = station.CanStore(pawn, out string reason);
                if (ColonialOfficeUIUtility.DrawActionButton(buttonRect, "DMSNF_RailBaseStation_Store".Translate(), canStore)
                    && station.TryStorePawn(pawn, true, out string storeReason))
                {
                    return;
                }

                if (!canStore)
                {
                    TooltipHandler.TipRegion(buttonRect, reason);
                }
            }
        }

        private void DrawManufactureSection(Rect rect)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, rect.y, rect.width, HeaderHeight),
                "DMSNF_RailBaseStation_ManufactureHeader".Translate(),
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Small,
                TextAnchor.MiddleLeft);

            float y = rect.y + HeaderHeight;
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(rect.x, y, rect.width, HintHeight),
                "DMSNF_RailBaseStation_LoadHint".Translate(station.TotalStored, station.InputCapacity),
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Tiny,
                TextAnchor.MiddleLeft);
            y += HintHeight;

            List<ThingDefCountClass> costs = station.Props.manufactureCost;
            if (!station.HasValidManufactureCost)
            {
                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(rect.x, y, rect.width, CostRowHeight),
                    "DMSNF_RailBaseStation_ConfigNoCost".Translate(),
                    ColonialOfficeUIUtility.SpecDanger,
                    GameFont.Tiny,
                    TextAnchor.MiddleLeft);
                y += CostRowHeight;
            }
            else if (costs != null)
            {
                for (int i = 0; i < costs.Count; i++)
                {
                    ThingDefCountClass cost = costs[i];
                    if (cost?.thingDef == null)
                    {
                        continue;
                    }

                    string text = "DMSNF_RailBaseStation_CostRow".Translate(
                        cost.thingDef.LabelCap,
                        station.StoredOf(cost.thingDef),
                        cost.count);
                    ColonialOfficeUIUtility.DrawColoredLabel(
                        new Rect(rect.x, y, rect.width, CostRowHeight),
                        text,
                        ColonialOfficeUIUtility.SpecTextMutedBlue,
                        GameFont.Tiny,
                        TextAnchor.MiddleLeft);
                    y += CostRowHeight;
                }
            }

            DrawProgressBar(new Rect(rect.x, y, rect.width, ProgressHeight), station.WorkDone / (float)station.WorkRequired);
            y += ProgressHeight + 4f;

            bool canStart = station.CanStartManufacture(out string startReason);
            if (station.IsManufacturing)
            {
                if (ColonialOfficeUIUtility.DrawTintedActionButton(
                    new Rect(rect.x, y, ButtonWidth, ButtonHeight),
                    "DMSNF_RailBaseStation_CancelManufacture".Translate(),
                    true,
                    ColonialOfficeUIUtility.SpecDanger,
                    ColonialOfficeUIUtility.SpecAmber)
                    && !station.TryCancelManufacture(out string cancelReason))
                {
                    Messages.Message(cancelReason, MessageTypeDefOf.RejectInput, false);
                }
            }
            else
            {
                if (ColonialOfficeUIUtility.DrawActionButton(
                    new Rect(rect.x, y, ButtonWidth, ButtonHeight),
                    "DMSNF_RailBaseStation_StartManufacture".Translate(),
                    canStart)
                    && !station.TryStartManufacture(out string startFailReason))
                {
                    Messages.Message(startFailReason, MessageTypeDefOf.RejectInput, false);
                }

                if (!canStart)
                {
                    TooltipHandler.TipRegion(new Rect(rect.x, y, ButtonWidth, ButtonHeight), startReason);
                }
            }

        }

        private void DrawProgressBar(Rect rect, float fill)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.08f, 0.09f, 0.12f, 0.9f));
            float clamped = Mathf.Clamp01(fill);
            if (clamped > 0f)
            {
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width * clamped, rect.height), new Color(0.35f, 0.75f, 0.55f, 0.95f));
            }

            Widgets.DrawBox(rect, 1, null);
            ColonialOfficeUIUtility.DrawColoredLabel(
                rect,
                station.WorkDone + " / " + station.WorkRequired,
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Tiny,
                TextAnchor.MiddleCenter);
        }

        private void DrawMaintenanceSection(Rect rect)
        {
            float y = rect.y;
            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(rect.x, y, ButtonWidth, RowHeight),
                station.AutoReleaseEnabled
                    ? "DMSNF_RailBaseStation_AutoReleaseOn".Translate()
                    : "DMSNF_RailBaseStation_AutoReleaseOff".Translate(),
                true))
            {
                station.AutoReleaseEnabled = !station.AutoReleaseEnabled;
            }

            y += RowHeight + RowGap;
            DrawThresholdRow(
                new Rect(rect.x, y, rect.width, RowHeight),
                "DMSNF_RailBaseStation_ReleaseThreshold".Translate(),
                station.AutoReleaseThresholdPercent,
                value => station.AutoReleaseThresholdPercent = value);

            y += RowHeight + RowGap;
            if (ColonialOfficeUIUtility.DrawActionButton(
                new Rect(rect.x, y, ButtonWidth, RowHeight),
                station.AutoDockOnlyWhenNeeded
                    ? "DMSNF_RailBaseStation_AutoDockOnlyWhenNeededOn".Translate()
                    : "DMSNF_RailBaseStation_AutoDockOnlyWhenNeededOff".Translate(),
                true))
            {
                station.AutoDockOnlyWhenNeeded = !station.AutoDockOnlyWhenNeeded;
            }

            y += RowHeight + RowGap;
            DrawThresholdRow(
                new Rect(rect.x, y, rect.width, RowHeight),
                "DMSNF_RailBaseStation_AutoDockThreshold".Translate(),
                station.AutoDockEnergyThresholdPercent,
                value => station.AutoDockEnergyThresholdPercent = value);
        }

        private static void DrawThresholdRow(Rect row, string label, int value, System.Action<int> setter)
        {
            ColonialOfficeUIUtility.DrawColoredLabel(
                new Rect(row.x, row.y, 200f, row.height),
                label,
                ColonialOfficeUIUtility.SpecTextMutedBlue,
                GameFont.Small,
                TextAnchor.MiddleLeft);

            int step = RailStepUtility.DeltaFromModifiers();
            Rect minusRect = new Rect(row.x + 200f, row.y + ((row.height - 24f) * 0.5f), 24f, 24f);
            Rect valueRect = new Rect(minusRect.xMax + 6f, row.y, 80f, row.height);
            Rect plusRect = new Rect(valueRect.xMax + 6f, minusRect.y, 24f, 24f);

            if (ColonialOfficeUIUtility.DrawSmallStepButton(minusRect, "−", value > 0))
            {
                setter(Mathf.Max(0, value - step));
            }

            ColonialOfficeUIUtility.DrawColoredLabel(
                valueRect,
                value + "%",
                ColonialOfficeUIUtility.SpecTextTitle,
                GameFont.Small,
                TextAnchor.MiddleCenter);

            if (ColonialOfficeUIUtility.DrawSmallStepButton(plusRect, "+", value < 100))
            {
                setter(Mathf.Min(100, value + step));
            }
        }
    }
}
