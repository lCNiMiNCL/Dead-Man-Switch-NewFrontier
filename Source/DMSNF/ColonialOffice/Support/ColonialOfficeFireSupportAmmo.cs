using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>火力支援弹种（当前仅迫击炮开放多种弹种；榴弹炮固定高爆）。</summary>
	internal enum ColonialOfficeFireSupportAmmo
	{
		HighExplosive,
		Incendiary,
		EMP,
		Smoke,
		Firefoam
	}

	internal static class ColonialOfficeFireSupportAmmoUtility
	{
		internal static readonly ColonialOfficeFireSupportAmmo[] MortarAmmoOptions =
		{
			ColonialOfficeFireSupportAmmo.Incendiary,
			ColonialOfficeFireSupportAmmo.HighExplosive,
			ColonialOfficeFireSupportAmmo.EMP,
			ColonialOfficeFireSupportAmmo.Smoke,
			ColonialOfficeFireSupportAmmo.Firefoam
		};

		internal static string KeyedLabel(ColonialOfficeFireSupportAmmo ammo)
		{
			switch (ammo)
			{
				case ColonialOfficeFireSupportAmmo.Incendiary:
					return "DMSNF_ColonialOffice_Support_FireSupport_Ammo_Incendiary".Translate();
				case ColonialOfficeFireSupportAmmo.EMP:
					return "DMSNF_ColonialOffice_Support_FireSupport_Ammo_EMP".Translate();
				case ColonialOfficeFireSupportAmmo.Smoke:
					return "DMSNF_ColonialOffice_Support_FireSupport_Ammo_Smoke".Translate();
				case ColonialOfficeFireSupportAmmo.Firefoam:
					return "DMSNF_ColonialOffice_Support_FireSupport_Ammo_Firefoam".Translate();
				default:
					return "DMSNF_ColonialOffice_Support_FireSupport_Ammo_HighExplosive".Translate();
			}
		}

		internal static string ProjectileDefName(ColonialOfficeFireSupportAmmo ammo)
		{
			switch (ammo)
			{
				case ColonialOfficeFireSupportAmmo.Incendiary:
					return "Bullet_Shell_Incendiary";
				case ColonialOfficeFireSupportAmmo.EMP:
					return "Bullet_Shell_EMP";
				case ColonialOfficeFireSupportAmmo.Smoke:
					return "Bullet_Shell_Smoke";
				case ColonialOfficeFireSupportAmmo.Firefoam:
					return "Bullet_Shell_Firefoam";
				default:
					return "Bullet_Shell_HighExplosive";
			}
		}

		internal static int QuotaCost(ColonialOfficeFireSupportKind kind, ColonialOfficeFireSupportAmmo ammo)
		{
			if (kind == ColonialOfficeFireSupportKind.Artillery)
			{
				return ColonialOfficeSupportCosts.ArtilleryQuota;
			}

			switch (ammo)
			{
				case ColonialOfficeFireSupportAmmo.EMP:
					return 320;
				case ColonialOfficeFireSupportAmmo.Smoke:
					return 192;
				case ColonialOfficeFireSupportAmmo.Firefoam:
					return 192;
				case ColonialOfficeFireSupportAmmo.Incendiary:
				default:
					return ColonialOfficeSupportCosts.MortarQuota;
			}
		}

		internal static ThingDef ResolveProjectileDef(ColonialOfficeFireSupportKind kind, ColonialOfficeFireSupportAmmo ammo)
		{
			// 注意：即使 CE 激活也保持使用原版/DMS 弹头。
			// FortifiedCE 对非 CE 弹头会返回 false 并走 Fortified 原版发射路径，
			// 这正是 DMS 原版 Royalty 火力支援在 CE 下可用的原因。
			if (kind == ColonialOfficeFireSupportKind.Artillery)
			{
				return DefDatabase<ThingDef>.GetNamedSilentFail("DMS_Bullet_EmperoExplosive");
			}

			return DefDatabase<ThingDef>.GetNamedSilentFail(ProjectileDefName(ammo));
		}
	}
}
