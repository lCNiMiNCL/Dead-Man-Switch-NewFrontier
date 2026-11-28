using System.Collections.Generic;
using DMSNF.ColonialOffice;
using RimWorld;
using UnityEngine;
using Verse;
using DMSNF.SpaceProject;
using DMSNF.SpaceProject.EngineTesting;

namespace DMSNF.SpaceProject.Program
{
    /// <summary>
    /// 发射台窗口：只读仪表盘。飞行任务由 PFL/原版事件登记，这里既不开始也不推进。
    /// 试车台走 <see cref="Dialog_EngineTestStand"/>，与本窗口无关。
    /// </summary>
    public sealed class Dialog_AerospaceProgram : Window
    {
        private readonly Comp_AerospaceFacility comp;
        private Vector2 scroll;

        private const float Pad = 16f;
        private const float RowHeight = 44f;

        public Dialog_AerospaceProgram(Comp_AerospaceFacility comp)
        {
            this.comp = comp;
            doCloseX = true;
            closeOnAccept = false;
            closeOnCancel = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(520f, 420f);

        public override void DoWindowContents(Rect inRect)
        {
            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            try
            {
                Rect inner = inRect.ContractedBy(Pad);

                string title = "DMSNF_AerospaceProgram_Title".Translate(comp.parent.LabelCap).ToString();
                float titleWidth = inner.width - 28f;
                float titleHeight = MeasureTitleHeight(title, titleWidth);

                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(inner.x, inner.y, titleWidth, titleHeight),
                    title,
                    ColonialOfficeUIUtility.SpecTextTitle,
                    GameFont.Medium);

                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(inner.x, inner.y + titleHeight, inner.width - 28f, 16f),
                    BuildStatsLine(),
                    ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Tiny);

                float top = Mathf.Max(inner.y + 48f, inner.y + titleHeight + 20f);
                Rect listRect = new Rect(inner.x, top, inner.width, inner.yMax - top - 12f);
                DrawActivities(listRect);
            }
            finally
            {
                Text.Font = previousFont;
                Text.Anchor = previousAnchor;
                GUI.color = Color.white;
            }
        }

        private string BuildStatsLine()
        {
            return "DMSNF_AerospaceProgram_Data".Translate(
                       AerospaceProgramUtility.CurrentData.ToString("0"))
                   + "    "
                   + "DMSNF_AerospaceProgram_Records".Translate(
                       CountCompletedRecords(),
                       CountTotalRecords());
        }

        /// <summary>
        /// 标题框按实际字形量高度：写死 24f 小于 Medium 行高，而 Widgets.Label 底层是
        /// GUI.Label，会按矩形裁剪，中文字形会被切掉底边。量法与其它窗口一致
        /// （Dialog_DMSColonialOfficeDeveloper.cs:37）。
        /// </summary>
        private static float MeasureTitleHeight(string title, float width)
        {
            GameFont previous = Text.Font;
            try
            {
                Text.Font = GameFont.Medium;
                return Mathf.Max(Text.CalcHeight(title, width), Text.LineHeightOf(GameFont.Medium));
            }
            finally
            {
                Text.Font = previous;
            }
        }

        private void DrawActivities(Rect outRect)
        {
            List<AerospaceActivityDef> activities = new List<AerospaceActivityDef>();
            List<AerospaceActivityDef> records = new List<AerospaceActivityDef>();
            foreach (AerospaceActivityDef activity in DefDatabase<AerospaceActivityDef>.AllDefsListForReading)
            {
                if (activity.source == AerospaceActivitySource.External)
                {
                    activities.Add(activity);
                }

                if (activity.grantsTestRecord)
                {
                    records.Add(activity);
                }
            }

            float contentHeight = 26f
                + activities.Count * (RowHeight + 2f)
                + 30f
                + records.Count * 20f
                + 8f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 20f, Mathf.Max(contentHeight, outRect.height));
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
            try
            {
                float y = 0f;
                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(0f, y, viewRect.width, 20f),
                    "DMSNF_AerospaceProgram_OperationsLaunchPad".Translate(),
                    ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Tiny);
                y += 24f;

                foreach (AerospaceActivityDef activity in activities)
                {
                    Rect row = new Rect(0f, y, viewRect.width, RowHeight);
                    ColonialOfficeUIUtility.DrawBoxSolid(row, ColonialOfficeUIUtility.SpecPanelBg);
                    ColonialOfficeUIUtility.DrawColoredLabel(
                        new Rect(row.x + 10f, row.y + 5f, row.width - 20f, 20f),
                        activity.LabelCap,
                        ColonialOfficeUIUtility.SpecTextTitle,
                        GameFont.Small);
                    ColonialOfficeUIUtility.DrawColoredLabel(
                        new Rect(row.x + 10f, row.y + 24f, row.width - 20f, 16f),
                        "DMSNF_AerospaceProgram_WaitingPfl".Translate(),
                        ColonialOfficeUIUtility.SpecTextMutedBlue,
                        GameFont.Tiny);
                    y += RowHeight + 2f;
                }

                y += 10f;
                ColonialOfficeUIUtility.DrawColoredLabel(
                    new Rect(0f, y, viewRect.width, 20f),
                    "DMSNF_AerospaceProgram_RecordsHeader".Translate(),
                    ColonialOfficeUIUtility.SpecTextMutedBlue,
                    GameFont.Tiny);
                y += 24f;

                foreach (AerospaceActivityDef activity in records)
                {
                    bool completed = AerospaceProgramUtility.HasTestRecord(activity);
                    int count = AerospaceProgramUtility.GetCompletionCount(activity);
                    string label = activity.LabelCap;
                    if (count > 1)
                    {
                        label += " ×" + count;
                    }

                    ColonialOfficeUIUtility.DrawColoredLabel(
                        new Rect(0f, y, 14f, 18f),
                        completed ? "\u2713" : "\u25CB",
                        completed ? ColonialOfficeUIUtility.SpecStatusGreen : ColonialOfficeUIUtility.SpecDisabledBg,
                        GameFont.Tiny);
                    ColonialOfficeUIUtility.DrawColoredLabel(
                        new Rect(16f, y, viewRect.width - 16f, 18f),
                        label,
                        completed ? ColonialOfficeUIUtility.SpecTextTitle : ColonialOfficeUIUtility.SpecTextMutedBlue,
                        GameFont.Tiny);
                    y += 20f;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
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
