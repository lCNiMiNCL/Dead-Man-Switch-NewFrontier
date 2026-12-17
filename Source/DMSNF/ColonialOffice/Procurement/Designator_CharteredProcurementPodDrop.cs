using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 特许采办货柜投放设计器：由玩家在目标地图上指定空投落点。
	/// 只校验目标地图、合约状态与 3×3 安全落点；库存仍在最终投放时复验。
	/// </summary>
	internal sealed class Designator_CharteredProcurementPodDrop : Designator
	{
		private readonly GameComponent_DMSNFColonialOfficeProcurement host;
		private readonly Map expectedMap;
		private readonly ThingDef? podDef;

		internal Designator_CharteredProcurementPodDrop(
			GameComponent_DMSNFColonialOfficeProcurement host,
			Map expectedMap)
		{
			this.host = host;
			this.expectedMap = expectedMap;
			podDef = DefDatabase<ThingDef>.GetNamedSilentFail(CharteredProcurementPodDelivery.PodDefName)!;
			defaultLabel = "DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_Label".Translate();
			defaultDesc = "DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_Desc".Translate();
			icon = podDef?.uiIcon ?? ThingDefOf.Shuttle.uiIcon;
			useMouseIcon = true;
		}

		public override bool DragDrawMeasurements => false;

		public override AcceptanceReport CanDesignateCell(IntVec3 loc)
		{
			Map map = Find.CurrentMap;
			if (map == null)
			{
				return false;
			}

			if (map != expectedMap)
			{
				return new AcceptanceReport(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_WrongMap".Translate());
			}

			if (!loc.InBounds(map))
			{
				return false;
			}

			return host.CanPlaceCharteredProcurementPodAt(map, loc, out string reason)
				? true
				: new AcceptanceReport(reason);
		}

		public override void DesignateSingleCell(IntVec3 loc)
		{
			Map map = Find.CurrentMap;
			if (map == null)
			{
				return;
			}

			if (host.TryDeployCharteredProcurementPodAt(map, loc))
			{
				Find.DesignatorManager.Deselect();
			}
		}

		public override void SelectedUpdate()
		{
			Map map = Find.CurrentMap;
			if (map == null || podDef == null)
			{
				return;
			}

			IntVec3 cell = UI.MouseCell();
			if (!cell.InBounds(map))
			{
				return;
			}

			CellRect rect = GenAdj.OccupiedRect(cell, Rot4.North, podDef.Size);
			Color color = CanDesignateCell(cell).Accepted
				? new Color(0.35f, 0.85f, 0.45f, 0.5f)
				: new Color(0.9f, 0.3f, 0.25f, 0.5f);
			GenDraw.DrawFieldEdges(rect.Cells.ToList(), color);
		}
	}
}
