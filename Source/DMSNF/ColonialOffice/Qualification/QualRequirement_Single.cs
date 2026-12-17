using Verse;

namespace DMSNF.ColonialOffice
{
	public class QualRequirement_Single : QualificationRequirement
	{
		public string branch = null!;

		private CpcbBranch? parsed;
		private bool resolved;

		private CpcbBranch? Branch
		{
			get
			{
				if (!resolved)
				{
					resolved = true;
					if (QualificationRequirementUtility.TryParseBranch(branch, out CpcbBranch b))
					{
						parsed = b;
					}
					else
					{
						QualificationRequirementUtility.LogInvalidRequirement(this, "Invalid CPCB branch \"" + branch + "\".");
					}
				}

				return parsed;
			}
		}

		public override bool IsMet(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			CpcbBranch? requiredBranch = Branch;
			return qual != null && requiredBranch.HasValue && qual.Has(requiredBranch.Value);
		}

		public override string GetLockedTip(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			if (IsMet(qual))
			{
				return null!;
			}

			return "DMSNF_ColonialOffice_Materiel_QualRequirement_Locked_Single".Translate(
				Branch.HasValue ? QualificationRequirementUtility.BranchDisplayName(Branch.Value) : branch ?? "<missing>");
		}
	}
}
