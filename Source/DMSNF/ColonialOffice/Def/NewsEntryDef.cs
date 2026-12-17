using System.Collections.Generic;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 跑马灯新闻场景：决定文案硬编码主语与参数形状。
	/// </summary>
	public enum NewsScene
	{
		Fleet,
		Army
	}

	/// <summary>
	/// 跑马灯新闻类别：决定所属新闻池（友好/中立/敌对 + 专属池）。
	/// </summary>
	public enum NewsCategory
	{
		Friendly,
		Neutral,
		Hostile,
		PirateOnly,
		RenegadesOnly
	}

	/// <summary>
	/// 跑马灯新闻条目；由 XML 维护（1.6/Defs/ColonialOffice/DMSNF_NewsEntries.xml），第三方可补丁追加。
	/// </summary>
	public class NewsEntryDef : Def
	{
		public NewsScene scene;
		public NewsCategory category;
		public string key = null!;
	}

	[StaticConstructorOnStartup]
	internal static class NewsEntryDefValidator
	{
		private static readonly HashSet<string> SeenKeys = new HashSet<string>();

		static NewsEntryDefValidator()
		{
			SeenKeys.Clear();
			foreach (NewsEntryDef entry in DefDatabase<NewsEntryDef>.AllDefsListForReading)
			{
				if (entry.key.NullOrEmpty())
				{
					Log.Error("[DMSNF] NewsEntryDef \"" + entry.defName + "\" has null/empty key.");
					continue;
				}

				if (!SeenKeys.Add(entry.key))
				{
					Log.Warning("[DMSNF] Duplicate NewsEntryDef key \"" + entry.key + "\" (entry \"" + entry.defName + "\").");
				}

				if (!LanguageDatabase.activeLanguage.HaveTextForKey(entry.key))
				{
					Log.Error("[DMSNF] NewsEntryDef \"" + entry.defName + "\" key \"" + entry.key + "\" not found in active language; marquee will show the raw key name.");
				}
			}
		}
	}
}
