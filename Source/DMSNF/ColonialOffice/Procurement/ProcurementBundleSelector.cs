using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementBundleSelector
	{
		internal readonly struct PickedCatalogLine
		{
			internal readonly int CatalogIndex;
			internal readonly MaterielCatalog.Offer Offer;

			internal PickedCatalogLine(int catalogIndex, MaterielCatalog.Offer offer)
			{
				CatalogIndex = catalogIndex;
				Offer = offer;
			}
		}

		internal static List<PickedCatalogLine> SelectAndFill(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			List<ProcurementBundleDef> eligible = BuildEligibleBundles(qual);
			if (eligible.Count == 0)
			{
				return new List<PickedCatalogLine>();
			}

			List<ProcurementBundleDef> remaining = new List<ProcurementBundleDef>(eligible);
			int maxAttempts = remaining.Count;
			for (int attempt = 0; attempt < maxAttempts; attempt++)
			{
				ProcurementBundleDef bundle = remaining.RandomElementByWeight(b => Mathf.Max(0.01f, b.weight));
				remaining.Remove(bundle);
				List<PickedCatalogLine> filled = TryFillBundle(bundle, qual);
				if (filled.Count >= bundle.minTotalLines)
				{
					return filled;
				}

				if (filled.Count > 0)
				{
					Log.Warning("[DMSNF] Procurement bundle \"" + bundle.defName + "\" under-filled (" + filled.Count + "/" + bundle.minTotalLines + "); trying another bundle.");
				}
			}

			Log.Warning("[DMSNF] Procurement bundle fill failed after " + maxAttempts + " attempt(s); returning empty draft.");
			return new List<PickedCatalogLine>();
		}

		private static List<ProcurementBundleDef> BuildEligibleBundles(GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			List<ProcurementBundleDef> list = new List<ProcurementBundleDef>();
			foreach (ProcurementBundleDef bundle in DefDatabase<ProcurementBundleDef>.AllDefsListForReading)
			{
				if (bundle.IsEligibleFor(qual))
				{
					list.Add(bundle);
				}
			}

			return list;
		}

		private static List<PickedCatalogLine> TryFillBundle(ProcurementBundleDef bundle, GameComponent_DMSNFColonialOfficeCpcbQualifications qual)
		{
			int totalLines = Rand.RangeInclusive(bundle.minTotalLines, bundle.maxTotalLines);
			List<PickedCatalogLine> picked = new List<PickedCatalogLine>(totalLines);
			HashSet<string> usedThingDefs = new HashSet<string>();
			int remaining = totalLines;

			List<ProcurementBundleSlot> slotOrder = new List<ProcurementBundleSlot>(bundle.slots);
			ShuffleSlots(slotOrder);

			for (int s = 0; s < slotOrder.Count && remaining > 0; s++)
			{
				ProcurementBundleSlot slot = slotOrder[s];
				if (slot == null || slot.catalogEntries == null || slot.catalogEntries.Count == 0)
				{
					continue;
				}

				List<PickedCatalogLine> candidates = BuildSlotCandidates(slot, qual, usedThingDefs);
				if (candidates.Count == 0)
				{
					continue;
				}

				int slotMax = Mathf.Min(slot.maxLines, remaining);
				if (slotMax <= 0)
				{
					continue;
				}

				int slotMin = Mathf.Min(slot.minLines, slotMax);
				int slotLines = Rand.RangeInclusive(slotMin, slotMax);
				slotLines = Mathf.Min(slotLines, candidates.Count);

				for (int i = 0; i < slotLines; i++)
				{
					PickedCatalogLine choice = candidates.RandomElement();
					candidates.Remove(choice);
					picked.Add(choice);
					usedThingDefs.Add(choice.Offer.ThingDefName);
					remaining--;
				}
			}

			return picked;
		}

		private static List<PickedCatalogLine> BuildSlotCandidates(
			ProcurementBundleSlot slot,
			GameComponent_DMSNFColonialOfficeCpcbQualifications qual,
			HashSet<string> usedThingDefs)
		{
			List<PickedCatalogLine> candidates = new List<PickedCatalogLine>();
			for (int i = 0; i < slot.catalogEntries.Count; i++)
			{
				string entryDefName = slot.catalogEntries[i];
				if (!MaterielCatalog.TryResolveOfferByCatalogEntryDefName(entryDefName, out MaterielCatalog.Offer offer, out int catalogIndex))
				{
					continue;
				}

				if (usedThingDefs.Contains(offer.ThingDefName))
				{
					continue;
				}

				if (!offer.QualificationRequirement.IsMet(qual))
				{
					continue;
				}

				candidates.Add(new PickedCatalogLine(catalogIndex, offer));
			}

			return candidates;
		}

		private static void ShuffleSlots(List<ProcurementBundleSlot> slots)
		{
			for (int i = slots.Count - 1; i > 0; i--)
			{
				int j = Rand.RangeInclusive(0, i);
				ProcurementBundleSlot tmp = slots[i];
				slots[i] = slots[j];
				slots[j] = tmp;
			}
		}
	}
}
