using System.Collections.Generic;
using Fortified;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal struct ColonialOfficeFireSupportEffectRow
	{
		internal string Label;
		internal string Value;
	}

	/// <summary>火力效果概要：优先读取 DMS Core <c>AirSupportDef</c>（DMS_Mortar_Bombard / DMS_155mm_Bombard），缺失时回退内置常量。</summary>
	internal static class ColonialOfficeFireSupportEffectUtility
	{
		private const string MortarAirSupportDefName = "DMS_Mortar_Bombard";
		private const string ArtilleryAirSupportDefName = "DMS_155mm_Bombard";

		// 回退参数（仅在 DMS Core AirSupportDef 缺失时使用；与 DMS Core 1.6 当前值一致）。
		private const int MortarSpreadRadius = 14;
		private const int MortarBurstMin = 3;
		private const int MortarBurstMax = 6;
		private const int MortarDelayMinTicks = 360;
		private const int MortarDelayMaxTicks = 400;
		private const int MortarBurstIntervalMin = 2;
		private const int MortarBurstIntervalMax = 100;
		private const int ArtillerySpreadRadius = 10;
		private const int ArtilleryBurstMin = 3;
		private const int ArtilleryBurstMax = 9;
		private const int ArtilleryDelayMinTicks = 120;
		private const int ArtilleryDelayMaxTicks = 300;
		private const int ArtilleryBurstIntervalMin = 2;
		private const int ArtilleryBurstIntervalMax = 100;

		private static AirSupportDef? cachedMortarDef;
		private static AirSupportDef? cachedArtilleryDef;
		private static AirSupportComp_Bombard? cachedMortarBombard;
		private static AirSupportComp_Bombard? cachedArtilleryBombard;

		internal static void BuildEffectRows(ColonialOfficeFireSupportKind kind, ColonialOfficeFireSupportAmmo ammo, List<ColonialOfficeFireSupportEffectRow> rows)
		{
			rows.Clear();
			if (!TryBuildRowsFromDef(kind, ammo, rows))
			{
				AddFallbackRows(kind, ammo, rows);
			}
		}

		internal static string KeyedSelectionTitle(ColonialOfficeFireSupportKind kind)
		{
			switch (kind)
			{
				case ColonialOfficeFireSupportKind.Artillery:
					return "DMSNF_ColonialOffice_Support_FireSupport_CurrentSelection_Artillery".Translate();
				default:
					return "DMSNF_ColonialOffice_Support_FireSupport_CurrentSelection_Mortar".Translate();
			}
		}

		internal static int QuotaCost(ColonialOfficeFireSupportKind kind, ColonialOfficeFireSupportAmmo ammo)
		{
			return ColonialOfficeFireSupportAmmoUtility.QuotaCost(kind, ammo);
		}

		internal static string PermitDefName(ColonialOfficeFireSupportKind kind)
		{
			return kind == ColonialOfficeFireSupportKind.Artillery
				? "DMS_Call_ArtillerySupport"
				: "DMS_Call_MortarSupport";
		}

		private static bool TryBuildRowsFromDef(ColonialOfficeFireSupportKind kind, ColonialOfficeFireSupportAmmo ammo, List<ColonialOfficeFireSupportEffectRow> rows)
		{
			AirSupportComp_Bombard? bombard = GetCachedBombard(kind);
			if (bombard == null)
			{
				return false;
			}

			ThingDef selectedProjectile = ColonialOfficeFireSupportAmmoUtility.ResolveProjectileDef(kind, ammo);

			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Spread".Translate(),
				"DMSNF_ColonialOffice_Support_FireSupport_Effect_SpreadValue".Translate(bombard.spreadRadius)));

			IntRange burstCount = bombard.burstCount;
			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Burst".Translate(),
				"DMSNF_ColonialOffice_Support_FireSupport_Effect_BurstValue".Translate(burstCount.min, burstCount.max)));

			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_DamageType".Translate(),
				DamageLabel(selectedProjectile, kind, ammo)));

			IntRange delayRange = bombard.delayRange;
			IntRange burstInterval = bombard.burstInterval;
			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Duration".Translate(),
				FormatDurationSeconds(delayRange.min, delayRange.max, burstInterval.min, burstInterval.max, burstCount.max)));

			return true;
		}

		private static AirSupportComp_Bombard? GetCachedBombard(ColonialOfficeFireSupportKind kind)
		{
			if (kind == ColonialOfficeFireSupportKind.Artillery)
			{
				if (cachedArtilleryBombard == null && cachedArtilleryDef == null)
				{
					cachedArtilleryDef = DefDatabase<AirSupportDef>.GetNamedSilentFail(ArtilleryAirSupportDefName);
					cachedArtilleryBombard = FindBombard(cachedArtilleryDef);
				}

				return cachedArtilleryBombard;
			}

			if (cachedMortarBombard == null && cachedMortarDef == null)
			{
				cachedMortarDef = DefDatabase<AirSupportDef>.GetNamedSilentFail(MortarAirSupportDefName);
				cachedMortarBombard = FindBombard(cachedMortarDef);
			}

			return cachedMortarBombard;
		}

		private static AirSupportComp_Bombard? FindBombard(AirSupportDef? def)
		{
			if (def?.comps == null)
			{
				return null!;
			}

			for (int i = 0; i < def.comps.Count; i++)
			{
				if (def.comps[i] is AirSupportComp_Bombard comp)
				{
					return comp;
				}
			}

			return null!;
		}

		private static string DamageLabel(ThingDef projectile, ColonialOfficeFireSupportKind kind, ColonialOfficeFireSupportAmmo ammo)
		{
			if (projectile?.projectile?.damageDef != null)
			{
				return projectile.projectile.damageDef.LabelCap;
			}

			if (kind == ColonialOfficeFireSupportKind.Artillery)
			{
				return "DMSNF_ColonialOffice_Support_FireSupport_Effect_Damage_Explosive".Translate();
			}

			if (ammo == ColonialOfficeFireSupportAmmo.Incendiary)
			{
				return "DMSNF_ColonialOffice_Support_FireSupport_Effect_Damage_Incendiary".Translate();
			}

			return "DMSNF_ColonialOffice_Support_FireSupport_Effect_Damage_Explosive".Translate();
		}

		private static void AddFallbackRows(ColonialOfficeFireSupportKind kind, ColonialOfficeFireSupportAmmo ammo, List<ColonialOfficeFireSupportEffectRow> rows)
		{
			if (kind == ColonialOfficeFireSupportKind.Artillery)
			{
				rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Spread".Translate(),
					"DMSNF_ColonialOffice_Support_FireSupport_Effect_SpreadValue".Translate(ArtillerySpreadRadius)));
				rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Burst".Translate(),
					"DMSNF_ColonialOffice_Support_FireSupport_Effect_BurstValue".Translate(ArtilleryBurstMin, ArtilleryBurstMax)));
				rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_DamageType".Translate(),
					"DMSNF_ColonialOffice_Support_FireSupport_Effect_Damage_Explosive".Translate()));
				rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Duration".Translate(),
					FormatDurationSeconds(ArtilleryDelayMinTicks, ArtilleryDelayMaxTicks, ArtilleryBurstIntervalMin, ArtilleryBurstIntervalMax, ArtilleryBurstMax)));
				return;
			}

			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Spread".Translate(),
				"DMSNF_ColonialOffice_Support_FireSupport_Effect_SpreadValue".Translate(MortarSpreadRadius)));
			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Burst".Translate(),
				"DMSNF_ColonialOffice_Support_FireSupport_Effect_BurstValue".Translate(MortarBurstMin, MortarBurstMax)));
			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_DamageType".Translate(),
				DamageLabel(ColonialOfficeFireSupportAmmoUtility.ResolveProjectileDef(kind, ammo), kind, ammo)));
			rows.Add(Row("DMSNF_ColonialOffice_Support_FireSupport_Effect_Duration".Translate(),
				FormatDurationSeconds(MortarDelayMinTicks, MortarDelayMaxTicks, MortarBurstIntervalMin, MortarBurstIntervalMax, MortarBurstMax)));
		}

		private static ColonialOfficeFireSupportEffectRow Row(string label, string value)
		{
			return new ColonialOfficeFireSupportEffectRow { Label = label, Value = value };
		}

		/// <summary>由 delayRange + burstInterval + burstCount 粗算秒数区间（tick / 60）。</summary>
		private static string FormatDurationSeconds(int delayMin, int delayMax, int burstIntervalMin, int burstIntervalMax, int burstCountMax)
		{
			float secMin = delayMin / 60f;
			float secMax = (delayMax + (burstCountMax - 1) * burstIntervalMax) / 60f;
			return "DMSNF_ColonialOffice_Support_FireSupport_Effect_DurationValue".Translate(
				secMin.ToString("F0"), secMax.ToString("F0"));
		}
	}
}
