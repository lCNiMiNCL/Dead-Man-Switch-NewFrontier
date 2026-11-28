using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using DMSNF.SpaceProject;

namespace DMSNF.SpaceProject.Program
{
    /// <summary>
    /// 在原生研究页左侧详情中显示航天数据和试验记录，并在门槛不足时接管开始按钮。
    /// 只处理挂了 ModExtension_AerospaceResearchRequirement 的项目，不影响其它研究页。
    /// </summary>
    [HarmonyPatch(typeof(MainTabWindow_Research), "DrawResearchPrerequisites")]
    public static class Patch_MainTabWindow_Research_DrawAerospaceRequirements
    {
        [HarmonyPostfix]
        public static void Postfix(Rect rect, ref float y, ResearchProjectDef project)
        {
            AerospaceRequirementStatus? status = AerospaceResearchGate.GetStatus(project);
            if (status == null)
            {
                return;
            }

            y += 4f;

            if (status.RequiredData > 0f)
            {
                string dataLine = "DMSNF_AerospaceDataRequirement".Translate(
                    status.CurrentData.ToString("0"),
                    status.RequiredData.ToString("0")).ToString();
                DrawColoredLabel(rect, ref y, dataLine, status.DataSatisfied);
            }

            IReadOnlyList<AerospaceActivityDef> records = status.RequiredRecords;
            if (records.Count > 0)
            {
                Widgets.Label(rect, ref y, "DMSNF_AerospaceTestRecordsHeader".Translate().ToString());
                for (int i = 0; i < records.Count; i++)
                {
                    AerospaceActivityDef activity = records[i];
                    if (activity == null)
                    {
                        continue;
                    }

                    bool completed = AerospaceProgramUtility.HasTestRecord(activity);
                    string line = (completed ? "✓ " : "○ ") + activity.LabelCap.ToString();
                    DrawColoredLabel(rect, ref y, line, completed);
                }
            }
        }

        private static void DrawColoredLabel(Rect rect, ref float y, string text, bool satisfied)
        {
            Color previous = GUI.color;
            GUI.color = satisfied
                ? new Color(0.45f, 0.78f, 0.48f)
                : new Color(0.92f, 0.45f, 0.38f);
            Widgets.Label(rect, ref y, text);
            GUI.color = previous;
        }
    }

    [HarmonyPatch(typeof(MainTabWindow_Research), "DrawStartButton")]
    public static class Patch_MainTabWindow_Research_DrawAerospaceStartButton
    {
        private static readonly FieldInfo? SelectedProjectField =
            AccessTools.Field(typeof(MainTabWindow_Research), "selectedProject");

        [HarmonyPrefix]
        public static bool Prefix(MainTabWindow_Research __instance, Rect startButRect)
        {
            ResearchProjectDef? selected = GetSelectedProject(__instance);
            if (selected == null || selected.IsFinished || Find.ResearchManager == null)
            {
                return true;
            }

            if (Find.ResearchManager.IsCurrentProject(selected))
            {
                return true;
            }

            // 让原版先显示前置、研究台等原生锁定原因；原生条件齐备后再由本补丁显示航天门槛。
            if (!selected.PrerequisitesCompleted || !selected.PlayerHasAnyAppropriateResearchBench)
            {
                return true;
            }

            AerospaceRequirementStatus? status = AerospaceResearchGate.GetStatus(selected);
            if (status == null || status.IsSatisfied)
            {
                return true;
            }

            DrawLockedButton(startButRect, status);
            return false;
        }

        private static ResearchProjectDef? GetSelectedProject(MainTabWindow_Research window)
        {
            return SelectedProjectField?.GetValue(window) as ResearchProjectDef;
        }

        private static void DrawLockedButton(Rect rect, AerospaceRequirementStatus status)
        {
            Widgets.DrawHighlight(rect);
            Rect inner = rect.ContractedBy(4f);

            TextAnchor previousAnchor = Text.Anchor;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(inner, "DMSNF_AerospaceResearchLocked".Translate().ToString());
            Text.Anchor = previousAnchor;

            TooltipHandler.TipRegion(rect, BuildLockedTooltip(status));
        }

        private static string BuildLockedTooltip(AerospaceRequirementStatus status)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("DMSNF_AerospaceResearchLocked".Translate().ToString());

            if (!status.DataSatisfied)
            {
                builder.AppendLine("DMSNF_AerospaceDataRequirement".Translate(
                    status.CurrentData.ToString("0"),
                    status.RequiredData.ToString("0")).ToString());
            }

            if (status.MissingRecords.Count > 0)
            {
                builder.AppendLine("DMSNF_AerospaceTestRecordsMissing".Translate().ToString());
                for (int i = 0; i < status.MissingRecords.Count; i++)
                {
                    builder.AppendLine("  - " + status.MissingRecords[i].LabelCap);
                }
            }

            return builder.ToString().TrimEndNewlines();
        }
    }
}
