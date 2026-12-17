using System.Collections.Generic;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 合约特许采办套餐：按 <see cref="requiredBranch"/> 主题与玩家持证集合匹配；槽位引用 <see cref="MaterielCatalogEntryDef"/> 白名单。
	/// </summary>
	public class ProcurementBundleDef : Def
	{
		public string requiredBranch = null!;
		public float weight = 1f;
		public int minTotalLines = 3;
		public int maxTotalLines = 6;
		public List<ProcurementBundleSlot> slots = null!;

		private CpcbBranch? parsedBranch;

		internal CpcbBranch RequiredBranch
		{
			get
			{
				if (!parsedBranch.HasValue)
				{
					if (!QualificationRequirementUtility.TryParseBranch(requiredBranch, out CpcbBranch branch))
					{
						Log.Warning("[DMSNF] ProcurementBundleDef \"" + defName + "\" has invalid requiredBranch \"" + requiredBranch + "\"; defaulting to BS.");
						branch = CpcbBranch.BS;
					}

					parsedBranch = branch;
				}

				return parsedBranch.Value;
			}
		}

		internal bool IsEligibleFor(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			return qual != null && qual.Has(RequiredBranch);
		}
	}
}
