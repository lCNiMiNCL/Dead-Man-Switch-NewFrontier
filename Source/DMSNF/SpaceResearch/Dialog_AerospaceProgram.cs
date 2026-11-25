using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 空天计划窗口。试车台列出可开始的发动机试车；发射台列出 PFL/原版飞行事件对应的活动，
    /// 只展示记录状态，不提供“点按钮完成”的入口。
    /// </summary>
    public sealed class Dialog_AerospaceProgram : Window
    {
        private const float Pad = 12f;
        private const float RowHeight = 58f;
        private const float RowGap = 4f;
        private const float RecordRowHeight = 22f;
        private const float ButtonWidth = 108f;
        private const float ButtonHeight = 28f;

        private readonly Comp_AerospaceFacility comp;
        private Vector2 scroll;

        public Dialog_AerospaceProgram(Comp_AerospaceFacility comp)
        {
            this.comp = comp;
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(780f, 660f);

        public override void DoWindowContents(Rect inRect)
        {
            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;
            try
            {
                Rect inner = inRect.ContractedBy(Pad);
                float y = inner.y;

                Text.Font = GameFont.Medium;
                Widgets.Label(
                    new Rect(inner.x, y, inner.width, 32f),
                    "DMSNF_AerospaceProgram_Title".Translate(comp.parent.LabelCap).ToString());
                y += 34f;

                Text.Font = GameFont.Small;
                Widgets.Label(new Rect(inner.x, y, inner.width, 24f), BuildStatsLine());
                y += 26f;

                Text.Font = GameFont.Tiny;
                GUI.color = new Color(0.7f, 0.75f, 0.8f);
                Widgets.Label(
                    new Rect(inner.x, y, inner.width, 32f),
                    "DMSNF_AerospaceProgram_Hint".Translate().ToString());
                GUI.color = previousColor;
                y += 36f;

                Text.Font = GameFont.Small;
                if (comp.IsRunning)
                {
                    DrawActiveOperation(new Rect(inner.x, y, inner.width, 54f));
                    y += 60f;
                }

                Rect listRect = new Rect(inner.x, y, inner.width, inner.yMax - y - 40f);
                DrawOperationsList(listRect);

                Rect closeRect = new Rect(inner.xMax - 120f, inner.yMax - 32f, 120f, 30f);
                if (Widgets.ButtonText(closeRect, "DMSNF_AerospaceProgram_Close".Translate()))
                {
                    Close();
                }
            }
            finally
            {
                Text.Font = previousFont;
                Text.Anchor = previousAnchor;
                GUI.color = previousColor;
            }
        }

        private string BuildStatsLine()
        {
            CompRefuelable? fuel = comp.parent.GetComp<CompRefuelable>();
            string fuelText = fuel == null
                ? "DMSNF_AerospaceProgram_NoFuelTank".Translate().ToString()
                : "DMSNF_AerospaceProgram_Fuel".Translate(
                    fuel.Fuel.ToString("0"),
                    fuel.Props.fuelCapacity.ToString("0")).ToString();
            return "DMSNF_AerospaceProgram_Data".Translate(
                       AerospaceProgramUtility.CurrentData.ToString("0"))
                   + "    "
                   + "DMSNF_AerospaceProgram_Records".Translate(
                       CountCompletedRecords(),
                       CountTotalRecords())
                   + "    "
                   + fuelText;
        }

        private void DrawActiveOperation(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.12f, 0.16f, 0.2f));
            Text.Font = GameFont.Small;
            Widgets.Label(
                new Rect(rect.x + 8f, rect.y + 4f, rect.width - 140f, 24f),
                "DMSNF_AerospaceProgram_Active".Translate(
                    comp.ActiveActivity!.LabelCap,
                    comp.Progress01.ToStringPercent()).ToString());

            Rect barRect = new Rect(rect.x + 8f, rect.y + 30f, rect.width - 160f, 16f);
            Widgets.FillableBar(barRect, comp.Progress01);

            Text.Font = GameFont.Tiny;
            Widgets.Label(
                new Rect(barRect.xMax + 8f, rect.y + 28f, 120f, 20f),
                "DMSNF_AerospaceProgram_Remaining".Translate(
                    comp.WorkLeft.ToString("0")).ToString());

            Rect cancelRect = new Rect(rect.xMax - ButtonWidth - 8f, rect.y + 13f, ButtonWidth, ButtonHeight);
            if (Widgets.ButtonText(cancelRect, "DMSNF_AerospaceProgram_Cancel".Translate()))
            {
                ConfirmCancel();
            }
        }

        private void DrawOperationsList(Rect outRect)
        {
            List<AerospaceActivityDef> activities = new List<AerospaceActivityDef>();
            List<AerospaceActivityDef> records = new List<AerospaceActivityDef>();
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (comp.CanHost(activity))
                {
                    activities.Add(activity);
                }

                if (activity.grantsTestRecord)
                {
                    records.Add(activity);
                }
            }

            float contentHeight = 30f
                + (activities.Count * (RowHeight + RowGap))
                + 30f
                + (records.Count * RecordRowHeight)
                + 12f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 20f, Mathf.Max(contentHeight, outRect.height));
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            try
            {
                float y = 0f;
                Text.Font = GameFont.Small;
                string header = comp.FacilityProps.kind == AerospaceFacilityKind.TestStand
                    ? "DMSNF_AerospaceProgram_OperationsTestStand".Translate().ToString()
                    : "DMSNF_AerospaceProgram_OperationsLaunchPad".Translate().ToString();
                Widgets.Label(new Rect(0f, y, viewRect.width, 24f), header);
                y += 28f;

                foreach (AerospaceActivityDef activity in activities)
                {
                    DrawOperationRow(new Rect(0f, y, viewRect.width, RowHeight), activity);
                    y += RowHeight + RowGap;
                }

                y += 8f;
                Widgets.Label(
                    new Rect(0f, y, viewRect.width, 24f),
                    "DMSNF_AerospaceProgram_RecordsHeader".Translate().ToString());
                y += 26f;

                Text.Font = GameFont.Tiny;
                foreach (AerospaceActivityDef activity in records)
                {
                    DrawRecordRow(new Rect(0f, y, viewRect.width, RecordRowHeight), activity);
                    y += RecordRowHeight;
                }
            }
            finally
            {
                Text.Font = GameFont.Small;
                Widgets.EndScrollView();
            }
        }

        private void DrawOperationRow(Rect rect, AerospaceActivityDef activity)
        {
            if (Mouse.IsOver(rect))
            {
                Widgets.DrawHighlight(rect);
            }

            Widgets.DrawBoxSolid(
                new Rect(rect.x, rect.yMax - 1f, rect.width, 1f),
                new Color(1f, 1f, 1f, 0.07f));

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(rect.x + 6f, rect.y + 4f, rect.width - 130f, 24f), activity.LabelCap);

            Text.Font = GameFont.Tiny;
            Color previous = GUI.color;
            GUI.color = new Color(0.75f, 0.8f, 0.85f);
            Widgets.Label(
                new Rect(rect.x + 6f, rect.y + 26f, rect.width - 130f, 30f),
                BuildActivityInfo(activity));
            GUI.color = previous;
            Text.Font = GameFont.Small;

            Rect buttonRect = new Rect(rect.xMax - ButtonWidth - 8f, rect.y + 14f, ButtonWidth, ButtonHeight);
            if (activity.source == AerospaceActivitySource.External)
            {
                DrawMutedButton(buttonRect, "DMSNF_AerospaceProgram_Pfl".Translate().ToString());
            }
            else if (comp.IsRunning && comp.ActiveActivity == activity)
            {
                DrawMutedButton(buttonRect, "DMSNF_AerospaceProgram_ActiveShort".Translate().ToString());
            }
            else
            {
                DrawStartButton(buttonRect, activity);
            }

            if (!activity.description.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, activity.description);
            }
        }

        private void DrawStartButton(Rect rect, AerospaceActivityDef activity)
        {
            AerospaceStartBlock block = comp.GetStartBlock(activity);
            if (block == AerospaceStartBlock.None)
            {
                if (Widgets.ButtonText(rect, "DMSNF_AerospaceProgram_Start".Translate()))
                {
                    ConfirmStart(activity);
                }

                return;
            }

            DrawMutedButton(rect, "DMSNF_AerospaceProgram_Start".Translate().ToString());
            TooltipHandler.TipRegion(rect, GetBlockReason(block, activity));
        }

        private void DrawMutedButton(Rect rect, string label)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.2f, 0.22f, 0.25f));
            TextAnchor previousAnchor = Text.Anchor;
            Color previous = GUI.color;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = new Color(0.6f, 0.65f, 0.7f);
            Widgets.Label(rect, label);
            GUI.color = previous;
            Text.Anchor = previousAnchor;
        }

        private void DrawRecordRow(Rect rect, AerospaceActivityDef activity)
        {
            bool completed = AerospaceProgramUtility.HasTestRecord(activity);
            int count = AerospaceProgramUtility.GetCompletionCount(activity);
            string label = (completed ? "✓ " : "○ ") + activity.LabelCap;
            if (count > 1)
            {
                label += " ×" + count;
            }

            Color previous = GUI.color;
            GUI.color = completed
                ? new Color(0.45f, 0.78f, 0.48f)
                : new Color(0.65f, 0.68f, 0.72f);
            Widgets.Label(new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height), label);
            GUI.color = previous;
        }

        private string BuildActivityInfo(AerospaceActivityDef activity)
        {
            StringBuilder builder = new StringBuilder();
            if (activity.source == AerospaceActivitySource.External)
            {
                builder.Append("DMSNF_AerospaceProgram_WaitingPfl".Translate());
            }
            else
            {
                builder.Append(GetBlockReason(comp.GetStartBlock(activity), activity));
                builder.Append(" · ")
                    .Append("DMSNF_AerospaceProgram_Cost".Translate(
                        activity.fuelCost,
                        activity.workAmount.ToStringTicksToPeriod()));
            }

            builder.Append(" · ").Append(BuildRewardText(activity));
            return builder.ToString();
        }

        private string BuildRewardText(AerospaceActivityDef activity)
        {
            int prior = AerospaceProgramUtility.GetCompletionCount(activity);
            float reward = AerospaceProgramMath.CalculateCompletionReward(
                activity.firstCompletionData,
                activity.repeatDataMultiplier,
                prior);
            string text = prior == 0
                ? "DMSNF_AerospaceProgram_RewardFirst".Translate(reward.ToString("0")).ToString()
                : "DMSNF_AerospaceProgram_RewardRepeat".Translate(reward.ToString("0")).ToString();
            if (prior == 0 && activity.grantsTestRecord)
            {
                text += "DMSNF_AerospaceProgram_RewardRecord".Translate().ToString();
            }

            return text;
        }

        private string GetBlockReason(AerospaceStartBlock block, AerospaceActivityDef activity)
        {
            switch (block)
            {
                case AerospaceStartBlock.None:
                    return "DMSNF_AerospaceProgram_Ready".Translate().ToString();
                case AerospaceStartBlock.Busy:
                    return "DMSNF_AerospaceProgram_Busy".Translate().ToString();
                case AerospaceStartBlock.ResearchMissing:
                    return "DMSNF_AerospaceProgram_NeedResearch".Translate(
                        activity.researchPrerequisite?.LabelCap ?? string.Empty).ToString();
                case AerospaceStartBlock.FuelMissing:
                    CompRefuelable? fuel = comp.parent.GetComp<CompRefuelable>();
                    return "DMSNF_AerospaceProgram_NoFuel".Translate(
                        activity.fuelCost,
                        (fuel?.Fuel ?? 0f).ToString("0")).ToString();
                case AerospaceStartBlock.NotStartable:
                    return "DMSNF_AerospaceProgram_NotStartable".Translate().ToString();
                default:
                    return "DMSNF_AerospaceProgram_Invalid".Translate().ToString();
            }
        }

        private void ConfirmStart(AerospaceActivityDef activity)
        {
            TaggedString text = "DMSNF_AerospaceProgram_ConfirmStart".Translate(
                activity.LabelCap,
                activity.fuelCost,
                activity.workAmount.ToStringTicksToPeriod());
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () =>
            {
                if (!comp.TryStart(activity, out string? reason) && !reason.NullOrEmpty())
                {
                    Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
                }
            }));
        }

        private void ConfirmCancel()
        {
            if (comp.ActiveActivity == null)
            {
                return;
            }

            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "DMSNF_AerospaceProgram_ConfirmCancel".Translate(comp.ActiveActivity.LabelCap),
                comp.Cancel,
                destructive: true));
        }

        private static int CountTotalRecords()
        {
            int total = 0;
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (activity.grantsTestRecord)
                {
                    total++;
                }
            }

            return total;
        }

        private static int CountCompletedRecords()
        {
            int completed = 0;
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (activity.grantsTestRecord && AerospaceProgramUtility.HasTestRecord(activity))
                {
                    completed++;
                }
            }

            return completed;
        }
    }
}
