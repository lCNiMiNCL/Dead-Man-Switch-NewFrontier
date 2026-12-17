using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal sealed class Designator_DMSNFProcurementShuttle : Designator
	{
		private readonly GameComponent_DMSNFColonialOfficeProcurement host;

		internal Designator_DMSNFProcurementShuttle(GameComponent_DMSNFColonialOfficeProcurement host)
		{
			this.host = host;
			defaultLabel = "DMSNF_ColonialOffice_Procurement_Designator_Label".Translate();
			defaultDesc = "DMSNF_ColonialOffice_Procurement_Designator_Desc".Translate();
			icon = ThingDefOf.Shuttle.uiIcon;
			useMouseIcon = true;
		}

		public override bool DragDrawMeasurements => false;

		public override AcceptanceReport CanDesignateCell(IntVec3 loc)
		{
			Map map = Find.CurrentMap;
			if (map == null || !loc.InBounds(map))
			{
				return false;
			}

			ThingDef shuttleDef = DefDatabase<ThingDef>.GetNamedSilentFail("DMS_Shuttle") ?? ThingDefOf.Shuttle;
			return RoyalTitlePermitWorker_CallShuttle.ShuttleCanLandHere(loc, map, shuttleDef);
		}

		public override void DesignateSingleCell(IntVec3 loc)
		{
			Map map = Find.CurrentMap;
			if (map == null || host == null)
			{
				return;
			}

			host.OnShuttleLanded(loc, map);
			Find.DesignatorManager.Deselect();
		}

		public override void SelectedUpdate()
		{
			Map map = Find.CurrentMap;
			if (map == null)
			{
				return;
			}

			ThingDef shuttleDef = DefDatabase<ThingDef>.GetNamedSilentFail("DMS_Shuttle") ?? ThingDefOf.Shuttle;
			IntVec3 cell = UI.MouseCell();
			if (cell.InBounds(map))
			{
				RoyalTitlePermitWorker_CallShuttle.DrawShuttleGhost(new LocalTargetInfo(cell), map, shuttleDef, shuttleDef.defaultPlacingRot);
			}
		}
	}
}
