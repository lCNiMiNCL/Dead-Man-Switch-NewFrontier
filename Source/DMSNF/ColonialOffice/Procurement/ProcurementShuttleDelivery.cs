using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	internal static class ProcurementShuttleDelivery
	{
		private const string ShuttleDefName = "DMS_Shuttle";
		private const string TransportShipDefName = "DMS_Ship_TransportShuttle";

		internal static Designator_DMSNFProcurementShuttle CreateDesignator(GameComponent_DMSNFColonialOfficeProcurement host)
		{
			return new Designator_DMSNFProcurementShuttle(host);
		}

		internal static bool TrySpawnAndBeginLoading(GameComponent_DMSNFColonialOfficeProcurement proc, IntVec3 cell, Map map, out TransportShip ship)
		{
			ship = null!;
			if (proc == null || map == null || !cell.InBounds(map))
			{
				return false;
			}

			ThingDef shuttleDef = DefDatabase<ThingDef>.GetNamedSilentFail(ShuttleDefName) ?? ThingDefOf.Shuttle;
			TransportShipDef shipDef = DefDatabase<TransportShipDef>.GetNamedSilentFail(TransportShipDefName);
			if (shipDef == null)
			{
				Messages.Message("DMSNF_ColonialOffice_Procurement_Shuttle_DefMissing".Translate(TransportShipDefName), MessageTypeDefOf.RejectInput);
				return false;
			}

			AcceptanceReport landReport = RoyalTitlePermitWorker_CallShuttle.ShuttleCanLandHere(cell, map, shuttleDef);
			if (!landReport.Accepted)
			{
				Messages.Message(landReport.Reason, new TargetInfo(cell, map), MessageTypeDefOf.RejectInput);
				return false;
			}

			Thing shuttle = ThingMaker.MakeThing(shuttleDef);
			CompShuttle compShuttle = shuttle.TryGetComp<CompShuttle>();
			if (compShuttle == null)
			{
				return false;
			}

			compShuttle.requiredItems.Clear();
			IReadOnlyList<ProcurementItem> lines = proc.RequiredItems;
			for (int i = 0; i < lines.Count; i++)
			{
				ProcurementItem line = lines[i];
				int remaining = line.Remaining;
				if (remaining <= 0)
				{
					continue;
				}

				ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(line.thingDefName);
				if (def != null)
				{
					compShuttle.requiredItems.Add(new ThingDefCount(def, remaining));
				}
			}

			TransportShip transportShip = TransportShipMaker.MakeTransportShip(shipDef, null, shuttle);
			transportShip.ArriveAt(cell, map.Parent);
			transportShip.AddJobs(ShipJobDefOf.WaitForever, ShipJobDefOf.FlyAway);
			if (transportShip.curJob is ShipJob_Wait waitJob)
			{
				waitJob.leaveImmediatelyWhenSatisfied = true;
				waitJob.showGizmos = false;
			}

			BeginProgrammaticLoading(proc, compShuttle, map);
			ship = transportShip;
			Messages.Message("DMSNF_ColonialOffice_Procurement_Shuttle_Arrived".Translate(), new TargetInfo(cell, map), MessageTypeDefOf.PositiveEvent);
			return true;
		}

		private static void BeginProgrammaticLoading(GameComponent_DMSNFColonialOfficeProcurement proc, CompShuttle compShuttle, Map map)
		{
			CompTransporter transporter = compShuttle.Transporter;
			List<CompTransporter> transporters = new List<CompTransporter> { transporter };
			List<TransferableOneWay> transferables = new List<TransferableOneWay>();
			ProcurementColonyInventory.BuildTransferablesForContract(proc.RequiredItems, transferables);
			for (int i = 0; i < transferables.Count; i++)
			{
				TransferableOneWay transferable = transferables[i];
				int need = 0;
				for (int l = 0; l < proc.RequiredItems.Count; l++)
				{
					ProcurementItem line = proc.RequiredItems[l];
					if (line.thingDefName == transferable.AnyThing.def.defName)
					{
						need = line.Remaining;
						break;
					}
				}

				transferable.AdjustTo(Mathf.Min(need, transferable.CountToTransferToDestination));
			}

			TransporterUtility.InitiateLoading(transporters);
			for (int i = 0; i < transferables.Count; i++)
			{
				int count = transferables[i].CountToTransfer;
				if (count > 0)
				{
					transporter.AddToTheToLoadList(transferables[i], count);
				}
			}

			List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
			TransporterUtility.MakeLordsAsAppropriate(colonists, transporters, map);
			Messages.Message("MessageShuttleLoadingProcessStarted".Translate(), compShuttle.parent, MessageTypeDefOf.TaskCompletion, historical: false);
		}
	}
}
