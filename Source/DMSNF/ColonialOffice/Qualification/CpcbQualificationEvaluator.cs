using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal readonly struct CpcbConditionRow
	{
		internal readonly bool Met;
		internal readonly string BodyText;

		internal CpcbConditionRow(bool met, string bodyText)
		{
			Met = met;
			BodyText = bodyText;
		}
	}

	internal static class CpcbQualificationEvaluator
	{
		private static readonly HashSet<string> BsBiomeBlacklist = new HashSet<string>
		{
			"SeaIce",
			"Underground",
			"Undercave",
			"Labyrinth",
			"MetalHell"
		};

		private const int BS_RequiredDays = 30;
		private const int BS_RequiredWealth = 30000;
		// Legacy CE-only conditions retained for future use; BuildConditions no longer calls them.
		private const int MN_GrenadeRequiredCE = 20;
		private const int WP_RifleRequiredCE = 3;
		private const int WP_AmmoRequiredCE = 200;
		private static readonly string[] WpAmmoDefNamesCE =
		{
			"Ammo_303British_FMJ",
			"Ammo_303British_AP",
			"Ammo_303British_HP",
			"Ammo_303British_Incendiary",
			"Ammo_303British_HE",
			"Ammo_303British_Sabot"
		};

		internal static List<CpcbConditionRow> BuildConditions(CpcbBranch branch, Map map)
		{
			List<Map> scope = new List<Map>();
			if (map != null)
			{
				scope.Add(map);
			}

			return BuildConditions(branch, scope);
		}

		/// <summary>在认定主定居点 + 玩家勾选的附加地图范围内聚合现场条件。</summary>
		internal static List<CpcbConditionRow> BuildConditions(CpcbBranch branch, List<Map> scopeMaps)
		{
			List<CpcbConditionRow> list = new List<CpcbConditionRow>();
			if (scopeMaps == null || scopeMaps.Count == 0)
			{
				list.Add(new CpcbConditionRow(false, "DMSNF_ColonialOffice_Qualification_NoAuditScope".Translate()));
				return list;
			}

			if (branch == CpcbBranch.BS)
			{
				BuildBsConditions(list, scopeMaps);
				return list;
			}

			switch (branch)
			{
				case CpcbBranch.MN:
					AddResearch(list, "Electricity", "DMSNF_ColonialOffice_Qualification_MN_Requirement_01");
					AddResearch(list, "Machining", "DMSNF_ColonialOffice_Qualification_MN_Requirement_02");
					AddResearch(list, "Smithing", "DMSNF_ColonialOffice_Qualification_MN_Requirement_03");
					AddCraftingCondition(list, "ComponentStamped", 12,
						"DMSNF_ColonialOffice_Qualification_MN_Requirement_04",
						null!);
					break;
				case CpcbBranch.SE:
					AddResearch(list, "Fabrication", "DMSNF_ColonialOffice_Qualification_SE_Requirement_01");
					AddResearch(list, "DMS_Hypothesis", "DMSNF_ColonialOffice_Qualification_SE_Requirement_02");
					AddCraftingCondition(list, "ComponentIndustrial", 20,
						"DMSNF_ColonialOffice_Qualification_SE_Requirement_03",
						null!);
					AddCraftingCondition(list, "Tungsteel", 500,
						"DMSNF_ColonialOffice_Qualification_SE_Requirement_04",
						null!);
					break;
				case CpcbBranch.WP:
					AddResearch(list, "DMS_EquipmentBasis", "DMSNF_ColonialOffice_Qualification_WP_Requirement_01");
					AddResearch(list, "DMS_EquipmentAdvanced", "DMSNF_ColonialOffice_Qualification_WP_Requirement_02");
					AddResearch(list, "DMS_EquipmentElite", "DMSNF_ColonialOffice_Qualification_WP_Requirement_03");
					AddCraftingCondition(list, "DMS_MiniMachineGun", 2,
						"DMSNF_ColonialOffice_Qualification_WP_Requirement_04",
						null!);
					break;
				case CpcbBranch.PM:
					AddResearch(list, "DMS_Plasfiber", "DMSNF_ColonialOffice_Qualification_PM_Requirement_01");
					AddResearch(list, "DrugProduction", "DMSNF_ColonialOffice_Qualification_PM_Requirement_02");
					AddCraftingCondition(list, "DMSNF_Petridish", 500,
						"DMSNF_ColonialOffice_Qualification_PM_Requirement_03",
						null!);
					break;
			}

			return list;
		}

		private static void BuildBsConditions(List<CpcbConditionRow> list, List<Map> scopeMaps)
		{
			// 条件1：原有 biome 检测（保留）
			bool biomeOk = ScopeAnyMap(scopeMaps, MapBiomeAllowedForBs);
			list.Add(new CpcbConditionRow(biomeOk, "DMSNF_ColonialOffice_Qualification_BS_Requirement_01".Translate()));
			if (!biomeOk)
			{
				list.Add(new CpcbConditionRow(false, BuildBsScopeDetail(scopeMaps)));
			}

			// 条件2：已经营 ≥30 天
			float maxAgeDays = MaxScopeAgeDays(scopeMaps);
			bool ageOk = maxAgeDays >= BS_RequiredDays;
			list.Add(new CpcbConditionRow(ageOk,
				"DMSNF_ColonialOffice_Qualification_BS_Requirement_02".Translate(maxAgeDays.ToString("F0"), BS_RequiredDays.ToString())));

			// 条件3：财富值 > 30000 白银
			float maxWealth = MaxScopeWealth(scopeMaps);
			bool wealthOk = maxWealth > BS_RequiredWealth;
			list.Add(new CpcbConditionRow(wealthOk,
				"DMSNF_ColonialOffice_Qualification_BS_Requirement_03".Translate(maxWealth.ToString("F0"), BS_RequiredWealth.ToString())));
		}

		private static float MaxScopeAgeDays(List<Map> scopeMaps)
		{
			float max = 0f;
			for (int i = 0; i < scopeMaps.Count; i++)
			{
				if (scopeMaps[i] != null && scopeMaps[i].AgeInDays > max)
				{
					max = scopeMaps[i].AgeInDays;
				}
			}

			return max;
		}

		private static float MaxScopeWealth(List<Map> scopeMaps)
		{
			float max = 0f;
			for (int i = 0; i < scopeMaps.Count; i++)
			{
				Map map = scopeMaps[i];
				if (map?.wealthWatcher != null && map.wealthWatcher.WealthTotal > max)
				{
					max = map.wealthWatcher.WealthTotal;
				}
			}

			return max;
		}

		private static string BuildBsScopeDetail(List<Map> scopeMaps)
		{
			StringBuilder sb = new StringBuilder();
			for (int i = 0; i < scopeMaps.Count; i++)
			{
				Map map = scopeMaps[i];
				if (map == null)
				{
					continue;
				}

				if (sb.Length > 0)
				{
					sb.AppendLine();
				}

				string mapLabel = ColonialOfficeColonyScopeUtility.MapScopeLabel(map);
				string biomeLabel = map.Biome?.LabelCap ?? "—";
				sb.Append("DMSNF_ColonialOffice_Qualification_BS_Requirement_01_ScopeLine".Translate(mapLabel, biomeLabel));
			}

			if (sb.Length == 0)
			{
				return "DMSNF_ColonialOffice_Qualification_BS_Requirement_01_ScopeEmpty".Translate();
			}

			return "DMSNF_ColonialOffice_Qualification_BS_Requirement_01_ScopeHeader".Translate() + "\n" + sb;
		}

		private static bool MapBiomeAllowedForBs(Map map)
		{
			if (map?.Biome == null)
			{
				return false;
			}

			return !BsBiomeBlacklist.Contains(map.Biome.defName);
		}

		private static readonly HashSet<string> QualityTrackedDefNames = new HashSet<string>
		{
			"Weapon_GrenadeFrag",
			"Gun_BoltActionRifle"
		};

		/// <summary>添加制作计数型条件（从 CraftingHistory 读取累计制作数）。</summary>
		private static void AddCraftingCondition(List<CpcbConditionRow> list, string defName, int required,
			string bodyKey, string unqualifiedNoteKey, bool legacyQualifiedCount = false)
		{
			GameComponent_DMSNFColonialOfficeCraftingHistory history =
				GameComponent_DMSNFColonialOfficeCraftingHistory.TryGet();
			CraftingRecord rec = history?.GetCraftingRecord(defName) ?? default;

			int count = legacyQualifiedCount ? rec.qualifiedCount : rec.totalCrafted;
			int unqualified = rec.unqualifiedCount;
			bool met = count >= required;

			// 检查该物品是否有 CompQuality，以确定是否跟踪品质
			bool hasQuality = QualityTrackedDefNames.Contains(defName);

			string bodyText;
			if (!hasQuality || unqualifiedNoteKey.NullOrEmpty())
			{
				// 无品质物品（如医药、零部件），仅显示进度
				bodyText = bodyKey.Translate(count.ToString(), required.ToString());
				list.Add(new CpcbConditionRow(met, bodyText));
			}
			else
			{
				// 有品质物品：显示达标/未达标
				bodyText = bodyKey.Translate(count.ToString(), required.ToString());
				if (unqualified > 0)
				{
					bodyText += " " + unqualifiedNoteKey.Translate(unqualified.ToString());
				}

				list.Add(new CpcbConditionRow(met, bodyText));
			}
		}

		/// <summary>添加弹药制作条件（CE）：跨多个弹种求和累计制作数（弹药无品质，全部视为达标）。</summary>
		private static void AddAmmoCraftingCondition(List<CpcbConditionRow> list, string[] defNames,
			int required, string bodyKey)
		{
			GameComponent_DMSNFColonialOfficeCraftingHistory history =
				GameComponent_DMSNFColonialOfficeCraftingHistory.TryGet();
			int total = 0;
			if (history != null)
			{
				for (int i = 0; i < defNames.Length; i++)
				{
					total += history.GetCraftingRecord(defNames[i]).qualifiedCount;
				}
			}

			bool met = total >= required;
			list.Add(new CpcbConditionRow(met, bodyKey.Translate(total.ToString(), required.ToString())));
		}

		/// <summary>Legacy CE-only conditions retained for future use. Not called by BuildConditions.</summary>
		private static void BuildLegacyCeConditions(List<CpcbConditionRow> list, CpcbBranch branch)
		{
			if (!CombatExtendedIntegration.IsActive)
			{
				return;
			}

			switch (branch)
			{
				case CpcbBranch.MN:
					AddResearch(list, "Electricity", "DMSNF_ColonialOffice_Qualification_MN_Requirement_01");
					AddResearch(list, "Machining", "DMSNF_ColonialOffice_Qualification_MN_Requirement_02");
					AddResearch(list, "Smithing", "DMSNF_ColonialOffice_Qualification_MN_Requirement_03");
					AddCraftingCondition(list, "Weapon_GrenadeFrag", MN_GrenadeRequiredCE,
						"DMSNF_ColonialOffice_Qualification_MN_Requirement_04_CE",
						"DMSNF_ColonialOffice_Qualification_MN_Requirement_04_UnqualifiedNote",
						legacyQualifiedCount: true);
					break;
				case CpcbBranch.WP:
					AddResearch(list, "Gunsmithing", "DMSNF_ColonialOffice_Qualification_WP_Legacy_Requirement_01");
					AddResearch(list, "Smithing", "DMSNF_ColonialOffice_Qualification_WP_Legacy_Requirement_02");
					AddCraftingCondition(list, "Gun_BoltActionRifle", WP_RifleRequiredCE,
						"DMSNF_ColonialOffice_Qualification_WP_Legacy_Requirement_03",
						"DMSNF_ColonialOffice_Qualification_WP_Legacy_Requirement_03_UnqualifiedNote",
						legacyQualifiedCount: true);
					AddAmmoCraftingCondition(list, WpAmmoDefNamesCE, WP_AmmoRequiredCE,
						"DMSNF_ColonialOffice_Qualification_WP_Legacy_Requirement_04");
					break;
			}
		}

		private static bool ScopeAnyMap(List<Map> scopeMaps, System.Func<Map, bool> predicate)
		{
			for (int i = 0; i < scopeMaps.Count; i++)
			{
				if (predicate(scopeMaps[i]))
				{
					return true;
				}
			}

			return false;
		}

		internal static bool AllMet(List<CpcbConditionRow> rows)
		{
			if (rows == null || rows.Count == 0)
			{
				return false;
			}

			for (int i = 0; i < rows.Count; i++)
			{
				if (!rows[i].Met)
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>CPCB 条件缓存失效：研究进度 + 评定范围地图 biome + 制作记录版本。</summary>
		internal static int ComputeResearchAndScopeFingerprint(List<Map> scopeMaps)
		{
			unchecked
			{
				int fp = 17;
				string[] researchDefs =
				{
					"Electricity", "Machining", "Smithing",
					"Fabrication", "DMS_Hypothesis",
					"DMS_EquipmentBasis", "DMS_EquipmentAdvanced", "DMS_EquipmentElite",
					"DrugProduction", "DMS_Plasfiber"
				};
				for (int i = 0; i < researchDefs.Length; i++)
				{
					fp = fp * 31 + (ResearchIsComplete(researchDefs[i]) ? 1 : 0);
				}

				if (scopeMaps != null)
				{
					for (int m = 0; m < scopeMaps.Count; m++)
					{
						Map map = scopeMaps[m];
						if (map == null)
						{
							continue;
						}

						fp = fp * 31 + map.uniqueID;
						fp = fp * 31 + (map.Biome?.defName?.GetHashCode() ?? 0);
						// 纳入地图年龄（天数，取整）和财富值（取整）供 BS 条件缓存失效
						fp = fp * 31 + (int)map.AgeInDays;
						fp = fp * 31 + (int)(map.wealthWatcher?.WealthTotal ?? 0f);
					}
				}

				// 纳入制作记录版本号，使制作完成后条件缓存自动失效
				GameComponent_DMSNFColonialOfficeCraftingHistory history =
					GameComponent_DMSNFColonialOfficeCraftingHistory.TryGet();
				fp = fp * 31 + (history?.CraftingVersion ?? 0);
				fp = fp * 31 + (history != null && history.HasTransportPodLaunched ? 1 : 0);

				return fp;
			}
		}

		private static void AddResearch(List<CpcbConditionRow> list, string projectDefName, string keyedBody)
		{
			bool ok = ResearchIsComplete(projectDefName);
			list.Add(new CpcbConditionRow(ok, keyedBody.Translate()));
		}

		private static bool ResearchIsComplete(string defName)
		{
			ResearchProjectDef def = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(defName);
			if (def == null || Find.ResearchManager == null)
			{
				return false;
			}

			// GetProgress 返回累计研究点数（以 baseCost 为钳制上限），不能用浮点阈值判定完成；
			// IsFinished 即 ProgressReal >= Cost，为原版标准判定。
			return def.IsFinished;
		}
	}
}
