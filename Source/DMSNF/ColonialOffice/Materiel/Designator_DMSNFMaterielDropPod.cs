using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 为殖民办公室物资配给订单选择原版空投舱着陆格（与 USAC 选址逻辑同类，使用 <see cref="ThingDefOf.ActiveDropPod"/> 蓝图规则）。
	/// </summary>
	internal sealed class Designator_DMSNFMaterielDropPod : Designator
	{
		private readonly GameComponent_DMSNFColonialOfficeMateriel host;
		private readonly Map targetMap;

		private bool orderSucceeded;

		internal Designator_DMSNFMaterielDropPod(GameComponent_DMSNFColonialOfficeMateriel host, Map targetMap)
		{
			this.host = host;
			this.targetMap = targetMap;
			defaultLabel = "DMSNF_ColonialOffice_Materiel_Designator_Label".Translate();
			defaultDesc = "DMSNF_ColonialOffice_Materiel_Designator_Desc".Translate();
			icon = ThingDefOf.ActiveDropPod.uiIcon;
			useMouseIcon = true;
		}

		public override bool DragDrawMeasurements => false;

		public override bool CanRemainSelected()
		{
			return host != null && host.CanUseDropPlacement(targetMap);
		}

		public override AcceptanceReport CanDesignateCell(IntVec3 loc)
		{
			if (!CanRemainSelected())
			{
				return false;
			}

			return GetDropSiteReport(targetMap, loc);
		}

		internal static AcceptanceReport GetDropSiteReport(Map map, IntVec3 loc)
		{
			if (map == null || !Find.Maps.Contains(map) || Find.CurrentMap != map || !loc.InBounds(map))
			{
				return "DMSNF_ColonialOffice_Materiel_Msg_InvalidDropSite".Translate();
			}

			AcceptanceReport placeReport = GenConstruct.CanPlaceBlueprintAt(ThingDefOf.ActiveDropPod, loc, Rot4.North, map, false, null, null, null, false, false, false);
			if (!placeReport.Accepted)
			{
				return placeReport;
			}

			CellRect occ = GenAdj.OccupiedRect(loc, Rot4.North, ThingDefOf.ActiveDropPod.size);
			foreach (IntVec3 c in occ)
			{
				if (!c.InBounds(map))
				{
					return "DMSNF_ColonialOffice_Materiel_Msg_InvalidDropSite".Translate();
				}

				RoofDef roof = c.GetRoof(map);
				if (roof != null && roof.isThickRoof)
				{
					return "DMSNF_ColonialOffice_Materiel_Msg_ThickRoof".Translate();
				}
			}

			return true;
		}

		public override void DesignateSingleCell(IntVec3 loc)
		{
			orderSucceeded = host != null && host.ConfirmDropAt(loc, targetMap);
			Find.DesignatorManager?.Deselect();
		}

		public override void Deselected()
		{
			if (!orderSucceeded)
			{
				host?.CancelDropPlacement();
			}
		}

		public override void SelectedUpdate()
		{
			GenDraw.DrawNoBuildEdgeLines();
		}
	}
}
