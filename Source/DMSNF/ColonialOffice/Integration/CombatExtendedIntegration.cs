using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// Combat Extended 可选集成：不引用 CE 程序集，仅通过 Mod 包 ID 判断。
	/// </summary>
	internal static class CombatExtendedIntegration
	{
		internal const string CombatExtendedPackageId = "CETeam.CombatExtended";
		internal const string CombatExtendedSteamPackageId = "CETeam.CombatExtended_steam";

		internal static bool IsActive =>
			ModLister.GetActiveModWithIdentifier(CombatExtendedPackageId, true) != null
			|| ModLister.GetActiveModWithIdentifier(CombatExtendedSteamPackageId, true) != null;
	}
}
