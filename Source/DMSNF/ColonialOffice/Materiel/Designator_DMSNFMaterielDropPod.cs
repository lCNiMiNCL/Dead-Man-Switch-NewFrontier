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

		private bool orderSucceeded;

		internal Designator_DMSNFMaterielDropPod(GameComponent_DMSNFColonialOfficeMateriel host)
		{
			this.host = host;
			defaultLabel = "DMSNF_ColonialOffice_Materiel_Designator_Label".Translate();
			defaultDesc = "DMSNF_ColonialOffice_Materiel_Designator_Desc".Translate();
			icon = ThingDefOf.ActiveDropPod.uiIcon;
			useMouseIcon = true;
		}

		public override bool DragDrawMeasurements => false;

		public override AcceptanceReport CanDesignateCell(IntVec3 loc)
		{
			if (!loc.InBounds(Find.CurrentMap))
			{
				return false;
			}

			AcceptanceReport placeReport = GenConstruct.CanPlaceBlueprintAt(ThingDefOf.ActiveDropPod, loc, Rot4.North, Find.CurrentMap, false, null, null, null, false, false, false);
			if (!placeReport.Accepted)
			{
				return placeReport;
			}

			CellRect occ = GenAdj.OccupiedRect(loc, Rot4.North, ThingDefOf.ActiveDropPod.size);
			foreach (IntVec3 c in occ)
			{
				RoofDef roof = c.GetRoof(Find.CurrentMap);
				if (roof != null && roof.isThickRoof)
				{
					return "DMSNF_ColonialOffice_Materiel_Msg_ThickRoof".Translate();
				}
			}

			return true;
		}

		public override void DesignateSingleCell(IntVec3 loc)
		{
			orderSucceeded = host != null && host.ConfirmDropAt(loc);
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
