using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 殖民办公室物资配给目录条目；由 XML 维护，第三方可补丁追加。
	/// </summary>
	public class MaterielCatalogEntryDef : Def
	{
		public ThingDef thingDef = null!;
		public MaterielCategory category;
		/// <summary>单件配额点数（可 <1，0.1 粒度；XML 填写小数如 0.1/0.2/0.5）。</summary>
		public float quotaPerUnit = 1f;
		public int maxPerOrder = 1;
		public MaterielAllowanceFormula allowanceFormula = MaterielAllowanceFormula.Bulk;
		public int displayOrder;
		public QualificationRequirement qualificationRequirement = null!;

		internal QualificationRequirement ResolvedQualificationRequirement =>
			QualificationRequirement.Coalesce(qualificationRequirement);
	}

	[StaticConstructorOnStartup]
	internal static class MaterielCatalogEntryValidator
	{
		private static readonly HashSet<ThingDef> SeenThingDefs = new HashSet<ThingDef>();

		static MaterielCatalogEntryValidator()
		{
			SeenThingDefs.Clear();
			foreach (MaterielCatalogEntryDef entry in DefDatabase<MaterielCatalogEntryDef>.AllDefsListForReading)
			{
				if (entry.thingDef == null)
				{
					Log.Error("[DMSNF] MaterielCatalogEntryDef \"" + entry.defName + "\" has null thingDef.");
					continue;
				}

				if (entry.quotaPerUnit <= 0f)
				{
					Log.Error("[DMSNF] MaterielCatalogEntryDef \"" + entry.defName + "\" quotaPerUnit must be > 0.");
				}

				if (entry.maxPerOrder < 1)
				{
					Log.Error("[DMSNF] MaterielCatalogEntryDef \"" + entry.defName + "\" maxPerOrder must be >= 1.");
				}

				if (entry.qualificationRequirement == null)
				{
					Log.Warning("[DMSNF] MaterielCatalogEntryDef \"" + entry.defName + "\" has no qualificationRequirement; treating as None.");
				}
				else
				{
					ValidateRequirement(entry);
				}

				if (!SeenThingDefs.Add(entry.thingDef))
				{
					Log.Warning("[DMSNF] Duplicate materiel catalog thingDef \"" + entry.thingDef.defName + "\" (entry \"" + entry.defName + "\").");
				}
			}
		}

		private static void ValidateRequirement(MaterielCatalogEntryDef entry)
		{
			if (entry.qualificationRequirement is QualRequirement_AnyOf anyOf)
			{
				if (anyOf.branches == null || anyOf.branches.Count == 0)
				{
					Log.Error("[DMSNF] MaterielCatalogEntryDef \"" + entry.defName + "\" AnyOf has empty branches.");
				}
			}
			else if (entry.qualificationRequirement is QualRequirement_AllOf allOf)
			{
				if (allOf.branches == null || allOf.branches.Count == 0)
				{
					Log.Error("[DMSNF] MaterielCatalogEntryDef \"" + entry.defName + "\" AllOf has empty branches.");
				}
			}
			else if (entry.qualificationRequirement is QualRequirement_Single single)
			{
				if (!QualificationRequirementUtility.TryParseBranch(single.branch, out _))
				{
					Log.Error("[DMSNF] MaterielCatalogEntryDef \"" + entry.defName + "\" Single has invalid branch \"" + single.branch + "\".");
				}
			}
		}
	}
}
