namespace DMSNF.ColonialOffice
{
	public class QualRequirement_None : QualificationRequirement
	{
		public override bool IsMet(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			return true;
		}

		public override string GetLockedTip(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			return null!;
		}
	}
}
