using Verse;

namespace DMSNF.ColonialOffice
{
	public class QualRequirement_Single : QualificationRequirement
	{
		public string branch = null!;

		private CpcbBranch? parsed;

		private CpcbBranch Branch
		{
			get
			{
				if (!parsed.HasValue)
				{
					if (QualificationRequirementUtility.TryParseBranch(branch, out CpcbBranch b))
					{
						parsed = b;
					}
					else
					{
						parsed = CpcbBranch.BS;
					}
				}

				return parsed.Value;
			}
		}

		public override bool IsMet(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			return qual != null && qual.Has(Branch);
		}

		public override string GetLockedTip(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			if (IsMet(qual))
			{
				return null!;
			}

			return "DMSNF_ColonialOffice_Materiel_QualRequirement_Locked_Single".Translate(
				QualificationRequirementUtility.BranchDisplayName(Branch));
		}
	}
}
