using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// Royalty DLC 运行时门控；军事分成 UI 与工人队入口均经此判断。交付实现（GainFavor / 许可 Worker）仍绑定 Royalty。
	/// </summary>
	internal static class ColonialOfficeRoyaltyIntegration
	{
		internal static bool IsRoyaltyActive =>
			ModsConfig.RoyaltyActive;

		internal static bool SupportsMilitaryPayoutSplit => IsRoyaltyActive;

		internal static bool SupportsWorkerTeam => IsRoyaltyActive;

		/// <summary>无 Royalty 时将军事比例归零，并按现有银/配额比例加权重分至 100%。</summary>
		internal static void RedistributeMilitaryPercentToSilverQuota(ref int silverPercent, ref int quotaPercent, ref int militaryPercent)
		{
			if (SupportsMilitaryPayoutSplit || militaryPercent <= 0)
			{
				return;
			}

			int freed = militaryPercent;
			militaryPercent = 0;
			int pairSum = silverPercent + quotaPercent;
			if (pairSum <= 0)
			{
				silverPercent = 50;
				quotaPercent = 50;
				return;
			}

			int addSilver = GenMath.RoundRandom(freed * (silverPercent / (float)pairSum));
			int addQuota = freed - addSilver;
			silverPercent += addSilver;
			quotaPercent += addQuota;
			ProcurementSplitMath.ClampTriplet(ref silverPercent, ref quotaPercent, ref militaryPercent);
		}
	}
}
