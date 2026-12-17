using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 特许采办货柜：复用 CompTransporter 的装载交互，但拒绝类别替代，
	/// 只接受封缄清单中列明的 ThingDef 与数量。
	/// </summary>
	public class CompCharteredProcurementPod : CompTransporter
	{
		public List<ProcurementItem> requirements = new List<ProcurementItem>();
		private bool sent;

		public new CompProperties_CharteredProcurementPod Props =>
			(CompProperties_CharteredProcurementPod)props;

		public bool IsInitialized => requirements != null && requirements.Count > 0;

		/// <summary>由生成端在空投前写入；之后货柜本体成为清单的唯一交付容器。</summary>
		public void Initialize(IReadOnlyList<ProcurementItem> contractLines)
		{
			requirements = new List<ProcurementItem>();
			sent = false;
			if (contractLines == null)
			{
				return;
			}

			for (int i = 0; i < contractLines.Count; i++)
			{
				ProcurementItem line = contractLines[i];
				if (line == null || line.thingDefName.NullOrEmpty() || line.Remaining <= 0)
				{
					continue;
				}

				ProcurementItem existing = null!;
				for (int r = 0; r < requirements.Count; r++)
				{
					if (requirements[r].thingDefName == line.thingDefName)
					{
						existing = requirements[r];
						break;
					}
				}

				if (existing != null)
				{
					existing.required += line.Remaining;
				}
				else
				{
					requirements.Add(new ProcurementItem(line.thingDefName, line.Remaining));
				}
			}
		}

		/// <summary>原版装载对话框过滤用；只返回封缄清单内的精确 ThingDef。</summary>
		public HashSet<string> GetRequiredThingDefNames()
		{
			HashSet<string> result = new HashSet<string>();
			if (requirements == null)
			{
				return result;
			}

			for (int i = 0; i < requirements.Count; i++)
			{
				if (!requirements[i].thingDefName.NullOrEmpty())
				{
					result.Add(requirements[i].thingDefName);
				}
			}

			return result;
		}

		public override string CompInspectStringExtra()
		{
			string baseString = base.CompInspectStringExtra();
			StringBuilder builder = new StringBuilder();
			if (!baseString.NullOrEmpty())
			{
				builder.AppendLine(baseString);
			}

			builder.Append("DMSNF_ColonialOffice_CharteredProcurement_Pod_Inspect".Translate());
			if (requirements != null)
			{
				for (int i = 0; i < requirements.Count; i++)
				{
					ProcurementItem line = requirements[i];
					ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(line.thingDefName);
					string label = def?.LabelCap ?? line.thingDefName;
					builder.Append('\n')
						.Append(label)
						.Append(": ")
						.Append(MatchingCount(line.thingDefName))
						.Append(" / ")
						.Append(line.required);
				}
			}

			return builder.ToString();
		}

		public override IEnumerable<Gizmo> CompGetGizmosExtra()
		{
			foreach (Gizmo gizmo in base.CompGetGizmosExtra())
			{
				// 特许采办货柜不暴露原版「装载」入口；封缄清单由专属自动装填命令处理。
				// Harmony 过滤仍作为第三方 UI 或其它入口的防线保留。
				if (gizmo is Command_LoadToTransporter)
				{
					continue;
				}

				yield return gizmo;
			}

			if (parent.Faction != Faction.OfPlayer || sent || !IsInitialized)
			{
				yield break;
			}

			Command_Action autoLoad = new Command_Action
			{
				defaultLabel = "DMSNF_ColonialOffice_CharteredProcurement_Pod_AutoLoad".Translate(),
				defaultDesc = "DMSNF_ColonialOffice_CharteredProcurement_Pod_AutoLoadDesc".Translate(),
				icon = ContentFinder<Texture2D>.Get("UI/Commands/LoadTransporter", true),
				action = AutoLoad,
			};
			if (AnythingLeftToLoad)
			{
				autoLoad.Disable("DMSNF_ColonialOffice_CharteredProcurement_Pod_AlreadyPlanned".Translate());
			}

			yield return autoLoad;

			Command_Action deliver = new Command_Action
			{
				defaultLabel = "DMSNF_ColonialOffice_CharteredProcurement_Pod_Deliver".Translate(),
				defaultDesc = "DMSNF_ColonialOffice_CharteredProcurement_Pod_DeliverDesc".Translate(),
				icon = ContentFinder<Texture2D>.Get("UI/Commands/LaunchShip", true),
				action = Deliver,
			};
			if (!IsSatisfied())
			{
				deliver.Disable("DMSNF_ColonialOffice_CharteredProcurement_Pod_NotEnough".Translate());
			}

			yield return deliver;
		}

		/// <summary>货柜着陆后由合约组件调用，自动把清单所需物资加入搬运队列。</summary>
		public void BeginLoading()
		{
			AutoLoad();
		}

		private void AutoLoad()
		{
			Map map = parent.Map;
			if (map == null)
			{
				return;
			}

			if (AnythingLeftToLoad)
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_AlreadyPlanned".Translate(),
					parent,
					MessageTypeDefOf.RejectInput,
					historical: false);
				return;
			}

			List<ProcurementItem> outstanding = BuildOutstandingRequirements();
			if (outstanding.Count == 0)
			{
				return;
			}

			List<TransferableOneWay> transferables = new List<TransferableOneWay>();
			ProcurementColonyInventory.BuildTransferablesForContract(map, outstanding, transferables);
			if (transferables.Count == 0)
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_NoneFound".Translate(),
					parent,
					MessageTypeDefOf.RejectInput,
					historical: false);
				return;
			}

			if (!LoadingInProgressOrReadyToLaunch)
			{
				TransporterUtility.InitiateLoading(Gen.YieldSingle((CompTransporter)this));
			}

			for (int i = 0; i < transferables.Count; i++)
			{
				TransferableOneWay transferable = transferables[i];
				if (transferable.CountToTransfer > 0)
				{
					AddToTheToLoadList(transferable, transferable.CountToTransfer);
				}
			}

			Messages.Message(
				"DMSNF_ColonialOffice_CharteredProcurement_Pod_Designated".Translate(),
				parent,
				MessageTypeDefOf.TaskCompletion,
				historical: false);
		}

		private List<ProcurementItem> BuildOutstandingRequirements()
		{
			List<ProcurementItem> outstanding = new List<ProcurementItem>();
			for (int i = 0; i < requirements.Count; i++)
			{
				ProcurementItem line = requirements[i];
				int remaining = line.required - MatchingCount(line.thingDefName);
				if (remaining > 0)
				{
					outstanding.Add(new ProcurementItem(line.thingDefName, remaining));
				}
			}

			return outstanding;
		}

		private bool IsSatisfied()
		{
			if (!IsInitialized)
			{
				return false;
			}

			List<KeyValuePair<string, int>> required = new List<KeyValuePair<string, int>>(requirements.Count);
			for (int i = 0; i < requirements.Count; i++)
			{
				ProcurementItem line = requirements[i];
				required.Add(new KeyValuePair<string, int>(line.thingDefName, line.required));
			}

			return CharteredProcurementManifestMath.IsSatisfied(required, MatchingCount);
		}

		private int MatchingCount(string thingDefName)
		{
			int count = 0;
			foreach (Thing thing in innerContainer)
			{
				if (thing.def.defName == thingDefName)
				{
					count += thing.stackCount;
				}
			}

			return count;
		}

		private void Deliver()
		{
			if (sent || !IsSatisfied())
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeProcurement proc =
				GameComponent_DMSNFColonialOfficeProcurement.TryGet();
			Map map = parent.Map;
			if (proc == null || map == null || !proc.CanDeliverCharteredCargoPod(parent))
			{
				Messages.Message(
					"DMSNF_ColonialOffice_CharteredProcurement_Pod_NotActive".Translate(),
					parent,
					MessageTypeDefOf.RejectInput,
					historical: false);
				return;
			}

			sent = true;
			ConsumeRequiredItems();
			proc.OnCharteredCargoPodDelivered(parent, map);
			SendAwayInternal();
		}

		private void ConsumeRequiredItems()
		{
			for (int r = 0; r < requirements.Count; r++)
			{
				int toConsume = requirements[r].required;
				List<Thing> matching = new List<Thing>();
				foreach (Thing thing in innerContainer)
				{
					if (thing.def.defName == requirements[r].thingDefName)
					{
						matching.Add(thing);
					}
				}

				for (int i = 0; i < matching.Count && toConsume > 0; i++)
				{
					int take = Mathf.Min(toConsume, matching[i].stackCount);
					Thing taken = innerContainer.Take(matching[i], take);
					toConsume -= take;
					taken.Destroy();
				}
			}
		}

		/// <summary>主动撤离：默认、逾期或外部清理时调用。设置 sent 后不会反向通知合约失败。</summary>
		public void SendAway()
		{
			if (sent)
			{
				return;
			}

			sent = true;
			SendAwayInternal();
		}

		private void SendAwayInternal()
		{
			if (parent.Destroyed)
			{
				return;
			}

			if (!parent.Spawned || parent.Map == null)
			{
				parent.Destroy(DestroyMode.QuestLogic);
				return;
			}

			CancelLoad();
			Map map = parent.Map;
			IntVec3 position = parent.Position;
			innerContainer.TryDropAll(position, map, ThingPlaceMode.Near);
			ThingDef leavingSkyfaller = Props.leavingSkyfaller;
			ThingDef platformDef = Props.platformDef;
			parent.Destroy(DestroyMode.QuestLogic);

			if (platformDef != null)
			{
				Thing platform = ThingMaker.MakeThing(platformDef);
				platform.SetFactionDirect(null);
				GenSpawn.Spawn(platform, position, map);
			}

			if (leavingSkyfaller != null)
			{
				SkyfallerMaker.SpawnSkyfaller(leavingSkyfaller, position, map);
			}
		}

		public override void PostDestroy(DestroyMode mode, Map previousMap)
		{
			base.PostDestroy(mode, previousMap);
			if (sent || parent.Faction != Faction.OfPlayer)
			{
				return;
			}

			GameComponent_DMSNFColonialOfficeProcurement proc =
				GameComponent_DMSNFColonialOfficeProcurement.TryGet();
			if (proc != null && proc.IsActiveCharteredCargoPod(parent))
			{
				proc.OnCharteredCargoPodLost(parent);
			}
		}

		public override void PostExposeData()
		{
			base.PostExposeData();
			Scribe_Collections.Look(ref requirements, "charteredRequirements", LookMode.Deep);
			Scribe_Values.Look(ref sent, "charteredPodSent", false);
			if (requirements == null)
			{
				requirements = new List<ProcurementItem>();
			}
		}
	}
}
