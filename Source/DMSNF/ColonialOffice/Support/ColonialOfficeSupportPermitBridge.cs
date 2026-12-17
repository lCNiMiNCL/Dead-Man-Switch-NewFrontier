using System.Collections.Generic;
using System.Reflection;
using Fortified;
using HarmonyLib;
using RimWorld;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace DMSNF.ColonialOffice
{
	/// <summary>办公室配额包装 DMS Royalty 许可：工人队（Quest）与迫击炮（Fortified 选点）。</summary>
	internal static class ColonialOfficeSupportPermitBridge
	{
		private const string WorkerPermitDefName = "DMS_WorkerTeam";

		private static readonly FieldInfo TargetedCaller = AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "caller");
		private static readonly FieldInfo TargetedMap = AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "map");
		private static readonly FieldInfo TargetedFree = AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "free");
		private static readonly FieldInfo TargetedParams = AccessTools.Field(typeof(RoyalTitlePermitWorker_Targeted), "targetingParameters");
		private static readonly MethodInfo AidDisabledNewTemp = AccessTools.Method(typeof(RoyalTitlePermitWorker), "AidDisabled_NewTemp");
		private delegate bool AidDisabledDelegate(RoyalTitlePermitWorker worker, Map map, Pawn pawn, Faction faction, out string reason, bool temperatureMatters);
		private static readonly AidDisabledDelegate AidDisabledNewTempCached = CreateAidDisabledDelegate();

		private static AidDisabledDelegate CreateAidDisabledDelegate()
		{
			if (AidDisabledNewTemp == null)
			{
				return null!;
			}

			return (AidDisabledDelegate)AidDisabledNewTemp.CreateDelegate(typeof(AidDisabledDelegate));
		}

		internal static void AppendWorkerBlockingReasons(Faction faction, Map map, Pawn negotiator, List<string> reasons)
		{
			reasons.Clear();
			if (faction == null)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_NoFaction".Translate());
				return;
			}

			if (map == null)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_NoMap".Translate());
				return;
			}

			if (faction.HostileTo(Faction.OfPlayer))
			{
				reasons.Add("DMSNF_ColonialOffice_Support_FactionHostile".Translate());
			}

			if (ColonialOfficeRelationUtility.IsServiceSuspended() && !faction.HostileTo(Faction.OfPlayer))
			{
				reasons.Add(ColonialOfficeRelationUtility.ServiceSuspendedReason());
			}

			GameComponent_DMSNFColonialOfficeSupportDeployments dep = GameComponent_DMSNFColonialOfficeSupportDeployments.TryGet();
			if (dep != null && dep.HasActiveLaborers)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_Worker_AlreadyActive".Translate());
			}

			RoyalTitlePermitDef permit = DefDatabase<RoyalTitlePermitDef>.GetNamedSilentFail(WorkerPermitDefName);
			if (permit == null)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_PermitMissing".Translate(WorkerPermitDefName));
				return;
			}

			if (!TitleMeetsPermit(faction, negotiator, permit))
			{
				reasons.Add("DMSNF_ColonialOffice_Support_TitleRequired".Translate(permit.minTitle.GetLabelCapFor(negotiator)));
			}

			GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			if (materiel == null || materiel.QuotaBalance < ColonialOfficeSupportCosts.WorkerTeamQuota)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_InsufficientQuota".Translate(ColonialOfficeSupportCosts.WorkerTeamQuota));
			}
		}

		internal static void BuildFireSupportConditionRows(Faction faction, Map map, Pawn negotiator, ColonialOfficeFireSupportKind kind, List<ColonialOfficeSupportConditionRow> rows, ColonialOfficeFireSupportAmmo ammo = ColonialOfficeFireSupportAmmo.HighExplosive)
		{
			rows.Clear();

			bool factionOk = faction != null;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = factionOk,
				Label = factionOk
					? "DMSNF_ColonialOffice_Support_Cond_Faction_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Faction_Fail".Translate(),
				UrgentFail = !factionOk
			});

			bool mapOk = map != null;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = mapOk,
				Label = mapOk
					? "DMSNF_ColonialOffice_Support_Cond_Map_Ok".Translate()
					: "DMSNF_ColonialOffice_Support_Cond_Map_Fail".Translate(),
				UrgentFail = !mapOk
			});

			bool servicesOk = !ColonialOfficeRelationUtility.IsServiceSuspended();
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = servicesOk,
				Label = servicesOk
					? "DMSNF_ColonialOffice_Support_Cond_Services_Ok".Translate()
					: ColonialOfficeRelationUtility.ServiceSuspendedReason(),
				UrgentFail = !servicesOk
			});

			string permitDefName = ColonialOfficeFireSupportEffectUtility.PermitDefName(kind);
			int quotaCost = ColonialOfficeFireSupportEffectUtility.QuotaCost(kind, ammo);
			RoyalTitlePermitDef permit = DefDatabase<RoyalTitlePermitDef>.GetNamedSilentFail(permitDefName);
			string condPrefix = kind == ColonialOfficeFireSupportKind.Artillery ? "Artillery" : "Mortar";
			bool permitOk = permit != null;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = permitOk,
				Label = permitOk
					? ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Permit_Ok").Translate()
					: ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Permit_Fail").Translate(),
				UrgentFail = !permitOk
			});

			string titleLabel = permit?.minTitle != null ? permit.minTitle.GetLabelCapFor(negotiator) : string.Empty;
			bool titleOk = permit != null && faction != null && negotiator != null && TitleMeetsPermit(faction, negotiator, permit);
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = titleOk,
				Label = titleOk
					? ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Title_Ok").Translate(titleLabel)
					: ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Title_Fail").Translate(titleLabel),
				UrgentFail = false
			});

			GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			float balance = materiel?.QuotaBalance ?? 0f;
			bool quotaOk = materiel != null && balance >= quotaCost;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = quotaOk,
				Label = quotaOk
					? ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Quota_Ok").Translate()
					: ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Quota_Fail").Translate(quotaCost, balance),
				UrgentFail = false
			});

			GameComponent_DMSNFColonialOfficeSupportDeployments dep = GameComponent_DMSNFColonialOfficeSupportDeployments.TryGet();
			int cooldownTicks = dep?.FireSupportCooldownTicksRemaining(kind) ?? 0;
			bool cooldownOk = cooldownTicks <= 0;
			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = cooldownOk,
				Label = cooldownOk
					? ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Cooldown_Ok").Translate()
					: ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Cooldown_Fail").Translate(cooldownTicks.ToStringTicksToPeriod()),
				UrgentFail = !cooldownOk
			});

			bool aidOk = true;
			string aidFailLabel = ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Aid_Fail").Translate();
			if (map != null && faction != null && negotiator != null && permit?.Worker is RoyalTitlePermitWorker worker && IsPermitAidDisabled(worker, map, negotiator, faction, out string aidReason))
			{
				aidOk = false;
				if (!aidReason.NullOrEmpty())
				{
					aidFailLabel = aidReason;
				}
			}

			rows.Add(new ColonialOfficeSupportConditionRow
			{
				Passed = aidOk,
				Label = aidOk
					? ("DMSNF_ColonialOffice_Support_" + condPrefix + "_Cond_Aid_Ok").Translate().ToString()
					: aidFailLabel,
				UrgentFail = !aidOk
			});
		}

		internal static bool AllFireSupportConditionsPassed(List<ColonialOfficeSupportConditionRow> rows)
		{
			return AllMortarConditionsPassed(rows);
		}

		internal static bool AllMortarConditionsPassed(List<ColonialOfficeSupportConditionRow> rows)
		{
			for (int i = 0; i < rows.Count; i++)
			{
				if (!rows[i].Passed)
				{
					return false;
				}
			}

			return true;
		}

		internal static string BuildMortarFailedTooltip(List<ColonialOfficeSupportConditionRow> rows)
		{
			return ColonialOfficeMilitaryAidUtility.BuildFailedConditionsTooltip(rows);
		}

		internal static void AppendFireSupportBlockingReasons(Faction faction, Map map, Pawn negotiator, ColonialOfficeFireSupportKind kind, List<string> reasons, ColonialOfficeFireSupportAmmo ammo = ColonialOfficeFireSupportAmmo.HighExplosive)
		{
			reasons.Clear();
			var rows = new List<ColonialOfficeSupportConditionRow>();
			BuildFireSupportConditionRows(faction, map, negotiator, kind, rows, ammo);
			for (int i = 0; i < rows.Count; i++)
			{
				if (!rows[i].Passed)
				{
					reasons.Add(rows[i].Label);
				}
			}
		}

		internal static bool TryBeginFireSupport(Pawn negotiator, Map map, Faction faction, ColonialOfficeFireSupportKind kind, List<string> reasons, ColonialOfficeFireSupportAmmo ammo = ColonialOfficeFireSupportAmmo.HighExplosive)
		{
			if (!ColonialOfficeRoyaltyIntegration.IsRoyaltyActive)
			{
				return false;
			}

			AppendFireSupportBlockingReasons(faction, map, negotiator, kind, reasons, ammo);
			if (reasons.Count > 0)
			{
				return false;
			}

			string permitDefName = ColonialOfficeFireSupportEffectUtility.PermitDefName(kind);
			RoyalTitlePermitDef permit = DefDatabase<RoyalTitlePermitDef>.GetNamedSilentFail(permitDefName);
			if (permit == null || !(permit.Worker is RoyalTitlePermitWorker_CallAirSupport airWorker))
			{
				reasons.Add("DMSNF_ColonialOffice_Support_PermitMissing".Translate(permitDefName));
				return false;
			}

			if (!SetupAirSupportTargeting(airWorker, negotiator, map))
			{
				reasons.Add("DMSNF_ColonialOffice_Support_PermitMissing".Translate(permitDefName));
				return false;
			}

			ThingDef selectedProjectile = ColonialOfficeFireSupportAmmoUtility.ResolveProjectileDef(kind, ammo);
			if (selectedProjectile == null)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_PermitMissing".Translate(permitDefName));
				return false;
			}

			AirSupportComp_Bombard bombard = FindBombardComp(permit);
			if (bombard == null)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_PermitMissing".Translate(permitDefName));
				return false;
			}

			AirSupportDef? supportDef = permit.GetModExtension<AirSupportExtension>()?.airSupportDef;
			if (supportDef == null)
			{
				reasons.Add("DMSNF_ColonialOffice_Support_PermitMissing".Translate(permitDefName));
				return false;
			}

			int quota = ColonialOfficeFireSupportEffectUtility.QuotaCost(kind, ammo);
			int cooldownTicks = Mathf.CeilToInt(permit.cooldownDays * GenDate.TicksPerDay);
			Find.Targeter.BeginTargeting(
				new FireSupportQuotaTargetingSource(airWorker, map, supportDef, selectedProjectile, kind, quota, cooldownTicks),
				null, false, null, null, true);
			Messages.Message("DMSNF_ColonialOffice_Support_FireSupport_TargetingHint".Translate(), MessageTypeDefOf.NeutralEvent, false);
			SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
			return true;
		}

		internal static bool TryBeginWorkerTeam(Pawn negotiator, Map map, Faction faction, List<string> reasons)
		{
			if (!ColonialOfficeRoyaltyIntegration.SupportsWorkerTeam)
			{
				return false;
			}

			AppendWorkerBlockingReasons(faction, map, negotiator, reasons);
			if (reasons.Count > 0)
			{
				return false;
			}

			RoyalTitlePermitDef permit = DefDatabase<RoyalTitlePermitDef>.GetNamed(WorkerPermitDefName);
			float range = permit.royalAid.targetingRange > 0f ? permit.royalAid.targetingRange : 39.9f;
			Find.Targeter.BeginTargeting(new WorkerTeamTargetingSource(negotiator, map, faction, permit, range), null, false, null, null, true);
			return true;
		}

		private static AirSupportComp_Bombard FindBombardComp(RoyalTitlePermitDef permit)
		{
			AirSupportExtension? ext = permit?.GetModExtension<AirSupportExtension>();
			if (ext?.airSupportDef?.comps == null)
			{
				return null!;
			}

			for (int i = 0; i < ext.airSupportDef.comps.Count; i++)
			{
				if (ext.airSupportDef.comps[i] is AirSupportComp_Bombard comp)
				{
					return comp;
				}
			}

			return null!;
		}

		private static bool SetupAirSupportTargeting(RoyalTitlePermitWorker_CallAirSupport worker, Pawn caller, Map map)
		{
			// 原版字段改名/移除时 AccessTools.Field 返回 null，SetValue 会抛 NRE；此处集中判空并中止。
			if (TargetedCaller == null || TargetedMap == null || TargetedFree == null || TargetedParams == null)
			{
				Log.Warning("[DMSNF] ColonialOfficeSupportPermitBridge: failed to bind RoyalTitlePermitWorker_Targeted fields; air support targeting disabled.");
				return false;
			}

			TargetedCaller.SetValue(worker, caller);
			TargetedMap.SetValue(worker, map);
			TargetedFree.SetValue(worker, true);
			TargetingParameters tp = new TargetingParameters
			{
				canTargetLocations = true,
				canTargetSelf = true,
				canTargetFires = true,
				canTargetItems = true
			};
			tp.validator = delegate(TargetInfo target)
			{
				if (target.Cell.Fogged(map))
				{
					return false;
				}

				RoofDef roof = target.Cell.GetRoof(map);
				return roof == null || !roof.isThickRoof;
			};
			TargetedParams.SetValue(worker, tp);
			return true;
		}

		private static bool IsPermitAidDisabled(RoyalTitlePermitWorker worker, Map map, Pawn negotiator, Faction faction, out string reason)
		{
			reason = null!;
			if (AidDisabledNewTempCached == null)
			{
				return false;
			}

			return AidDisabledNewTempCached(worker, map, negotiator, faction, out reason, false);
		}

		private static bool TitleMeetsPermit(Faction faction, Pawn negotiator, RoyalTitlePermitDef permit)
		{
			if (permit?.minTitle == null)
			{
				return true;
			}

			if (negotiator?.royalty == null)
			{
				return false;
			}

			return permit.minTitle.seniority <= negotiator.GetCurrentTitleSeniorityIn(faction);
		}

		private static void GenerateWorkerQuest(Map map, Faction faction, IntVec3 landingCell, RoyalTitlePermitDef permit)
		{
			Slate slate = new Slate();
			slate.Set("map", map);
			slate.Set("laborersCount", permit.royalAid.pawnCount);
			slate.Set("permitFaction", faction);
			slate.Set("laborersPawnKind", permit.royalAid.pawnKindDef);
			slate.Set("laborersDurationDays", permit.royalAid.aidDurationDays);
			slate.Set("landingCell", landingCell);
			QuestUtility.GenerateQuestAndMakeAvailable(QuestScriptDefOf.Permit_CallLaborers, slate);
			int days = Mathf.Max(1, (int)permit.royalAid.aidDurationDays);
			GameComponent_DMSNFColonialOfficeSupportDeployments.TryGet()?.SetLaborerEndTick(Find.TickManager.TicksGame + days * GenDate.TicksPerDay);
		}

		private sealed class WorkerTeamTargetingSource : ITargetingSource
		{
			private readonly Pawn negotiator;
			private readonly Map map;
			private readonly Faction faction;
			private readonly RoyalTitlePermitDef permit;
			private readonly float range;
			private readonly TargetingParameters targetingParameters;

			internal WorkerTeamTargetingSource(Pawn negotiator, Map map, Faction faction, RoyalTitlePermitDef permit, float range)
			{
				this.negotiator = negotiator;
				this.map = map;
				this.faction = faction;
				this.permit = permit;
				this.range = range;
				targetingParameters = new TargetingParameters
				{
					canTargetLocations = true,
					canTargetSelf = false,
					canTargetPawns = false,
					canTargetFires = false,
					canTargetBuildings = true,
					canTargetItems = true,
					validator = delegate(TargetInfo target)
					{
						return range <= 0f || target.Cell.DistanceTo(negotiator.Position) <= range;
					}
				};
			}

			public bool CasterIsPawn => true;
			public bool IsMeleeAttack => false;
			public bool Targetable => true;
			public bool MultiSelect => false;
			public bool HidePawnTooltips => false;
			public Thing Caster => negotiator;
			public Pawn CasterPawn => negotiator;
			public Verb GetVerb => null!;
			public Texture2D UIIcon => null!;
			public TargetingParameters targetParams => targetingParameters;
			public ITargetingSource DestinationSelector => null!;

			public bool CanHitTarget(LocalTargetInfo target) => target.IsValid;

			public bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
			{
				if (!target.IsValid)
				{
					return false;
				}

				AcceptanceReport report = RoyalTitlePermitWorker_CallShuttle.ShuttleCanLandHere(target, map);
				if (!report.Accepted && showMessages)
				{
					Messages.Message(report.Reason, new LookTargets(target.Cell, map), MessageTypeDefOf.RejectInput, historical: false);
				}

				return report.Accepted;
			}

			public void DrawHighlight(LocalTargetInfo target)
			{
				GenDraw.DrawRadiusRing(negotiator.Position, range, Color.white);
				RoyalTitlePermitWorker_CallShuttle.DrawShuttleGhost(target, map, ThingDefOf.Shuttle, ThingDefOf.Shuttle.defaultPlacingRot);
			}

			public void OrderForceTarget(LocalTargetInfo target)
			{
				GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
				if (materiel == null || !materiel.TrySpendQuota(ColonialOfficeSupportCosts.WorkerTeamQuota))
				{
					Messages.Message("DMSNF_ColonialOffice_Support_InsufficientQuota".Translate(ColonialOfficeSupportCosts.WorkerTeamQuota), MessageTypeDefOf.RejectInput);
					return;
				}

				GenerateWorkerQuest(map, faction, target.Cell, permit);
			}

			public void OnGUI(LocalTargetInfo target)
			{
				if (!target.IsValid || !RoyalTitlePermitWorker_CallShuttle.ShuttleCanLandHere(target, map).Accepted)
				{
					GenUI.DrawMouseAttachment(TexCommand.CannotShoot);
				}
			}
		}

		private sealed class FireSupportQuotaTargetingSource : ITargetingSource
		{
			private readonly RoyalTitlePermitWorker_CallAirSupport inner;
			private readonly Map map;
			private readonly AirSupportDef supportDef;
			private readonly ThingDef selectedProjectile;
			private readonly ColonialOfficeFireSupportKind kind;
			private readonly int quotaCost;
			private readonly int cooldownTicks;

			internal FireSupportQuotaTargetingSource(
				RoyalTitlePermitWorker_CallAirSupport inner,
				Map map,
				AirSupportDef supportDef,
				ThingDef selectedProjectile,
				ColonialOfficeFireSupportKind kind,
				int quotaCost,
				int cooldownTicks)
			{
				this.inner = inner;
				this.map = map;
				this.supportDef = supportDef;
				this.selectedProjectile = selectedProjectile;
				this.kind = kind;
				this.quotaCost = quotaCost;
				this.cooldownTicks = cooldownTicks;
			}

			public bool CasterIsPawn => inner.CasterIsPawn;
			public bool IsMeleeAttack => inner.IsMeleeAttack;
			public bool Targetable => inner.Targetable;
			public bool MultiSelect => inner.MultiSelect;
			public bool HidePawnTooltips => inner.HidePawnTooltips;
			public Thing Caster => inner.Caster;
			public Pawn CasterPawn => inner.CasterPawn;
			public Verb GetVerb => inner.GetVerb;
			public Texture2D UIIcon => inner.UIIcon;
			public TargetingParameters targetParams => inner.targetParams;
			public ITargetingSource DestinationSelector => inner.DestinationSelector;

			// 取消原版 RoyalTitlePermitWorker_Targeted 的视线（LineOfSight）限制。
			// 远程火力支援应由迷雾/厚屋顶等 targetParams 规则约束，而不是请求者视线/距离。
			public bool CanHitTarget(LocalTargetInfo target) => target.IsValid;

			public bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
			{
				if (!target.IsValid)
				{
					return false;
				}

				if (inner.targetParams?.validator != null && !inner.targetParams.validator(target.ToTargetInfo(map)))
				{
					if (showMessages)
					{
						Messages.Message("DMSNF_ColonialOffice_Support_FireSupport_InvalidTarget".Translate(), new LookTargets(target.Cell, map), MessageTypeDefOf.RejectInput, historical: false);
					}

					return false;
				}

				return true;
			}

			public void DrawHighlight(LocalTargetInfo target)
			{
				// 只绘制目标高亮（原版红色/白色选点圈），不绘制以请求者为中心的大半径圈。
				if (target.IsValid)
				{
					GenDraw.DrawTargetHighlight(target);
				}
			}

			public void OnGUI(LocalTargetInfo target)
			{
				// 不绘制原版“不可射击”鼠标提示，避免距离/视线误判。
			}

			public void OrderForceTarget(LocalTargetInfo target)
			{
				if (ColonialOfficeRelationUtility.IsServiceSuspended())
				{
					Messages.Message(ColonialOfficeRelationUtility.ServiceSuspendedReason(), MessageTypeDefOf.RejectInput, historical: false);
					return;
				}

				GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
				if (materiel == null || !materiel.TrySpendQuota(quotaCost))
				{
					Messages.Message("DMSNF_ColonialOffice_Support_InsufficientQuota".Translate(quotaCost), MessageTypeDefOf.RejectInput);
					return;
				}

				GameComponent_DMSNFColonialOfficeSupportDeployments.TryGet()?.MarkFireSupportUsed(kind, cooldownTicks);

				List<AirSupportComp> originalComps = supportDef.comps!;
				try
				{
					supportDef.comps = BuildCompsWithProjectile(originalComps, selectedProjectile);
					inner.OrderForceTarget(target);
				}
				finally
				{
					supportDef.comps = originalComps;
				}
			}

			private static List<AirSupportComp> BuildCompsWithProjectile(List<AirSupportComp> comps, ThingDef projectile)
			{
				var result = new List<AirSupportComp>(comps.Count);
				for (int i = 0; i < comps.Count; i++)
				{
					if (comps[i] is AirSupportComp_Bombard bombard)
					{
						result.Add(CloneBombardWithProjectile(bombard, projectile));
					}
					else
					{
						result.Add(comps[i]);
					}
				}

				return result;
			}

			private static AirSupportComp_Bombard CloneBombardWithProjectile(AirSupportComp_Bombard source, ThingDef projectile)
			{
				return new AirSupportComp_Bombard
				{
					ProjectileDef = projectile,
					spreadRadius = source.spreadRadius,
					delayRange = source.delayRange,
					delayRangeSound = source.delayRangeSound,
					burstCount = source.burstCount,
					burstInterval = source.burstInterval,
					soundDef = source.soundDef
				};
			}
		}
	}
}
