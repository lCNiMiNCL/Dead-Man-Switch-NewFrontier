using HarmonyLib;
using RimWorld;
using Verse;

namespace DMSNF.SpaceProject.Program
{
    /// <summary>
    /// 将航天数据与试验记录纳入原版研究项目的可开始判断。
    /// CanStartNow 控制 UI 的锁定状态；SetCurrentProject 防止其他代码绕过按钮直接启动。
    /// </summary>
    [HarmonyPatch(typeof(ResearchProjectDef), nameof(ResearchProjectDef.CanStartNow), MethodType.Getter)]
    public static class Patch_ResearchProjectDef_CanStartNow_AerospaceRequirements
    {
        [HarmonyPostfix]
        public static void Postfix(ResearchProjectDef __instance, ref bool __result)
        {
            if (__result && !AerospaceResearchGate.IsSatisfied(__instance))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.SetCurrentProject))]
    public static class Patch_ResearchManager_SetCurrentProject_AerospaceRequirements
    {
        [HarmonyPrefix]
        public static bool Prefix(ResearchProjectDef proj)
        {
            if (proj == null || !AerospaceResearchGate.HasRequirement(proj))
            {
                return true;
            }

            if (AerospaceResearchGate.IsSatisfied(proj))
            {
                return true;
            }

            Messages.Message(
                "DMSNF_AerospaceRequirementsUnmet".Translate(proj.LabelCap),
                MessageTypeDefOf.RejectInput,
                historical: false);
            return false;
        }
    }
}
