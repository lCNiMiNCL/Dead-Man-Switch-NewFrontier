using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 物资配给周期上限 band 系数；由 <c>1.6/Defs/ColonialOffice/DMSNF_MaterielAllowanceTuning.xml</c> 维护。
	/// 玩家可调刷新周期与数目倍率见 <see cref="DMSNF.DMSNF_ModSettings"/>。
	/// 调参门面 <c>DMSNF.MaterielAllowanceTuning</c> 已上移根级（见 <c>Source/DMSNF/MaterielAllowanceTuning.cs</c>）。
	/// </summary>
	public class MaterielAllowanceTuningDef : Def
	{
		public float highValueCertStep = 0.5f;
		public float smallCaliberAllowanceFactor = 1.5f;
		public float largeCaliberShellAllowanceFactor = 0.5f;
		public int defaultRestockIntervalDays = 7;
	}
}
