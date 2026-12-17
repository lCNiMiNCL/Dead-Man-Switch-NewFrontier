using System.Collections.Generic;
using RimWorld;
using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 殖民办公室机动编队专用：按 XML <c>selectionWeight</c> 公平填点，不复用原版
	/// <see cref="PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints"/> 的「最贵单位权重曲线」
	///（该曲线会把 150CP 龙骑权重放大、30CP 獒犬压到约 1%）。
	/// </summary>
	internal static class ColonialOfficeFairPawnGroupFill
	{
		private const string GatlingKindDefName = "DMS_Squad_ArmyDragoon_Gatling";

		/// <summary>机动支援：加特林菩萨最多 2 台（原版 kind 无 maxPerGroup，高 points 会把剩余预算全灌龙骑）。</summary>
		private const int SupportGatlingMaxPerGroup = 2;

		internal static bool UsesFairFill(PawnGroupKindDef kind)
		{
			if (kind == null)
			{
				return false;
			}

			return kind.defName == "DMS_SupportCombat_DragoonSweep"
				|| kind.defName == "DMS_SupportCombat_DragoonSweep_Fallback";
		}

		internal static bool UsesFairFill(ColonialOfficeSupportCombatGroup group)
		{
			return group == ColonialOfficeSupportCombatGroup.DragoonSweep;
		}

		internal static List<PawnGenOptionWithXenotype> ChoosePawnGenOptionsByPoints(
			float pointsTotal,
			List<PawnGenOption> options,
			PawnGroupMakerParms groupParms)
		{
			var chosen = new List<PawnGenOptionWithXenotype>();
			if (options == null || options.Count == 0 || groupParms?.faction == null)
			{
				return chosen;
			}

			if (groupParms.seed.HasValue)
			{
				Rand.PushState(groupParms.seed.Value);
			}

			try
			{
				float maxPawnCost = PawnGroupMakerUtility.MaxPawnCost(
					groupParms.faction,
					pointsTotal,
					groupParms.raidStrategy,
					groupParms.groupKind);
				float remaining = pointsTotal;
				bool leaderChosen = false;
				var kindCounts = new Dictionary<PawnKindDef, int>();
				var valid = new List<PawnGenOption>(options.Count);

				while (true)
				{
					valid.Clear();
					for (int i = 0; i < options.Count; i++)
					{
						PawnGenOption option = options[i];
						if (option?.kind == null)
						{
							continue;
						}

						if (option.Cost > remaining || option.Cost > maxPawnCost)
						{
							continue;
						}

						if (groupParms.generateFightersOnly && !option.kind.isFighter)
						{
							continue;
						}

						if (groupParms.raidStrategy != null
							&& !groupParms.raidStrategy.Worker.CanUsePawnGenOption(
								remaining,
								option,
								chosen,
								groupParms.faction))
						{
							continue;
						}

						if (groupParms.dontUseSingleUseRocketLaunchers
							&& option.kind.weaponTags != null
							&& option.kind.weaponTags.Contains("GunHeavy"))
						{
							continue;
						}

						if (leaderChosen && option.kind.factionLeader)
						{
							continue;
						}

						int maxPerGroup = GetEffectiveMaxPerGroup(option.kind);
						if (maxPerGroup > 0
							&& kindCounts.TryGetValue(option.kind, out int existing)
							&& existing >= maxPerGroup)
						{
							continue;
						}

						valid.Add(option);
					}

					if (valid.Count == 0)
					{
						break;
					}

					PawnGenOption pick = valid.RandomElementByWeight(o => o.selectionWeight);
					chosen.Add(new PawnGenOptionWithXenotype(pick, null, pick.selectionWeight));
					remaining -= pick.Cost;
					if (pick.kind.factionLeader)
					{
						leaderChosen = true;
					}

					if (!kindCounts.TryGetValue(pick.kind, out int count))
					{
						count = 0;
					}

					kindCounts[pick.kind] = count + 1;
				}
			}
			finally
			{
				// 中途异常也必须弹出随机状态，避免污染全局随机序列。
				if (groupParms.seed.HasValue)
				{
					Rand.PopState();
				}
			}

			return chosen;
		}

		private static int GetEffectiveMaxPerGroup(PawnKindDef kind)
		{
			if (kind == null)
			{
				return 0;
			}

			if (kind.defName == GatlingKindDefName)
			{
				return SupportGatlingMaxPerGroup;
			}

			return kind.maxPerGroup;
		}
	}
}
