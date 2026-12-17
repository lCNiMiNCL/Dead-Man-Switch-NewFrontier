using System.Collections.Generic;
using Verse;

namespace DMSNF.ColonialOffice
{
	[StaticConstructorOnStartup]
	internal static class ProcurementBundleValidator
	{
		static ProcurementBundleValidator()
		{
			foreach (ProcurementBundleDef bundle in DefDatabase<ProcurementBundleDef>.AllDefsListForReading)
			{
				ValidateBundle(bundle);
			}
		}

		private static void ValidateBundle(ProcurementBundleDef bundle)
		{
			if (bundle.weight <= 0f)
			{
				Log.Warning("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" weight must be > 0.");
			}

			if (bundle.minTotalLines < 1)
			{
				Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" minTotalLines must be >= 1.");
			}

			if (bundle.maxTotalLines < bundle.minTotalLines)
			{
				Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" maxTotalLines < minTotalLines.");
			}

			if (!QualificationRequirementUtility.TryParseBranch(bundle.requiredBranch, out _))
			{
				Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" requiredBranch \"" + bundle.requiredBranch + "\" is invalid.");
			}

			if (bundle.slots == null || bundle.slots.Count == 0)
			{
				Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" has no slots.");
				return;
			}

			for (int i = 0; i < bundle.slots.Count; i++)
			{
				ValidateSlot(bundle, bundle.slots[i], i);
			}
		}

		private static void ValidateSlot(ProcurementBundleDef bundle, ProcurementBundleSlot slot, int index)
		{
			if (slot == null)
			{
				Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" slot[" + index + "] is null.");
				return;
			}

			if (slot.minLines < 0 || slot.maxLines < slot.minLines)
			{
				Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" slot[" + index + "] has invalid min/max lines.");
			}

			if (slot.catalogEntries == null || slot.catalogEntries.Count == 0)
			{
				Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" slot[" + index + "] has empty catalogEntries.");
				return;
			}

			for (int e = 0; e < slot.catalogEntries.Count; e++)
			{
				string entryName = slot.catalogEntries[e];
				if (entryName.NullOrEmpty())
				{
					Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" slot[" + index + "] has empty catalog entry.");
					continue;
				}

				MaterielCatalogEntryDef entry = DefDatabase<MaterielCatalogEntryDef>.GetNamedSilentFail(entryName);
				if (entry == null)
				{
					Log.Error("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" slot[" + index + "] references missing MaterielCatalogEntryDef \"" + entryName + "\".");
				}
				else if (entry.thingDef == null)
				{
					Log.Warning("[DMSNF] ProcurementBundleDef \"" + bundle.defName + "\" catalog entry \"" + entryName + "\" has null thingDef.");
				}
			}
		}
	}
}
