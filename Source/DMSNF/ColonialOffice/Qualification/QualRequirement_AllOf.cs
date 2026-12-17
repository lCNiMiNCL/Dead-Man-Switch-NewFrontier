using System.Collections.Generic;
using Verse;

namespace DMSNF.ColonialOffice
{
	public class QualRequirement_AllOf : QualificationRequirement
	{
		public List<string> branches = new List<string>();

		private List<CpcbBranch> parsed = null!;

		private List<CpcbBranch> ResolvedBranches => parsed ?? (parsed = QualificationRequirementUtility.ParseBranchList(branches, "AllOf"));

		public override bool IsMet(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			if (qual == null)
			{
				return false;
			}

			List<CpcbBranch> list = ResolvedBranches;
			if (list.Count == 0)
			{
				return true;
			}

			for (int i = 0; i < list.Count; i++)
			{
				if (!qual.Has(list[i]))
				{
					return false;
				}
			}

			return true;
		}

		public override string GetLockedTip(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			if (IsMet(qual))
			{
				return null!;
			}

			return "DMSNF_ColonialOffice_Materiel_QualRequirement_Locked_AllOf".Translate(
				QualificationRequirementUtility.FormatBranchList(ResolvedBranches));
		}
	}
}
