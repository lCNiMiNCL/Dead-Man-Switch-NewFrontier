using System.Collections.Generic;
using Verse;

namespace DMSNF.SpaceResearch
{
    /// <summary>
    /// 附加在 ResearchProjectDef 上的航天研究门槛。
    /// 航天数据是达到即满足的阈值；requiredTestRecords 为空时表示改进型项目。
    /// </summary>
    public sealed class ModExtension_AerospaceResearchRequirement : DefModExtension
    {
        public float aerospaceDataRequired = 0f;

        public List<AerospaceActivityDef> requiredTestRecords = new List<AerospaceActivityDef>();

        public bool HasAnyRequirement =>
            aerospaceDataRequired > 0f || (requiredTestRecords != null && requiredTestRecords.Count > 0);

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }

            if (aerospaceDataRequired < 0f)
            {
                yield return "aerospaceDataRequired must not be negative";
            }

            if (requiredTestRecords == null)
            {
                yield break;
            }

            HashSet<AerospaceActivityDef> seen = new HashSet<AerospaceActivityDef>();
            for (int i = 0; i < requiredTestRecords.Count; i++)
            {
                AerospaceActivityDef activity = requiredTestRecords[i];
                if (activity == null)
                {
                    yield return "requiredTestRecords contains a null entry";
                    continue;
                }

                if (!activity.grantsTestRecord)
                {
                    yield return "requiredTestRecords contains data-only activity " + activity.defName;
                }

                if (!seen.Add(activity))
                {
                    yield return "requiredTestRecords contains duplicate activity " + activity.defName;
                }
            }
        }
    }
}
