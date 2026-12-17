using System.Collections.Generic;

using System.Linq;

using Verse;



namespace DMSNF.ColonialOffice

{

	/// <summary>

	/// 物资配给目录：条目来自 <see cref="MaterielCatalogEntryDef"/> XML；缺失 <c>thingDef</c> 时不显示。

	/// 顶栏固定七类（技术资料置顶）；「弹药」栏常显。CE 仅通过 LoadFolders 决定是否加载 <c>Ammo_*</c> 条目，不再切换栏数。

	/// </summary>

	internal static class MaterielCatalog

	{

		internal const int CatTechnicalDocuments = 0;

		internal const int CatFoodAndDrug = 1;

		internal const int CatRawMaterials = 2;

		internal const int CatFabric = 3;

		internal const int CatManufacturingEngineering = 4;

		internal const int CatWeapons = 5;

		internal const int CatAmmo = 6;



		/// <summary>顶栏分类数（固定，与 <see cref="MaterielCategory"/> 一致）。</summary>

		internal const int CategoryCount = 7;



		/// <summary>兼容旧常量名。</summary>

		internal const int CatWeaponsAndAmmo = CatWeapons;



		internal readonly struct Offer

		{

			internal readonly int CategoryIndex;

			internal readonly string ThingDefName;
			internal readonly string CatalogEntryDefName;

			internal readonly float QuotaPerUnit;

			internal readonly int MaxPerOrder;

			internal readonly MaterielAllowanceFormula AllowanceFormula;

			internal readonly QualificationRequirement QualificationRequirement;



			internal Offer(

				int categoryIndex,

				string thingDefName,
				string catalogEntryDefName,

				float quotaPerUnit,

				int maxPerOrder,

				MaterielAllowanceFormula allowanceFormula,

				QualificationRequirement qualificationRequirement)

			{

				CategoryIndex = categoryIndex;

				ThingDefName = thingDefName;
				CatalogEntryDefName = catalogEntryDefName;

				QuotaPerUnit = quotaPerUnit;

				MaxPerOrder = maxPerOrder;

				AllowanceFormula = allowanceFormula;

				QualificationRequirement = qualificationRequirement;

			}

		}



		private static bool? cachedCeActive;

		private static Offer[] offers = null!;



		private static Offer[] Offers

		{

			get

			{

				bool ce = CombatExtendedIntegration.IsActive;

				if (offers == null || cachedCeActive != ce)

				{

					cachedCeActive = ce;

					offers = BuildOffers();

				}



				return offers;

			}

		}



		/// <summary>原材料、织物、弹药（炮弹与 CE 子弹）等可堆叠大宗品：Shift/Ctrl 步长加大。</summary>

		internal static bool UsesBulkQuantityStep(int categoryIndex)

		{

			return categoryIndex == CatRawMaterials

				|| categoryIndex == CatFabric

				|| categoryIndex == CatAmmo;

		}



		internal static string GetCategoryLabelKey(int categoryIndex)

		{

			switch (categoryIndex)

			{

				case CatTechnicalDocuments:

					return "DMSNF_ColonialOffice_Materiel_Cat_TechnicalDocuments";

				case CatFoodAndDrug:

					return "DMSNF_ColonialOffice_Materiel_Cat_FoodAndDrug";

				case CatRawMaterials:

					return "DMSNF_ColonialOffice_Materiel_Cat_RawMaterials";

				case CatFabric:

					return "DMSNF_ColonialOffice_Materiel_Cat_Fabric";

				case CatManufacturingEngineering:

					return "DMSNF_ColonialOffice_Materiel_Cat_ManufacturingEngineering";

				case CatWeapons:

					return "DMSNF_ColonialOffice_Materiel_Cat_Weapons";

				case CatAmmo:

					return "DMSNF_ColonialOffice_Materiel_Cat_Ammo";

				default:

					return "DMSNF_ColonialOffice_Materiel_Cat_TechnicalDocuments";

			}

		}



		private static Offer[] BuildOffers()

		{

			IEnumerable<MaterielCatalogEntryDef> sorted = DefDatabase<MaterielCatalogEntryDef>.AllDefsListForReading

				.Where(entry => entry.thingDef != null)

				.Where(entry => (int)entry.category >= 0 && (int)entry.category < CategoryCount)

				.OrderBy(entry => entry.displayOrder)

				.ThenBy(entry => entry.defName);



			var list = new List<Offer>();

			foreach (IGrouping<string, MaterielCatalogEntryDef> entries in sorted.GroupBy(entry => entry.defName))

			{

				if (entries.Key.NullOrEmpty() || entries.Count() != 1)
				{
					Log.Error("[DMSNF] Skipping materiel catalog entries with empty or duplicate defName: \"" + entries.Key + "\".");
					continue;
				}

				MaterielCatalogEntryDef entry = entries.First();

				list.Add(new Offer(

					(int)entry.category,

					entry.thingDef.defName,
					entry.defName,

					entry.quotaPerUnit,

					entry.maxPerOrder,

					entry.allowanceFormula,

					entry.ResolvedQualificationRequirement));

			}



			return list.ToArray();

		}



		internal static int OfferCount => Offers.Length;



		internal static Offer GetOffer(int index)

		{

			return Offers[index];

		}



		internal static ThingDef ResolveDef(int index)

		{

			if (index < 0 || index >= Offers.Length)

			{

				return null!;

			}



			return DefDatabase<ThingDef>.GetNamedSilentFail(Offers[index].ThingDefName);

		}



		internal static bool IsOfferMet(int index, GameComponent_DMSNFColonialOfficeCpcbQualifications qual)

		{

			return GetOffer(index).QualificationRequirement.IsMet(qual);

		}



		internal static bool TryResolveOfferByCatalogEntryDefName(

			string catalogEntryDefName,

			out Offer offer,

			out int catalogIndex)

		{

			offer = default;

			catalogIndex = -1;

			if (catalogEntryDefName.NullOrEmpty())

			{

				return false;

			}



			MaterielCatalogEntryDef entry = DefDatabase<MaterielCatalogEntryDef>.GetNamedSilentFail(catalogEntryDefName);

			if (entry?.thingDef == null)

			{

				return false;

			}



			Offer[] all = Offers;

			for (int i = 0; i < all.Length; i++)

			{

				if (all[i].CatalogEntryDefName == entry.defName)

				{

					offer = all[i];

					catalogIndex = i;

					return true;

				}

			}



			return false;

		}

	}

}


