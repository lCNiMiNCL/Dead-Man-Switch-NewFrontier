using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// Scenario 开局初始配额点数（外部模组在 ScenarioDef parts 中配置；默认 0）。
	/// </summary>
	public class ScenPart_ColonialOfficeInitialQuota : ScenPart
	{
		public int initialQuotaPoints;

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref initialQuotaPoints, "initialQuotaPoints", 0);
		}

		public override void PostGameStart()
		{
			if (initialQuotaPoints <= 0)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeMateriel.TryGet()?.SetStartingQuotaBalance(initialQuotaPoints);
		}

		public override string Summary(Scenario scen)
		{
			if (initialQuotaPoints <= 0)
			{
				return null!;
			}

			return ScenSummaryList.SummaryWithList(scen, "DMSNF_ColonialOfficeInitialQuota", "DMSNF_ColonialOffice_ScenPart_InitialQuota_Summary".Translate(initialQuotaPoints));
		}

		public override System.Collections.Generic.IEnumerable<string> GetSummaryListEntries(string tag)
		{
			if (tag == "DMSNF_ColonialOfficeInitialQuota" && initialQuotaPoints > 0)
			{
				yield return "DMSNF_ColonialOffice_ScenPart_InitialQuota_ListEntry".Translate(initialQuotaPoints);
			}
		}
	}
}
