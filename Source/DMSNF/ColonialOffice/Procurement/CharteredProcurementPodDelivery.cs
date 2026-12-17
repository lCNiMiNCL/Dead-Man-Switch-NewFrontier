using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 特许采办货柜的部署与着陆后装载入口。
	/// 复用 DMS 的货柜造型、空投/离场特效与升降底座，不创建 Quest。
	/// </summary>
	internal static class CharteredProcurementPodDelivery
	{
		internal const string PodDefName = "DMSNF_CharteredProcurementPod";

		internal static bool TryDeploy(
			GameComponent_DMSNFColonialOfficeProcurement proc,
			Map map,
			IntVec3 cell,
			out Thing pod)
		{
			pod = null!;
			if (proc == null || map == null || !cell.InBounds(map))
			{
				return false;
			}

			ThingDef podDef = DefDatabase<ThingDef>.GetNamedSilentFail(PodDefName);
			if (podDef == null)
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_DefMissing".Translate(PodDefName),
					MessageTypeDefOf.RejectInput);
				return false;
			}

			CompProperties_CharteredProcurementPod properties =
				podDef.GetCompProperties<CompProperties_CharteredProcurementPod>();
			if (properties?.incomingSkyfaller == null)
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_ComponentMissing".Translate(PodDefName),
					MessageTypeDefOf.RejectInput);
				return false;
			}

			Thing spawnedPod = ThingMaker.MakeThing(podDef);
			spawnedPod.SetFactionDirect(Faction.OfPlayer);
			CompCharteredProcurementPod comp = spawnedPod.TryGetComp<CompCharteredProcurementPod>();
			if (comp == null)
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_ComponentMissing".Translate(PodDefName),
					MessageTypeDefOf.RejectInput);
				return false;
			}

			if (!DropCellFinder.SkyfallerCanLandAt(cell, map, podDef.Size, Faction.OfPlayer))
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_Designator_InvalidCell".Translate(),
					new TargetInfo(cell, map),
					MessageTypeDefOf.RejectInput,
					historical: false);
				return false;
			}

			comp.Initialize(proc.RequiredItems);
			SkyfallerMaker.SpawnSkyfaller(properties.incomingSkyfaller, spawnedPod, cell, map);
			pod = spawnedPod;
			Messages.Message(
				"DMSNF_ColonialOffice_CharteredProcurement_Pod_Arrived".Translate(),
				new TargetInfo(cell, map),
				MessageTypeDefOf.PositiveEvent);
			return true;
		}

		internal static bool TryBeginLoading(Thing? pod)
		{
			CompCharteredProcurementPod? comp = pod?.TryGetComp<CompCharteredProcurementPod>();
			if (comp == null)
			{
				return false;
			}

			comp.BeginLoading();
			return true;
		}
	}
}
