using System.Collections.Generic;
using Verse;

namespace DMS.NF.Retrofit
{
    /// <summary>
    /// 可进行「自动化改装」的工作台 ThingDef 列表（与 DMSNF_Retrofit_Automation 的 Automatable 标签、DMS_Operate 的 fixedBillGiverDefs 一致）。
    /// 第三方可通过补丁向 <see cref="automatableBenches"/> 追加条目。
    /// </summary>
    public class AutomatableWorkbenchSettingsDef : Def
    {
        public List<ThingDef> automatableBenches = new List<ThingDef>();
    }

    [StaticConstructorOnStartup]
    internal static class AutomatableWorkbenchSettingsValidator
    {
        static AutomatableWorkbenchSettingsValidator()
        {
            var def = DefDatabase<AutomatableWorkbenchSettingsDef>.GetNamedSilentFail("DMSNF_AutomatableWorkbenchSettings");
            if (def == null)
            {
                Log.Error("[DMSNF] Missing AutomatableWorkbenchSettingsDef DMSNF_AutomatableWorkbenchSettings. Automatable bench detection will not work.");
                return;
            }

            if (def.automatableBenches.NullOrEmpty())
                Log.Warning("[DMSNF] DMSNF_AutomatableWorkbenchSettings.automatableBenches is empty.");
            else
            {
                for (int i = 0; i < def.automatableBenches.Count; i++)
                {
                    if (def.automatableBenches[i] == null)
                        Log.Warning("[DMSNF] DMSNF_AutomatableWorkbenchSettings.automatableBenches contains a null ThingDef at index " + i + ".");
                }
            }
        }
    }
}
