using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 特许采办货柜的组件属性：复用 DMS 的升降特效与底座，
	/// 但由 DMSNF 自己按封缄清单逐项核验指定物品和数量。
	/// </summary>
	public class CompProperties_CharteredProcurementPod : CompProperties_Transporter
	{
		public ThingDef incomingSkyfaller = null!;
		public ThingDef leavingSkyfaller = null!;
		public ThingDef platformDef = null!;

		public CompProperties_CharteredProcurementPod()
		{
			compClass = typeof(CompCharteredProcurementPod);
		}
	}
}
