using System.Collections.Generic;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>物资配给申领资格规则（XML 多态，非 per-item C# 硬编码）。</summary>
	public abstract class QualificationRequirement
	{
		private static readonly QualRequirement_None NoneInstance = new QualRequirement_None();

		internal static QualificationRequirement None => NoneInstance;

		internal static QualificationRequirement Coalesce(QualificationRequirement req)
		{
			return req ?? NoneInstance;
		}

		public abstract bool IsMet(GameComponent_DMSNFColonialOfficeCpcbQualifications qual);

		/// <summary>锁定 Tooltip：已满足时返回空。</summary>
		public abstract string GetLockedTip(GameComponent_DMSNFColonialOfficeCpcbQualifications qual);
	}
}
