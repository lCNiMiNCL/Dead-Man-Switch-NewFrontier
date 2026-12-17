using System.Collections.Generic;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 委托板列表/详情文案的 Keyed 命名约定（与文书、匪营一致）：<c>DMSNF_ColonialOffice_Commission_{defName}_{Suffix}</c>。
	/// Royal 策展剧本亦走同一套键；具体 <c>defName</c> 列表见 <see cref="ColonialOfficeArmyOfferedRoyaltyQuestSpawn"/> 内数组及 <b>Docs/ColonialOffice.md</b>「委托板按 defName 文案」。
	/// </summary>
	internal static class CommissionEntryDisplayKeys
	{
		internal const string KeyPrefix = "DMSNF_ColonialOffice_Commission_";

		internal const string SuffixRowTitle = "_RowTitle";

		internal const string SuffixRowType = "_RowType";

		internal const string SuffixRowDifficulty = "_RowDifficulty";

		internal const string SuffixSummaryBody = "_SummaryBody";

		internal const string SuffixEstReward = "_EstReward";

		internal static string RowTitle(string defName) => KeyPrefix + defName + SuffixRowTitle;

		internal static string RowType(string defName) => KeyPrefix + defName + SuffixRowType;

		internal static string RowDifficulty(string defName) => KeyPrefix + defName + SuffixRowDifficulty;

		internal static string SummaryBody(string defName) => KeyPrefix + defName + SuffixSummaryBody;

		internal static string EstReward(string defName) => KeyPrefix + defName + SuffixEstReward;

		/// <summary>
		/// 与 <see cref="ColonialOfficeArmyOfferedRoyaltyQuestSpawn.CuratedQuestScriptDefNames"/> 同序（便于对照文档与翻译表）。
		/// </summary>
		internal static IEnumerable<string> RoyalCuratedDefNamesForDocumentation()
		{
			return ColonialOfficeArmyOfferedRoyaltyQuestSpawn.AllCuratedRoyalDefNamesInOrder();
		}
	}
}
