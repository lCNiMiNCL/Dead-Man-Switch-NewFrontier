using System.Collections.Generic;
using System.Text;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class QualificationRequirementUtility
	{
		internal static readonly CpcbBranch[] AllBranches =
		{
			CpcbBranch.BS,
			CpcbBranch.MN,
			CpcbBranch.SE,
			CpcbBranch.WP,
			CpcbBranch.PM
		};

		private static readonly List<CpcbBranch> ScratchBranches = new List<CpcbBranch>();

		internal static bool TryParseBranch(string name, out CpcbBranch branch)
		{
			branch = default;
			if (name.NullOrEmpty())
			{
				return false;
			}

			switch (name.Trim())
			{
				case "BS":
					branch = CpcbBranch.BS;
					return true;
				case "MN":
					branch = CpcbBranch.MN;
					return true;
				case "SE":
					branch = CpcbBranch.SE;
					return true;
				case "WP":
					branch = CpcbBranch.WP;
					return true;
				case "PM":
					branch = CpcbBranch.PM;
					return true;
				default:
					return false;
			}
		}

		internal static List<CpcbBranch> ParseBranchList(List<string> names, string contextDefName)
		{
			var list = new List<CpcbBranch>();
			if (names == null)
			{
				return list;
			}

			for (int i = 0; i < names.Count; i++)
			{
				string raw = names[i];
				if (!TryParseBranch(raw, out CpcbBranch branch))
				{
					Log.Error("[DMSNF] Invalid CPCB branch \"" + raw + "\" in materiel catalog entry \"" + contextDefName + "\".");
					continue;
				}

				if (!list.Contains(branch))
				{
					list.Add(branch);
				}
			}

			return list;
		}

		internal static string FormatBranchList(IList<CpcbBranch> branches)
		{
			if (branches == null || branches.Count == 0)
			{
				return string.Empty;
			}

			var sb = new StringBuilder();
			for (int i = 0; i < branches.Count; i++)
			{
				if (i > 0)
				{
					sb.Append(", ");
				}

				sb.Append(BranchDisplayName(branches[i]));
			}

			return sb.ToString();
		}

		internal static string BranchDisplayName(CpcbBranch branch)
		{
			switch (branch)
			{
				case CpcbBranch.BS:
					return "DMSNF_ColonialOffice_Qualification_BS_Name".Translate();
				case CpcbBranch.MN:
					return "DMSNF_ColonialOffice_Qualification_MN_Name".Translate();
				case CpcbBranch.SE:
					return "DMSNF_ColonialOffice_Qualification_SE_Name".Translate();
				case CpcbBranch.WP:
					return "DMSNF_ColonialOffice_Qualification_WP_Name".Translate();
				case CpcbBranch.PM:
					return "DMSNF_ColonialOffice_Qualification_PM_Name".Translate();
				default:
					return branch.ToString();
			}
		}
	}
}
