using Verse;

namespace DMSNF.ColonialOffice
{
	/// <summary>
	/// 殖民办公室 CPCB 资质：舰队对殖民地工业能力的评定（非生产许可）。考证通过后写入 <c>obtainedMask</c>。
	/// </summary>
	public sealed class GameComponent_DMSNFColonialOfficeCpcbQualifications : GameComponent
	{
		private int obtainedMask;

		/// <summary>是否已发放「首次获得任一 CPCB」的全局配额奖励（撤证后再获证不重置）。</summary>
		private bool cpcbFirstGrantBonusAwarded;

		internal int ObtainedMask => obtainedMask;

		/// <summary>已持有 CPCB 档位数（0–5）；军事支援许可等级与此数量一致。</summary>
		internal int ObtainedBranchCount
		{
			get
			{
				int n = 0;
				for (int i = 0; i < 5; i++)
				{
					if ((obtainedMask & (1 << i)) != 0)
					{
						n++;
					}
				}

				return n;
			}
		}

		internal static int GetSupportCombatPermitLevelOrDefault()
		{
			GameComponent_DMSNFColonialOfficeCpcbQualifications qual = TryGet();
			return qual?.ObtainedBranchCount ?? 0;
		}

		public GameComponent_DMSNFColonialOfficeCpcbQualifications(Game game)
		{
		}

		internal static GameComponent_DMSNFColonialOfficeCpcbQualifications TryGet()
		{
			return Current.Game?.GetComponent<GameComponent_DMSNFColonialOfficeCpcbQualifications>()!;
		}

		internal bool Has(CpcbBranch branch)
		{
			int bit = 1 << (int)branch;
			return (obtainedMask & bit) != 0;
		}

		/// <summary>首次获得该档 CPCB：写入档案；全局仅首次发证时发放后勤部配额点数奖励。</summary>
		internal bool TryGrantFirstTime(CpcbBranch branch)
		{
			if (Has(branch))
			{
				return false;
			}

			obtainedMask |= 1 << (int)branch;
			GameComponent_DMSNFColonialOfficeMateriel materiel = GameComponent_DMSNFColonialOfficeMateriel.TryGet();
			if (!cpcbFirstGrantBonusAwarded)
			{
				cpcbFirstGrantBonusAwarded = true;
				if (materiel != null)
				{
					materiel.CreditQuotaPoints(
						MaterielEconomyRates.CpcbFirstGrantBonusQuotaPoints,
						"DMSNF_ColonialOffice_Quota_Msg_CpcbFirstGrant".Translate(
							BranchDisplayName(branch),
							MaterielEconomyRates.CpcbFirstGrantBonusQuotaPoints));
				}
			}

			materiel?.NotifyCpcbGranted();

			return true;
		}

		internal void Revoke(CpcbBranch branch)
		{
			obtainedMask &= ~(1 << (int)branch);
		}

		internal string BranchDisplayName(CpcbBranch branch)
		{
			return ("DMSNF_ColonialOffice_Qualification_" + branch + "_Name").Translate();
		}

		public override void ExposeData()
		{
			base.ExposeData();
			Scribe_Values.Look(ref obtainedMask, "dmsnfCpcbObtainedMask", 0);
			Scribe_Values.Look(ref cpcbFirstGrantBonusAwarded, "dmsnfCpcbFirstGrantBonusAwarded", false);
			if (Scribe.mode == LoadSaveMode.PostLoadInit && obtainedMask != 0)
			{
				cpcbFirstGrantBonusAwarded = true;
			}
		}
	}

	internal enum CpcbBranch
	{
		BS = 0,
		MN = 1,
		SE = 2,
		WP = 3,
		PM = 4
	}
}
