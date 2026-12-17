using System.Collections.Generic;

namespace DMSNF.ColonialOffice
{
	/// <summary>征购套餐槽位：在 <see cref="catalogEntries"/> 白名单内抽取若干行。</summary>
	public class ProcurementBundleSlot
	{
		public string label = null!;
		public int minLines = 1;
		public int maxLines = 1;
		public float weight = 1f;
		public List<string> catalogEntries = null!;
	}
}
