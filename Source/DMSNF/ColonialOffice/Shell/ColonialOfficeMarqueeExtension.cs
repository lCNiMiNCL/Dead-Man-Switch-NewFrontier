using System.Collections.Generic;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 跑马灯新闻第三方扩展点（Harmony 预留接口，当前 DMSNF 自身不使用）。
	/// 第三方模组可在任意静态初始化 / Harmony Patch 中向 <see cref="ExtraNewsKeys"/> 追加 Keyed 键，
	/// 对应文案须自带语言文件（键不存在时 Translate 回退为键名，不会抛错）。
	/// 推荐优先使用 XML 追加 <see cref="NewsEntryDef"/>（纯数据扩展），此钩子用于运行时动态场景。
	/// </summary>
	public static class ColonialOfficeMarqueeExtension
	{
		public static readonly List<string> ExtraNewsKeys = new List<string>();
	}
}
