using System.Collections.Generic;
using RimWorld;
using Verse;
using DMSNF.SpaceProject;

namespace DMSNF.SpaceProject.Program
{
    /// <summary>
    /// 研究项目航天门槛的查询与判定。航天数据为达到即满足、不扣除。
    /// </summary>
    public static class AerospaceResearchGate
    {
        public static bool HasRequirement(ResearchProjectDef project)
        {
            return project?.GetModExtension<ModExtension_AerospaceResearchRequirement>()?.HasAnyRequirement == true;
        }

        public static bool IsSatisfied(ResearchProjectDef project)
        {
            if (project == null)
            {
                return true;
            }

            ModExtension_AerospaceResearchRequirement? requirement =
                project.GetModExtension<ModExtension_AerospaceResearchRequirement>();
            if (requirement == null || !requirement.HasAnyRequirement)
            {
                return true;
            }

            GameComponent_DMSNFAerospaceProgram? component = GameComponent_DMSNFAerospaceProgram.CompSafe;
            if (component == null)
            {
                return false;
            }

            if (component.AerospaceData + 0.001f < requirement.aerospaceDataRequired)
            {
                return false;
            }

            if (requirement.requiredTestRecords == null)
            {
                return true;
            }

            for (int i = 0; i < requirement.requiredTestRecords.Count; i++)
            {
                if (!component.HasTestRecord(requirement.requiredTestRecords[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public static AerospaceRequirementStatus? GetStatus(ResearchProjectDef project)
        {
            if (project == null)
            {
                return null;
            }

            ModExtension_AerospaceResearchRequirement? requirement =
                project.GetModExtension<ModExtension_AerospaceResearchRequirement>();
            if (requirement == null || !requirement.HasAnyRequirement)
            {
                return null;
            }

            GameComponent_DMSNFAerospaceProgram? component = GameComponent_DMSNFAerospaceProgram.CompSafe;
            float currentData = component?.AerospaceData ?? 0f;
            List<AerospaceActivityDef> missingRecords = new List<AerospaceActivityDef>();

            if (requirement.requiredTestRecords != null)
            {
                for (int i = 0; i < requirement.requiredTestRecords.Count; i++)
                {
                    AerospaceActivityDef activity = requirement.requiredTestRecords[i];
                    if (activity != null && component?.HasTestRecord(activity) != true)
                    {
                        missingRecords.Add(activity);
                    }
                }
            }

            return new AerospaceRequirementStatus(
                requirement,
                currentData,
                missingRecords);
        }
    }

    public sealed class AerospaceRequirementStatus
    {
        public readonly ModExtension_AerospaceResearchRequirement Requirement;
        public readonly float CurrentData;
        public readonly List<AerospaceActivityDef> MissingRecords;

        public AerospaceRequirementStatus(
            ModExtension_AerospaceResearchRequirement requirement,
            float currentData,
            List<AerospaceActivityDef> missingRecords)
        {
            Requirement = requirement;
            CurrentData = currentData;
            MissingRecords = missingRecords;
        }

        public float RequiredData => Requirement.aerospaceDataRequired;

        public bool DataSatisfied => CurrentData + 0.001f >= RequiredData;

        public bool IsSatisfied => DataSatisfied && MissingRecords.Count == 0;

        public IReadOnlyList<AerospaceActivityDef> RequiredRecords =>
            Requirement.requiredTestRecords ?? EmptyRecords;

        private static readonly List<AerospaceActivityDef> EmptyRecords = new List<AerospaceActivityDef>();
    }
}
