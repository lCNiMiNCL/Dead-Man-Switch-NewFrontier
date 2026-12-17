namespace DMSNF.ColonialOffice
{
	/// <summary>支援简报面板条件行：逐条展示通过/失败。</summary>
	internal struct ColonialOfficeSupportConditionRow
	{
		public bool Passed;
		public string Label;
		/// <summary>失败时使用 <see cref="ColonialOfficeUIUtility.SpecDanger"/> 正文（冷却、派系等紧急阻断）。</summary>
		public bool UrgentFail;
	}
}
